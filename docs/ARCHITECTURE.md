# Architecture and boundaries

```mermaid
flowchart LR
  W[WinForms 4.8.1] -->|HTTP and bearer token| A[ASP.NET Core 10]
  W --> D[Domain contracts and rules]
  A --> D
  A --> I[EF Core / Infrastructure]
  I --> D
  I --> P[Platform identity, tenants and audit]
  I --> T[Selected SQL Server tenant]
```

The tenant lease and platform tier determine scope. Reports reuse the API calculation for dashboard, point evidence and campaign verification. The catalog version separates earlier meanings of G1–G6. ReportingMath implements continuous interpolation and safe division. ReportingFacts and QuotationStore hold the optional SQL projections and commands. Conversion reuses the existing server pricing path. Conditional linking and order creation share a transaction. The unique quote-order link prevents a second conversion. The test project uses the compiled API assembly without starting the production seeder.

Campaign windows run from start through the earlier of today and scheduled end. A preceding window of the same length uses the same audience. Revenue lift is the absolute difference in booked totals. Incremental orders are the count difference. Estimated ROI is 100 × (lift × contribution margin fraction − spend) / spend. This comparison does not establish causality. Redemptions count recorded eligible customers. A retention action covers its specific customer.

![Selected tenant relationships](ERD.png)

The existing API includes direct EF access, WinForms still has legacy input checks and shared wire DTOs remain. The schema retains existing status strings, order snapshots and denormalized customer fields. A complete normalization and layer isolation audit is outstanding.
