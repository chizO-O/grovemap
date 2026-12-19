# Final laboratory — Phase 1: Branch foundation
**Updated source baseline:** iMPrints_Crm (4).zip, December 16, 2026.

This is the integrated branch foundation source candidate, not a new UI redesign. Keep your original folder and database backups. The latest dashboard and campaign editors are unchanged.

## Implemented
- Shared TenantDbContext schema for all three subscriptions.
- Nullable BranchId columns for PrintOrders, Leads, Inquiries, FollowUps and ReturnFeedbacks.
- Branch foreign keys and indexes for these tables, Equipment, InventoryItems, DashboardKpiSnapshots and tenant AspNetUsers. Orphaned existing branch IDs stop the migration rather than being deleted or reassigned.
- Current tenant/tier/subscription, account, role and active branch verified on MVC requests using the same tenant lease; changed role/branch/tier requires a fresh login. Scoped Enterprise roles cannot sign in without an active branch; owners are tenant-wide, A/B single-site.
- Request-local EF filters for branch-owned data and related orders/items/payments/maintenance/jobs. Cross-branch lookups and create/update validations on the main EF-based controllers. Owner can explicitly attach unassigned customer/lead/equipment/inventory via API; assigned owner-independent records cannot be moved in this phase.
- Login and user DTOs expose BranchId. Owner can use existing POST/PUT api/users with branchId to assign an Enterprise manager/staff/Branch account. For example when creating Tagum's manager, include the actual active Tagum id. Basic/Analytics cannot create Branch-role users. User role changes replace identity membership rather than altering a composite key.
- Preserve existing branch assignments and existing tenant tier/plan/sync setting on restart. Only new empty demo databases get automatic branch fixture assignment. Existing unassigned records remain unassigned.
- All tenant MVC database requests now use the validated cloud/local lease, rather than assuming a legacy local provider is cloud.
- EF design-time default databases match the current suffix-2 local configuration. Still specify a connection for each migration.
- Added policy/migration/SQL-generation checks to tests/iMPrints.Checks and a read-only API smoke check at tests/BranchingPhase1.ps1.

## Decisions for this checkpoint
- Branch scope follows the **subscription tier**, using your current role/module matrix (Tenant C Enterprise in the current baseline).
- Existing customer-linked rows with unknown historical branch retain NULL in the new column. Their temporary visibility follows the customer's current branch, matching the earlier reporting behavior. New customer-linked rows have a persistent BranchId when the customer has an established branch. Rows with neither assignment are owner-visible only. Explicit historical attribution, branch transfer and reporting formula reconciliation remain Phase 3/4 work.
- Owner-created standalone operational records may remain unassigned if the old screen cannot choose a branch yet. Only the owner sees them; the API accepts explicit valid branchId. Phase 2/3 will provide the UI to prevent new unassigned records.
- Full branch management and user assignment UI is **Phase 2**. Adding an Enterprise Manager/Staff/Branch through the old user editor (which has no branch selector) will fail validation; use the API with branchId for testing or wait for Phase 2. Existing assigned accounts continue to work.
- The branch lead charts remain unavailable in the existing BI calculation until Phase 4; no formula/UI changes beyond common scope resolution.
- The cloud is not configured. No cloud sync acceptance is claimed. Approvals remain PendingSync in local mode. Existing sync implementation does not yet support the new fields and all related entities as a complete replication workflow. New FK constraints also require proper branch identity mapping before cloud operation; do not enable cloud based on this checkpoint.
- The current staff view-only role rule for equipment/inventory is now enforced in backend writes. Existing staff UI may show buttons; UI alignment follows Phase 3.
- Local API requests now fail closed with 503 if the platform/tenant identity cannot be verified. This is intentional; the configured platform LocalDB is still the offline source for verification.

## Step 1 — Before opening this source
1. Stop API and WinForms.
2. Back up your existing source folder and your four local SQL Server databases using SSMS / SQL Server Object Explorer. Do not delete or reset any database.
3. Extract the new ZIP to a new folder. Open its iMPrints.sln, or open Developer PowerShell in the folder containing that solution.
4. Check iMPrints.Api/appsettings.json on your machine. Expected database names, based on the submitted archive: iMPrints_Platform2, iMPrints_TenantA2, iMPrints_TenantB2, iMPrints_TenantC2. Keep your own private settings. Do not share tokens or passwords.

## Step 2 — Build and verify model before database writes
Run from the solution directory:

```powershell
dotnet build iMPrints.sln
dotnet ef migrations has-pending-model-changes --project iMPrints.Infrastructure --startup-project iMPrints.Api --context TenantDbContext
dotnet ef migrations script 20261210100000_AddCampaignEvidenceGovernance 20261216100000_AddBranchFoundation --project iMPrints.Infrastructure --startup-project iMPrints.Api --context TenantDbContext
dotnet run --project tests/iMPrints.Checks/iMPrints.Checks.csproj
```

Expected: build success, no pending model changes, migration script containing only the new columns/FKs/indexes for Up, and PASS results. The new migration/snapshot were prepared manually because no .NET SDK is available in the execution environment. **If the build, migration model comparison or test runner fails, stop and send the actual error rather than applying the migration or starting the API.** The test runner uses an EF model-only connection string for SQL text generation; it does not create that database.

## Step 3 — Read-only preflight for pre-existing branch IDs
Run this in each actual tenant database before applying the migration; all results should be empty. If a row is returned, verify its correct ownership with the owner and repair it explicitly before migrating.

```sql
SELECT 'AspNetUsers' AS SourceTable,t.Id,t.BranchId FROM AspNetUsers t LEFT JOIN Branches b ON b.Id=t.BranchId WHERE t.BranchId IS NOT NULL AND b.Id IS NULL
UNION ALL SELECT 'Equipment',t.Id,t.BranchId FROM Equipment t LEFT JOIN Branches b ON b.Id=t.BranchId WHERE t.BranchId IS NOT NULL AND b.Id IS NULL
UNION ALL SELECT 'InventoryItems',t.Id,t.BranchId FROM InventoryItems t LEFT JOIN Branches b ON b.Id=t.BranchId WHERE t.BranchId IS NOT NULL AND b.Id IS NULL
UNION ALL SELECT 'DashboardKpiSnapshots',t.Id,t.BranchId FROM DashboardKpiSnapshots t LEFT JOIN Branches b ON b.Id=t.BranchId WHERE t.BranchId IS NOT NULL AND b.Id IS NULL;
```

## Step 4 — Apply additive migration to all three tenant schemas
Only after backup and successful Step 2/3. Check the exact target names from your config first.

```powershell
foreach ($db in 'iMPrints_TenantA2','iMPrints_TenantB2','iMPrints_TenantC2') {
    $conn = "Server=(localdb)\MSSQLLocalDB;Database=$db;Trusted_Connection=True;TrustServerCertificate=True;"
    dotnet ef database update 20261216100000_AddBranchFoundation --project iMPrints.Infrastructure --startup-project iMPrints.Api --context TenantDbContext --connection $conn
    if ($LASTEXITCODE -ne 0) { throw "Migration failed for $db; stop here." }
    dotnet ef migrations list --project iMPrints.Infrastructure --startup-project iMPrints.Api --context TenantDbContext --connection $conn
    if ($LASTEXITCODE -ne 0) { throw "Could not verify migration for $db." }
}
```

No new PlatformDbContext migration is needed. Do not migrate unrelated legacy databases. The API normally migrates local schemas and seeds on startup, so wait until the above verification is complete before launching it.

## Step 5 — Local API smoke checks
Start the API:

```powershell
dotnet run --project iMPrints.Api/iMPrints.Api.csproj
```

In a second PowerShell window at the same solution folder, run:

```powershell
.\tests\BranchingPhase1.ps1
```

The script asks for passwords (no secrets are printed), then checks owner/manager branch scope, scoped customer/lead/equipment/inventory lists, attempts another branch report, and validates A/B restrictions. If a test account differs from your database, pass -BasicUser, -AnalyticsUser, -Owner or -BranchUser. Default scoped test account is managerc. A dataset containing only one branch's customers can pass a scoped-list test without proving cross-branch isolation. Add controlled Tagum records and tests during Phase 2/3.

## Step 6 — Manual acceptance before Phase 2
- Login adminc: confirm existing branches are visible and the new dashboard still opens.
- Login managerc: confirm own branch data only (unassigned equipment/leads intentionally hidden). Confirm no Branch Management module.
- Login adminb: confirm BI works, no Branch Management.
- Login admin: confirm basic customer/inquiry workflow, no analytics or branching.
- In the Tenant C local database use read-only SELECT Id,UserName,BranchId FROM AspNetUsers; record assignments. Stop/restart API; confirm they have not changed.
- For the owner, GET api/users now includes branchId. If using API to create a test user, specify the actual assigned active branchId in addition to username/fullName/password/role/email. Use only disposable test data.
- Confirm existing campaign records were retained and no local approval became Confirmed without genuine synchronization.

## Remaining phases
Phase 2: branch CRUD, management UI, branch selectors and full owner user assignment UI.
Phase 3: historical reconciliation, complete branch-specific CRM screens and cross-branch integration tests.
Phase 4: analytics scope selector, lead attribution, drill-down and campaign alignment, preserving evidence history.
Phase 5: Windows end-to-end verification and lab demonstration.

**Verification here:** source/static checks only. No .NET SDK, Visual Studio, or Windows LocalDB was available; no compilation, test suite execution or live migration was performed. The supplied archive contains existing fixture/test outputs from previous dates, not a current pass. Do not treat this as a production-ready authorization audit.
