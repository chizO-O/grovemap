# For an existing disposable lab ONLY. Normal startup already tries to associate
# recognizable original fixtures with compatible existing synthetic purchase orders.
# This command creates a clearly labelled replacement DEMO purchase only for the remaining
# original sample rows, and attaches via the ordinary scoped API. No records are deleted.
[CmdletBinding()]
param(
    [string] $Api = 'http://localhost:5080',
    [ValidateSet('A','B','C','All')][string] $Tenant = 'All',
    [string] $OwnerA = 'admin',
    [string] $OwnerB = 'adminb',
    [string] $OwnerC = 'adminc'
)
$ErrorActionPreference = 'Stop'
$Api = $Api.TrimEnd('/')
if (([uri]$Api).Host -notin @('localhost','127.0.0.1','::1')) { throw 'Lab repair requires a loopback API.' }
Write-Host 'This command repairs only identified ORIGINAL SAMPLE rows. It may create synthetic purchase orders and simulated payments; lab revenue and transaction counts can change.'
if ((Read-Host 'Back up disposable databases, remove ALL cloud connection strings, stop other writers. Type REPAIR DEMO to continue') -cne 'REPAIR DEMO') { return }
function Login([string]$Name) {
    $secret = Read-Host "Owner password for $Name" -AsSecureString
    $p = [pscredential]::new($Name,$secret).GetNetworkCredential().Password
    try { Invoke-RestMethod "$Api/api/auth/login" -Method Post -ContentType 'application/json' -Body (@{username=$Name;password=$p}|ConvertTo-Json) }
    finally { $p=$null }
}
function Call([string]$Path,$Session,[string]$Method='Get',$Body=$null,[int]$Branch=0) {
    $headers = @{Authorization="Bearer $($Session.token)"}
    if ($Branch -gt 0) { $headers['X-Branch-Id']="$Branch" }
    $request=@{Uri="$Api/$Path";Method=$Method;Headers=$headers}
    if ($null -ne $Body) { $request.ContentType='application/json'; $request.Body=($Body|ConvertTo-Json -Depth 12) }
    Invoke-RestMethod @request
}
function AssertLocal($Session,[string]$Code) {
    $info=Call 'api/sync/status' $Session
    if ($info.tenantCode -ne $Code -or $info.databaseMode -ne 'Local' -or $info.cloudConfigured -ne $false) {
        throw "$Code is not verified local-only. Refusing to repair."
    }
}
function FixtureSyncId([string]$Key) {
    # Stable per original sample row. If the command is interrupted before linking, retry
    # retrieves the already-created order by SyncId rather than making another purchase.
    $sha=[System.Security.Cryptography.SHA256]::Create()
    try {
        $hash=$sha.ComputeHash([System.Text.Encoding]::UTF8.GetBytes("iMPrints-OriginalSampleRepair-v1:$Key"))
        $first = New-Object byte[] 16
        [Array]::Copy($hash,$first,16)
        [Guid]::new($first)
    } finally { $sha.Dispose() }
}
$definitions=@(
    @{Tag='A';Code='TENANTA';Tier='Basic';Name=$OwnerA},
    @{Tag='B';Code='TENANTB';Tier='Analytics';Name=$OwnerB},
    @{Tag='C';Code='TENANTC';Tier='Enterprise';Name=$OwnerC}
) | Where-Object {$Tenant -eq 'All' -or $_.Tag -eq $Tenant}
$sessions=@{}
foreach($d in $definitions) {
    $s=Login $d.Name
    if($s.role -ne 'AdminOwner' -or $s.tier -ne $d.Tier) {throw "Unexpected owner/tier for $($d.Code)."}
    AssertLocal $s $d.Code
    $sessions[$d.Code]=$s
}
$known=@('SampleComplaint','SampleFeedback','WrongSize','LateDelivery','GreatQuality')
$summary=@()
$unassignedCount=0
foreach($d in $definitions) {
    $code=$d.Code; $s=$sessions[$code]
    $branches=@(0)
    if($d.Tag -eq 'C') {
        $branches=@(Call 'api/branches/workspace' $s | ForEach-Object {[int]$_.id})
        if($branches.Count -eq 0) {throw 'Tenant C requires at least one active workspace.'}
        $unassigned=@(Call 'api/branches/unassigned' $s | Where-Object {$_.kind -eq 'Customer'})
        $unassignedCount += $unassigned.Count
        if($unassigned.Count -gt 0) {Write-Warning "$($unassigned.Count) customers have no confirmed branch. Assign their true branch in Branch Management before repairing their samples. No ownership is guessed."}
    }
    foreach($branch in $branches) {
        AssertLocal $s $code
        $rows=@(Call 'api/returnsfeedback' $s 'Get' $null $branch)
        $pending=@($rows | Where-Object {$null -eq $_.printOrderId -and $_.demoFixtureKind -in $known})
        $repairCount=0
        $services=@()
        if($pending.Count -gt 0) {
            $services=@(Call 'api/printorders/services' $s 'Get' $null $branch | Where-Object {$_.unitPrice -gt 0})
            if($services.Count -eq 0) {throw "$code B$branch needs an active priced print service."}
        }
        foreach($row in $pending) {
            AssertLocal $s $code
            $day=([DateTime]$row.dateRecorded).Date
            if($day -gt (Get-Date).Date -or $day -lt [DateTime]'1753-01-03') {throw "Sample #$($row.id) has an invalid historical date. Review manually."}
            $marker="LAB FEEDBACK REPAIR $code B$branch RF$($row.id)"
            $sync=(FixtureSyncId "$code/$branch/$($row.id)").ToString()
            $method='Pickup'; $delivery=''; $orderDay=$day; $due=$day
            $width=1; $height=1
            $service=$services | Where-Object {$_.category -eq 'Document Printing'} | Select-Object -First 1
            if($row.demoFixtureKind -eq 'WrongSize') {
                $service=$services | Where-Object {$_.category -eq 'Tarpaulin' -and $_.pricingMethod -eq 'PerSqFt'} | Select-Object -First 1
                if($null -eq $service) {throw "Sample #$($row.id) needs an active square-foot-priced tarpaulin print service."}
                $width=3; $height=6
            } elseif($row.demoFixtureKind -eq 'LateDelivery') {
                $method='Delivery'; $delivery='Synthetic lab delivery location (not a real address)'
                $orderDay=$day.AddDays(-3); $due=$day.AddDays(-2)
            }
            if($null -eq $service) {$service=$services[0]}
            $item=@{printServiceId=$service.id;quantity=1;width=$width;height=$height;specification="$marker synthetic print specification"}
            $body=@{customerId=$row.customerId;syncId=$sync;orderDate=$orderDay.ToString('yyyy-MM-dd');dueDate=$due.ToString('yyyy-MM-dd');
                fulfillmentMethod=$method;deliveryAddress=$delivery;notes=$marker;discount=0;items=@($item)}
            $order=Call 'api/printorders' $s 'Post' $body $branch
            if($order.notes -cne $marker -or $order.customerId -ne $row.customerId -or ([DateTime]$order.orderDate).Date -gt $day -or
                ($branch -gt 0 -and $order.branchId -ne $branch) -or $order.status -eq 'Cancelled') {
                throw "Replacement order for sample #$($row.id) is inconsistent. No link was fabricated."
            }
            if($order.status -eq 'Pending') {$order=Call "api/printorders/$($order.id)/status" $s 'Post' @{status='In Production'} $branch}
            if($order.status -eq 'In Production') {$order=Call "api/printorders/$($order.id)/status" $s 'Post' @{status='Ready'} $branch}
            if($order.status -eq 'Ready') {
                $balance=[decimal]$order.totalAmount-[decimal]$order.amountPaid
                if($balance -gt 0) {$order=Call "api/printorders/$($order.id)/payments" $s 'Post' @{amount=$balance;method='Cash';referenceNo=$marker} $branch}
                $order=Call "api/printorders/$($order.id)/status" $s 'Post' @{status='Completed'} $branch
            }
            if($order.status -ne 'Completed') {throw "Replacement demo order $($order.orderNumber) did not complete."}
            # Preserve the original sample content, original recorded date, ID and customer.
            # Existing unrelated reviews are never touched.
            $record=@{id=$row.id;customerId=$row.customerId;printOrderId=$order.id;type=$row.type;subject=$row.subject;details=$row.details;
                rating=$row.rating;status=$row.status;dateRecorded=$day.ToString('yyyy-MM-dd')}
            $null=Call "api/returnsfeedback/$($row.id)" $s 'Put' $record $branch
            $saved=@(Call ("api/returnsfeedback?search="+[uri]::EscapeDataString($order.orderNumber)) $s 'Get' $null $branch | Where-Object {$_.id -eq $row.id})
            if($saved.Count -ne 1 -or $saved[0].orderLinkStatus -ne 'Verified' -or $saved[0].printOrderId -ne $order.id -or $saved[0].orderNumber -ne $order.orderNumber) {
                throw "Verification failed for sample #$($row.id)."
            }
            $repairCount++
            Write-Host "$code B$branch sample #$($row.id) -> $($order.orderNumber)" -ForegroundColor Green
        }
        $after=@(Call 'api/returnsfeedback' $s 'Get' $null $branch)
        $remaining=@($after | Where-Object {$_.demoFixtureKind -in $known -and $_.orderLinkStatus -ne 'Verified'})
        $unknown=@($after | Where-Object {$null -eq $_.printOrderId -and $_.demoFixtureKind -notin $known})
        $summary += [pscustomobject]@{Tenant=$code;Branch=$branch;Repaired=$repairCount;SampleIssues=$remaining.Count;UnconfirmedOther=$unknown.Count}
        if($unknown.Count -gt 0) {Write-Warning "$code B$branch has $($unknown.Count) other unconfirmed historical records. Identify the actual purchase order manually; no evidence will be guessed."}
    }
}
$summary | Format-Table -AutoSize
if(($summary | Where-Object {$_.SampleIssues -gt 0}).Count -gt 0 -or $unassignedCount -gt 0) {
    Write-Warning 'Some original linked/branch evidence still needs review. Inactive/unassigned branches are not repaired by this command.'
} else {
    Write-Host 'PASS: all recognized original demo reviews in the processed active workspaces have verified purchase-order evidence.' -ForegroundColor Green
}
