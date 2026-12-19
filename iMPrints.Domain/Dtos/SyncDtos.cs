using System;
using System.Collections.Generic;

namespace iMPrints.Domain.Dtos
{
    public class SyncStatusDto
    {
        public string TenantCode { get; set; }
        public string DatabaseMode { get; set; }
        public bool IsOfflineFallback { get; set; }
        public bool CloudConfigured { get; set; }
        public string RouteReason { get; set; }
        public int PendingUploads { get; set; }
        public DateTime? LastSyncAt { get; set; }
    }

    public class SyncResultDto
    {
        public bool Success { get; set; }
        public string Message { get; set; }
        public int Pushed { get; set; }
        public int Pulled { get; set; }
        public int AuditsPushed { get; set; }
        public DateTime CompletedAt { get; set; }
    }

    public class OfflineReadinessDto
    {
        public bool CloudAvailable { get; set; }
        public bool LocalPlatformReady { get; set; }
        public bool LocalTenantReady { get; set; }
        public string CheckedTenant { get; set; }
        public int PlatformUsers { get; set; }
        public int PlatformRoles { get; set; }
        public int Tenants { get; set; }
        public int TenantUsers { get; set; }
        public int TenantRoles { get; set; }
        public int TenantCustomers { get; set; }
        public List<string> Issues { get; set; } = new List<string>();
    }
}
