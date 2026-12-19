# Opt-in SQL Server LocalDB verification. Creates and drops ONLY a uniquely named test database.
# Run in Windows PowerShell from the solution directory after the solution builds.
[CmdletBinding()]
param([Parameter(Mandatory=$true)][switch]$RunDisposableLocalDbTest)
$ErrorActionPreference='Stop'
if (!$RunDisposableLocalDbTest) { throw 'Explicit -RunDisposableLocalDbTest is required.' }
$db='iMPrints_CustomerMigration_TEST_' + [guid]::NewGuid().ToString('N')
$conn="Server=(localdb)\MSSQLLocalDB;Database=$db;Integrated Security=True;TrustServerCertificate=True"
$root=Split-Path -Parent $PSScriptRoot
function Sql([string]$statement) {
    $c=New-Object System.Data.SqlClient.SqlConnection -ArgumentList $conn
    try {
        $c.Open()
        $q=$c.CreateCommand()
        $q.CommandText=$statement
        $q.CommandTimeout=60
        [void]$q.ExecuteNonQuery()
    }
    finally { $c.Dispose() }
}
function Migrate([string]$target) {
    & dotnet ef database update $target --project iMPrints.Infrastructure --startup-project iMPrints.Api --context TenantDbContext --connection $conn
    if ($LASTEXITCODE -ne 0) { throw "Could not migrate disposable database to $target." }
}
Push-Location $root
try {
    Migrate '20261217100000_LinkFeedbackToPrintOrders'
    Sql @"
INSERT INTO [Customers] ([SyncId],[CustomerCode],[FullName],[Email],[Phone],[Address],[IsActive],[LifetimeValue],[CreatedAt],[UpdatedAt],[Version])
VALUES ('72767428-FE7F-4BDE-8FAD-C6F788CDEAA1',N'NORMALIZE-TEST',N'Maria Dela Cruz',N'legacy@example.invalid',N'09123456789',N'House 12, address as recorded',1,0,SYSUTCDATETIME(),SYSUTCDATETIME(),0);
"@
    Migrate '20261217180000_NormalizeCustomerIdentity'
    Sql @"
IF NOT EXISTS (SELECT 1 FROM [Customers] WHERE [CustomerCode]=N'NORMALIZE-TEST' AND [SyncId]='72767428-FE7F-4BDE-8FAD-C6F788CDEAA1' AND [FullName]=N'Maria Dela Cruz' AND [LegacyFullName]=N'Maria Dela Cruz' AND [Address]=N'House 12, address as recorded' AND [LegacyAddress]=N'House 12, address as recorded' AND [FirstName] IS NULL AND [LastName] IS NULL AND [City] IS NULL)
    THROW 51001,'Legacy source details were not preserved.',1;
UPDATE [Customers] SET [LegacyFullName]=NULL,[FirstName]=N'Maria',[LastName]=N'Dela Cruz',[LegacyAddress]=NULL,[HouseUnit]=N'12',[StreetName]=N'Main Street',[Barangay]=N'Lab Barangay',[City]=N'Davao City',[PostalCode]=N'8000',[Country]=N'Philippines' WHERE [CustomerCode]=N'NORMALIZE-TEST';
IF NOT EXISTS (SELECT 1 FROM [Customers] WHERE [CustomerCode]=N'NORMALIZE-TEST' AND [FullName]=N'Maria Dela Cruz' AND [Address]=N'12 Main Street, Lab Barangay, Davao City, 8000, Philippines')
    THROW 51002,'Computed values do not match name/address parts.',1;
BEGIN TRY
    UPDATE [Customers] SET [FirstName]=NULL WHERE [CustomerCode]=N'NORMALIZE-TEST';
    THROW 51003,'Database accepted a structured customer without a first name.',1;
END TRY
BEGIN CATCH
    IF ERROR_NUMBER()<>547 THROW;
END CATCH;
"@
    Write-Host 'PASS existing row and stable identity survive; structured values compute and invalid name is rejected.' -ForegroundColor Green
}
finally {
    # Generated name cannot refer to any existing application database. Never use app configuration here.
    [System.Data.SqlClient.SqlConnection]::ClearAllPools()
    $master=New-Object System.Data.SqlClient.SqlConnection -ArgumentList "Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=True;TrustServerCertificate=True"
    try {
        $master.Open()
        $q=$master.CreateCommand()
        $q.CommandText="IF DB_ID(N'$db') IS NOT NULL BEGIN ALTER DATABASE [$db] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [$db]; END"
        [void]$q.ExecuteNonQuery()
    } finally { $master.Dispose(); Pop-Location }
}
