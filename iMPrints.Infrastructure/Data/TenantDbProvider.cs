using Microsoft.EntityFrameworkCore;

namespace iMPrints.Infrastructure.Data;

/// <summary>
/// Builds a TenantDbContext for the right tenant database.
/// The connection string comes from the Tenants table in the Platform database.
/// </summary>
public class TenantDbProvider : IDisposable
{
    private readonly PlatformDbContext _platform;
    private readonly List<TenantDbContext> _created = new();

    public TenantDbProvider(PlatformDbContext platform) => _platform = platform;

    public TenantDbContext Create(string connectionString)
    {
        var options = new DbContextOptionsBuilder<TenantDbContext>().UseSqlServer(connectionString).Options;
        var ctx = new TenantDbContext(options);
        _created.Add(ctx);
        return ctx;
    }

    public async Task<TenantDbContext> ForTenantCodeAsync(string code)
    {
        var tenant = await _platform.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Code == code)
                     ?? throw new InvalidOperationException($"Tenant '{code}' was not found.");
        return Create(tenant.ConnectionString);
    }

    public void Dispose()
    {
        foreach (var c in _created) c.Dispose();
        _created.Clear();
    }
}
