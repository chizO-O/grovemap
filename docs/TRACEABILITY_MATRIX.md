> See [Reporting & Analytics, 14 December 2026](UI-Vision.md) for the current dashboard, evidence workflow, metric definitions and runtime checks. Earlier reporting layouts remain under **More reports**.

# Requirement traceability

|Requirement|Implementation|Evidence|Status|
|---|---|---|---|
|Preserve existing solution|iMPrints.sln plus iMPrints.Checks|Debug and Release builds|Verified|
|Existing migration alignment|TenantDbContext and PlatformDbContext|EF has-pending-model-changes|Verified|
|Tenant migration and reconciliation|AnalyticsExtension.sql and ReportingFacts|LocalDB connection failed before query execution|Blocked|
|KPI 1–6|ReportingAnalyticsController.Calculate and ReportingMath|One fixture assertion per KPI code, zero-denominator test|Verified|
|G1–G6 data|Calculate and SupportingRows|Quantiles, histogram, first orders, growth, funnel and source totals|Verified|
|G1–G6 visual controls|ReportingAnalyticsForm.BuildChart|Charts.ps1 in-memory rendering and point tags|Verified|
|Two drill routes|InsightDialog and existing TabPages|Smoke.ps1 snapshot total, point, report and Back|Verified|
|Live row detail|TransactionDialog, OrderDetail and LeadDetail|Anonymous route guards passed, authenticated reads outstanding|Implemented|
|Campaign editor positions|Compiled forms under Forms/Dialogs|EditorLayout.ps1 native form checks in both modes|Verified|
|Quotation and delivery workflow|OrderExtensions, Quotations and QuotationStore|Tabs constructed, live persistence outstanding|Implemented|
|Campaign performance and origins|CampaignAnalysis controller and dialog|Anonymous guard passed, live calculations outstanding|Implemented|
|Immutable maker and approver controls|CampaignGovernance|Actor separation and invalid date tests|Verified|
|API entry point|Program.cs --verify-startup|Health 200 and dashboard 401|Verified|
|Authenticated regression and database integrity|Configured SQL Server tenants|No working SQL connection in this session|Blocked|
|Designer and multi-monitor DPI|WinForms design surfaces|No interactive VS Designer session|Blocked|
|Full 3NF conversion and elimination of legacy UI business logic|Existing solution|Remaining gaps listed in Implementation.md|Not Started|
