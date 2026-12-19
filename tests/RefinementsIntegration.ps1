# Explicit opt-in integration tests. Creates permanent labelled fixtures and policy revisions.
param([string] $Api='http://localhost:5080', [string] $SuperAdmin='superadmin',
    [string] $OwnerA='admin', [string] $OwnerB='adminb', [string] $OwnerC='adminc')
$ErrorActionPreference='Stop'
$Api=$Api.TrimEnd('/')
if (([uri]$Api).Host -notin @('localhost','127.0.0.1','::1')) { throw 'Use a disposable local test API.' }
if ((Read-Host 'This creates new policy versions and LAB fixtures. Back up first; type LAB') -cne 'LAB') {return}
function Check([string]$Name,[bool]$Passed) { if (!$Passed) {throw "FAIL $Name"}; Write-Host "PASS $Name" -ForegroundColor Green }
function Login([string]$Name,[string]$Password='') {
    if (!$Password) { $sec=Read-Host "Password for $Name" -AsSecureString; $Password=[pscredential]::new($Name,$sec).GetNetworkCredential().Password }
    Invoke-RestMethod "$Api/api/auth/login" -Method Post -ContentType 'application/json' -Body (@{username=$Name;password=$Password}|ConvertTo-Json)
}
function Call([string]$Path,$Session,[string]$Method='Get',$Body=$null,[int]$Branch=0){
    $headers=@{Authorization="Bearer $($Session.token)"}
    if($Branch -gt 0){$headers['X-Branch-Id']="$Branch"}
    $requestArgs=@{Uri="$Api/$Path";Headers=$headers;Method=$Method}
    if($null -ne $Body){$requestArgs.ContentType='application/json';$requestArgs.Body=$Body|ConvertTo-Json -Depth 12}
    Invoke-RestMethod @requestArgs
}
function Reject([string]$Name,[scriptblock]$Action,[int]$Status){
    try{$null=&$Action}catch{Check $Name ($null -ne $_.Exception.Response -and [int]$_.Exception.Response.StatusCode -eq $Status);return}
    Check $Name $false
}
$super=Login $SuperAdmin
$a=Login $OwnerA
$b=Login $OwnerB
$c=Login $OwnerC
Check 'Platform account' ($super.role -eq 'SuperAdmin')
foreach($s in @($a,$b,$c)){
    $status=Call 'api/sync/status' $s
    Check 'Disposable local-only' ($status.databaseMode -eq 'Local' -and $status.cloudConfigured -eq $false)
}
$plans=@(Call 'api/subscriptions' $super)
foreach($plan in $plans){
    $d=Call "api/subscriptions/$($plan.id)/features" $super
    Check "$($plan.code) entitlement list" ($d.modulesByRole.AdminOwner -contains 'User Management')
    Check "$($plan.code) role gating" ($d.modulesByRole.Staff -notcontains 'User Management')
    if($plan.code -eq 'TENANTA'){Check 'Basic excludes analytics' ($d.modulesByRole.AdminOwner -notcontains 'Reporting and Analytics')}
    if($plan.code -eq 'TENANTC'){Check 'Enterprise includes analytics & branches' ($d.modulesByRole.AdminOwner -contains 'Reporting and Analytics' -and $d.modulesByRole.AdminOwner -contains 'Branch Management')}
}
$key=[guid]::NewGuid().ToString('N').Substring(0,8)
$draft=Call 'api/policies' $super
$v1=Call 'api/policies' $super 'Post' @{terms="$($draft.terms) `nLAB $key revision 1";privacy="$($draft.privacy) `nLAB $key revision 1"}
foreach($s in @($a,$b,$c)){
    Check 'New policy visible to owner' ((Call 'api/policies' $s).version -eq $v1.version)
    $null=Call "api/policies/$($v1.version)/acknowledge" $s 'Post' @{}
    Check 'Acknowledgement saved' ($null -ne (Call 'api/policies' $s).acknowledgedAtUtc)
}
Reject 'Tenant cannot publish policy' {Call 'api/policies' $a 'Post' @{terms='x';privacy='y'}} 403
$v2=Call 'api/policies' $super 'Post' @{terms="$($draft.terms) `nLAB $key revision 2";privacy="$($draft.privacy) `nLAB $key revision 2"}
Check 'New revision distinct' ($v2.version -gt $v1.version)
Check 'Old revision receipts preserved' (@(Call "api/policies/$($v1.version)/acknowledgements" $super | Where-Object {$null -ne $_.acceptedAtUtc}).Count -ge 3)
Check 'New revision requires fresh acknowledgement' ($null -eq (Call 'api/policies' $a).acknowledgedAtUtc)
Reject 'Cannot acknowledge outdated policy version' {Call "api/policies/$($v1.version)/acknowledge" $a 'Post' @{}} 409
foreach($s in @($a,$b,$c)){
    $null=Call "api/policies/$($v2.version)/acknowledge" $s 'Post' @{}
}
$day=(Get-Date).ToString('yyyy-MM-dd')
$lead=Call 'api/leads' $b 'Post' @{fullName="LAB $key Lead";contact='Lab';serviceInterest='Document Printing';stage='New';source='Walk-in';notes='Dynamic KPI test'}
$old=Call "api/dashboard/overview?from=$day&to=$day" $b
$before=@(($old.cards|Where-Object {$_.code -eq 'V4'}).points|Where-Object {$_.evidenceKey -eq 'Converted'})[0].value
$rate=($old.cards|Where-Object {$_.code -eq 'M4'}).level
$lead.stage='Converted'
$null=Call "api/leads/$($lead.id)" $b 'Put' $lead
$new=Call "api/dashboard/overview?from=$day&to=$day" $b
$after=@(($new.cards|Where-Object {$_.code -eq 'V4'}).points|Where-Object {$_.evidenceKey -eq 'Converted'})[0].value
Check 'Conversion graph recalculates after transition' ($after -eq ($before+1))
Check 'Lead conversion KPI recalculates after transition' (($new.cards|Where-Object {$_.code -eq 'M4'}).level -gt $rate)
$detail=Call "api/dashboard/drilldown?code=V4&kind=G&key=Converted&from=$day&to=$day" $b
Check 'Converted graph evidence includes updated lead' ($detail.balanced -and @($detail.rows|ForEach-Object {$_.cells.LeadId}) -contains "$($lead.id)")
foreach($s in @($a,$b)){
    $username="lab-$key-$($s.tier.ToLowerInvariant())"
    $password='Lab!'+[guid]::NewGuid().ToString('N')
    $employee=Call 'api/users' $s 'Post' @{username=$username;fullName="LAB $key Staff";role='Staff';password=$password;email=''}
    $staff=Login $username $password
    $null=Call "api/users/$($employee.id)" $s 'Delete'
    Reject 'Deactivated token denied' {Call 'api/customers' $staff} 403
    $null=Call "api/users/$($employee.id)/activate" $s 'Post' @{}
    $staff=Login $username $password
    Check 'Reactivated employee can access assigned modules' ($staff.role -eq 'Staff')
    $null=Call "api/users/$($employee.id)" $s 'Delete'
}
Write-Host "LAB $key refinements complete. Policy revisions and test lead retained; A/B test staff deactivated."
