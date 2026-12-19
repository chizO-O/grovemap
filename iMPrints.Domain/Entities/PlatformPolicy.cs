using System;

namespace iMPrints.Domain.Entities
{
    public class PlatformPolicy
    {
        public int Id { get; set; } // Immutable published revision number
        public string Terms { get; set; }
        public string Privacy { get; set; }
        public DateTime PublishedAtUtc { get; set; }
        public string PublishedBy { get; set; }
    }

    public class TenantPolicyAcknowledgement
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public int PolicyVersionId { get; set; }
        public string AcceptedBy { get; set; }
        public DateTime AcceptedAtUtc { get; set; }
    }
}

namespace iMPrints.Domain.Entities
{
    /// <summary>Last successful cloud policy read; separate from authoritative local revisions.</summary>
    public class PlatformPolicyCache
    {
        public string SourceKey { get; set; }
        public int Version { get; set; }
        public string Terms { get; set; }
        public string Privacy { get; set; }
        public DateTime? PublishedAtUtc { get; set; }
        public string PublishedBy { get; set; }
        public DateTime CachedAtUtc { get; set; }
    }
}
