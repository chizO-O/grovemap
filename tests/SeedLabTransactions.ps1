# Explicit, append-only LAB top-up. Run only with the API connected to a disposable local database.
# This script does not reset, delete, modify, or fabricate links for existing records.
param(
    [string] $Api = 'http://localhost:5080',
    [string] $OwnerA = 'admin',
    [string] $OwnerB = 'adminb',
    [string] $OwnerC = 'adminc',
    [ValidateRange(200,10000)][int] $Target = 200,
    [switch] $CreateMissingBranchEmployees
)
$ErrorActionPreference = 'Stop'
$Api = $Api.TrimEnd('/')
if (([uri]$Api).Host -notin @('localhost','127.0.0.1','::1')) { throw 'Lab command only supports a loopback API.' }
if ((Read-Host 'Back up the disposable local databases, clear ALL cloud connection strings, and stop other writers. Type LAB to add synthetic data') -cne 'LAB') { return }
function Login([string] $Name) {
    $secret = Read-Host "Owner password for $Name" -AsSecureString
    $p = [pscredential]::new($Name,$secret).GetNetworkCredential().Password
    try { Invoke-RestMethod "$Api/api/auth/login" -Method Post -ContentType 'application/json' -Body (@{username=$Name;password=$p}|ConvertTo-Json) }
    finally { $p=$null }
}
function Call([string] $Path, $Session, [string] $Method = 'Get', $Body = $null, [int] $Branch = 0) {
    $headers = @{ Authorization = "Bearer $($Session.token)" }
    if ($Branch -gt 0) { $headers['X-Branch-Id'] = "$Branch" }
    $request = @{ Uri = "$Api/$Path"; Headers = $headers; Method = $Method }
    if ($null -ne $Body) { $request.ContentType = 'application/json'; $request.Body = ($Body | ConvertTo-Json -Depth 12) }
    Invoke-RestMethod @request
}
function AssertLocal($Session, [string] $Code) {
    $info = Call 'api/sync/status' $Session
    if ($info.tenantCode -ne $Code -or $info.databaseMode -ne 'Local' -or $info.cloudConfigured -ne $false) {
        throw "$Code is not verified local-only. Refusing to seed; configure a disposable local environment without cloud endpoints."
    }
}
function Counts($Session, [int] $Branch) {
    $orders = @(Call 'api/printorders' $Session 'Get' $null $Branch | Where-Object { $_.status -ne 'Cancelled' })
    $inquiries = @(Call 'api/inquiries' $Session 'Get' $null $Branch)
    $reviews = @(Call 'api/returnsfeedback' $Session 'Get' $null $Branch | Where-Object { $_.orderLinkStatus -eq 'Verified' })
    $complaints = @($reviews | Where-Object { $_.type -eq 'Complaint' }).Count
    $feedback = @($reviews | Where-Object { $_.type -eq 'Feedback' }).Count
    [pscustomobject]@{Branch=$Branch;Orders=$orders.Count;Inquiries=$inquiries.Count;Complaints=$complaints;Feedback=$feedback;Total=($orders.Count+$inquiries.Count+$complaints+$feedback)}
}
$definitions = @(
    @{Code='TENANTA'; Tier='Basic'; Name=$OwnerA},
    @{Code='TENANTB'; Tier='Analytics'; Name=$OwnerB},
    @{Code='TENANTC'; Tier='Enterprise'; Name=$OwnerC}
)
$sessions = @{}
# Validate all three targets BEFORE writing any data.
foreach ($d in $definitions) {
    $s = Login $d.Name
    if ($s.role -ne 'AdminOwner' -or $s.tier -ne $d.Tier) { throw "Unexpected account or tier for $($d.Code)" }
    AssertLocal $s $d.Code
    $sessions[$d.Code] = $s
}
$run = [Guid]::NewGuid().ToString('N').Substring(0,8)
$summary = @()
foreach ($d in $definitions) {
    $s = $sessions[$d.Code]; $code = $d.Code
    $branches = @(0)
    if ($code -eq 'TENANTC') {
        $branches = @(Call 'api/branches' $s | Where-Object { $_.isActive } | Sort-Object id | ForEach-Object {[int]$_.id})
        if ($branches.Count -lt 2) { throw 'Tenant C requires at least two active branches. Create/activate them before running the seed.' }
        $users = @(Call 'api/users' $s)
        foreach ($branch in $branches) {
            foreach ($role in @('Manager','Staff')) {
                if (@($users | Where-Object {$_.branchId -eq $branch -and $_.role -eq $role -and $_.isActive}).Count -eq 0) {
                    if (!$CreateMissingBranchEmployees) { Write-Warning "Branch $branch has no active $role. Create one in User Management, or rerun with -CreateMissingBranchEmployees."; continue }
                    $username = "lab-$branch-$($role.ToLowerInvariant())-$run"
                    $secret = Read-Host "Set password (8+ characters) for new $username" -AsSecureString
                    $password = [pscredential]::new($username,$secret).GetNetworkCredential().Password
                    try { $null = Call 'api/users' $s 'Post' @{username=$username;fullName="LAB $role Branch $branch";password=$password;role=$role;branchId=$branch;email=''} }
                    finally { $password=$null }
                    Write-Host "Created branch employee $username"
                }
            }
        }
    }
    $perBranch = [int][math]::Ceiling($Target / [double]$branches.Count)
    foreach ($branch in $branches) {
        AssertLocal $s $code
        $before = Counts $s $branch
        Write-Host "$code workspace $branch starts with $($before.Total) valid combined records."
        # A complete cohort provides at least one record in each category, even if the old total meets the threshold.
        $needs = [math]::Max(0,$perBranch-$before.Total)
        $cycles = [int][math]::Ceiling($needs/4.0)
        if ($before.Orders -eq 0 -or $before.Inquiries -eq 0 -or $before.Complaints -eq 0 -or $before.Feedback -eq 0) { $cycles = [math]::Max(1,$cycles) }
        if ($cycles -gt 0) {
            $services = @(Call 'api/printorders/services' $s 'Get' $null $branch | Where-Object { $_.unitPrice -gt 0 })
            if ($services.Count -eq 0) { throw "$code needs an active print service." }
            $customers = @()
            for ($i=0; $i -lt [math]::Min(8,$cycles); $i++) {
                $customers += Call 'api/customers' $s 'Post' @{firstName="LAB $run";lastName="$code B$branch Customer $i"; email='';phone='';city='Synthetic lab fixture'} $branch
            }
            for ($i=0; $i -lt $cycles; $i++) {
                # Dates remain within the current dashboard year and never extend into the future.
                $today = (Get-Date).Date
                $day = $today.AddDays(-($i % [math]::Max(1,[math]::Min(90,$today.DayOfYear)))).ToString('yyyy-MM-dd')
                $customer = $customers[$i % $customers.Count]
                $service = $services[$i % $services.Count]
                $tag = "LAB $run $code B$branch #$i"
                $item = @{printServiceId=$service.id;quantity=(1+($i%20));width=1;height=1;specification=$tag}
                $order = Call 'api/printorders' $s 'Post' @{customerId=$customer.id;syncId=[Guid]::NewGuid().ToString();orderDate=$day;fulfillmentMethod='Pickup';deliveryAddress='';notes=$tag;discount=0;items=@($item)} $branch
                # Complete genuinely recorded lab purchases through the normal workflow.
                $null = Call "api/printorders/$($order.id)/status" $s 'Post' @{status='In Production'} $branch
                $null = Call "api/printorders/$($order.id)/status" $s 'Post' @{status='Ready'} $branch
                $null = Call "api/printorders/$($order.id)/payments" $s 'Post' @{amount=$order.totalAmount;method='Cash';paymentDate=$day;referenceNo=$tag} $branch
                $null = Call "api/printorders/$($order.id)/status" $s 'Post' @{status='Completed'} $branch
                $null = Call 'api/inquiries' $s 'Post' @{customerId=$customer.id;serviceRequested='Document Printing';inquiryDate=$day;description="$tag Synthetic inquiry";status='Resolved'} $branch
                $null = Call 'api/returnsfeedback' $s 'Post' @{customerId=$customer.id;printOrderId=$order.id;type='Complaint';subject="$tag Lab issue";details='Synthetic quality issue for testing';rating=0;status='Resolved';dateRecorded=$day} $branch
                $null = Call 'api/returnsfeedback' $s 'Post' @{customerId=$customer.id;printOrderId=$order.id;type='Feedback';subject="$tag Lab rating";details='Synthetic customer feedback for testing';rating=(1+($i%5));status='Resolved';dateRecorded=$day} $branch
                if ($i % 10 -eq 0) { Write-Host "$code B$branch cohort $($i+1)/$cycles" }
            }
        }
        # Create a few leads for an empty analytics workspace; they are not counted towards 200.
        if ($d.Tier -ne 'Basic' -and @(Call 'api/leads' $s 'Get' $null $branch).Count -eq 0) {
            foreach ($stage in @('New','Contacted','Interested','Qualified','Quoted','Converted','Lost')) {
                $null = Call 'api/leads' $s 'Post' @{fullName="LAB $run $code B$branch $stage";contact='Lab';serviceInterest='Document Printing';source='Walk-in';stage=$stage;notes='Synthetic fixture';dateAdded=(Get-Date).ToString('yyyy-MM-dd')} $branch
            }
        }
        $after = Counts $s $branch
        if ($after.Total -lt $perBranch) { throw "Verification failed for $code branch $branch" }
        $summary += [pscustomobject]@{Tenant=$code; Branch=$branch; Orders=$after.Orders; Inquiries=$after.Inquiries; Complaints=$after.Complaints; Feedback=$after.Feedback; Total=$after.Total}
    }
}
$summary | Format-Table -AutoSize
$summary | Group-Object Tenant | ForEach-Object {
    $total = ($_.Group | Measure-Object -Property Total -Sum).Sum
    if ($total -lt $Target) { throw "$($_.Name) has only $total qualifying records." }
    Write-Host "PASS: $($_.Name) $total combined qualifying records" -ForegroundColor Green
}
Write-Host "LAB $run complete. Existing records preserved. Legacy unlinked feedback, returns and cancelled orders not counted."
