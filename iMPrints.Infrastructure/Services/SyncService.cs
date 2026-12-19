using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using iMPrints.Domain.Entities;
using iMPrints.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Infrastructure.Services;

public class SyncResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int Pushed { get; set; }
    public int Pulled { get; set; }
    public int AuditsPushed { get; set; }
    public DateTime CompletedAt { get; set; }
}

public interface ISyncService
{
    Task<SyncResult> SyncAsync(string tenantCode, CancellationToken ct = default);
}

/// <summary>
/// Cloud is the master. Offline writes queued in the local SyncOutbox are replayed
/// to the cloud (idempotent by SyncId); then newer cloud rows are pulled to local.
/// </summary>
public class SyncService : ISyncService
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        MaxDepth = 8
    };

    private static readonly string[] PullEntities =
    {
        "Branch", "Customer", "InventoryItem", "Equipment", "MaintenanceRecord",
        "Promotion", "PrintJob", "RetentionAction", "DashboardKpiSnapshot"
    };

    // The existing reflection sync cannot safely serialize orders/items, payment workflow,
    // branch-campaign evidence or production job dependencies. Keep these pending rather than
    // copying foreign numeric IDs or acknowledging incomplete transaction graphs.
    private static readonly HashSet<string> EnterpriseDeferred = new()
    {
        "PrintOrder", "Payment", "Promotion", "RetentionAction", "PrintJob", "DashboardKpiSnapshot"
    };

    private readonly ITenantDatabaseResolver _resolver;
    private readonly CloudEndpoints _endpoints;
    private readonly ICloudConnectionState _state;

    public SyncService(ITenantDatabaseResolver resolver, CloudEndpoints endpoints, ICloudConnectionState state)
    {
        _resolver = resolver;
        _endpoints = endpoints;
        _state = state;
    }

    public async Task<SyncResult> SyncAsync(string tenantCode, CancellationToken ct = default)
    {
        if (!_endpoints.CloudFirst)
            return new SyncResult { Success = false, Message = "Explicit local-only mode: cloud synchronization is disabled." };
        var info = await _resolver.GetDatabaseInfoAsync(tenantCode, ct);
        var deviceId = TenantDbContextFactory.DeviceIdentity.Value;

        if (!info.SyncEnabled)
            return new SyncResult { Success = false, Message = "Sync is disabled for this tenant." };
        if (string.IsNullOrWhiteSpace(info.CloudConnectionString) || string.IsNullOrWhiteSpace(info.LocalConnectionString))
            return new SyncResult { Success = false, Message = "Cloud and local connection strings are both required." };

        var reachable = await SqlConnectivity.CanConnectAsync(info.CloudConnectionString, _endpoints.ProbeTimeoutSeconds, ct);
        // The platform health worker alone manages platform cloud availability.
        if (!reachable)
            return new SyncResult { Success = false, Message = "Cloud is still unreachable. Offline data stays in the local database." };

        await using var local = new TenantDbContext(new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer(info.LocalConnectionString).Options) { TenantCode = tenantCode, DeviceId = deviceId };
        await using var cloud = new TenantDbContext(new DbContextOptionsBuilder<TenantDbContext>()
            .UseSqlServer(info.CloudConnectionString).Options) { TenantCode = tenantCode, DeviceId = deviceId };

        // Do not replay a new customer payload into an older schema when the cloud
        // becomes reachable after an offline startup. Upgrade it before syncing.
        if ((await local.Database.GetPendingMigrationsAsync(ct)).Any() ||
            (await cloud.Database.GetPendingMigrationsAsync(ct)).Any())
            return new SyncResult { Success = false, Message = "Database schema upgrade required before synchronization. Restart the API after backing up both databases, with the cloud reachable. Local queued changes are preserved." };

        var pushed = await PushAsync(local, cloud, tenantCode, ct);
        var pulled = await PullAsync(cloud, local, tenantCode, deviceId, ct);
        // Audit evidence created while offline lives in the local Platform DB, so it needs its own push.
        var auditsPushed = await PushAuditLogsAsync(tenantCode, ct);

        var pending = await local.SyncOutbox.CountAsync(x => x.PushedAt == null, ct);
        return new SyncResult
        {
            Success = pending == 0 && tenantCode != "TENANTC",
            Message = tenantCode == "TENANTC"
                ? $"Supported records only; {pending} queued records remain. Enterprise transaction, campaign and approval replication is not complete."
                : $"Synchronization finished with {pending} queued records remaining. Audit rows uploaded: {auditsPushed}.",
            Pushed = pushed,
            Pulled = pulled,
            AuditsPushed = auditsPushed,
            CompletedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Pushes audit rows written to the local Platform DB while the cloud was unreachable.
    /// Idempotent by AuditLog.SyncId; rows are marked IsSyncedToCloud once present in the cloud.
    /// </summary>
    private async Task<int> PushAuditLogsAsync(string tenantCode, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_endpoints.PlatformCloud) ||
            string.IsNullOrWhiteSpace(_endpoints.PlatformLocal))
            return 0;

        if (!await SqlConnectivity.CanConnectAsync(_endpoints.PlatformCloud,
                _endpoints.ProbeTimeoutSeconds, ct))
            return 0;

        await using var local = new PlatformDbContext(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseSqlServer(_endpoints.PlatformLocal).Options);
        await using var cloud = new PlatformDbContext(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseSqlServer(_endpoints.PlatformCloud).Options);

        var pending = await local.AuditLogs
            .Where(a => !a.IsSyncedToCloud &&
                        (a.TenantCode == tenantCode || a.TenantCode == string.Empty))
            .OrderBy(a => a.Id)
            .Take(500)
            .ToListAsync(ct);

        var pushed = 0;
        foreach (var item in pending)
        {
            var exists = await cloud.AuditLogs.AnyAsync(a => a.SyncId == item.SyncId, ct);
            if (!exists)
            {
                cloud.AuditLogs.Add(new AuditLog
                {
                    SyncId = item.SyncId,
                    Timestamp = item.Timestamp,
                    Username = item.Username,
                    TenantCode = item.TenantCode,
                    Role = item.Role,
                    Action = item.Action,
                    Entity = item.Entity,
                    EntityId = item.EntityId,
                    Details = item.Details,
                    Reason = item.Reason,
                    BiEvidenceJson = item.BiEvidenceJson,
                    CorrelationId = item.CorrelationId,
                    IsSyncedToCloud = true
                });
                await cloud.SaveChangesAsync(ct);
            }

            item.IsSyncedToCloud = true;
            await local.SaveChangesAsync(ct);
            pushed++;
        }

        return pushed;
    }

    private async Task<int> PushAsync(TenantDbContext local, TenantDbContext cloud, string tenantCode, CancellationToken ct)
    {
        var pending = await local.SyncOutbox.AsNoTracking()
            .Where(x => x.PushedAt == null)
            .OrderBy(x => x.Id)
            .Take(500)
            .ToListAsync(ct);

        var pushed = 0;
        foreach (var item in pending)
        {
            if (tenantCode == "TENANTC" && EnterpriseDeferred.Contains(item.Entity))
            {
                await MarkErrorAsync(local, item.Id, "Transactional graph/evidence requires a verified sync handler; not uploaded.", ct);
                continue;
            }
            var type = ResolveType(item.Entity);
            if (type == null)
            {
                await MarkErrorAsync(local, item.Id, "Unknown entity type", ct);
                continue;
            }

            try
            {
                var entity = JsonSerializer.Deserialize(item.PayloadJson, type, Json);
                if (entity == null) throw new InvalidOperationException("Empty payload.");
                if (entity is Customer queuedCustomer)
                {
                    using var payload = JsonDocument.Parse(item.PayloadJson);
                    if (!payload.RootElement.TryGetProperty("firstName", out _))
                    {
                        entity = await FindBySyncIdAsync(local, type, queuedCustomer.SyncId, ct)
                            ?? throw new InvalidOperationException("Legacy queued customer has no current local record; review before replay.");
                    }
                    // Always detach a scalar copy before branch ID remapping.
                    var copy = new Customer();
                    CopyScalars(entity, copy, type);
                    entity = copy;
                }

                if (tenantCode == "TENANTC")
                {
                    var clean = Activator.CreateInstance(type) ?? throw new InvalidOperationException("Cannot allocate scalar copy.");
                    CopyScalars(entity, clean, type);
                    entity = clean;
                }
                await RemapForeignKeysAsync(entity, type, local, cloud, ct);

                var syncId = GetGuid(entity, "SyncId");
                var existing = syncId == Guid.Empty ? null : await FindBySyncIdAsync(cloud, type, syncId, ct);

                if (existing != null)
                {
                    if (entity is Customer incoming && existing is Customer saved &&
                        WouldReplaceStructuredCustomerWithLegacy(incoming, saved))
                        throw new InvalidOperationException("Customer details were normalized in the cloud. Review the older local record before replay.");
                    CopyScalars(entity, existing, type);
                    cloud.Entry(existing).State = EntityState.Modified;
                }
                else
                {
                    type.GetProperty("Id")?.SetValue(entity, 0);
                    cloud.Add(entity);
                }

                await cloud.SaveChangesAsync(ct);
                await MarkAsync(local, item.Id, string.Empty, ct);
                pushed++;
            }
            catch (Exception ex)
            {
                cloud.ChangeTracker.Clear();
                await MarkErrorAsync(local, item.Id, ex.Message, ct);
            }
        }

        return pushed;
    }

    private async Task<int> PullAsync(TenantDbContext cloud, TenantDbContext local, string tenantCode,
        string deviceId, CancellationToken ct)
    {
        var state = await local.SyncStates.FirstOrDefaultAsync(
            s => s.TenantCode == tenantCode && s.DeviceId == deviceId, ct);

        if (state == null)
        {
            state = new SyncState
            {
                TenantCode = tenantCode,
                DeviceId = deviceId,
                LastWatermarkUtc = DateTime.UtcNow.AddDays(-30),
                Status = "Syncing"
            };
            local.SyncStates.Add(state);
            await local.SaveChangesAsync(ct);
        }

        var watermark = state.LastWatermarkUtc;
        var pulled = 0;

        foreach (var name in PullEntities)
        {
            if (tenantCode == "TENANTC" && EnterpriseDeferred.Contains(name)) continue;
            var type = ResolveType(name);
            if (type == null) continue;

            var cloudRows = await LoadAllAsync(cloud, type, ct);
            var localRows = await LoadAllAsync(local, type, ct);

            foreach (var remote in cloudRows)
            {
                if (LastUpdated(remote) <= watermark) continue;

                var syncId = GetGuid(remote, "SyncId");
                var match = syncId == Guid.Empty ? null : localRows.FirstOrDefault(x => GetGuid(x, "SyncId") == syncId);

                if (match == null)
                {
                    var copy = JsonSerializer.Deserialize(JsonSerializer.Serialize(remote, type, Json), type, Json);
                    if (copy == null) continue;
                    await RemapForeignKeysAsync(copy, type, cloud, local, ct);
                    type.GetProperty("Id")?.SetValue(copy, 0);
                    local.Add(copy);
                }
                else
                {
                    var copy = Activator.CreateInstance(type) ?? throw new InvalidOperationException("Cannot allocate scalar copy.");
                    CopyScalars(remote, copy, type);
                    await RemapForeignKeysAsync(copy, type, cloud, local, ct);
                    if (copy is Customer incoming && match is Customer saved &&
                        WouldReplaceStructuredCustomerWithLegacy(incoming, saved))
                        throw new InvalidOperationException("Customer details were normalized locally. Resolve the older cloud record before pulling.");
                    CopyScalars(copy, match, type);
                    local.Entry(match).State = EntityState.Modified;
                }

                pulled++;
            }

            await local.SaveChangesAsync(ct);
        }

        state.LastWatermarkUtc = DateTime.UtcNow;
        state.LastSyncAt = DateTime.UtcNow;
        state.Status = "Idle";
        await local.SaveChangesAsync(ct);
        return pulled;
    }

    // ---------- reflection helpers ---------------------------------------------------------------

    private static Type? ResolveType(string name) =>
        Type.GetType($"iMPrints.Domain.Entities.{name}, iMPrints.Domain", false);

    private static async Task<List<object>> LoadAllAsync(DbContext context, Type type, CancellationToken ct)
    {
        var setMethod = typeof(DbContext).GetMethods()
            .First(m => m.Name == "Set" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0)
            .MakeGenericMethod(type);
        var dbSet = setMethod.Invoke(context, null)!;
        var query = (IQueryable)dbSet;
        var method = typeof(EntityFrameworkQueryableExtensions).GetMethods()
            .First(m => m.Name == "ToListAsync" && m.IsGenericMethodDefinition && m.GetParameters().Length == 2)
            .MakeGenericMethod(type);
        var task = (Task)method.Invoke(null, new object[] { query, ct })!;
        await task.ConfigureAwait(false);
        var result = (IEnumerable)task.GetType().GetProperty("Result")!.GetValue(task)!;
        return result.Cast<object>().ToList();
    }

    private static async Task<object?> FindBySyncIdAsync(DbContext context, Type type, Guid syncId, CancellationToken ct)
    {
        var rows = await LoadAllAsync(context, type, ct);
        return rows.FirstOrDefault(x => GetGuid(x, "SyncId") == syncId);
    }

    private static Guid GetGuid(object entity, string propertyName) =>
        entity.GetType().GetProperty(propertyName)?.GetValue(entity) is Guid g ? g : Guid.Empty;

    private static int GetId(object entity) =>
        entity.GetType().GetProperty("Id")?.GetValue(entity) is int id ? id : 0;

    private static DateTime LastUpdated(object entity)
    {
        foreach (var name in new[] { "UpdatedAt", "CreatedAt", "LastUpdatedAt", "Timestamp", "DateAdded" })
        {
            if (entity.GetType().GetProperty(name)?.GetValue(entity) is DateTime dt) return dt;
        }
        return DateTime.MinValue;
    }

    private static bool WouldReplaceStructuredCustomerWithLegacy(Customer incoming, Customer saved) =>
        (incoming.LegacyFullName != null && saved.LegacyFullName == null) ||
        (!string.IsNullOrWhiteSpace(incoming.LegacyAddress) && saved.LegacyAddress == null &&
            new[] { saved.HouseUnit, saved.StreetName, saved.Barangay, saved.City, saved.Province, saved.PostalCode, saved.Country }.Any(x => !string.IsNullOrWhiteSpace(x)));

    private static void CopyScalars(object source, object target, Type type)
    {
        foreach (var property in type.GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            if (property.Name == "Id" || !property.CanWrite) continue;
            if (type == typeof(Customer) && (property.Name == nameof(Customer.FullName) || property.Name == nameof(Customer.Address))) continue;
            if (!property.PropertyType.IsValueType && property.PropertyType != typeof(string)) continue;
            property.SetValue(target, property.GetValue(source));
        }
    }

    private static async Task RemapForeignKeysAsync(object entity, Type type,
        DbContext source, DbContext target, CancellationToken ct)
    {
        var metadata = source.Model.FindEntityType(type);
        if (metadata == null) throw new InvalidOperationException("Sync entity is not mapped.");
        foreach (var fk in metadata.GetForeignKeys())
        {
            if (fk.Properties.Count != 1) throw new InvalidOperationException("Composite foreign-key synchronization requires an explicit handler.");
            var property = fk.Properties[0].PropertyInfo;
            if (property == null || property.GetValue(entity) == null) continue;
            if (property.GetValue(entity) is not int value || value <= 0)
                throw new InvalidOperationException("Invalid foreign key in synchronization payload.");
            var principalType = fk.PrincipalEntityType.ClrType;
            if (principalType.GetProperty("SyncId") == null)
                throw new InvalidOperationException($"Cannot safely map {type.Name}.{property.Name} without a stable principal identity.");
            var sourcePrincipal = (await LoadAllAsync(source, principalType, ct)).SingleOrDefault(x => GetId(x) == value);
            var principalSyncId = sourcePrincipal == null ? Guid.Empty : GetGuid(sourcePrincipal, "SyncId");
            if (principalSyncId == Guid.Empty) throw new InvalidOperationException($"Missing source identity for {property.Name}.");
            var targetPrincipal = (await LoadAllAsync(target, principalType, ct)).SingleOrDefault(x => GetGuid(x, "SyncId") == principalSyncId);
            if (targetPrincipal == null) throw new InvalidOperationException($"Missing target identity for {property.Name}; synchronize the parent first.");
            property.SetValue(entity, GetId(targetPrincipal));
        }
    }

    private static async Task MarkAsync(TenantDbContext db, long outboxId, string error, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($@"
UPDATE SyncOutbox SET PushedAt = {DateTime.UtcNow}, RetryCount = RetryCount + 1, LastError = {error}
WHERE Id = {outboxId};", ct);
    }

    private static async Task MarkErrorAsync(TenantDbContext db, long outboxId, string error, CancellationToken ct)
    {
        await db.Database.ExecuteSqlInterpolatedAsync($@"
UPDATE SyncOutbox SET RetryCount = RetryCount + 1, LastError = {error}
WHERE Id = {outboxId};", ct);
    }
}
