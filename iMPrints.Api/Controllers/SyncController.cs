using iMPrints.Api.Services;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

[Route("api/sync")]
public class SyncController : TenantControllerBase
{
    private readonly ISyncService _sync;
    private readonly ICloudConnectionState _state;
    private readonly CloudEndpoints _endpoints;
    private readonly ITenantDatabaseResolver _resolver;
    private readonly IIdentityReplicationService _identity;

    public SyncController(TenantDbProvider tenants, AuditService audit, ITenantDbContextFactory factory,
        ISyncService sync, ICloudConnectionState state, CloudEndpoints endpoints,
        ITenantDatabaseResolver resolver, IIdentityReplicationService identity)
        : base(tenants, audit, factory)
    {
        _sync = sync;
        _state = state;
        _endpoints = endpoints;
        _resolver = resolver;
        _identity = identity;
    }

    [HttpGet("status")]
    public async Task<ActionResult<SyncStatusDto>> Status()
    {
        var lease = await GetLeaseAsync();
        var info = await _resolver.GetDatabaseInfoAsync(TenantCode);

        int pending;
        DateTime? lastSyncAt;

        // Pending uploads always live in the local fallback database, even while the app is online.
        if (!string.IsNullOrWhiteSpace(info.LocalConnectionString))
        {
            var options = new DbContextOptionsBuilder<TenantDbContext>()
                .UseSqlServer(info.LocalConnectionString)
                .Options;
            await using var local = new TenantDbContext(options) { TenantCode = TenantCode };
            pending = await local.SyncOutbox.CountAsync(x => x.PushedAt == null);
            lastSyncAt = await local.SyncStates
                .Where(s => s.TenantCode == TenantCode)
                .Select(s => (DateTime?)s.LastSyncAt)
                .MaxAsync();
        }
        else
        {
            pending = await lease.Db.SyncOutbox.CountAsync(x => x.PushedAt == null);
            lastSyncAt = await lease.Db.SyncStates
                .Where(s => s.TenantCode == TenantCode)
                .Select(s => (DateTime?)s.LastSyncAt)
                .MaxAsync();
        }

        return new SyncStatusDto
        {
            TenantCode = TenantCode,
            DatabaseMode = lease.Mode,
            IsOfflineFallback = lease.IsFallback,
            CloudConfigured = !string.IsNullOrWhiteSpace(info.CloudConnectionString) || !string.IsNullOrWhiteSpace(_endpoints.PlatformCloud),
            RouteReason = lease.Reason,
            PendingUploads = pending,
            LastSyncAt = lastSyncAt
        };
    }

    [HttpPost("run")]
    public async Task<ActionResult<SyncResultDto>> Run()
    {
        if (Role != Roles.AdminOwner) return Forbid();
        var result = await _sync.SyncAsync(TenantCode);

        await Audit.LogAsync(Username, TenantCode, Role, "SYNC_RUN", "SyncOutbox", 0,
            $"Pushed {result.Pushed} / pulled {result.Pulled} / audits {result.AuditsPushed}. {result.Message}");

        return new SyncResultDto
        {
            Success = result.Success,
            Message = result.Message,
            Pushed = result.Pushed,
            Pulled = result.Pulled,
            AuditsPushed = result.AuditsPushed,
            CompletedAt = result.CompletedAt
        };
    }

    [HttpGet("cloud-status")]
    public ActionResult<object> CloudStatus() => new
    {
        cloudAvailable = _state.PlatformCloudAvailable,
        cloudFirst = _endpoints.CloudFirst,
        lastCheckedUtc = _state.LastCheckedUtc
    };

    /// <summary>Refreshes the LocalDB identity cache from the cloud (Super Admin / Admin Owner).</summary>
    [HttpPost("identity")]
    public async Task<ActionResult<IdentityReplicationResult>> ReplicateIdentity()
    {
        if (Role != Roles.SuperAdmin && Role != Roles.AdminOwner)
            return Forbid();

        var result = await _identity.ReplicateAllAsync();

        await Audit.LogAsync(Username, TenantCode, Role, "IDENTITY_REPLICATED", "Identity", 0,
            $"Platform users {result.PlatformUsers}, tenant users {result.TenantUsers}, " +
            $"tenants {result.TenantsProcessed}, new roles {result.NewRoles}.");

        return result;
    }

    /// <summary>Checks that LocalDB can serve an offline login and dashboard.</summary>
    [HttpGet("offline-readiness")]
    public async Task<ActionResult<OfflineReadinessDto>> Readiness()
    {
        var readiness = await _identity.CheckOfflineReadinessAsync(TenantCode);

        return new OfflineReadinessDto
        {
            CloudAvailable = readiness.CloudAvailable,
            LocalPlatformReady = readiness.LocalPlatformReady,
            LocalTenantReady = readiness.LocalTenantReady,
            CheckedTenant = readiness.CheckedTenant,
            PlatformUsers = readiness.PlatformUsers,
            PlatformRoles = readiness.PlatformRoles,
            Tenants = readiness.Tenants,
            TenantUsers = readiness.TenantUsers,
            TenantRoles = readiness.TenantRoles,
            TenantCustomers = readiness.TenantCustomers,
            Issues = readiness.Issues
        };
    }
}
