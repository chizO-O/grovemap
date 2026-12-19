# Read-only API smoke checks. Run after the build/migrations and starting the API.
# Prompts for credentials without printing password or bearer tokens.
param(
    [string] $Api = 'http://localhost:5080',
    [string] $Owner = 'adminc',
    [string] $BranchUser = 'managerc',
    [string] $BasicUser = 'admin',
    [string] $AnalyticsUser = 'adminb'
)
$ErrorActionPreference = 'Stop'
$Api = $Api.TrimEnd('/')
function Login([string] $UserName) {
    $secure = Read-Host "Password for $UserName" -AsSecureString
    $credential = New-Object System.Management.Automation.PSCredential($UserName, $secure)
    $payload = @{username=$UserName;password=$credential.GetNetworkCredential().Password} | ConvertTo-Json
    try { return Invoke-RestMethod -Uri "$Api/api/auth/login" -Method Post -ContentType 'application/json' -Body $payload }
    finally { Remove-Variable payload,credential,secure -ErrorAction SilentlyContinue }
}
function Check([string] $Name, [bool] $Ok) {
    if (!$Ok) { throw "FAIL: $Name" }
    Write-Host "PASS: $Name" -ForegroundColor Green
}
function Get-Rows([string] $Path, $Session) {
    Invoke-RestMethod -Uri "$Api/$Path" -Headers @{Authorization="Bearer $($Session.token)"} -Method Get
}
function Expect-403([string] $Path, $Session) {
    try {
        $null = Get-Rows $Path $Session
    } catch {
        $response = $_.Exception.Response
        if ($response -and [int]$response.StatusCode -eq 403) { return $true }
        throw
    }
    return $false
}
$ownerSession=Login $Owner
Check 'Tenant C owner is Enterprise and unscoped' ($ownerSession.tier -eq 'Enterprise' -and $ownerSession.role -eq 'AdminOwner' -and $null -eq $ownerSession.branchId)
$branches=@(Get-Rows 'api/branches' $ownerSession)
Check 'At least one active branch' (@($branches | Where-Object {$_.isActive}).Count -gt 0)
$branchSession=Login $BranchUser
Check 'Tenant C scoped account has a branch' ($branchSession.tier -eq 'Enterprise' -and $null -ne $branchSession.branchId)
$branchId=$branchSession.branchId
Check 'Assigned branch is active' (@($branches | Where-Object {$_.id -eq $branchId -and $_.isActive}).Count -eq 1)
Check 'Scoped user cannot administer branches' (Expect-403 'api/branches' $branchSession)
foreach($path in @('api/customers','api/leads','api/equipment','api/inventory')) {
    $own=@(Get-Rows $path $branchSession)
    $other=@($own | Where-Object {$_.branchId -ne $branchId})
    Check "$path returns only assigned branch (rows: $($own.Count))" ($other.Count -eq 0)
}
$otherBranch=@($branches | Where-Object {$_.isActive -and $_.id -ne $branchId}) | Select-Object -First 1
if($otherBranch) {
    Check 'Reporting denies another branch' (Expect-403 "api/dashboard/overview?branchId=$($otherBranch.id)" $branchSession)
} else {
    Write-Host 'SKIP: no other active branch for cross-branch report check.'
}
$basicSession=Login $BasicUser
Check 'Basic remains single-site' ($basicSession.tier -eq 'Basic' -and $null -eq $basicSession.branchId)
Check 'Basic cannot access branches' (Expect-403 'api/branches' $basicSession)
Check 'Basic cannot access BI' (Expect-403 'api/dashboard/overview' $basicSession)
$analyticsSession=Login $AnalyticsUser
Check 'Analytics remains single-site' ($analyticsSession.tier -eq 'Analytics' -and $null -eq $analyticsSession.branchId)
Check 'Analytics cannot access branches' (Expect-403 'api/branches' $analyticsSession)
$null=Get-Rows 'api/dashboard/overview' $analyticsSession
Check 'Analytics dashboard responds' $true
Remove-Variable ownerSession,branchSession,basicSession,analyticsSession -ErrorAction SilentlyContinue
Write-Host 'Read-only Phase 1 smoke checks completed. No records were created or edited.'
