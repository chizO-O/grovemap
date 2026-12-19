using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>Lives in the PLATFORM database so the Super Admin can see everything. Append-only.</summary>
    public class AuditLog
    {
        public int Id { get; set; }
        public Guid SyncId { get; set; }
        public DateTime Timestamp { get; set; }
        public string Username { get; set; } = string.Empty;
        public string TenantCode { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string Action { get; set; } = string.Empty;
        public string Entity { get; set; } = string.Empty;
        public int EntityId { get; set; }
        public string Details { get; set; } = string.Empty;

        // Mandatory BI justification for retention actions.
        public string Reason { get; set; } = string.Empty;
        public string BiEvidenceJson { get; set; } = string.Empty;
        public string CorrelationId { get; set; } = string.Empty;
        public bool IsSyncedToCloud { get; set; }
    }
}
