# Reporting & Analytics · 14 December 2026

Open **Reporting & Analytics** in the main sidebar. MainForm now opens OverviewForm. **More reports** retains the previous reports. The shared navigation and UiTheme use the reference palette. The dashboard and EvidenceForm have dedicated Designer layouts with painted VisualCard controls. Other modules retain their individual layouts.

Select a date range and click a chart mark or card. EvidenceForm shows the selection, analysis, reconciliation, supporting rows and PDF export. Select a customer to inspect orders, then an order to inspect the transaction. Eligible users can open a promotion or retention draft with the evidence attached. The API validates the selection again. Review shows saved evidence, current values and recorded approval and execution information. The timeline is limited to persisted fields.

## Data and interpretation

The new dashboard uses GET api/dashboard/overview and the drilldown endpoint. M1–M6 and V1–V6 distinguish the new calculations from historical evidence keys. Test data belongs to the check harness only.

- Revenue uses completed orders by order date after discounts. Growth compares with an equal preceding period. Monthly changes compare consecutive buckets, which can be partial. Service revenue apportions order net by line totals with rounding residual assigned to the largest line.
- Targets are optional. The Reporting:RevenueTargets configuration key uses tenant code, branch ID or All, then yyyyMMdd-yyyyMMdd as nested keys. Enter a peso amount only for the exact inclusive range. Missing targets show N/A. On-time delivery needs recorded actual delivery data.
- Repeat customers have at least two completed orders in the period. Inactivity uses 90 days. Customers are ranked by revenue with ID as tie breaker. The top group rounds 20% of distinct customers up to a whole customer. The orange curve shows cumulative revenue share.
- Lead conversion uses status. The funnel requires recorded sequential transitions. Response time depends on contact audit records. Branch-specific results require attributable leads.
- Satisfaction uses recorded ratings. Return frequency uses returns relative to orders. Uptime uses calendar capacity and capped per-machine downtime attributed to its start. Stock at or below reorder point is flagged.
- Customer growth combines first-time customers and reactivations less customers reaching the inactivity threshold. The supporting views include volume, downtime and repeat trends.

## Verification

Debug and Release built with zero errors. Five NU1902/NU1903 package warnings remain. The standalone WinForms executable reached its login message loop. API startup with `--verify-startup` returned 200 for health and 401 for protected access. Normal API startup was avoided because it can migrate and seed databases.

[81 passing checks](UI-Results.txt) cover calculations, unauthorized requests, reconciliation, form rendering, scrolling and campaign layouts. In a separate [navigation test](../tests/ReportingRoute.ps1), the compiled MainForm opened OverviewForm against a local fixture. A simulated Pareto click opened the top group with 25 rows and a visible campaign action. The test disposed the forms and exited with code 0.

These are native WinForms captures with isolated fixture values. [Sidebar route](UI/liveRoute.png) · [Campaign editor](UI/campaign.png)

| Window at 96 DPI | Dashboard | Evidence |
| --- | --- | --- |
| 1366 × 768 | [View](UI/dash1366.png) | [View](UI/detail1366.png) |
| 1600 × 900 | [View](UI/dash1600.png) | [View](UI/detail1600.png) |
| 1920 × 1080 | [View](UI/dash1920.png) | [View](UI/detail1920.png) |

LocalDB failed during connection encryption setup. Authenticated tenant queries, live transaction drill-down and campaign submission remain unverified. No database scripts were applied. Visual Studio Designer and 125% and 150% Windows scaling were not verified.
