using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using iMPrints.Domain.Entities;
using iMPrints.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace iMPrints.Infrastructure.Services;

/// <summary>
/// Attached only to LOCAL (offline fallback) tenant contexts. Every insert/update of a
/// syncable entity is captured in SyncOutbox so it can be replayed to the cloud later.
/// </summary>
public sealed class SyncOutboxInterceptor : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReferenceHandler = ReferenceHandler.IgnoreCycles,
        MaxDepth = 8
    };

    private sealed record Draft(string Entity, int Key, string Operation, string Payload, Guid SyncId);
    private readonly ConditionalWeakTable<DbContext, List<Draft>> _drafts = new();

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData, InterceptionResult<int> result)
    {
        Capture(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken ct = default)
    {
        Capture(eventData.Context);
        return ValueTask.FromResult(result);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        FlushAsync(eventData.Context, default).GetAwaiter().GetResult();
        return result;
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData, int result, CancellationToken ct = default)
    {
        await FlushAsync(eventData.Context, ct);
        return result;
    }

    private void Capture(DbContext? context)
    {
        if (context is not TenantDbContext tenant || string.IsNullOrWhiteSpace(tenant.TenantCode)) return;

        var drafts = new List<Draft>();
        foreach (var entry in tenant.ChangeTracker.Entries())
        {
            if (entry.State != EntityState.Added && entry.State != EntityState.Modified) continue;
            if (entry.Entity is SyncOutbox || entry.Entity is SyncState) continue;

            var syncProperty = entry.Entity.GetType().GetProperty("SyncId");
            if (syncProperty == null || syncProperty.GetValue(entry.Entity) is not Guid syncId || syncId == Guid.Empty)
                continue;

            var idProperty = entry.Entity.GetType().GetProperty("Id");
            var key = idProperty?.GetValue(entry.Entity) is int id ? id : 0;
            var operation = entry.State == EntityState.Added ? "Insert" : "Update";

            drafts.Add(new Draft(entry.Entity.GetType().Name, key, operation,
                JsonSerializer.Serialize(entry.Entity, entry.Entity.GetType(), Json), syncId));
        }

        _drafts.Remove(context);
        if (drafts.Count > 0) _drafts.Add(context, drafts);
    }

    private async Task FlushAsync(DbContext? context, CancellationToken ct)
    {
        if (context is not TenantDbContext tenant) return;
        if (!_drafts.TryGetValue(context, out var drafts)) return;
        _drafts.Remove(context);

        // One outbox row per entity (SyncId is unique). A later offline update refreshes
        // that row instead of inserting a second one, and marks it pending again.
        foreach (var draft in drafts.GroupBy(d => d.SyncId).Select(g => g.Last()))
        {
            await tenant.Database.ExecuteSqlInterpolatedAsync($@"
IF EXISTS (SELECT 1 FROM SyncOutbox WHERE SyncId = {draft.SyncId})
BEGIN
    UPDATE SyncOutbox
       SET TenantCode = {tenant.TenantCode},
           Entity = {draft.Entity},
           EntityKey = {draft.Key},
           Operation = {draft.Operation},
           PayloadJson = {draft.Payload},
           DeviceId = {tenant.DeviceId},
           CreatedAt = {DateTime.UtcNow},
           PushedAt = {null},
           RetryCount = {0},
           LastError = {string.Empty}
     WHERE SyncId = {draft.SyncId};
END
ELSE
BEGIN
    INSERT INTO SyncOutbox
     (SyncId, TenantCode, Entity, EntityKey, Operation, PayloadJson, DeviceId, CreatedAt, PushedAt, RetryCount, LastError)
    VALUES
     ({draft.SyncId}, {tenant.TenantCode}, {draft.Entity}, {draft.Key}, {draft.Operation},
      {draft.Payload}, {tenant.DeviceId}, {DateTime.UtcNow}, {null}, {0}, {string.Empty});
END", ct);
        }
    }
}
