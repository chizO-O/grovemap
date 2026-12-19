> **Final lab exam:** Start with [FINAL-EXAM-RUBRIC.md](FINAL-EXAM-RUBRIC.md) for the five-criterion traceability and acceptance checks.

# iMPrints CRM — Multi-Tenant Printing-Services CRM (Laboratory Exam 2)

Architecture: WinForms (.NET Framework 4.8.1) --HTTP/JSON--> iMPrints.Api (ASP.NET Core .NET 10) --> iMPrints.Infrastructure (EF Core) --> 4 LocalDB databases (Platform + Tenant A/B/C).

| Project | Target | Purpose |
|---|---|---|
| iMPrints.WinForms | .NET Framework 4.8.1 | Forms (one per module) + Models (view models) + Services (ApiClient, UiTheme, GridHelper) |
| iMPrints.Api | ASP.NET Core .NET 10 Web API | Controllers (one per module), JWT, `[ModuleAccess]` RBAC/tier filter, AuditService |
| iMPrints.Domain | **.NET Standard 2.0** | Entities, per-module DTOs, Roles/Modules/RoleAccess/Role matrix (shared) |
| iMPrints.Infrastructure | .NET 10 | EF Core DbContexts, Identity, migrations, idempotent seeder, sync outbox |

Domain stays `netstandard2.0` (no newer runtime APIs) because the .NET Framework 4.8.1 client can only reference .NET Standard 2.0 libraries. The client keeps the built-in `System.Windows.Forms.DataVisualization.Charting` control; no heavyweight UI library was added.

Databases: `iMPrints_Platform` (Super Admin, Tenants/Subscriptions, Audit Log), `iMPrints_TenantA` (Basic), `iMPrints_TenantB` (Analytics), `iMPrints_TenantC` (Enterprise). Cloud is the source of truth when reachable; LocalDB is the offline fallback and offline writes are queued in `SyncOutbox` and replayed by `POST api/sync/run`. Connection strings live in `appsettings.json` / user secrets — never in code.

## Folder structure (instructor naming guide)

```
iMPrints.Api/                                  API  ->  Controllers  ->  Folder
  Controllers/        <Module>Controller.cs    one controller per use-case module (+ Auth, Sync, TenantControllerBase)
  Filters/  Services/
iMPrints.WinForms/                             View  ->  Forms  ->  model
  Forms/
    MainForm.cs(.Designer.cs)                  host shell (sidebar + content panel); LoginForm
    <Module>Form.cs + <Module>Form.Designer.cs one borderless child Form per module
    Components/
      KpiTile.cs(.Designer.cs)                 owner-drawn KPI tile (value, delta chip, sparkline, gauge)
      ChartCard.cs(.Designer.cs)               dashboard chart card (title, KPI badge, chart, click hint)
    Dialogs/
      InsightDialog.cs(.Designer.cs)           Analysis / Data Report / How computed / Action
      RetentionEditorForm.cs(.Designer.cs)     PromotionEditorForm.cs(.Designer.cs)
      ReasonPromptDialog.cs(.Designer.cs)      UserEditForm.cs(.Designer.cs)   SubscriptionEditForm.cs(.Designer.cs)
  Models/             <Module>Model.cs         one view model per module (+ InsightRequest)
  Services/           ApiClient, UiTheme, GridHelper, UiHelper, Session
iMPrints.Domain/                               Domain  ->  Entities  ->  model
  Entities/                                    entity classes (netstandard2.0)
  Dtos/               <Module>Dtos.cs          one DTO file per module (+ AuthDtos, SyncDtos)
  Security/  Constants/  Pricing/
iMPrints.Infrastructure/
  Data/  Identity/  Migrations/Platform|Tenant/  Services/
```

Where the UI lives: every Form, dialog and component keeps its layout in its own `X.Designer.cs` and its logic in `X.cs`.
The only controls created at run time are the six dashboard `ChartCard`s and the six `KpiTile`s, because there is one per
API-supplied graph / KPI. `KpiTile` is painted by hand, so its designer file only holds base properties.

## Module map (use-case oval -> controller -> form -> view model -> DTOs -> route)

| Use-case module | Controller | Form (+ Designer) | View model | DTO file | Route |
|---|---|---|---|---|---|
| Subscription Management | SubscriptionManagementController | SubscriptionManagementForm (+SubscriptionEditForm) | SubscriptionManagementModel | SubscriptionManagementDtos | `api/subscriptions` |
| Audit Log | AuditLogController | AuditLogForm | AuditLogModel | AuditLogDtos | `api/audit` |
| User Management | UserManagementController | UserManagementForm (+UserEditForm) | UserManagementModel | UserManagementDtos | `api/users` |
| Branch Management | BranchManagementController | BranchManagementForm | BranchManagementModel | BranchManagementDtos | `api/branches` |
| Customer Management | CustomerManagementController | CustomerManagementForm | CustomerManagementModel | CustomerManagementDtos | `api/customers` |
| Promotions & Retentions Management | PromotionsRetentionsManagementController | PromotionsRetentionsManagementForm (+Retention/Promotion editors, ReasonPromptDialog) | PromotionsRetentionsManagementModel | PromotionsRetentionsManagementDtos | `api/retention-actions`, `api/promotions` |
| Lead & Pipeline Management | LeadPipelineManagementController | LeadPipelineManagementForm | LeadPipelineManagementModel | LeadPipelineManagementDtos | `api/leads` |
| Returns & Feedback Management | ReturnsFeedbackManagementController | ReturnsFeedbackManagementForm | ReturnsFeedbackManagementModel | ReturnsFeedbackManagementDtos | `api/returnsfeedback` |
| Reporting and Analytics | ReportingAnalyticsController | ReportingAnalyticsForm (+KpiTile, ChartCard, InsightDialog) | ReportingAnalyticsModel | ReportingAnalyticsDtos | `api/dashboard`, `api/dashboard/drilldown` |
| Inquiry Management | InquiryManagementController | InquiryManagementForm | InquiryManagementModel | InquiryManagementDtos | `api/inquiries` |
| Product and Inventory Management | ProductInventoryManagementController | ProductInventoryManagementForm | ProductInventoryManagementModel | ProductInventoryManagementDtos | `api/inventory` |
| Equipment Management | EquipmentManagementController | EquipmentManagementForm | EquipmentManagementModel | EquipmentManagementDtos | `api/equipment` |
| Follow-up Management | FollowUpManagementController | FollowUpManagementForm | FollowUpManagementModel | FollowUpManagementDtos | `api/followups` |
| Print Order Management (extra, supports the others) | PrintOrderManagementController | PrintOrderManagementForm | PrintOrderManagementModel | PrintOrderManagementDtos | `api/printorders` |

Shared infrastructure (not a module): `AuthController` / `AuthDtos`, `SyncController` / `SyncDtos`, `TenantControllerBase`.
Print Order Management is not in the use-case diagram; it stays as a supporting module because the revenue, volume and
retention data come from print orders. API routes are unchanged from the baseline.

## Laboratory Exam 2 — what was delivered

The exam asks for: Business Intelligence (KPIs, 6 significant graphs, reports) and Actions based on BI, documented with a
reason (Retentions). Graphs are clickable and open a description / analysis plus the table or graph showing how the data
was derived. Each action shows its reason as problem and solution.

**A. Dashboard (ReportingAnalyticsForm)** — cobalt theme from `UiTheme`, one vertically scrolling page.
- Six owner-drawn `KpiTile`s: rounded tinted gradients, soft shadow, hover highlight, large value (auto-shrinks if long),
  target, delta chip vs the previous equal-length period (direction-aware colours), sparkline. At least two tiles are
  semicircle gauges (Equipment Uptime and Lead Conversion; if fewer than two are gauges, the first KPIs with a target are used).
  Layout: 6 across when wide, 3 x 2 / 2 x 3 when narrower, never below 250 px wide.
- Six `ChartCard`s, each a different chart type and accent colour: two columns when each card can stay at least 560 px wide,
  otherwise one; cards are about 410-430 px tall. Every card shows title, subtitle, aligned-KPI badge, a click hint, axis
  titles with units, and an empty-state message when the range has no data.
- Clicking works on every chart type: each DataPoint carries its graph point, so hit-testing is exact for Funnel, Bubble,
  Area, Doughnut and stacked series. The mouse wheel scrolls the page even over a chart.

**B. Date filter** — From / To pickers, Apply, Reset, quick ranges (This Month, Last 30 Days, This Quarter, This Year).
- Validation shows inline and disables Apply: From <= To, To not in the future, at most 5 years (1,825 days). The API enforces the same rules.
- The header shows the active range and the comparison period, e.g. "Showing 01 Dec 2026 - 03 Dec 2026 (3 days) · compared with 28 Nov 2026 - 30 Nov 2026".
- The applied range is passed unchanged to every KPI, chart, report and drilldown. Unapplied picker changes are flagged and never leak into dialogs.
- Loading disables the filter; a failed load shows a banner with Retry; an empty range shows an explanatory status and empty charts; a one-day range renders as a single column.

**C. Insight dialog (click a KPI tile, a chart point or a report row)**
- **Analysis**: what was clicked, its value and the period, then description, business implication and recommended action.
- **Data Report**: the exact rows behind the number in a grid, with a totals line, a Table / Graph toggle for the same rows, and Export PDF.
- **How it was computed**: range filter, final value, formula, source tables, row count.
- **Action**: for customer-linked points, "Create Retention Action" opens the editor pre-filled with problem, solution, reason, KPI code and BI evidence.
- A banner states **Reconciled** (green) or **Does not reconcile** (red): chart points compare the clicked value with the value the
  API computed for that point (`SelectionValue`); KPI tiles and report rows compare the number shown with the API's final value,
  to the precision displayed.
- `GET api/dashboard/drilldown?code=&kind=K|G|R&key=&from=&to=` returns columns, rows, totals, formula, source tables, row count,
  support points, final value, and the selection label / value for a clicked point.

**D. Structure** — every module has a controller, a Form (+ `.Designer.cs`), a view model and a DTO file named after the module (see the map above).

**E. Retentions and Promotions — CRUD with documented reasons** (Promotions & Retentions Management, two tabs)
- Retention action: Problem, Solution, Expected outcome, Reason (>= 20 chars), KPI code, BI evidence (valid JSON), channel, action type.
- Lifecycle: **Planned -> Approved -> Sent -> Converted / Closed**. Buttons are enabled only for the moves the API allows. Sent, Converted and
  Closed actions are locked: only the outcome and status can change. Marking Converted requires a recorded outcome.
- Promotion: Problem, Solution, trigger KPI, BI evidence, Reason (>= 20 chars), unique code (3-20 chars), valid dates, percent 1-100 or a fixed amount.
- Create, Read, Update, Delete: edits need a change reason (>= 10 chars); retention delete and promotion deactivation (soft delete) need a deletion reason; every change writes an Audit Log row with its reason and BI evidence.
- "View BI evidence" opens the same Insight dialog for the action's KPI, using the date range stored in the evidence.
- Details panel reads Problem -> Solution -> Reason -> BI evidence -> Status -> Outcome; an impact chart compares sent vs converted.

## KPI catalogue

| Code | Tile | Unit | Target | Better when | Gauge | Aligned graph |
|---|---|---|---|---|---|---|
| KPI_REVENUE | Print Revenue | ₱ | 100,000 | higher | no | G2 |
| KPI_PRINT_VOLUME | Print Volume | units | 500,000 | higher | no | G1 |
| KPI_UPTIME | Equipment Uptime | % | 95 | higher | yes | G3 |
| KPI_LEAD_CONVERSION | Lead Conversion Rate | % | 40 | higher | yes | G4 |
| KPI_CUSTOMER_INACTIVITY | Retention Candidates | customers | 0 | lower | no | G5 |
| KPI_STOCK_RISK | Stockout Risk Items | items | 0 | lower | no | G6 |

## Graph catalogue

| Graph | Title | Chart type | Aligned KPI | Clicking a point shows | Data source and formula |
|---|---|---|---|---|---|
| G1 | Print Volume Over Time | SplineArea (single column for a one-day range) | KPI_PRINT_VOLUME | the orders of that period | Completed print order items; units summed per bucket (days, weeks, or months for ranges over 62 days), clamped to the range |
| G2 | Revenue by Service Category | Doughnut, total in the centre | KPI_REVENUE | the rows of that category | Completed order lines grouped by service category; revenue = sum of line totals |
| G3 | Equipment Downtime by Machine | Bar (horizontal, red above threshold) | KPI_UPTIME | that machine's maintenance records | Maintenance records in range; uptime % = (available minutes - downtime) / available minutes |
| G4 | Lead Conversion Funnel | Funnel | KPI_LEAD_CONVERSION | the leads in that stage | Leads by stage; conversion % = converted / total leads |
| G5 | Customer Recency (Inactivity) | Bubble (x = days inactive, y and size = lifetime value, colour = risk band) | KPI_CUSTOMER_INACTIVITY | that customer, with Create Retention Action | The 25 customers with the highest lifetime value; days since last completed order; candidates at 90+ days |
| G6 | Inventory Stock Health | StackedColumn (healthy / low / critical) | KPI_STOCK_RISK | the items of that category and status | Inventory items grouped by category; status from on-hand vs reorder level |

Reports: R1 Print Volume, R2 Revenue by Service Category, R3 Equipment Downtime, R4 Lead Pipeline, R5 Customer Retention, R6 Inventory Reorder. Double-click a row to open its Data Report.

## BI -> Action -> Reason

An action is only justified when a KPI or graph shows a problem. These are the links in the seeded demo data (`SeedBiImprovementDataAsync`):

| BI evidence (KPI / graph) | Problem found (from the seed) | Solution (action) | Reason documented |
|---|---|---|---|
| KPI_CUSTOMER_INACTIVITY / G5 | A high-value customer placed no order for 130+ days; three high-LTV customers inactive 90+ days | Retention action (promo by SMS, follow-up call) and a win-back promotion | Lifetime value at risk; the evidence JSON stores days inactive, lifetime value and the date range |
| KPI_CUSTOMER_INACTIVITY / G5 (Low band) | Customer inactive 60-89 days after regular orders; high-LTV customer with no repeat order for 45 days | Early-intervention retention actions before the 90-day Critical band | Silent churn risk shown on the Customer Recency graph |
| KPI_PRINT_VOLUME / G1 | Order volume fell about 22% versus the previous equal-length period; press capacity underused | Volume-recovery promotion | The period comparison on the Print Volume trend |
| KPI_REVENUE / G2 | Repeat frequency of high-LTV customers slipped; the category mix depends on repeat Personalized Printing orders | Loyalty promotion on that category | The Revenue by Category mix in the evidence |

Stock risk (KPI_STOCK_RISK / G6) has no seeded action; a reorder or clearance promotion created from it would follow the same pattern (problem, solution, reason, evidence).

## Quick start

1. Open `iMPrints.sln` in Visual Studio 2022 (do **not** use "Open Folder"); wait for NuGet restore.
2. Solution Properties > Multiple startup projects: `iMPrints.Api` = Start (first), `iMPrints.WinForms` = Start.
3. Press F5. The API listens on `http://localhost:5080`; the WinForms login window opens. `http://localhost:5080/health` returns `{ "status": "ok" }`.
4. Log in (password `Password123!`). Use `adminb` (Tenant B / Analytics) for the full BI + retention demo.

Command line:

```powershell
dotnet build iMPrints.sln
dotnet run --project iMPrints.Api --urls http://localhost:5080
# then start iMPrints.WinForms\bin\Debug\net481\iMPrints.WinForms.exe
```

Migrations apply and demo data seeds automatically on first run. To start fresh, delete `iMPrints_Platform`, `iMPrints_TenantA`, `iMPrints_TenantB`, `iMPrints_TenantC` in SQL Server Object Explorer, then run again.

## Demo accounts (password `Password123!`)

| Username | Role | Tenant / tier |
|---|---|---|
| superadmin | Super Admin | Platform |
| admin / manager / staff | AdminOwner / Manager / Staff | Tenant A / Basic |
| adminb / managerb / staffb | AdminOwner / Manager / Staff | Tenant B / Analytics |
| adminc / branchc / managerc / staffc | AdminOwner / Branch / Manager / Staff | Tenant C / Enterprise |

## Demo script (about 7 minutes, account `adminb`)

1. Log in as `adminb` (Tenant B, Analytics) and open **Reporting and Analytics**. Point out the six KPI tiles (two gauges) and the six differently-typed charts.
2. Press **Last 30 Days**, then type a From date after the To date to show the inline error; press Reset.
3. Click the **Revenue** tile: Analysis, then the Data Report table, the Graph toggle, and the green **Reconciled** banner.
4. Click a slice of **Revenue by Service Category**, then a bar of **Equipment Downtime**: each opens only that point's rows.
5. Click a bubble in **Customer Recency**, open the Action tab and choose **Create Retention Action**: problem, solution and reason are pre-filled. Save it.
6. Open **Promotions & Retentions Management**: Approve the action, Send it, Mark it Converted with an outcome; try to edit it after it is sent (locked).
7. Edit a Planned action (change reason required), deactivate a promotion (deletion reason required), then click **View BI evidence**.
8. Log in as `superadmin` and open **Audit Log**: every step above appears with its reason and BI evidence.

## Tiers and RBAC

- **Basic** (Tenant A): Print Orders, Customers, Inquiries, Returns & Feedback, Follow-ups.
- **Analytics** (Tenant B): Basic + Reporting and Analytics, Lead & Pipeline, Promotions & Retentions, Product & Inventory, Equipment.
- **Enterprise** (Tenant C): Analytics + Branch Management and the Branch role.
- Super Admin: Subscription Management, Audit Log, User Management. Enforcement happens twice: the sidebar only lists allowed modules, and the API rejects forbidden calls with 403 (`[ModuleAccess]`, `RoleAccess.cs`).

## Build verification

Run `dotnet build iMPrints.sln` and record the result here: expected **0 Warning(s), 0 Error(s)**. The Phase 2-8 refinements
(view-model split, designer files, dashboard, drilldown reconciliation, date filter, retention lifecycle) were made without a
compiler available, so the first build on your machine is the real check. No new database migration was added.
See `QA-CHECKLIST.md` for the full test script and `RELEASE-NOTES.txt` for the change list.
