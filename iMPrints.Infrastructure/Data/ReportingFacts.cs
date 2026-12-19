using Microsoft.EntityFrameworkCore;

namespace iMPrints.Infrastructure.Data;

/// <summary>Read-only projections for the optional tenant extension. Never provisions a database.</summary>
public static class ReportingFacts
{
    public static async Task<bool> AddInvestmentAsync(TenantDbContext db, int? promo, int? retention, decimal spend, decimal margin)
    {
        if (await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name='CampaignInvestment'").SingleAsync() == 0) return false;
        return await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.CampaignInvestment(PromotionId,RetentionActionId,Spend,ContributionMargin)
            SELECT {promo},{retention},{spend},{margin} WHERE NOT EXISTS
            (SELECT 1 FROM dbo.CampaignInvestment WITH (UPDLOCK,HOLDLOCK)
             WHERE PromotionId={promo} OR RetentionActionId={retention})
            """) == 1;
    }

    public static async Task<bool> AddMemberAsync(TenantDbContext db, int promo, int customer, DateTime? redeemed)
    {
        if (await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name='PromotionAudience'").SingleAsync() == 0) return false;
        if (redeemed.HasValue)
            return await db.Database.ExecuteSqlInterpolatedAsync($"""
                UPDATE dbo.PromotionAudience SET Redeemed={redeemed}
                WHERE PromotionId={promo} AND CustomerId={customer} AND Redeemed IS NULL
                """) == 1;
        return await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT dbo.PromotionAudience(PromotionId,CustomerId)
            SELECT {promo},{customer} WHERE NOT EXISTS
            (SELECT 1 FROM dbo.PromotionAudience WITH (UPDLOCK,HOLDLOCK)
             WHERE PromotionId={promo} AND CustomerId={customer})
            """) == 1;
    }

    public record Investment(decimal Spend, decimal ContributionMargin);
    public static async Task<Investment?> InvestmentAsync(TenantDbContext db, int? promotion, int? retention)
    {
        if (!await db.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS [Value] FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name='CampaignInvestment'").AnyAsync(v => v > 0))
            return null;
        return await db.Database.SqlQuery<Investment>($"""
            SELECT Spend,ContributionMargin FROM dbo.CampaignInvestment
            WHERE PromotionId={promotion} OR RetentionActionId={retention}
            """).SingleOrDefaultAsync();
    }
    public record Delivery(int OrderId, DateTime ConfirmedDate, DateTime PromisedDate, DateTime DeliveredDate);
    public record Quote(int Id, int CustomerId, DateTime Issued, int? OrderId);
    public record Audience(int PromotionId, int CustomerId, DateTime? Redeemed);
    public record Facts(List<Delivery> Deliveries, List<Quote> Quotes, List<Audience> Members);

    public static async Task<Facts> ReadAsync(TenantDbContext db, DateTime from, DateTime end, int? branch)
    {
        var available = await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS [Value] FROM sys.tables WHERE schema_id=SCHEMA_ID('dbo') AND name IN ('DeliveryEvents','Quotations','PromotionAudience')").SingleAsync();
        if (available != 3) return new([], [], []);
        var deliveries = await db.Database.SqlQuery<Delivery>($"""
            SELECT d.OrderId,d.ConfirmedDate,d.PromisedDate,d.DeliveredDate FROM dbo.DeliveryEvents d
            JOIN dbo.PrintOrders o ON o.Id=d.OrderId JOIN dbo.Customers c ON c.Id=o.CustomerId
            WHERE d.DeliveredDate >= {from} AND d.DeliveredDate < {end} AND ({branch} IS NULL OR (c.BranchId={branch} AND COALESCE(o.BranchId,c.BranchId)={branch}))
            """).ToListAsync();
        var quotes = await db.Database.SqlQuery<Quote>($"""
            SELECT q.Id,q.CustomerId,q.Issued,o.Id AS OrderId FROM dbo.Quotations q JOIN dbo.Customers c ON c.Id=q.CustomerId
            LEFT JOIN dbo.PrintOrders o ON o.Id=q.OrderId AND o.CustomerId=q.CustomerId AND ({branch} IS NULL OR COALESCE(o.BranchId,c.BranchId)={branch})
            WHERE q.Issued >= {from} AND q.Issued < {end} AND ({branch} IS NULL OR c.BranchId={branch})
            """).ToListAsync();
        var members = await db.Database.SqlQuery<Audience>($"""
            SELECT a.PromotionId,a.CustomerId,CASE WHEN a.Redeemed >= CAST(p.ValidFrom AS date)
            AND a.Redeemed <= CAST(p.ValidTo AS date) AND a.Redeemed < {end} THEN a.Redeemed END AS Redeemed
            FROM dbo.PromotionAudience a JOIN dbo.Promotions p ON p.Id=a.PromotionId JOIN dbo.Customers c ON c.Id=a.CustomerId
            WHERE p.ValidFrom < {end} AND p.ValidTo >= {from} AND ({branch} IS NULL OR (c.BranchId={branch} AND p.BranchId={branch}))
            """).ToListAsync();
        return new(deliveries, quotes, members);
    }
}