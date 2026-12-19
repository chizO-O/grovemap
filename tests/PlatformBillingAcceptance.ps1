# Local disposable lab only. By default read-only; -RecordAndVoidFixture leaves an explicit voided audit receipt.
param([string]$Api='http://localhost:5080', [string]$SuperAdmin='superadmin', [string]$TenantOwner='admin', [switch]$RecordAndVoidFixture)
$ErrorActionPreference='Stop'
$Api=$Api.TrimEnd('/')
if (([uri]$Api).Host -notin @('localhost','127.0.0.1','::1','[::1]')) { throw 'Local API required.' }
function Check([string]$Name,[bool]$Pass) { if (!$Pass) { throw "FAIL $Name" }; Write-Host "PASS $Name" -ForegroundColor Green }
function Login([string]$Username) {
    $secret=Read-Host "Password for $Username" -AsSecureString
    $password=[pscredential]::new($Username,$secret).GetNetworkCredential().Password
    try { Invoke-RestMethod "$Api/api/auth/login" -Method Post -ContentType 'application/json' -Body (@{username=$Username;password=$password}|ConvertTo-Json) }
    finally { $secret=$null; $password=$null }
}
function Call([string]$Path,$Session,[string]$Method='Get',$Body=$null) {
    $request=@{Uri="$Api/$Path";Headers=@{Authorization="Bearer $($Session.token)"};Method=$Method}
    if ($null -ne $Body) { $request.ContentType='application/json'; $request.Body=$Body|ConvertTo-Json -Depth 10 }
    Invoke-RestMethod @request
}
function Reject([string]$Name,[int]$Status,[scriptblock]$Action) {
    try { $null=& $Action }
    catch { Check $Name ($null -ne $_.Exception.Response -and [int]$_.Exception.Response.StatusCode -eq $Status); return }
    Check $Name $false
}
$platform=Login $SuperAdmin
$catalog=Call 'api/subscriptions/catalog' $platform
Check 'Local authoritative platform' ($catalog.storeMode -eq 'Local (authoritative)' -and $catalog.canWrite)
Check 'Three ordered plan cards' (($catalog.plans.tier -join ',') -eq 'Basic,Analytics,Enterprise')
Check 'Plan B includes reporting' (@($catalog.plans[1].includedModules | Where-Object { $_ -like '*Reporting*' }).Count -gt 0)
Check 'Plan C includes branch management' (@($catalog.plans[2].includedModules | Where-Object { $_ -like '*Branch*' }).Count -gt 0)
$policy=Call 'api/policies' $platform
Check 'Terms can load in local authority' ($policy.canWrite -and $policy.storeMode -eq 'Local (authoritative)')
$owner=Login $TenantOwner
Reject 'Tenant cannot read platform catalogue' 403 { Call 'api/subscriptions/catalog' $owner }
Reject 'Tenant cannot read platform income' 403 { Call 'api/subscriptions/income' $owner }
Reject 'Tenant cannot record platform payment' 403 { Call 'api/subscriptions/payments' $owner 'Post' @{} }
$today=(Get-Date).ToString('yyyy-MM-dd')
$route="api/subscriptions/income?from=$today&to=$today"
$before=Call $route $platform
$total=[decimal]0
foreach ($row in @($before.payments)) { if ($row -and !$row.voidedAtUtc) { $total += [decimal]$row.amount } }
Check 'Receipt rows reconcile with actual collected total' ($total -eq [decimal]$before.collectedTotal)
$projection=[decimal]0
foreach ($row in @($before.activeSubscriptions)) { if ($row -and $row.hasSubscription) { $projection += [decimal]$row.monthlyFee } }
Check 'Current fee projection is calculated separately' ($projection -eq [decimal]$before.projectedMonthlyFee)
if (!$RecordAndVoidFixture) { return }
if ((Read-Host 'Back up and use DISPOSABLE lab only. This leaves a voided synthetic receipt. Type LAB') -cne 'LAB') { return }
$dto=@{paymentKey=[guid]::NewGuid().ToString();tenantId=$catalog.tenants[0].id;paidOn=$today;amount=123.45;method='Cash';reference=('LAB-SUB-'+[guid]::NewGuid().ToString('N'))}
$invalid=$dto.Clone(); $invalid.amount=-1
Reject 'Negative receipt rejected' 400 { Call 'api/subscriptions/payments' $platform 'Post' $invalid }
$payment=Call 'api/subscriptions/payments' $platform 'Post' $dto
try {
    $retry=Call 'api/subscriptions/payments' $platform 'Post' $dto
    Check 'Same request does not duplicate receipt' ($retry.id -eq $payment.id)
    $duplicate=$dto.Clone(); $duplicate.paymentKey=[guid]::NewGuid().ToString()
    Reject 'Duplicate reference rejected' 409 { Call 'api/subscriptions/payments' $platform 'Post' $duplicate }
    $after=Call $route $platform
    Check 'Collection increases only once' ([decimal]$after.collectedTotal -eq ([decimal]$before.collectedTotal+123.45))
} finally {
    $null=Call "api/subscriptions/payments/$($payment.id)/void" $platform 'Post' @{reason='Correction of explicitly authorized disposable lab fixture.'}
}
$afterVoid=Call $route $platform
Check 'Void preserves evidence and excludes amount from income' ([decimal]$afterVoid.collectedTotal -eq [decimal]$before.collectedTotal -and @($afterVoid.payments | Where-Object {$_.id -eq $payment.id -and $_.voidedAtUtc}).Count -eq 1)
