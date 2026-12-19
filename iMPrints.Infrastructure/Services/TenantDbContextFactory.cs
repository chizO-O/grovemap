using System.Collections.Concurrent;
using iMPrints.Domain.Entities;
using iMPrints.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Infrastructure.Services;

/// <summary>
/// Opens the tenant database cloud-first. The local database is only used when
/// the cloud connection cannot be established, and those writes are captured
/// in SyncOutbox by SyncOutboxInterceptor.
/// </summary>
public class TenantDbContextFactory : ITenantDbContextFactory
{
    private readonly ITenantDatabaseResolver _resolver;
    private readonly CloudEndpoints _endpoints;
    private readonly SyncOutboxInterceptor _outboxInterceptor;
    private readonly ConcurrentDictionary<string, (bool Ok, DateTime CheckedAt)> _probeCache = new();

    public TenantDbContextFactory(ITenantDatabaseResolver resolver, CloudEndpoints endpoints,
        SyncOutboxInterceptor outboxInterceptor)
    {
        _resolver = resolver;
        _endpoints = endpoints;
        _outboxInterceptor = outboxInterceptor;
    }

    public async Task<TenantDbLease> CreateAsync(string tenantCode, bool forceCloud = false,
        bool forceLocal = false, CancellationToken ct = default)
    {
        var info = await _resolver.GetDatabaseInfoAsync(tenantCode, ct);
        var deviceId = DeviceIdentity.Value;

        if (forceLocal)
            return Local(info, deviceId, "Forced local mode");

        if (forceCloud && string.IsNullOrWhiteSpace(info.CloudConnectionString))
            throw new InvalidOperationException(
                $"No cloud connection string is configured for tenant '{tenantCode}'.");

        var cloudOk = forceCloud || await CloudAvailableAsync(tenantCode, info.CloudConnectionString, ct);

        if (_endpoints.CloudFirst && info.CloudFirst && cloudOk)
            return Cloud(info, deviceId, "Cloud reachable");

        if (string.IsNullOrWhiteSpace(info.LocalConnectionString))
            throw new InvalidOperationException(
                $"Cloud is unreachable and no local fallback is configured for tenant '{tenantCode}'.");

        return Local(info, deviceId, "Cloud unreachable - offline fallback");
    }

    private TenantDbLease Cloud(TenantDatabaseInfo info, string deviceId, string reason)
    {
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer(info.CloudConnectionString)
            .Options;
        var db = new TenantDbContext(options) { TenantCode = info.TenantCode, DeviceId = deviceId };
        return new TenantDbLease(db, true, false, info.TenantCode, reason);
    }

    private TenantDbLease Local(TenantDatabaseInfo info, string deviceId, string reason)
    {
        var options = new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer(info.LocalConnectionString)
            .AddInterceptors(_outboxInterceptor)
            .Options;
        var db = new TenantDbContext(options) { TenantCode = info.TenantCode, DeviceId = deviceId };
        return new TenantDbLease(db, false, true, info.TenantCode, reason);
    }

    private async Task<bool> CloudAvailableAsync(string tenantCode, string connectionString, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(connectionString)) return false;

        if (_probeCache.TryGetValue(tenantCode, out var cached) &&
            (DateTime.UtcNow - cached.CheckedAt).TotalSeconds < _endpoints.ProbeCacheSeconds)
            return cached.Ok;

        var ok = await SqlConnectivity.CanConnectAsync(connectionString, _endpoints.ProbeTimeoutSeconds, ct);
        _probeCache[tenantCode] = (ok, DateTime.UtcNow);
        return ok;
    }

    internal static class DeviceIdentity
    {
        public static readonly string Value =
            Environment.MachineName + "-" + Environment.UserName;
    }
}
