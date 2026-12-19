# iMPrints CRM – Exam Improvements Part 3

## Included
- Added `Controls/Components/KpiTile.cs` and `.Designer.cs`.
- Replaced the previous plain KPI panels with a custom owner-drawn WinForms control.
- Tiles use the existing cobalt/slate theme, rounded borders, hover feedback, large values, targets, favorable/unfavorable target-gap indicators, and mini sparklines.
- Lead Conversion Rate is rendered with a semicircular gauge.
- Clicking a tile opens the existing KPI Insight dialog.
- Sparkline points are sourced from the dashboard graph associated with the KPI; no synthetic data is generated.

## Important limitation
The current `DashboardKpiDto` does not contain a previous-period value or a time-series KPI history. Therefore this part displays the KPI's gap versus its configured target, not a fabricated previous-period delta. The mini sparkline uses the points already returned by the associated graph. A later API enhancement is needed to calculate and return an equal-length previous-period value for a true period-over-period delta.

## Build and test
1. Open `iMPrints.sln` in Visual Studio.
2. Build the solution.
3. Sign in using the existing demo account `adminb` (password `Password123!`).
4. Open Command Center.
5. Confirm six tiles render; Lead Conversion shows the gauge.
6. Hover over a tile to see its highlight.
7. Click a tile and confirm the existing Insight dialog opens.
8. Change the date range and confirm tiles and graph-backed sparklines refresh.

Build verification has not been performed in this environment because the .NET SDK / MSBuild toolchain is unavailable here.
