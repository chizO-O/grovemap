# iMPrints CRM — Tenant C integrated branching

This is a **complete source solution candidate**, not a files-only UI patch. It combines the supplied Phase 1 source with the later campaign evidence UI fix and the new branch workspace integration. Preserve the existing source and database backups. Do not replace configuration containing your own credentials.

## What to open

Extract the ZIP into a new folder. Open `iMPrints.sln` inside `iMPrints_Crm`. Use Visual Studio on Windows or Developer PowerShell. This build is intended for the existing .NET 10 API/infrastructure and .NET Framework 4.8.1 WinForms client.

**Verification status:** The previous Phase 1 build/migration/tests were reported passing on your Windows machine. The new integration was source-reviewed here; the current environment has no .NET SDK, Visual Studio, Windows LocalDB or PowerShell. New compilation, API/UI execution, and live database acceptance are not claimed. Do not deploy until the following succeeds.

## 1. Back up and validate

Stop the existing API and WinForms and back up the source and all four SQL Server LocalDB databases. Check your own `iMPrints.Api/appsettings.json` and WinForms API base URL. Do not delete or reset any database.

Run in the solution directory:

```powershell
dotnet build iMPrints.sln
dotnet ef migrations has-pending-model-changes --project iMPrints.Infrastructure --startup-project iMPrints.Api --context TenantDbContext
dotnet run --project tests/iMPrints.Checks/iMPrints.Checks.csproj
```

Expect no pending model changes. This integration uses the already existing Phase 1 shared **20261216100000_AddBranchFoundation** migration; no extra EF migration is required for the source changes. The previously applied Phase 1 data migration must exist in all three tenant schemas. Check migration history rather than running it blindly. See `docs/BRANCHING-PHASE1.md` for explicit database connections and preflight commands if not already applied. Preserve the original database names including suffix 2. If build or model check fails, stop and inspect the error before starting the API.

If quotation/delivery/campaign-measurement tables were installed from `docs/AnalyticsExtension.sql`, preserve them. This is an optional SQL extension (not a new EF migration); any existing extension deployment should be verified separately.

## 2. Launch

```powershell
dotnet run --project iMPrints.Api/iMPrints.Api.csproj
```

Start `iMPrints.WinForms` in Visual Studio. Use the existing tenant credentials. The owner/admin account retains tenant-wide identity authority, while scoped roles have one branch.

## 3. Tenant C demo workflow

1. Log in as Tenant C admin/owner (existing `adminc`). Open **Branch Management**. Existing Davao Main and Tagum branches should remain as they are; their real database IDs are authoritative. The grid includes active staff, customer count and order count. Add/edit branches here. A branch cannot be deactivated while it has active assigned employees or if it is the last active branch.
2. Open **User Management → Add user**. Select Manager, Staff or Branch; explicitly choose an active branch. Owner accounts intentionally remain tenant-wide. Save. User Management shows the assigned branch; reassignments take effect at next login (old tokens are rejected).
3. Use the sidebar **Choose branch** workspace button. Select Davao or Tagum. The active branch is displayed in the sidebar even on Reporting & Analytics. Switching disposes the current view and returns Home so new screens load fresh data.
4. Add a customer, inquiry, lead, feedback, follow-up, inventory/equipment record or print order from that workspace. New standalone records take the selected branch; customer-linked transactions use the customer's valid branch. Print catalogue and prices remain tenant-wide. Branch employees are pinned to the assigned branch and have no switching option.
5. Open Reporting & Analytics. Its existing six main KPI cards, six main charts, additional print-volume/equipment-downtime/retention-trend visuals and legacy reports use the selected branch population. Lead conversion and lead report details are now enabled for attributed leads. Missing records yield empty/N/A rather than invented activity.
6. Click a KPI or graph selection. Inspect its calculation, actual supporting records and transaction detail. PDF exports explicitly carry the branch ID and report dates; the primary evidence dialog also includes print preview. The selected branch and dates stay consistent in drill-downs.
7. From eligible nonempty, reconciled evidence, propose a promotion or retention for that branch. A retention customer must be represented in that evidence. Admin/Owner approval requires a separate actor and a reason; a locally approved proposal remains PendingSync and cannot execute until genuine online server confirmation. Saved original evidence is immutable; the campaign evidence dialog has separate original and current/live views.
8. Switch to another branch and confirm its list, charts and campaigns change. Owners can explicitly select **All branches — reports and legacy evidence** for consolidated reporting and read-only campaign review; select an actual branch for operational screens/campaign actions.

Tenant A remains Basic, Tenant B Analytics, and Tenant C Enterprise. All tenants use the same schema; tier and role determine allowed modules. A/B have no branch selector and cannot access the branch workspace endpoint or supply a branch workspace header.

## 4. Legacy records

Existing unassigned records are NOT automatically moved into Davao or Tagum. In Branch Management select a destination branch then **Assign legacy records**. Confirm each customer's, lead's, inventory item's or equipment item's ownership. If assigning a previously unassigned customer, its NULL-branch inquiry/order/feedback/follow-up history is attributed to that branch in one transaction, after checking for known conflicting attribution. Verify ownership before accepting. For already assigned customers, old transaction records with NULL BranchId remain temporarily visible through their customer's current branch (same legacy convention as Phase 1); new records persist their own BranchId.

Existing legacy campaign snapshots are not rewritten, reverified, or given a fabricated branch. Unassigned campaigns are preserved in tenant-wide owner review. Assigned data cannot casually be moved across branches. If confirmed older histories span branches, reconcile them with the owner before using them for a lab demonstration. Reassignment of user accounts does not reassign customers or transactions.

## 5. Test

With the API running, execute these from the solution folder:

```powershell
.\tests\BranchingPhase1.ps1
.\tests\BranchingIntegration.ps1
```

Both default to read-only checks. The second verifies actual selected branch context, separate reporting populations, branch-specific lists, and forged/mismatched scope denial.

On a **disposable backed-up lab database only**, run:

```powershell
.\tests\BranchingIntegration.ps1 -CreateFixtures
```

This intentionally creates labeled test employee, customer, lead, completed print orders/payments and retention campaign history in both branches. It asks for explicit confirmation, does not send a real message, verifies that each employee cannot see or mutate the other branch's records, and checks the KPI/graph evidence and separate approval workflow. Test orders and campaign history are retained intentionally; do not run against a production database. Deactivate the test account afterwards. Windows test results are pending.

## 6. Limits and design choices

- Current dashboard visuals and formulas are preserved (M1–M6, V1–V6, S1–S3, and existing distribution definitions). This release changes their branch population and enables documented lead attribution; it does not replace the latest BI specification with earlier designs.
- Branch role can view analytics, evidence, campaign results and submit proposals; approval stays owner-only and execution/closure stays with the existing Owner/Manager workflow. Staff still cannot write inventory/equipment records. Proposals remain immutable after submission.
- Davao/Tagum are taken from the real database. If Tagum lacks activity, its analytics correctly show no data until actual transactions are created. No demo records are fabricated in an existing Enterprise database on restart.
- Cloud infrastructure is unconfigured in the supplied solution. **Full cross-database replication and automatic PendingSync → Confirmed reconciliation are not verified or completed by this branch integration.** Existing fail-closed behavior remains; do not force-confirm approvals or enable enterprise cloud sync without identity, branch ID, evidence and transaction replication tests.
- Source package has no generated IDE caches/build outputs and does not include a database replacement. It retains historical documentation for reference; follow this guide over older patch instructions.
