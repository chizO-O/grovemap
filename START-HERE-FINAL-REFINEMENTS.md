# iMPrints CRM — integrated final refinements

Use this file first. This is a full source solution based on the previously delivered Tenant C integrated branching ZIP, not a small overlay. Keep a backup of your old source, configuration, and **all databases**. The previous branch foundation migration remains unchanged.

## Build and security hotfix (revision 7 — current)

This release fixes compiler error CS0103 in `ReportPdfExporter.cs` (the platform-income flag was used outside its declaring method). PDF scope is now determined by the saved report type within the shared renderer, so platform exports identify the platform while tenant and branch reports retain their normal scope. It also fixes the two CS8629 warnings in the print-order controller: missing area dimensions still fail validation; checked, non-null decimal values are used for price calculation.

The reported NU1902/NU1903 Identity package advisories (GHSA-47j5-f64q-w7xc and GHSA-fq9x-gv3c-8fxr) identify 10.0.16 as their fixed .NET 10 package version. Identity Core, Identity EF, related Microsoft EF/Core and ASP.NET Core references are aligned to 10.0.16; OpenAPI is 2.13.0 and crypto references are 10.0.16 to meet the updated packages' dependency requirements. No vulnerability-warning suppression was added. Install the latest supported .NET 10 SDK and ASP.NET Core 10 runtime (at least the patched 10.0.16 runtime), and restore NuGet packages from Visual Studio. Stop the API and client first. In Developer PowerShell at the extracted solution root, run:

```powershell
dotnet restore iMPrints.sln --force-evaluate
dotnet build iMPrints.sln --no-restore
dotnet list iMPrints.sln package --vulnerable --include-transitive
```

If the original error remains, confirm that Visual Studio opened this extracted revision and use Clean Solution then Rebuild Solution. No new database migration or data reset is needed for revision 7; earlier migrations still apply. Source/archive checks were performed, but actual NuGet restore, Windows compilation and runtime checks must be performed on your computer.

## Super Admin: tier catalogue, policy authority and subscription income (revision 6)

Stop the running WinForms/API processes, back up the source and local AND cloud databases, extract this complete solution, restore NuGet packages and rebuild. The new platform-only EF migration `20261218023000_AddPlatformBillingAndPolicyCache` adds subscription receipts and a separate read-only cloud-policy cache. No tenant/branch schema is changed by this revision. Startup migrates the selected platform plus local schemas; if cloud had been offline, reconnect and restart the API to migrate cloud before routing to it. Do not delete the database to upgrade.

**Subscriptions:** the Super Admin's module opens on a three-card comparison (A Basic, B Analytics, C Enterprise), with actual saved fees, current active subscriber counts, tenant names and the modules derived from the same role/tier permissions enforced by the API. A card's View subscribers button opens its filtered tenant list; select a tenant, then Edit subscription or View role permissions. There is no global invented plan price or automatic price update. Existing monthly fees are preserved; missing subscription rows are labelled Not configured and can be configured through Edit subscription. A zero configured fee is distinct from missing. Active counts use inclusive start/end dates and active subscription status. Monthly fee projections are not proof of payment.

**Terms and conditions:** previously a configured cloud connection forced policy access to fail when the API was using the local database. In an intentional local-only exam deployment, set `Sync:CloudFirst` to `false` in the API's effective configuration (or leave PlatformCloud blank when there is no cloud). For the existing API user-secrets configuration, if it overrides appsettings, set the same key from the solution folder:

```powershell
dotnet user-secrets set "Sync:CloudFirst" "false" --project iMPrints.Api
```

Restart the API and sign in again. Local authoritative mode is a separate deployment; its policies, acknowledgements and receipt ledger are local, not automatically merged into the real cloud. Do not use this setting to bypass cloud authority in a production deployment. With cloud-first enabled and a reachable migrated cloud, Super Admin can review/edit both documents and publish a new immutable version; a tenant owner opens Terms & Privacy and acknowledges that exact current version. While cloud is offline, the module displays the last successfully cached published policy (including cache time and warning); if none exists it shows a clearly labelled preview/draft, not a published policy. Publishing, viewing authoritative acknowledgements/history and creating acknowledgements are disabled offline. Reconnect and Refresh. The default text remains a draft for institutional review; review actual obligations, contact details and privacy provisions before publishing.

**Income & payments:** as Super Admin, go to Subscription Management > Income & payments. Choose From and To, then Load period. Record payment only when money has actually been received; explicitly choose the tenant, amount in PHP, date, payment method and unique receipt/reference number. Save the receipt. This records a collection, not an automatic charge, subscription activation or refund. If a receipt is erroneous, select it and Void erroneous receipt with a reason; the retained voided row is excluded from collections. Select the reporting date range and Export PDF. PDF includes total actual receipts in the selected inclusive period, current monthly fees (separate projection), tenant/tier breakdown, reference, date, method, operator, void reason, evidence rows, and calculation/source details. No CSV. This is platform subscription income only, not the tenants' print-order sales, not profit or a verified bank balance. No historic collections are inferred or fabricated. When there are no receipts, actual income is zero until you record genuine receipts. When cloud is unavailable, authoritative billing writes and income export are paused; catalogue can show the explicitly labelled stale local copy.

**Verification:** run `dotnet build iMPrints.sln`, both existing C# harnesses and `./tests/PlatformBillingAcceptance.ps1` against your local-only lab. The read-only acceptance script checks actual permission denials, policy authority, plan features and reconciled receipt/projection totals. Add `-RecordAndVoidFixture` only on a backed-up, disposable local exam database: it records and voids a marked test receipt, preserving the audit row. The WinForms harness tests the tier cards, date invalidation, receipt form retry, PDF parsing and offline restrictions. Manually exercise terms publishing/tenant acknowledgement on the disposable lab and reconnect/cloud cache behavior when appropriate. The .NET/Windows/SQL runtime is not available in the source-editing environment; tests are provided but must be run on the exam PC.

## Returns & Feedback evidence and layout (revision 5)

This revision fixes the purchase order picker that overlapped Details. The selected customer and purchase order occupy separate fixed rows above the scrolling editor; all action buttons stay in a fixed footer. The grid puts the actual purchase order number first, beside its evidence status. Clicking a linked complaint, return or feedback restores the exact saved purchase order number, date and status. The customer and order of a linked record remain locked. New/unconfirmed rows offer only non-cancelled orders for the same customer/workspace dated on or before the record date. No order is auto-selected. Changing the record date filters out ineligible choices. A previously verified order cancelled later remains visible for historical evidence and does not count as verified KPI evidence.

**Why older samples showed "Legacy - unlinked":** the original sample seeder inserted reviews before the purchase-order foreign key existed. Those rows never had an actual stored order ID. Normal startup now recognizes the exact original synthetic review templates (including the three starter examples) and associates them only with compatible original synthetic purchases, using the same customer, branch and permissible date. Named scenarios also require compatible order details. It prefers completed orders and never changes already-linked records or attaches a real/unknown historical review to an arbitrary order. The original review IDs, dates, subjects and details remain intact. Fresh databases create order-backed synthetic review fixtures directly after seeding purchases and branch ownership. No new schema migration is required in revision 5: the existing PrintOrderId FK is used.

To fix any remaining old SAMPLE records when their original seeded purchase cannot be found, first back up your disposable local lab databases, clear cloud connection strings, rebuild and start the revised API. From the solution directory in Windows PowerShell run:

```powershell
./tests/RepairSampleFeedback.ps1
```

Confirm REPAIR DEMO and enter the tenant owner passwords. Use `-Tenant A`, `-Tenant B` or `-Tenant C` to repair only one tenant. The command only processes the server-recognized original sample templates that still lack an order. It explicitly creates a marked replacement synthetic purchase through the normal order API, with a real database order ID, matching customer/branch and an order date no later than the old review; it completes the simulated order and payment through the normal workflow (completion/payment times are the actual repair-run times, not recovered historical events). It then updates and verifies the review, searches by its purchase order, and prints a per-workspace summary. This is demo evidence, not proof of a genuine past purchase. Extra synthetic orders/payments change lab totals; that is why this is a deliberate local-only command. The stable repair SyncId prevents duplicate replacement orders on retry. It does not delete or reset any database. Inactive or unassigned C workspaces are not guessed: confirm the customer's true branch first using Branch Management, then rerun in the active workspace.

Real/unknown historical records whose purchase evidence is missing remain marked **Order confirmation required**. Select the correct documented purchase order manually and Update; do not fabricate a historical association. Invalid or later-cancelled links are not silently replaced. Valid linked records show their actual PO number with Verified status. A print production job is distinct from the purchase order FK; separate job/production metrics are not fabricated.

After repair, refresh the module. Run the expanded WinForms regression harness and `tests/ExamAcceptance.ps1 -RequireSampleLinks -Require200` after topping up the lab (or omit -Require200 if just checking order evidence). The extra sample check verifies every recognized sample row in active workspaces resolves to the exact matching PO in the lookup. The actual Windows/SQL/API tests are supplied, not executed here.

## Customer normalization and layout (revision 4)

Customer Management now stores first, middle and last names and suffix separately; addresses use house/unit, street, barangay, city/municipality, province, postal code and country. First and last names are required for new/normalized customers; other fields are optional. Phone and postal code remain text to preserve leading zeroes. The same model and CRUD validation apply in A, B and scoped C workspaces. The customer list includes separate first/last names and the database-generated display name/address. Search matches those display values and contacts; other modules still read the familiar display name. Foreign keys, IDs, and branch ownership are unchanged.

**Upgrade both API and desktop client together.** The new tenant EF migration is `20261217180000_NormalizeCustomerIdentity` (SQL Server 2017+ or Azure SQL). It renames the old name/address fields to legacy columns and adds atomic fields and calculated display columns. There is no guessed splitting of old multi-word names or addresses. Existing records stay readable and linked to their transactions. Select a legacy customer, uncheck **Keep original name until reviewed** or **Keep original address until reviewed**, fill the separated fields, and click Update. Leave the checkboxes checked when you only want to edit contact details. New writes must supply the structured name. Once reviewed, display values derive from the components only. Old client versions and scripts that write the old columns must not be used after migration.

Back up the existing local AND cloud databases before upgrade. Rebuild the whole solution. The ordinary startup migrates the configured local databases and the selected tenant databases. Ensure any previously offline cloud database receives the migration before reconnecting/synchronizing. Do not delete databases or run old SQL patch generators. Previously distributed cloud sync has its documented limitations (including deferred Enterprise transaction/evidence synchronization); this revision preserves branch routing and guards older unstructured customer sync payloads from silently replacing reviewed values. Conflicting legacy/structured identities require review.

Customer Management now has independent scrolling for its editor and list, with action buttons in a separate fixed footer. The sidebar has a clipped menu viewport beneath the fixed brand/branch switcher; its scrollbar is inside navigation, appears only when needed and hides/reset when the available height increases. Promotions & Retentions action buttons have minimum height, padding and responsive wrapping, including evidence, approve, send, converted and close actions.

Before the final exam, run these after building on Windows and restoring packages:

```powershell
dotnet run --project tests/iMPrints.Checks/iMPrints.Checks.csproj
dotnet run --project tests/iMPrints.WinForms.Checks/iMPrints.WinForms.Checks.csproj
./tests/TestCustomerMigration.ps1 -RunDisposableLocalDbTest
```

The last test creates a disposable, uniquely named LocalDB database (not an actual tenant database), migrates an old fixture, checks legacy preservation and calculated values, and drops that disposable database. Run `tests/ExamAcceptance.ps1` against the normal lab API for structured customer CRUD, search, and branch isolation. Use `-Require200` after the chosen lab seed. Visually check A/B/C customer lists/forms, legacy review, navigation at small and maximized windows, both campaign tabs and Windows scaling (100%/125%/150%). The Windows and SQL runtime checks are supplied, not executed in the source review environment.

## Final laboratory exam rubric (revision 3)

Read **FINAL-EXAM-RUBRIC.md** before your final demonstration. This revision tightens the five rubric criteria without changing tenant plans, database schemas or the earlier employee/PDF workflows. Core entry forms and their API controllers share field validation; search now includes backend inventory/equipment filtering; refreshed forms reset stale selections; Add requires a clear/new record; concurrent core transaction submits and branch navigation are guarded. Confirmed order changes are shown before list refresh. Unexpected database failures produce safe, actionable messages and a reference rather than returning raw internal exceptions. A temporary per-start JWT signing key replaces the publicly distributed sample unless a private Jwt key is configured; sessions require login again after unconfigured API restart. Login requests are throttled per IP.

Satisfy the actual Excellent rubric by running the local build, automated tests and demonstration in the guide. Use the new `tests/ExamAcceptance.ps1 -Require200` after the opt-in lab seed to verify real CRUD, search, rejected invalid inputs, basic plan restrictions, branch scope and combined record counts. The author has not executed Windows/.NET/SQL runtime tests. No additional migration is introduced in revision 3.

## PDF-only exports (revision 2)

All existing WinForms evidence/report export actions now use **Export PDF**. Open a KPI, graph, secondary report or saved campaign evidence, review its scope and records, click Export PDF, choose a folder and filename, then confirm the save. A successful save displays its location. The PDF preserves the loaded report rather than silently fetching different records. It includes organization/subscription, branch ID, period, live/saved origin, result, reconciliation, totals, chart image and chart values where available, analysis, formula, source tables, and all supporting rows with repeated table headers and row numbers. Wide tables use column groups; the same row number connects those groups. If chart rendering fails, the document explicitly states that the image is unavailable and includes the recorded chart values. Normal Print report remains a separate printer-preview action, not an export. Role and subscription entitlements are unchanged.

Restore NuGet packages (the WinForms project now references PDFsharp-GDI 6.2.4, compatible with .NET Framework 4.8.1), rebuild, then run the Windows regression harness below. It now checks genuine PDF parsing, Unicode metadata, chart capture, multi-page 205-record output, empty results, safe replacement, and rejection of non-PDF paths. Manually open live B and branch-specific C PDFs, plus original campaign evidence, in a PDF reader; check the first and last record, chart, branch ID and date range against the open report and check Cancel and invalid output paths. PDF saving does not modify the database; no additional migration is required. The historical Part 4 source generator has been retired because rerunning it would undo current report fixes. Older release notes describe prior CSV functionality, not the current UI.

## Employee workflow correction (revision 1)

If your Add User dialog previously showed fields but no submit button, use this updated source. The old fixed-coordinate footer was incorrectly anchored; a dedicated flow footer now provides the visible **Add employee** (or **Save changes**) and **Cancel** buttons. The form is scrollable with a separate validation area and adapts to Windows display scaling. New accounts start active, scoped Tenant C employees must have an explicit active branch, and branch list failures expose Reload. Enter submits and Escape cancels before sending; pending requests prevent duplicate clicks. A failed request leaves inputs visible; after a confirmed save the user grid refreshes, clears any hiding filter, selects the saved account, and shows success. The same footer correction is applied to subscription editing and campaign approval-reason confirmation.

No additional database migration is required for the correction itself. Rebuild both the WinForms and API projects (employee edit API now rejects short replacement passwords and permits clearing an optional email). Keep your own connections/secrets and existing databases. Stop the running API and desktop client before rebuilding.

Run the actual Windows dialog regression harness locally before the demonstration:

```powershell
dotnet build iMPrints.sln
dotnet run --project tests/iMPrints.WinForms.Checks/iMPrints.WinForms.Checks.csproj
```

The latter displays the real production modal dialogs, uses controlled in-memory service responses, and exercises visible footer bounds at several sizes, Cancel, required branch selection, invalid password, API rejection with retry, a pending save, successful Add, editing across branch assignments, single-site A/B and platform mode, subscription Cancel, and campaign reason confirmation. It does not create accounts or connect to your database. For actual persistence, run the existing opt-in lab integration checks after verifying the build. The revision was source-reviewed and archive-verified in an environment without .NET or Windows, so the runtime harness was supplied but not executed here.

## What changed

| Tenant | Entitlements |
|---|---|
| A — Basic | Customers, inquiries, prints/purchase orders, order-linked feedback/complaints/returns, follow-ups; owner employee management; terms/privacy |
| B — Analytics | A modules plus lead and pipeline, KPIs, charts, drill-down reports, evidence-based campaigns, inventory, equipment |
| C — Enterprise | B modules plus branches, branch assignments, branch-scoped transactions, KPIs/graphs/evidence/reports and campaign records; owner-wide branch/employee administration |
| Platform | Subscription management, plan/service and per-role details, policy publication/history/tenant receipts, audit, platform user administration |

Role restrictions still apply (e.g. staff do not receive manager/owner approval or employee administration powers). Tenant A/B/C are fixed demonstration capability profiles. Existing billing dates, subscription status, recorded seat/fee settings are retained. Seat limits are recorded metadata, not newly enforced account quotas.

Cloud/local use the existing per-tenant database routing. **Tenant C has one shared TenantCLocal and one TenantCCloud setting, not a database per branch.** BranchId is the relational foreign key in each database; Branch.SyncId is a stable cross-database identity. Scoped employees cannot switch branch; owners select the workspace. The owner must assign an active branch when creating or editing C employees with scoped roles. Activate/Deactivate preserves the employee record and immediately disallows disabled accounts on subsequent requests against the authoritative database. Fresh local demo databases have Davao and Tagum manager/staff fixtures; for existing databases, add employees using the owner UI or the optional lab command switch below.

## 1. Prerequisites and backup

Windows with Visual Studio, .NET 10 SDK, .NET Framework 4.8.1 targeting pack, SQL Server LocalDB or your existing SQL Server databases, PowerShell. Extract into a new directory; open `iMPrints_Crm/iMPrints.sln`. Preserve your own connection strings and credentials. Do not delete or recreate existing databases. Review `START-HERE-TENANT-C.md` for preceding branching rules and analytics extensions (its old statement that no new migration is required is superseded by this release).

From the solution directory:

```powershell
dotnet build iMPrints.sln
dotnet ef migrations has-pending-model-changes --project iMPrints.Infrastructure --startup-project iMPrints.Api --context TenantDbContext
dotnet ef migrations has-pending-model-changes --project iMPrints.Infrastructure --startup-project iMPrints.Api --context PlatformDbContext
dotnet run --project tests/iMPrints.Checks/iMPrints.Checks.csproj
```

If any check fails, stop and inspect the error. No migration has been applied by the author here. The new migration files and updated model snapshots are:
- Tenant DBs: `20261217100000_LinkFeedbackToPrintOrders` (nullable historical link + FK/index); `20261217180000_NormalizeCustomerIdentity` (atomic name/address parts, migration-safe legacy values, calculated display columns).
- Platform DB: `20261217100100_AddPlatformPolicies` (immutable versions, unique tenant/revision acknowledgement).

The API startup migrates its configured local schemas and selected databases. If you manage SQL Server migrations manually, apply the tenant migration to **each** tenant database, including the shared C database; apply the platform migration to the platform database. Back up first. There is no migration per branch.

## 2. Start local lab

Make sure all actual cloud connection strings are empty for the isolated lab, including any user-secrets/environment overrides. API uses port 5080 by default:

```powershell
dotnet run --project iMPrints.Api/iMPrints.Api.csproj
```

Then launch the WinForms project in Visual Studio. New/edited feedback, complaints and returns require a real, same-customer, same-branch, non-cancelled purchase order; date cannot precede that order. Known original demo templates are repaired as described in revision 5; real/unknown rows without evidence are marked Order confirmation required and must be confirmed manually. Once linked, the customer/order and the order's customer/date are protected from incompatible changes. Later cancellation preserves the old link for history but excludes it from verified KPI/seed counts. Linked orders cannot be deleted.

## 3. Deliberately seed at least 200 combined valid transactions per tenant

This command is append-only and intentionally not triggered on each startup. Existing sample/operational rows are not overwritten or deleted. It counts the combination of non-cancelled orders, inquiries, verified complaints, verified feedback (not returns, customers, leads, payments, or unlinked legacy reviews). It tops up active branches to a balanced per-branch floor for Tenant C; the tenant counts may exceed 200. Every new complaint and feedback is attached to a real synthetic purchase order created and paid/completed through the API. New fixtures are clearly marked LAB. If a category is empty, it adds a complete cohort to demonstrate all four transaction types. Run on a backed-up disposable *local* lab only.

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\SeedLabTransactions.ps1 -CreateMissingBranchEmployees
```

The switch is optional but recommended for an existing C database that has unstaffed active branches. You will enter the three owner passwords, confirm LAB, and set passwords for any new branch managers/staff. Use `-OwnerA`, `-OwnerB`, `-OwnerC` if usernames were changed. `-Target 200` is the default; larger targets are supported. The script requires loopback and verifies local-only mode before writing. It prints the four separate counts and verified combined totals. Never run against production data or connect this synthetic lab data to production cloud sync. Do not run concurrently with other writers. If interrupted, rerun the same script; it recounts records and tops up based on actual totals. Existing employees are not modified. Fresh databases have illustrative complaints/feedback/returns linked to already-created sample orders. The 200-record acceptance check remains the explicit command.

## 4. Super Admin & tenant policy workflow

1. Sign in as Super Admin and open **Subscription Management**. Click View subscribers on a tier card, select a tenant and click View role permissions to read included services by role, status, expiry and recorded seats.
2. Open **Terms & Privacy**. Review/edit both tabs. The initial sample is an *unpublished draft*, not a legally approved privacy policy. Publish a new immutable revision.
3. Tenant owners open Terms & Privacy, read both documents and acknowledge the current revision. Staff and managers can read, not acknowledge on behalf of a tenant. Super Admin can list every old revision and its acknowledgement receipts; new versions have new pending receipts. Acknowledgement is recorded, not a blocking login gate.
4. The sample needs institutional review, actual contact details, deployment-specific retention periods and applicable legal review before real use. Do not claim compliance merely because the screen exists.
5. When cloud-first authority is configured, offline viewing is limited to a labelled cached copy or preview; publishing and acknowledgement require the authoritative store. A deliberate separate local-only deployment supports local policy versions and acknowledgements.

## 5. Demonstrate live analytics & campaign evidence

Open B or C Reporting & Analytics. KPI and chart values are calculated from live authorized records and the selected dates; the primary dashboard refreshes approximately every 10s while active, and secondary reports every 15s while active. Create a lead with New stage, update it to Converted, reopen reporting (or observe the current live dashboard from another signed-in client). Conversion KPI M4 and current-stage chart V4 both change. V4 counts each current stage once, including Lost; no historical transitions are fabricated. Secondary G5 continues to count open/converted stages and exclude Lost. Click a chart segment to view exactly the supporting lead rows.

M5 feedback KPI includes only linked, qualifying order evidence. New M5/V4 definitions are version 4; legacy version 3 snapshots remain readable but must not be compared as if the formula were identical. Preserve the existing campaign workflow: KPI/graph evidence is necessary, maker cannot self-approve, approval must be independently documented, and local PendingSync approvals cannot execute as cloud-confirmed. Tenant C branch employee roles use only their own branch evidence. Owners choose one branch before operating; cross-branch aggregate reports are for owner review, not a substitute for branch campaign evidence.

## 6. Verification checklist

After build / migration checks / explicit seed, run these against disposable local data:

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\RefinementsIntegration.ps1
powershell -ExecutionPolicy Bypass -File .\tests\BranchingIntegration.ps1 -CreateFixtures
```

The first exercises actual tier permissions, immutable policy revisions/receipts, live B conversion KPI/graph evidence, A/B employee deactivation and activation. The second exercises C branch workspaces, stale tokens, cross-branch access denial, purchase-order backing and campaign evidence/approval isolation. The scripts retain labelled test records; do not run them against production. Use `tests/BranchingIntegration.ps1` without fixtures for the existing read-only checks.

## 7. Important cloud limitations and recommendations

Schema/route design is shared per tenant/environment, with branch IDs throughout. Identity refresh now maps Branch.SyncId rather than copying numeric IDs; mismatched branch codes/stable IDs are rejected, not silently reassigned. Existing generic synchronization is **not a complete offline transaction replicator**: C transactional graphs, payment/production links and approval/evidence records are explicitly held back from unsafe replay instead of reporting success. Unlinked historical feedback is intentionally preserved. No cloud server is provided or provisioned. Do not connect the synthetic datasets to production. Configure your own shared TenantCCloud connection via secure secrets, apply migrations, reconcile branch stable identities, and test cloud isolation and replication on disposable databases before enabling it. A full, dependency-aware bidirectional sync with stable keys for every transaction, policy/identity master rules, tombstones, conflict resolution, and verified server-side campaign approval is recommended as a dedicated next phase.

## Verification performed with this delivery

Source review, migration/snapshot consistency inspection, archive contents/CRC verification only. This environment has no .NET SDK, SQL Server/LocalDB, Windows WinForms runtime or PowerShell, so the compilation, migrations, integration scripts, exact live counts and UI behavior still require the tests above on your Windows lab. Do not deploy this source candidate before validating.
