> See [Reporting & Analytics, 14 December 2026](UI-Vision.md) for the current dashboard, evidence workflow, metric definitions and runtime checks. Earlier reporting layouts remain under **More reports**.

# Reporting graphs

|Code|Category|Graph|Rendering|Population and aggregation|Source|
|---|---|---|---|---|---|
|G1|Percentile|Order Value Distribution|BoxPlot|PERCENTILE_CONT of TotalAmount, linear interpolation at (N−1) × p|PrintOrders|
|G2|Percentile|Turnaround Time Distribution|Histogram|Count by calendar days between confirmation and delivery for deliveries in range|PrintOrders,DeliveryEvents|
|G3|Growth|Monthly Revenue Growth|Line|Sum of order totals by order month. MoM compares adjacent displayed buckets, including partial months|PrintOrders|
|G4|Growth|Customer Acquisition Growth|Area|Count first-ever orders by order month, ties broken by order ID|PrintOrders,Customers|
|G5|Leads|Lead Conversion Funnel|Funnel|Count leads created in range by current open or converted stage. Lost excluded, Interested retained as a legacy stage|Leads|
|G6|Leads|Lead Source Conversion|StackedBar|Count leads created in range by source and current outcome|Leads|

G1 uses minimum and maximum whiskers with P25, P50, P75, P90 and P99. G2 separates day counts from percentile markers. A percentile opens the entire contributing sample. A day bin opens just that day's elapsed-time group. G3 uses ordinary least squares over month index and displays the MoM percentage only with a nonzero previous bucket. G4 uses full history and opens the first orders of that monthly cohort. G5 uses New, Contacted, Qualified, Quoted and Converted plus historical Interested records when present. It counts current stages rather than reconstructing transitions. G6 uses Converted, Lost and Active, where Active includes every remaining stage.

Background → summary → total → formula, source, joins and date predicates. Point → selected value → record grid → authorized order or lead detail. Point keys are percentile names, D plus day count, year-month, stage or source|outcome. Graph-specific date overrides survive drill navigation. Returning to the global date filter resets chart overrides. The transaction dialog preserves the parent grid. Snapshot views cannot start a write or fetch current record detail.
