using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>TENANT DB. Offline writes waiting to be pushed to the cloud.</summary>
    public class SyncOutbox
    {
        public long Id { get; set; }
        public Guid SyncId { get; set; }
        public string TenantCode { get; set; } = string.Empty;
        public string Entity { get; set; } = string.Empty;
        public int EntityKey { get; set; }
        public string Operation { get; set; } = string.Empty;   // Insert / Update
        public string PayloadJson { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? PushedAt { get; set; }
        public int RetryCount { get; set; }
        public string LastError { get; set; } = string.Empty;
    }

    /// <summary>TENANT DB. Per-device watermark for cloud -&gt; local pulls.</summary>
    public class SyncState
    {
        public int Id { get; set; }
        public string TenantCode { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        public DateTime LastWatermarkUtc { get; set; }
        public DateTime LastSyncAt { get; set; }
        public string Status { get; set; } = "Idle";
    }
}
