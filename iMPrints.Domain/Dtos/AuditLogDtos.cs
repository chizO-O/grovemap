using System;

namespace iMPrints.Domain.Dtos
{
    public class AuditLogDto
    {
        public int Id { get; set; }
        public DateTime Timestamp { get; set; }
        public string Username { get; set; }
        public string TenantCode { get; set; }
        public string Role { get; set; }
        public string Action { get; set; }
        public string Entity { get; set; }
        public string Details { get; set; }
        public string Reason { get; set; }
        public string BiEvidenceJson { get; set; }
        public string CorrelationId { get; set; }
    }
}
