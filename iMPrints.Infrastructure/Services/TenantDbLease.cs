using iMPrints.Infrastructure.Data;

namespace iMPrints.Infrastructure.Services;

/// <summary>An opened tenant context plus which database (cloud or local fallback) was used.</summary>
public sealed class TenantDbLease : IAsyncDisposable
{
    public TenantDbLease(TenantDbContext db, bool isCloud, bool isFallback, string tenantCode, string reason)
    {
        Db = db;
        IsCloud = isCloud;
        IsFallback = isFallback;
        TenantCode = tenantCode;
        Reason = reason;
    }

    public TenantDbContext Db { get; }
    public bool IsCloud { get; }
    public bool IsFallback { get; }
    public string TenantCode { get; }
    public string Reason { get; }
    public string Mode => IsCloud ? "Cloud" : "Local";

    public ValueTask DisposeAsync() => Db.DisposeAsync();
}

public interface ITenantDbContextFactory
{
    /// <summary>Cloud first. Falls back to LocalDB only when the cloud probe fails.</summary>
    Task<TenantDbLease> CreateAsync(string tenantCode, bool forceCloud = false, bool forceLocal = false,
        CancellationToken ct = default);
}
