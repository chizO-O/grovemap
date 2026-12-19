> See [Reporting & Analytics, 14 December 2026](UI-Vision.md) for the current dashboard, evidence workflow, metric definitions and runtime checks. Earlier reporting layouts remain under **More reports**.

# KPI dictionary • definition version 3

The interval is [@from, @end), with @end the day following the selected end date. A denominator of zero yields N/A. Rates use two decimal places in calculations. Monetary values use the existing peso ledger. The 250 target is in ledger units and has no exchange-rate adjustment. Orders include every status, so order value is booked value and can include cancellations.

|Code|Card|Calculation|Sources|Target|
|---|---|---|---|---|
|KPI_FULFILLMENT|Order Fulfillment Rate|100 × deliveries on or before promise / deliveries in period|PrintOrders,DeliveryEvents|≥ 95%|
|KPI_AOV|Average Order Value|Sum of TotalAmount / count of orders placed in period|PrintOrders|≥ ₱250|
|KPI_QUOTE|Quote-to-Order Conversion Rate|100 × linked orders / quotes issued in period (current outcome)|Quotations,PrintOrders|≥ 40%|
|KPI_RETENTION|Customer Retention Rate|100 × customers with at least two orders / purchasing customers in trailing 12 months|PrintOrders,Customers|≥ 65%|
|KPI_LEAD_CONVERSION|Lead Conversion Rate|100 × converted / leads created in period (current stage)|Leads|≥ 25%|
|KPI_REDEMPTION|Promotion Redemption Rate|100 × distinct redeemers through period end / distinct eligible customers of overlapping promotions|PromotionAudience,Promotions,Customers|≥ 30%|

## Reconciliation

ReportingAnalyticsController.Load uses EF projections and ReportingFacts.ReadAsync uses parameterized SQL. Calculate performs aggregates in memory. The following equivalent SQL is for independent tenant-wide reconciliation. For a branch, restrict customers to that branch and promotions to the same branch before aggregation. Lead measures are unavailable in branch scope. Retention uses the exclusive end minus 12 calendar months. The preceding equal-length report supplies comparisons.

```sql
-- KPI_FULFILLMENT
SELECT 100.0*SUM(CASE WHEN d.DeliveredDate<=d.PromisedDate THEN 1 ELSE 0 END)/NULLIF(COUNT(*),0)
FROM DeliveryEvents d JOIN PrintOrders o ON o.Id=d.OrderId JOIN Customers c ON c.Id=o.CustomerId WHERE d.DeliveredDate>=@from AND d.DeliveredDate<@end;

-- KPI_AOV
SELECT AVG(o.TotalAmount)
FROM PrintOrders o JOIN Customers c ON c.Id=o.CustomerId WHERE o.OrderDate>=@from AND o.OrderDate<@end;

-- KPI_QUOTE
SELECT 100.0*COUNT(o.Id)/NULLIF(COUNT(*),0)
FROM Quotations q JOIN Customers c ON c.Id=q.CustomerId LEFT JOIN PrintOrders o ON o.Id=q.OrderId AND o.CustomerId=q.CustomerId WHERE q.Issued>=@from AND q.Issued<@end;

-- KPI_RETENTION
SELECT 100.0*SUM(CASE WHEN n>=2 THEN 1 ELSE 0 END)/NULLIF(COUNT(*),0)
FROM (SELECT o.CustomerId,COUNT(*) n FROM PrintOrders o JOIN Customers c ON c.Id=o.CustomerId WHERE o.OrderDate>=DATEADD(month,-12,@end) AND o.OrderDate<@end GROUP BY o.CustomerId) buyers;

-- KPI_LEAD_CONVERSION
SELECT 100.0*SUM(CASE WHEN l.Stage='Converted' THEN 1 ELSE 0 END)/NULLIF(COUNT(*),0)
FROM Leads l WHERE l.DateAdded>=@from AND l.DateAdded<@end;

-- KPI_REDEMPTION
SELECT 100.0*COUNT(DISTINCT CASE WHEN a.Redeemed BETWEEN CAST(p.ValidFrom AS date) AND CAST(p.ValidTo AS date) AND a.Redeemed<@end THEN a.CustomerId END)/NULLIF(COUNT(DISTINCT a.CustomerId),0)
FROM PromotionAudience a JOIN Promotions p ON p.Id=a.PromotionId JOIN Customers c ON c.Id=a.CustomerId WHERE p.ValidFrom<@end AND p.ValidTo>=@from;
```
