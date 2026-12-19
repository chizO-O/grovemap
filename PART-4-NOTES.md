# Part 4 – BI Insight and Drilldown

## Files changed
- `iMPrints.Domain/Dtos/Phase4Dtos.cs` – added typed `DashboardDrilldownDto`.
- `iMPrints.Api/Controllers/DashboardController.cs` – added date-validated drilldown endpoint for G1–G6 and R1–R6; returns columns, rows, totals, formula, source tables, and row count.
- `iMPrints.WinForms/Controls/InsightDialog.cs` – redesigned tabbed insight behavior, async drilldown loading, supporting chart, and PDF export (updated in final refinements revision 2).
- `iMPrints.WinForms/Controls/InsightDialog.Designer.cs` – designer-backed layout for the four tabs.
- `iMPrints.WinForms/Controls/CommandCenterControl.cs` – passes graph/report/KPI code, point key, and active date range into the dialog.

## Included behavior
- Analysis: description, business implication, and recommended action.
- Data Report: grid, numeric supporting chart, and PDF export (updated in final refinements revision 2).
- How computed: period, source tables, formula, row count, numeric totals, and original BI evidence.
- Action: customer-linked graph points retain the existing Create Retention Action workflow.

## Assumptions and limitations
- Existing dashboard builders are the source of truth for grouped drilldown evidence. Some individual graph points contain aggregate values, so they appear as one aggregate row rather than a transaction-by-transaction list. Report payloads show their grouped rows when available.
- Inventory stock health is a current-state snapshot, not a historical stock movement report.
- No database migration is required for Part 4.
- Build verification is pending because .NET SDK/MSBuild is unavailable in the preparation environment.

## Migration
- None.

## Manual verification
Follow `QA-CHECKLIST.md` after opening the solution in Visual Studio.
