# Run against a backed-up DISPOSABLE lab database only when -CreateFixtures is supplied.
# Without -CreateFixtures, the script is a read-only branch isolation smoke test.
param(
    [string] $Api = 'http://localhost:5080',
    [string] $Owner = 'adminc',
    [string] $BranchUser = 'managerc',
    [switch] $CreateFixtures
)
$ErrorActionPreference = 'Stop'
$Api = $Api.TrimEnd('/')
function Check([string] $Name, [bool] $Ok) {
    if (!$Ok) { throw "FAIL: $Name" }
    Write-Host "PASS: $Name" -ForegroundColor Green
}
function Login([string] $Name, [string] $Password = '') {
    if (!$Password) {
        $sec = Read-Host "Password for $Name" -AsSecureString
        $cred = New-Object System.Management.Automation.PSCredential($Name,$sec)
        $Password = $cred.GetNetworkCredential().Password
    }
    Invoke-RestMethod "$Api/api/auth/login" -Method Post -ContentType 'application/json' -Body (@{username=$Name;password=$Password}|ConvertTo-Json)
}
function Call([string] $Path, $Session, [string] $Method = 'Get', $Body = $null, [int] $Branch = 0) {
    $headers = @{ Authorization = "Bearer $($Session.token)" }
    if ($Branch -gt 0) { $headers['X-Branch-Id'] = "$Branch" }
    $requestArgs = @{ Uri = "$Api/$Path"; Headers = $headers; Method = $Method }
    if ($null -ne $Body) { $requestArgs['ContentType'] = 'application/json'; $requestArgs['Body'] = ($Body | ConvertTo-Json -Depth 15) }
    Invoke-RestMethod @requestArgs
}
function Reject([string] $Name, [scriptblock] $Request, [int[]] $Status = @(400,403,404)) {
    try { $null = & $Request }
    catch {
        $response = $_.Exception.Response
        Check $Name ($null -ne $response -and $Status -contains [int]$response.StatusCode)
        return
    }
    Check $Name $false
}
$ownerSession = Login $Owner
$userSession = Login $BranchUser
Check 'Tenant C owner' ($ownerSession.tier -eq 'Enterprise' -and $ownerSession.role -eq 'AdminOwner')
Check 'Scoped Tenant C employee' ($userSession.tier -eq 'Enterprise' -and $userSession.branchId -gt 0 -and (@('Manager','Branch') -contains $userSession.role))
$branches = @(Call 'api/branches' $ownerSession | Where-Object {$_.isActive})
$own = [int]$userSession.branchId
$other = [int](($branches | Where-Object {$_.id -ne $own} | Select-Object -First 1).id)
Check 'Two distinct active branches required' ($other -gt 0)
$visible = @(Call 'api/branches/workspace' $userSession)
Check 'Employee sees exactly assigned workspace' ($visible.Count -eq 1 -and $visible[0].id -eq $own)
Reject 'Employee workspace header cannot impersonate another branch' { Call 'api/customers' $userSession 'Get' $null $other } @(403)
Reject 'Employee cannot query another dashboard branch' { Call "api/dashboard/overview?branchId=$other" $userSession } @(403)
Reject 'Owner selected workspace and report branch must agree' { Call "api/dashboard/overview?branchId=$other" $ownerSession 'Get' $null $own } @(403)
foreach ($branch in @($own,$other)) {
    $board = Call 'api/dashboard/overview' $ownerSession 'Get' $null $branch
    Check "Overview scope $branch" ($board.branchId -eq $branch -and @($board.cards).Count -eq 12)
    $legacy = Call 'api/dashboard' $ownerSession 'Get' $null $branch
    Check "Legacy KPI/report scope $branch" ($legacy.branchId -eq $branch -and @($legacy.kpis).Count -eq 6)
    foreach ($path in @('api/customers','api/leads','api/printorders','api/inventory','api/equipment','api/promotions','api/retention-actions')) {
        $rows = @(Call $path $ownerSession 'Get' $null $branch)
        Check "Scoped list $path branch $branch" (@($rows | Where-Object {$_.branchId -ne $branch}).Count -eq 0)
    }
}
if (!$CreateFixtures) {
    Write-Host 'Read-only checks completed. Use -CreateFixtures on a disposable lab database for controlled writes and cross-branch evidence.'
    return
}
if ((Read-Host 'This creates permanent test orders/payments/campaign history. Type LAB to continue') -cne 'LAB') { return }
$key = [Guid]::NewGuid().ToString('N').Substring(0,8)
$pwd = 'Lab!' + [Guid]::NewGuid().ToString('N')
$employee = @{ username="lab-$key"; fullName="LAB $key Tagum manager"; password=$pwd; role='Manager'; email="lab-$key@example.invalid" }
Reject 'New scoped employee requires branch' { Call 'api/users' $ownerSession 'Post' $employee } @(400)
$employee.branchId = $other
$new = Call 'api/users' $ownerSession 'Post' $employee
Check 'Employee saved in selected branch' ($new.branchId -eq $other)
$changes = @{fullName="LAB $key Updated Manager"; role='Manager'; email=''; branchId=$other; isActive=$true; newPassword='short'}
Reject 'Invalid replacement password is rejected' { Call "api/users/$($new.id)" $ownerSession 'Put' $changes } @(400)
$changes.newPassword = $null
$null = Call "api/users/$($new.id)" $ownerSession 'Put' $changes
$edited = Call 'api/users' $ownerSession | Where-Object {$_.id -eq $new.id} | Select-Object -First 1
Check 'Employee changes persisted without losing branch or status' ($edited.fullName -eq $changes.fullName -and $edited.branchId -eq $other -and $edited.isActive)
Check 'Optional employee email can actually be cleared' ([string]::IsNullOrEmpty($edited.email))

$otherSession = Login $employee.username $pwd
Check 'Employee login reflects assigned branch' ($otherSession.branchId -eq $other)
$null = Call "api/users/$($new.id)" $ownerSession 'Delete'
Reject 'Deactivated employee token cannot transact' { Call 'api/customers' $otherSession } @(403)
$null = Call "api/users/$($new.id)/activate" $ownerSession 'Post' @{}
$otherSession = Login $employee.username $pwd
Check 'Employee reactivation restores selected branch' ($otherSession.branchId -eq $other)
$day = (Get-Date).ToString('yyyy-MM-dd')
$service = Call 'api/printorders/services' $ownerSession | Where-Object { $_.unitPrice -gt 0 } | Select-Object -First 1
Check 'Active printing service' ($null -ne $service)
$fixtures = @()
foreach ($branch in @($own,$other)) {
    $customer = Call 'api/customers' $ownerSession 'Post' @{firstName="LAB $key";lastName="B$branch";email='';phone='';city='Lab test'} $branch
    Check 'Customer created in selected workspace' ($customer.branchId -eq $branch)
    $lead = Call 'api/leads' $ownerSession 'Post' @{fullName="LAB $key Lead B$branch";contact='Lab test';serviceInterest='Document Printing';source='Walk-in';stage='Converted';notes='Lab fixture';dateAdded=$day} $branch
    Check 'Lead created in selected workspace' ($lead.branchId -eq $branch)
    $item = @{printServiceId=$service.id;quantity=1;width=1;height=1;specification="LAB $key"}
    $draft = @{customerId=$customer.id;syncId=[Guid]::NewGuid().ToString();orderDate=$day;fulfillmentMethod='Pickup';deliveryAddress='';notes="LAB $key";discount=0;items=@($item)}
    $order = Call 'api/printorders' $ownerSession 'Post' $draft $branch
    Check 'Order persisted in selected workspace' ($order.branchId -eq $branch)
    $null = Call "api/printorders/$($order.id)/status" $ownerSession 'Post' @{status='In Production'} $branch
    $null = Call "api/printorders/$($order.id)/status" $ownerSession 'Post' @{status='Ready'} $branch
    $null = Call "api/printorders/$($order.id)/payments" $ownerSession 'Post' @{amount=$order.totalAmount;method='Cash';paymentDate=$day;referenceNo="LAB $key"} $branch
    $order = Call "api/printorders/$($order.id)/status" $ownerSession 'Post' @{status='Completed'} $branch
    $fixtures += [pscustomobject]@{Branch=$branch;Customer=$customer;Lead=$lead;Order=$order}
}
foreach ($f in $fixtures) {
    $rival = $fixtures | Where-Object {$_.Branch -ne $f.Branch}
    $session = if ($f.Branch -eq $own) { $userSession } else { $otherSession }
    $tag = "LAB $key verified feedback"
    $review = @{customerId=$f.Customer.id;type='Feedback';subject=$tag;details='Synthetic order evidence';rating=4;status='Resolved';dateRecorded=$day}
    Reject 'Feedback without order is rejected' { Call 'api/returnsfeedback' $session 'Post' $review } @(400)
    $review.printOrderId = $rival.Order.id
    Reject 'Cross-branch feedback is rejected' { Call 'api/returnsfeedback' $session 'Post' $review } @(400)
    $review.printOrderId = $f.Order.id
    $savedReview = Call 'api/returnsfeedback' $session 'Post' $review
    Check 'Feedback is linked to real order and branch' ($savedReview.printOrderId -eq $f.Order.id -and $savedReview.branchId -eq $f.Branch -and $savedReview.orderLinkStatus -eq 'Verified')
    $orders = @(Call 'api/printorders' $session)
    Check 'Employee can see own order only' (($orders.id -contains $f.Order.id) -and ($orders.id -notcontains $rival.Order.id))
    Reject 'Other branch order detail denied' { Call "api/printorders/$($rival.Order.id)" $session } @(404)
    Reject 'Other branch status change denied' { Call "api/printorders/$($rival.Order.id)/status" $session 'Post' @{status='Cancelled'} } @(404)
    Reject 'Other branch lead drilldown denied' { Call "api/dashboard/leads/$($rival.Lead.id)" $session } @(404)
    $evidence = Call "api/dashboard/drilldown?code=M1&kind=K&from=$day&to=$day" $session
    $ids = @($evidence.rows | ForEach-Object { $_.cells.OrderId })
    Check 'KPI evidence uses same branch records' ($evidence.branchId -eq $f.Branch -and $evidence.balanced -and ($ids -contains "$($f.Order.id)") -and ($ids -notcontains "$($rival.Order.id)"))
    $month = (Get-Date).ToString('yyyy-MM')
    $graph = Call "api/dashboard/drilldown?code=V1&kind=G&key=$month&from=$day&to=$day" $session
    Check 'Revenue graph evidence uses same scope' ($graph.branchId -eq $f.Branch -and $graph.balanced -and (@($graph.rows | ForEach-Object { $_.cells.OrderId }) -contains "$($f.Order.id)") -and (@($graph.rows | ForEach-Object { $_.cells.OrderId }) -notcontains "$($rival.Order.id)"))
    $proposal = @{branchId=$f.Branch;customerId=$f.Customer.id;basisType='KPI';basisKey='M1';evidenceFrom=$day;evidenceTo=$day;actionType='Callback';channel='Call';problemStatement='Lab branch evidence requires review.';solutionStatement='Lab proposes a callback test only.';reason='Lab verification of branch evidence isolation and approval rule.';startDate=$day;endDate=$day}
    $ret = Call 'api/retention-actions' $session 'Post' $proposal
    Check 'Branch proposal saved with verified snapshot' ($ret.branchId -eq $f.Branch -and $ret.approvalStatus -eq 'Pending' -and $ret.evidenceStatus -eq 'Verified')
    Reject 'Scoped employee cannot approve' { Call "api/retention-actions/$($ret.id)/approve" $session 'Post' @{reason='Lab attempted unauthorized approval'} } @(403)
    Reject 'Owner in other workspace cannot approve' { Call "api/retention-actions/$($ret.id)/approve" $ownerSession 'Post' @{reason='Lab attempted wrong workspace'} $rival.Branch } @(404)
    $approved = Call "api/retention-actions/$($ret.id)/approve" $ownerSession 'Post' @{reason='Lab test of separate owner approval.'} $f.Branch
    Check 'Owner approves only selected branch proposal' ($approved.approvalStatus -eq 'Approved')
    if ($approved.approvalSyncStatus -eq 'PendingSync') {
        Reject 'Offline-approved campaign cannot execute' { Call "api/retention-actions/$($ret.id)/send" $ownerSession 'Post' @{reason='Lab offline block must prevent this execution'} $f.Branch } @(400)
    }
}
Write-Host "Fixtures retained for lab inspection: LAB $key. Deactivate test employee from User Management when finished."
