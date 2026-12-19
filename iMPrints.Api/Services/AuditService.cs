using iMPrints.Domain.Entities;
using iMPrints.Infrastructure.Data;

namespace iMPrints.Api.Services;

/// <summary>Writes to the Audit Log (stored in the Platform database).</summary>
public class AuditService
{
    private readonly PlatformDbContext _db;
    public AuditService(PlatformDbContext db) => _db = db;

    public Task LogAsync(string username, string tenantCode, string action, string entity, string details)
        => LogAsync(username, tenantCode, string.Empty, action, entity, 0, details, null, null, null);

    public async Task LogAsync(string username, string tenantCode, string role, string action,
        string entity, int entityId, string details, string? reason = null,
        string? biEvidenceJson = null, string? correlationId = null)
    {
        _db.AuditLogs.Add(new AuditLog
        {
            SyncId = Guid.NewGuid(),
            Timestamp = DateTime.UtcNow,
            Username = username ?? string.Empty,
            TenantCode = tenantCode ?? string.Empty,
            Role = role ?? string.Empty,
            Action = action ?? string.Empty,
            Entity = entity ?? string.Empty,
            EntityId = entityId,
            Details = Truncate(details, 4000),
            Reason = Truncate(reason, 4000),
            BiEvidenceJson = Truncate(biEvidenceJson, 4000),
            CorrelationId = correlationId ?? string.Empty
        });
        try { await _db.SaveChangesAsync(); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new AuditWriteException(ex);
        }
    }

    private static string Truncate(string? value, int max) =>
        string.IsNullOrEmpty(value) ? string.Empty : value.Length > max ? value[..max] : value;
}
