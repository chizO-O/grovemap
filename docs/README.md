> See [Reporting & Analytics, 14 December 2026](UI-Vision.md) for the current dashboard, evidence workflow, metric definitions and runtime checks. Earlier reporting layouts remain under **More reports**.

# iMPrints CRM • evaluation guide

Open the existing iMPrints.sln with Visual Studio Community 18. The selected solution launch profile should start iMPrints.Api and iMPrints.WinForms. The desktop client uses http://localhost:5080/. The supported targets remain .NET 10 for API and Infrastructure, .NET Standard 2.0 for Domain and .NET Framework 4.8.1 for the Windows client.

**Normal API startup runs the existing schema, seed and identity replication logic.** For a database-free evaluation, run the following from the solution root. The startup check listens briefly on a random loopback port, suppresses all database bootstrap and cloud workers, and then exits.

```powershell
dotnet restore iMPrints.sln
dotnet build iMPrints.sln --no-restore
dotnet run --project iMPrints.Api --no-build --no-launch-profile -- --verify-startup
dotnet run --project tests/iMPrints.Checks --no-build
```

The three Windows PowerShell scripts under tests run in separate STA sessions against the Debug build. EditorLayout uses injected empty lookups. Smoke displays transparent native windows without signing in. Charts renders six graph types to in-memory PNGs. Run each with Windows PowerShell where script execution is allowed.

## Evaluation paths

- Reporting & Analytics → select a period. Click a KPI, a graph background or an individual point. Each graph's subtitle changes only its dates. The large result button opens the derivation or supporting rows. Open an order or lead by clicking a row. Close to return to the selected record.
- For a promotion, use Action from a populated KPI or specific graph point. For retention select an order with a customer in Data Report first. The API checks the customer against the evidence rows. The original immutable approval workflow remains in place. Historical snapshots open read-only. Only version 3 offers comparison to live definitions.
- Print Orders → create an unsaved draft with services and quantities. Use Quotations → Issue from draft. Load quotations, select one to see items, then Convert to order. Changed prices require a new quote. Delivery accepts a completed order and actual confirmation, promise and delivery dates.
- Promotions & Retentions → View BI evidence opens the observed comparison. Record results collects campaign investment and registers eligible customers and redemptions for promotions. Use the decision evidence button to inspect the saved basis.

## Database boundaries

The EF scripts PlatformDbContext.sql and TenantDbContext.sql describe the existing migration chains. AnalyticsExtension.sql is a separate optional SQL Server migration for one tenant. It is never run by the app or the checks. Quotation, delivery, audience and investment writes need this extension. Missing evidence gives unavailable results. Existing CompletedAt and DueDate do not prove delivery. No sample facts are written.

Cloud-first routing, platform tenant mappings, environment overrides and the selected fallback decide the actual target. Local configuration uses iMPrints_Platform2, iMPrints_TenantA2, iMPrints_TenantB2 and iMPrints_TenantC2. Design-time defaults omit the trailing 2. Before deployment verify the server, database, tenant, table definitions and __EFMigrationsHistory. Use a backed-up staging copy and check the extension against that copy first. Keep the platform database separate. The optional tables are tenant-local and have no replication handler. Avoid independent entry on fallback and primary databases until reconciliation is in place.

See Implementation.md and TestResults.txt for scope and outstanding validation.
