using iMPrints.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace iMPrints.Infrastructure.Services;

/// <summary>
/// Resolves a tenant's cloud/local connection strings from the Platform database,
/// with an appsettings fallback for the seeded TENANTA record.
/// </summary>
public class TenantDatabaseResolver : ITenantDatabaseResolver
{
    private readonly PlatformDbContext _platform;
    private readonly IConfiguration _configuration;
    private readonly CloudEndpoints _endpoints;

    public TenantDatabaseResolver(PlatformDbContext platform, IConfiguration configuration, CloudEndpoints endpoints)
    {
        _platform = platform;
        _configuration = configuration;
        _endpoints = endpoints;
    }

    public async Task<TenantDatabaseInfo> GetDatabaseInfoAsync(string tenantCode, CancellationToken ct = default)
    {
        var tenant = await _platform.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code == tenantCode, ct);

        var cloudKey = tenant?.CloudConnectionStringKey;
        var localKey = tenant?.LocalConnectionStringKey;
        var credentialKey = tenant?.CredentialKey;

        // Fallback for the seeded tenant when the Platform row is still on the old schema.
        if (string.IsNullOrWhiteSpace(cloudKey))
            cloudKey = tenantCode == "TENANTA" ? "TenantACloud" : $"{tenantCode}Cloud";
        if (string.IsNullOrWhiteSpace(localKey))
            localKey = tenantCode == "TENANTA" ? "TenantALocal" : $"{tenantCode}Local";
        if (string.IsNullOrWhiteSpace(credentialKey))
            credentialKey = tenantCode == "TENANTA" ? "TenantA" : tenantCode;

        var cloud = _configuration.GetConnectionString(cloudKey) ?? string.Empty;
        var local = _configuration.GetConnectionString(localKey) ?? string.Empty;

        // A tenant row without its own appsettings keys (for example one added straight to the
        // Platform database) falls back to the connection string stored on the row itself.
        var rowConnection = tenant?.ConnectionString;
        if (string.IsNullOrWhiteSpace(local) && !string.IsNullOrWhiteSpace(rowConnection))
            local = rowConnection;

        return new TenantDatabaseInfo
        {
            TenantCode = tenantCode,
            CompanyName = tenant?.CompanyName ?? tenantCode,
            CloudConnectionString = SqlConnectivity.WithCredentials(cloud, _configuration, credentialKey),
            LocalConnectionString = SqlConnectivity.WithCredentials(local, _configuration, credentialKey),
            CredentialKey = credentialKey,
            CloudFirst = _endpoints.CloudFirst,
            SyncEnabled = tenant?.SyncEnabled ?? true,
            PreferredMode = string.IsNullOrWhiteSpace(tenant?.DatabaseMode) ? "Cloud" : tenant.DatabaseMode
        };
    }
}
