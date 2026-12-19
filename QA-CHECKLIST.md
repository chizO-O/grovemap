# iMPrints CRM - QA Checklist

Use this checklist before the laboratory demo. Tick every box; if a box fails, note the exact
module, account and error text so it can be reproduced.

Demo password for every seeded account: `Password123!`
API status: `http://localhost:5080/`   Liveness: `http://localhost:5080/health`

Demo accounts
- `superadmin` - platform / tenant management
- `admin`, `manager`, `staff` - Tenant A (Basic)
- `adminb`, `managerb`, `staffb` - Tenant B (Analytics)
- `adminc`, `branchc`, `managerc`, `staffc` - Tenant C (Enterprise)

---

## 0. Seeded demo data

The API seeds/up-dates demo data on startup, so a fresh database is never empty.

- [ ] Tenant B (`adminb`) shows 6 inventory items and 4 equipment records in their grids.
- [ ] Tenant B has 6 print jobs, 3 maintenance records and completed revenue in the current month.
- [ ] Tenant B has 3 dormant customers (90+ days inactive), so the Customer Recency graph has retention candidates.
- [ ] Re-running the API does not duplicate the seeded records (idempotent top-up).
- [ ] Tenant A (Basic) still has its original transaction/customer/inquiry demo data.
- [ ] Tenant C (Enterprise) has branch-scoped demo data and a Branch user assigned to Davao Main.

---

## 1. Build and startup

- [ ] `dotnet build iMPrints.sln` finishes with `0 Warning(s), 0 Error(s)`.
- [ ] In Visual Studio, `iMPrints.Api` and `iMPrints.WinForms` are both set to **Start**, API first.
- [ ] Pressing F5 opens the API console and the WinForms login window.
- [ ] `http://localhost:5080/health` returns `{ "status": "ok" }`.
- [ ] Closing the API console and trying to log in shows the friendly
      "Cannot reach the iMPrints API" message, not an unhandled crash.
- [ ] Login with a wrong password shows an inline error and does not close the app.
- [ ] Login with every demo account succeeds and shows the correct company + plan in the header.

## 2. DataGridView exception regression

Exact exception being guarded:
`System.InvalidOperationException: 'No row can be added to a DataGridView control that does not have columns.'`

- [ ] Open **Command Center** on a fresh login. The Reports grid shows 6 rows with 5 columns.
- [ ] Click **Refresh** five times. No exception; rows are replaced cleanly (no duplicate rows).
- [ ] Switch to another module and back to Command Center repeatedly. No exception and no ghost rows.
- [ ] Open **Customer Management**, **Inquiry**, **Lead**, **Inventory**, **Equipment** with empty data.
      Each grid shows an empty body (or an empty-state row), never the "no columns" exception.
- [ ] Resize the window while each grid is visible; headers and columns stay aligned.
- [ ] If a developer clears `grid.Columns` at runtime, `GridHelper.EnsureColumns` re-creates them
      before the next `Rows.Add`; `GridHelper.TryClear` refuses to clear a column-less grid.

## 3. Full CRUD - every data module

For each module below: create a record, read it in the grid, update one field, refresh, confirm the
change, delete it, refresh, confirm it is gone. Also try the negative cases noted.

### Customers
- [ ] Create with full name only (email/phone/address optional).
- [ ] Create without a full name is blocked with a warning.
- [ ] Update name/phone/email.
- [ ] Delete a customer with no inquiries/returns/follow-ups.
- [ ] Delete a customer that has history is blocked with an explanatory message.

### Inquiries
- [ ] Create against an existing customer; status/service dropdowns load.
- [ ] Update status and notes; refresh keeps the change.
- [ ] Delete an inquiry.
- [ ] Submitting with no customer is blocked.

### Equipment (full CRUD added in this pass)
- [ ] Create `EQ-TEST` / "Test Printer" / Printer / model / Operational / optional next maintenance.
- [ ] Toggle **Next Maint.** checkbox on and off; the saved value reflects the checkbox.
- [ ] Update status to `Maintenance`; refresh shows the new status.
- [ ] Duplicate equipment code is rejected by the API.
- [ ] Delete `EQ-TEST` succeeds when it has no maintenance or print jobs.
- [ ] Delete equipment that has maintenance/print history is blocked with the "set status to Retired" message.
- [ ] Negative/blank code or name is blocked in the form and by the API.

### Inventory (full CRUD added in this pass)
- [ ] Create `INV-TEST` / "Test Paper" / Paper / ream / unit price / qty / reorder level.
- [ ] Update quantity to a value below reorder level; the Command Center stock KPI/graph reacts after refresh.
- [ ] Duplicate item code is rejected by the API.
- [ ] Delete `INV-TEST` succeeds and it disappears after refresh.
- [ ] Negative price/quantity/reorder values cannot be entered (NumericUpDown minimum is 0).
- [ ] Decimal values (e.g. 1.25) are stored and shown with 2 decimals.

### Leads
- [ ] Create a lead with source/stage/service.
- [ ] Update the stage to Converted; the pipeline summary and Command Center G4 reflect it.
- [ ] Delete a lead.

### Follow-ups, Returns & Feedback, Print Orders
- [ ] Create/update/delete a follow-up.
- [ ] Create/update a return or feedback record.
- [ ] Create a print order, add items, record a payment, change status.

## 4. Clickable charts - individual points

- [ ] Hover any bar/slice/line point: the cursor becomes a hand and a tooltip shows label + value.
- [ ] Click a **donut slice** in Revenue by Service Category: the modal title contains that category,
      and the description mentions that category and its revenue share.
- [ ] Click a **bar** in Equipment Downtime: the modal describes that machine's downtime minutes.
- [ ] Click a **bar** in Lead Conversion Funnel: the modal describes that stage's lead count.
- [ ] Click a **bar** in Customer Recency: the modal describes that customer's inactive days and LTV.
- [ ] Click a **bar** in Inventory Stock Health: the modal describes that item's on-hand vs reorder level.
- [ ] Click a **line marker** in Print Volume Over Time: the modal describes that month's units.
- [ ] Clicking empty chart space does nothing (no empty modal, no crash).
- [ ] Double-click a **Reports** row: the report modal opens with summary, implication and drilldown JSON.
- [ ] Click a KPI card: the KPI modal opens with its description and implication.

## 5. KPI to graph alignment

Each graph has exactly one aligned KPI, shown as the second line of the chart title.

- [ ] G1 Print Volume Over Time -> **KPI_PRINT_VOLUME**: the latest month point equals the KPI value.
- [ ] G2 Revenue by Service Category -> **KPI_REVENUE**: the sum of all slices equals the KPI value.
- [ ] G3 Equipment Downtime by Machine -> **KPI_UPTIME**: KPI uptime = (available minutes - sum of downtime) / available minutes.
- [ ] G4 Lead Conversion Funnel -> **KPI_LEAD_CONVERSION**: Converted count / total leads = KPI percentage.
- [ ] G5 Customer Recency -> **KPI_CUSTOMER_INACTIVITY**: number of bars with 90+ days equals the KPI count.
- [ ] G6 Inventory Stock Health -> **KPI_STOCK_RISK**: number of bars at/below reorder level equals the KPI count.
- [ ] Changing an inventory quantity or a lead stage and pressing Refresh moves both the KPI and the graph.
- [ ] KPI value formatting: percentages show `%`, counts show whole numbers, money uses thousands separators.

## 6. Smart retention + audit trail

- [ ] With at least one customer inactive 90+ days, the footer shows a smart-check warning.
- [ ] Open a Customer Recency bar for an inactive customer.
- [ ] The modal shows **Create Retention Action**.
- [ ] The retention form requires a reason of at least 20 characters; Save stays disabled until then.
- [ ] **Use suggested reason** fills a factual template from the BI evidence (still editable).
- [ ] Saving posts to `api/retention-actions` and shows the audit confirmation.
- [ ] Open **Audit Log**: a `RETENTION_ACTION_CREATED` row exists with the reason, the BI evidence JSON,
      the KPI code and a correlation id.
- [ ] Save with a 19-character reason is blocked by both the form and the API.
- [ ] Save with invalid evidence JSON is blocked by the API.
- [ ] A non-inactive customer point shows "no retention action required yet" rather than a false alarm.

## 7. RBAC and tier gating

- [ ] `admin` (Basic) sees transactions/customers/inquiries/returns/follow-up only; no BI, leads,
      promotions, inventory, equipment or branches.
- [ ] `adminb` (Analytics) additionally sees Reporting/BI, Leads, Promotions & Retentions, Inventory, Equipment.
- [ ] `adminc` (Enterprise) additionally sees Branch Management and the Admin -> Branch -> Manager -> Staff hierarchy.
- [ ] `branchc` (Enterprise Branch) can open branch-scoped data but cannot open Branch Management.
- [ ] `superadmin` sees platform tenant management and is blocked from tenant customer data.
- [ ] Direct API calls for a blocked module return `403`, not data.
- [ ] A Basic tenant calling `api/dashboard` returns `403`; Analytics/Enterprise return `200`.

## 8. Offline fallback and sync

- [ ] With the cloud connection strings blank, the API starts in offline local mode and the footer says
      "offline fallback - queued for cloud".
- [ ] Create/update records while offline; they persist in LocalDB after an app restart.
- [ ] Pending uploads count increases in the footer after offline writes.
- [ ] **Sync to Cloud** shows a clear result message and does not crash when cloud is unavailable.
- [ ] Offline readiness reports platform and tenant databases ready.
- [ ] No unhandled exception in the API console during the whole test.

## 9. UI / UX theme

- [ ] Sidebar is dark slate; the active module is cobalt; hover is a lighter slate.
- [ ] Brand header, primary buttons and chart series use the same cobalt family.
- [ ] Grid headers are cobalt with white bold text; selected rows use a soft cobalt tint.
- [ ] Login header and login button match the cobalt brand.
- [ ] No module overlaps another: switching modules replaces the content panel completely.
- [ ] Every hosted TopLevel=false form calls Show() after Controls.Add (MainForm.SetContent);
      without it the child Form stays invisible and the content panel is blank even though the
      sidebar/header render. Clicking each sidebar item must show that module's grid/toolbar.
- [ ] Each module is its own borderless hosted Form (`CustomerManagementForm`, `InquiryManagementForm`,
      `LeadPipelineManagementForm`, `ProductInventoryManagementForm`, `EquipmentManagementForm`,
      `ReportingAnalyticsForm`, ...) with its own `.Designer.cs`; every form opens in the Visual Studio designer.
- [ ] Text is readable at 100% and 125% Windows scaling; no clipped labels at 1200x720.

## 10. Edge cases to try explicitly

- [ ] Empty database / first run: every module opens without a DataGridView exception.
- [ ] Very long names (150+ chars) are rejected by validation, not by a database crash.
- [ ] Duplicate codes (equipment/item) are rejected with a readable message.
- [ ] Deleting a record that is referenced elsewhere is blocked with a readable message.
- [ ] Rapidly clicking a chart point repeatedly opens one modal at a time and closes cleanly.
- [ ] Pressing Esc closes the insight/retention dialogs without saving.
- [ ] Losing the API connection mid-session shows the friendly error, not a stack trace.
- [ ] Refresh with an expired token returns the "session expired" message and returns to login.

## 11. KPI tiles and dashboard layout (Exam 2)

- [ ] Reporting and Analytics opens with six KPI tiles in tinted cobalt/slate gradients with rounded corners and a soft shadow.
- [ ] Each tile shows title, large value, target, a delta chip vs the previous equal-length period (green up-is-good, red otherwise; lower-is-better KPIs invert) and a sparkline.
- [ ] At least two tiles are semicircle gauges (Equipment Uptime, Lead Conversion); a target-based gauge reads "NN% of target".
- [ ] Hovering a tile shows a highlight border and "Analyze ›"; clicking it opens the Insight dialog.
- [ ] At 1920 px wide the tiles sit in one row of six; at about 1366 px they wrap to 3 x 2; none is narrower than 250 px.
- [ ] Six chart cards, each a different chart type and accent colour, each at least 560 px wide and about 410-430 px tall; two columns when wide, one when narrow.
- [ ] G1 SplineArea, G2 Doughnut (total in the centre), G3 horizontal Bar (red above threshold), G4 Funnel (counts + conversion %), G5 Bubble (risk legend), G6 StackedColumn.
- [ ] Every card shows title, subtitle, "Aligned KPI" badge, axis titles with units and the click hint; chart text is at least 9 pt.
- [ ] The whole page scrolls vertically; the mouse wheel also scrolls while the pointer is over a chart.
- [ ] Hover any point (Funnel, Bubble, Area, Doughnut, stacked column): hand cursor; empty chart space does nothing.
- [ ] A range with no data shows the empty message inside each chart card.

## 12. Date filter (Exam 2)

- [ ] From / To pickers, Apply, Reset and quick ranges (This Month, Last 30 Days, This Quarter, This Year); the matching quick range is highlighted.
- [ ] The header shows e.g. "Showing 01 Dec 2026 - 03 Dec 2026 (3 days) · compared with 28 Nov 2026 - 30 Nov 2026".
- [ ] Applying a range changes every KPI tile, chart and report row; deltas and sparklines use the previous equal-length period.
- [ ] From later than To: red inline message, Apply disabled, no API call.
- [ ] A range over 5 years: red inline message, Apply disabled. The date pickers cannot go past today.
- [ ] Changing a picker without pressing Apply shows "Unapplied changes"; Insight dialogs opened meanwhile still use the applied range.
- [ ] Enter in a date picker applies the range.
- [ ] A one-day range works (single column on the trend chart); a range with no orders shows the "No activity recorded" status.
- [ ] Stop the API and press Apply: a red banner with Retry appears; restart the API and press Retry: the dashboard returns.
- [ ] Click presets quickly several times: the dashboard ends on the last preset (no stale data).
- [ ] API: `GET api/dashboard?from=2026-01-01&to=2026-01-31` works; From after To, To in the future, and over 5 years return HTTP 400 with a clear message.
- [ ] Over a range longer than 62 days, the monthly G1 points add up to the Print Volume tile.

## 13. Insight dialog (Exam 2)

- [ ] Clicking a KPI tile, a chart point or double-clicking a report row opens the resizable dialog with Analysis, Data Report, How it was computed and Action tabs.
- [ ] The header shows what was clicked and the date range; Analysis starts with Clicked / Value / Period.
- [ ] Data Report shows only the rows behind the clicked point, a totals line, and a Table / Graph toggle for the same rows.
- [ ] Export PDF saves a document that opens in a PDF reader, preserves branch/date scope, totals, graph and formula, and includes all supporting rows across pages.
- [ ] How it was computed lists the range, final value, formula, source tables and row count.
- [ ] A green "Reconciled" banner appears for all six KPI tiles, a point on each of G1-G6, and report rows R1-R6.
- [ ] Click a G6 segment (e.g. "Paper • Critical"): rows appear (not empty) and the total matches the segment.
- [ ] Click a G1 bucket: the rows and total cover only that period.
- [ ] Equipment Uptime and Lead Conversion tiles show their own value (percentage) as the final value, not downtime minutes or a count.
- [ ] Stop the API and click a tile: the dialog shows the error and a Retry button.
- [ ] A G5 bubble enables Create Retention Action; the editor opens pre-filled with problem, solution, reason, KPI and evidence.
- [ ] Operational points (revenue, volume, uptime, stock) show no customer and the action button stays disabled.

## 14. Retention Actions and Promotions CRUD (Exam 2)

Module: Promotions & Retentions Management (two tabs). Use `adminb`.

- [ ] Retention actions: Add, Edit, Delete, Refresh and the lifecycle buttons Approve, Send, Mark Converted, Close.
- [ ] Buttons follow the status: Approve only on Planned; Send only on Approved; Mark Converted only on Sent; Close on any open action; Edit only on Planned / Approved; Delete not on Sent / Converted.
- [ ] Save is blocked until customer, action type, channel, problem, solution and a 20+ character reason are valid, and the BI evidence is valid JSON.
- [ ] Editing a retention action or a promotion asks for a change reason (10+ characters); cancelling the prompt cancels the save.
- [ ] A Sent action cannot be edited: Edit explains that it is locked; the API also rejects a content change with a readable 400.
- [ ] Mark Converted requires an outcome; Close and Delete require a reason.
- [ ] The details panel reads Problem, Solution, Reason, BI evidence, Status, Outcome; the impact chart compares sent vs converted.
- [ ] **View BI evidence** opens the Insight dialog for the action's KPI on both tabs.
- [ ] Promotions: Add, Edit, Deactivate; unique code (3-20 characters), valid dates, percent 1-100, problem / solution / reason required.
- [ ] Deactivating a promotion needs a reason (10+ characters) and keeps the row (soft delete); deactivating it again is refused.
- [ ] API rejects: a 19-character reason, an invalid action type or channel, a bad promotion code, a reversed date range, and a duplicate code.
- [ ] Every create, update, approval, send, conversion, close and delete writes an Audit Log row with its reason and BI evidence.
- [ ] Staff accounts do not see the module; the API returns 403 to them.

## 15. Structure and naming (Exam 2)

- [ ] No `Controls/` folder, no `*Control` class names, no `PhaseN` or `Legacy` file or method names.
- [ ] `LegacyModuleModels.cs` and `PlatformManagementDtos.cs` no longer exist.
- [ ] All 13 use-case modules have a controller, a Form + Designer, a `<Module>Model.cs` and a `<Module>Dtos.cs` named exactly after the module (see README module map).
- [ ] API routes are unchanged.
- [ ] Every Form, dialog and component opens in the Visual Studio designer; AuditLogForm, BranchManagementForm and PrintOrderManagementForm declare their controls in their designer files.
- [ ] Existing modules still work: Customers, Inquiries, Leads, Follow-ups, Returns & Feedback, Print Orders, Inventory, Equipment, Branches, Users, Subscriptions, Sync.

## 16. Demo-day pass criteria

- [ ] Build: `dotnet build iMPrints.sln` reports 0 warnings and 0 errors.
- [ ] `/health` is ok; the dashboard returns 6 KPIs, 6 graphs and 6 reports for the requested range.
- [ ] Six KPI tiles (two gauges) and six large charts of six different types; the date filter changes all of them.
- [ ] Every tile, chart point and report row opens the Insight dialog with a green Reconciled banner.
- [ ] A retention action can be created from a bubble, approved, sent and converted; its reasons and BI evidence appear in the Audit Log.
- [ ] A retention action or promotion cannot be saved without problem, solution and a 20+ character reason.
- [ ] Basic / Analytics / Enterprise / Branch gating behaves as described in the README.
- [ ] No blank content panel after login: every module renders its toolbar and grid.
- [ ] Offline fallback and sync still behave as before (regression).
