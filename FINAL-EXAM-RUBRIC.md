# IT13/L final laboratory exam — iMPrints CRM acceptance guide
Source: supplied **IT13L - Final Lab Exam_2026-2027.pdf**, five criteria on page 1.
Target band: **Excellent (95–90)** for each criterion. The rubric requires correctness, not merely feature presence. This release is a reviewed source candidate; passing every runtime check on the examination computer is the acceptance gate. No grade is guaranteed.

## Revision 6 demonstration addendum
- Super Admin: open Plans & features, compare actual tier access and saved fees, select a plan card, open the filtered tenant list and view role permissions. Confirm the role/module list agrees with each tenant's permitted modules.
- Demonstrate Terms & Privacy on a local-authoritative lab: publish reviewed text as a new version, sign in as a tenant owner to acknowledge it, return as Super Admin to view receipts. A cloud-offline copy cannot publish or acknowledge; test the labelled cached read-only state if using cloud.
- In Income & payments, load the date range, verify actual receipts separately from current monthly projections, and export and open the PDF. If demonstrating new collections, use clearly marked lab fixtures and void corrections, never pretend projections are collections. Test security, receipt-reference duplication, date validation and reconciliation using the new acceptance script.
- Build and execute the runtime tests on the examination PC; source review alone does not prove a successful demonstration.

## Revision 5 demonstration addendum
- Open Returns & Feedback Management in each tenant/active branch. Click a sample record; its actual saved PO number appears both in the first grid column and in the purchase order picker above Details. Search by that exact PO. Click another record and verify its exact order replaces the old selection.
- Create a review only after choosing its customer, eligible purchase order and record date. Switching customer or moving date earlier filters choices. Linked order/customer remain locked. Old unknown records must be manually confirmed; never present fabricated evidence as a real purchase.
- The original fixtures without suitable sample purchases can be completed with the explicit, local-only `tests/RepairSampleFeedback.ps1` repair described in the start guide. Run `tests/ExamAcceptance.ps1 -RequireSampleLinks -Require200` for actual sample lookup ties and counts after lab top-up.
- Shrink the window: PO picker remains above the independently scrollable editor and all four action buttons remain reachable; no overlapping Details field. The Windows harness checks selected order restoration, filtering, historical cancellation and layout. Runtime verification on Windows remains required.

## Revision 4 demonstration addendum
- Show customer creation using atomic first/last name and optional middle/suffix, house/unit, street, barangay, city, province, postal code and country. Search by surname and barangay. Select the record, update the street or city, and verify persisted details plus calculated display name/address.
- For older customer records, show the original data, explicitly unlock individual name/address fields for review, then save. No guessed names, addresses, or branch assignments are introduced by migration. Verify existing linked orders still show the customer.
- Restore and shrink the app. The brand and branch workspace stay fixed; the sidebar scrolls only inside its own viewport. The customer action footer remains visible when the editor scrolls. In both retention/promotion tabs, text and buttons stay inside the toolbar and the rows wrap as needed.
- Run `tests/TestCustomerMigration.ps1 -RunDisposableLocalDbTest` on Windows for a disposable SQL Server migration regression, plus the expanded WinForms checks and ExamAcceptance script. Current runtime tests remain an acceptance requirement; they have not run in the source review environment.

## 1. Rubric-to-project traceability

| Exam criterion | Implementation to show | Acceptance evidence |
|---|---|---|
| **MVC Design and Project Organization** | `iMPrints.Domain` entities, DTOs, shared validation, pricing, security and reporting calculations (model); `iMPrints.Api/Controllers` ASP.NET Core MVC API controllers (controller); `iMPrints.Infrastructure` EF Core contexts, migrations, identity and tenant routing; `iMPrints.WinForms/Forms` views, with API calls in Services. | Open iMPrints.sln; point to these layers; build without compilation errors. Walk one request from form through API route, validation, EF query/write, then refreshed view. |
| **Database Integration and CRUD** | Platform DB and tenant A/B/C DB routing; one shared local C DB and one shared cloud C DB (BranchId identifies ownership, stable SyncId maps identities); EF migrations; CRUD for permitted business records; employee deactivate/reactivate, not destructive deletion. | Back up and start local API. Run ExamAcceptance.ps1 for real create/read/update/delete across A, B and each active C branch. Show validation errors do not insert rows and linked records cannot be deleted. Reopen app and show persisted results. |
| **Search, Validation and Security** | Scoped, parameterized EF search for customers/inquiries/orders/feedback/follow-ups/leads/inventory/equipment; shared validation before API entry and again in API; role/module/branch and current-session checks, hashed passwords, signed tokens; per-IP login throttling; safe exception messages and error references; one in-flight operation on core transaction screens. | Search existing and unmatched records, apostrophes, refresh; reject blank name, invalid email, excessive length, invalid status/date/amount, invalid purchase order, duplicate code. Try forbidden access as A/staff/wrong branch and using a deactivated employee token. Demonstrate duplicate-click guard. |
| **Report Generation and User Interface** | B and C dynamic, database-derived KPIs, graphs, period and branch filters, evidence rows and formulas. PDF-only exports (all existing exports), paginated rows and chart data. Clear Add/Update/Delete/Refresh actions, confirmation and error handling. | Change a B lead stage and observe both the funnel and conversion KPI; click a chart point and compare calculation with the exact rows; export/open a PDF in a reader. Demonstrate C branch-specific data, original campaign evidence, and user form footer at lab display scaling. |
| **Program Completeness** | A has its permitted core CRM features; B inherits core plus analytic modules and campaigns; C has B functionality scoped by branch, per-branch manager/staff and owner-wide administration; Super Admin plans, module lists, versioned terms/privacy/receipts; verified purchase-order-linked feedback/complaints; append-only, explicit 200-record lab seed. | Run seed and count check; demonstrate actual end-to-end flows in all three tiers; test employee add/edit/deactivate/reactivate, branch assignments and role isolation; Super Admin plan/terms version and tenant acknowledgment; KPI-based retention/promotion approval flow and report PDF. |

**Architecture clarification:** the project uses ASP.NET Core MVC **API** controllers and a separate WinForms desktop view/client, not a server-rendered Razor MVC website. Do not present it as Razor. If the examiner specifically requires Razor Views rather than a desktop client, confirm that requirement with your instructor; converting the application would be a separate architecture change.

Workflow:
```text
WinForms view
  -> ApiClient (authenticated JSON; selected branch)
  -> MVC controller (current-account, subscription, role, branch checks)
  -> Domain (DTO / shared validation / pricing / reporting logic)
  -> EF Core Infrastructure (correct tenant DB + scoped query)
  -> HTTP result
  -> refreshed WinForms list / evidence / PDF
```

## 2. Build and runtime gates (Windows)

Requirements: Visual Studio with .NET desktop development and ASP.NET workloads, .NET 10 SDK, .NET Framework 4.8.1 targeting pack, SQL Server/LocalDB, PowerShell, PDF reader. Use a new extracted directory and stop both old processes before rebuilding. Keep your own database files, connection settings and secret overrides. Do not create a database per C branch. Do not deploy using the public demo password.

From the extracted iMPrints_Crm directory:

```powershell
dotnet restore iMPrints.sln
dotnet build iMPrints.sln --no-restore
dotnet run --project iMPrints.Api --no-build --no-launch-profile -- --verify-startup
dotnet run --project tests/iMPrints.Checks/iMPrints.Checks.csproj
dotnet run --project tests/iMPrints.WinForms.Checks/iMPrints.WinForms.Checks.csproj
```

Check both EF model snapshots using the command in START-HERE-FINAL-REFINEMENTS.md. The latest rubric updates do not create or modify migrations, but all earlier migrations must be applied. Do not ignore build/runtime failures.

## 3. Local-only disposable lab setup

1. Back up the platform and all tenant databases. Keep cloud connection strings empty (including secret/environment overrides) when using lab fixtures. Start the API at localhost:5080, and start the WinForms app. Confirm all four databases are correctly routed before testing. Confirm the C Davao and Tagum (or your supplied) branch records and branch managers/staff.
2. Run the deliberate seed script. It is append-only and tops up actual non-cancelled print orders, inquiries, and verified linked complaints and feedback to at least 200 combined per tenant. Synthetic lab records are clearly labelled; do not mix them with production records.
3. Run the acceptance checks. They request passwords interactively and do not log passwords. They create temporary LAB-RUBRIC records and delete only those IDs in reverse dependency order. Audit records remain; a failed run may leave labelled records and will identify unsuccessful cleanup. Run against a disposable copy, not real customer data.

```powershell
powershell -ExecutionPolicy Bypass -File .\tests\SeedLabTransactions.ps1 -CreateMissingBranchEmployees
powershell -ExecutionPolicy Bypass -File .\tests\ExamAcceptance.ps1 -Require200
powershell -ExecutionPolicy Bypass -File .\tests\RefinementsIntegration.ps1
powershell -ExecutionPolicy Bypass -File .\tests\BranchingIntegration.ps1 -CreateFixtures
```

The last two scripts intentionally keep labelled fixtures and create policy revision history. Test them on a disposable lab only. If a login is throttled, wait one minute. Run one script at a time. Test scripts do not provide a production load or security certification.

## 4. Manual examination demonstration in logical order

Record Pass/Fail/Not run, the actual result, and time tested for every line.

### Model, connection, create, search, update and delete
- [ ] Build and API startup, then login as each tenant owner. Show the correct plan, module navigation and database mode.
- [ ] **A**: Customers → Add a named test customer → Search using its name (Enter or Search) → select → Update → search again → verify updated value. Clear resets the editor. Search for a nonexistent name; verify an empty list, no previous selection and no stale edit fields.
- [ ] Create an inquiry and follow-up for the same customer. Open Print Orders and save a genuine purchase order with item, quantity and server-calculated price. Update a pending order. Record payment and progress on a separate test order; prevent overpayment and invalid status transitions.
- [ ] Create a complaint and feedback using the order from the correct customer. Search by purchase order. Try without the order or with a different customer's order; verify rejection. Verify linked order/customer deletion is refused. Delete only your own unlinked disposable fixtures, not retained or paid transactions.
- [ ] On customer, inquiry, follow-up, lead, equipment, stock and feedback forms, submit invalid entries. Form remains usable and reports the actual issue; correct input and resubmit. Attempt a repeat click while saving; only one request may start. Search/refresh resets the selected record; Add requires Clear if an existing record is selected. Successful Add/Update clears the old filter so the refreshed list displays the saved record set.
- [ ] Stop the API, attempt search, read the error, restart, sign in again, retry. After any write timeout or uncertain audit result, check the actual record before repeating the operation.
- [ ] On A, B and C owners, Users → Add employee → save; select and edit; deactivate; verify account cannot use an old session; reactivate. C requires active branch assignment for manager/staff. Verify visible Add/Save and Cancel at the exam computer's scaling.

### Reporting and branch isolation
- [ ] **B**: create a New lead → note the current KPI M4 and funnel V4 values for today's date → change stage to Converted → verify both change and the selected evidence references that lead. Select period, inspect formula and rows, export PDF, open it and verify the expected values and last row. Try closing/cancelling an export; no file should be written.
- [ ] **C**: owner selects Davao and adds a temporary customer/order → Tagum workspace excludes those records → switch back and verify they remain. Sign in as a branch manager and staff; check only their branch transactions, own KPIs, graphs, reports, campaigns, and forbidden employee-admin/cross-branch requests. Verify owner can see permitted aggregate reports and select each separate branch.
- [ ] Create retention and promotion actions from actual evidence in a B or C branch; inspect saved original evidence and PDF. Verify independent authorized approval, documented reason, and invalid/unauthorized action denial. Do not execute unsynced local approval as cloud-confirmed.
- [ ] Verify the `-Require200` result for A, B, C; count category subtotals, not an invented number or unrelated rows.

### Super Admin
- [ ] Sign in as Super Admin; Subscription Management → click a tenant's plan → inspect the included modules by role. A must not gain B/C analytics just because a hidden UI control is clicked.
- [ ] Terms & Privacy → publish a test revision (review the terms first) → tenant owner reads and acknowledges → new revision retains previous receipts and needs new acknowledgment. Verify staff cannot acknowledge as owner; tenants cannot publish.

## 5. Security and functionality limits that must not be hidden

- The distributed static JWT signing key has been removed. By default a strong random per-process key is generated, so a local single-instance lab can start without manual setup. On restart, sign in again. For deployment, provision a private random key through `Jwt__Key` or development user secrets (at least 32 UTF-8 bytes; do not copy the former sample key), keep it outside the ZIP/repository, and use HTTPS for remote access. Multiple server instances need the same securely provisioned key. A login throttle allows 30 attempts per minute per connecting IP; shared IPs share the allowance. Do not rely on it alone for internet-facing security.
- Existing demo passwords and lab data are for isolated demonstration only. Change demo credentials before any external use. Subscription/role/branch checks are still server-side. Tenant A does not receive paid analytics modules. Do not give C branches separate databases or managers tenant-wide authority.
- Generic offline/cloud transaction replication is not complete. Tenant C's local and cloud identity/branch mapping is present, but several dependent transaction and campaign writes are deliberately protected against unsafe replay. Verify your own cloud connection and data isolation separately; do not claim synchronized live cloud functionality merely from the Lab local tests. See START-HERE-FINAL-REFINEMENTS.md.
- Quotation, delivery, campaign-investment and audience writes need the existing optional `docs/AnalyticsExtension.sql`. If those workflows are part of your exam, have the database administrator review and apply the extension to the backed-up correct **tenant** databases (not Platform; one shared C database), then test issue/convert, delivery and campaign results. The extension is not automatically run. Absence of supporting evidence is shown as unavailable, not fabricated.
- The audit log is in a different database from most business writes. If the audit write fails, the API explicitly reports that the business change may already exist. Refresh and investigate; do not repeat blindly. A durable atomic outbox is a future improvement.
- Terms/privacy defaults are unpublished samples requiring actual institutional/legal review before production.
- The source has been reviewed, project XML and archive integrity checked, and automated test cases supplied. This authoring environment does not have .NET, Windows WinForms, PowerShell or SQL Server available, so compilation, real CRUD, login, PDF rendering and live integration checks have **not been executed here**. Do not mark them Pass until the exam computer has passed the checks.
