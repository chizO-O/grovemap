using iMPrints.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Infrastructure.Data;

/// <summary>Optional quotation and delivery tables in the selected tenant database.</summary>
public static class QuotationStore
{
    public record Header(int Id, int CustomerId, string Customer, DateTime Issued, decimal Amount, int? OrderId,
        decimal Discount, bool Ship, string DeliveryAddress, string Notes);
    public record Line(int PrintServiceId, string Service, string Specification, int Quantity, decimal? Width, decimal? Height, decimal UnitPrice);

    public static async Task<bool> ReadyAsync(TenantDbContext db) =>
        await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name IN ('DeliveryEvents','Quotations','QuotationItems')").SingleAsync() == 3;

    public static IQueryable<Header> Headers(TenantDbContext db, int? branch) =>
        db.Database.SqlQuery<Header>($"""
        SELECT q.Id,q.CustomerId,c.FullName Customer,q.Issued,q.Amount,q.OrderId,q.Discount,q.Ship,q.DeliveryAddress,q.Notes
        FROM dbo.Quotations q JOIN dbo.Customers c ON c.Id=q.CustomerId
        WHERE ({branch} IS NULL OR c.BranchId={branch})
        """);

    public static Task<List<Line>> LinesAsync(TenantDbContext db, int id) =>
        db.Database.SqlQuery<Line>($"""
        SELECT l.PrintServiceId,s.Name Service,l.Specification,l.Quantity,l.Width,l.Height,l.UnitPrice
        FROM dbo.QuotationItems l JOIN dbo.PrintServices s ON s.Id=l.PrintServiceId WHERE l.QuotationId={id} ORDER BY l.Id
        """).ToListAsync();

    public static async Task<int> IssueAsync(TenantDbContext db, Header q, Guid key, List<PrintOrderItem> items)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var existing = await db.Database.SqlQuery<int>($"SELECT Id AS [Value] FROM dbo.Quotations WHERE SyncId={key} AND CustomerId={q.CustomerId}").SingleOrDefaultAsync();
        if (existing != 0) return existing;
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.Quotations(CustomerId,Issued,Amount,SyncId,Discount,Ship,DeliveryAddress,Notes)
            VALUES({q.CustomerId},{q.Issued},{q.Amount},{key},{q.Discount},{q.Ship},{q.DeliveryAddress},{q.Notes})
            """);
        var id = await db.Database.SqlQuery<int>($"SELECT Id AS [Value] FROM dbo.Quotations WHERE SyncId={key}").SingleAsync();
        foreach (var l in items)
            await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.QuotationItems(QuotationId,PrintServiceId,Specification,Quantity,Width,Height,UnitPrice)
            VALUES({id},{l.PrintServiceId},{l.Specification},{l.Quantity},{l.Width},{l.Height},{l.UnitPrice})
            """);
        await tx.CommitAsync();
        return id;
    }

    public static async Task<bool> LinkAsync(TenantDbContext db, int quote, int order) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.Quotations SET OrderId={order} WHERE Id={quote} AND OrderId IS NULL") == 1;

    public static async Task<bool> DeliverAsync(TenantDbContext db, int order, DateTime confirmed, DateTime promised, DateTime delivered) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"""
        INSERT dbo.DeliveryEvents(OrderId,ConfirmedDate,PromisedDate,DeliveredDate)
        SELECT {order},{confirmed},{promised},{delivered} WHERE NOT EXISTS
        (SELECT 1 FROM dbo.DeliveryEvents WITH (UPDLOCK,HOLDLOCK) WHERE OrderId={order})
        """) == 1;
}