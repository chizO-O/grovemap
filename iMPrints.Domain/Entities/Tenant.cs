using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>Lives in the PLATFORM (Super Admin) database. One row per company/tenant.</summary>
    public class Tenant
    {
        public int Id { get; set; }
        public string CompanyName { get; set; }
        public string Code { get; set; }
        /// <summary>Single connection string kept for backward-compatible seed data.</summary>
        public string ConnectionString { get; set; }

        // Cloud-first routing: cloud is the source of truth, local is the offline fallback.
        public string LocalConnectionStringKey { get; set; } = string.Empty;   // e.g. TenantALocal
        public string CloudConnectionStringKey { get; set; } = string.Empty;   // e.g. TenantACloud
        public string CredentialKey { get; set; } = string.Empty;              // e.g. TenantA
        public string DatabaseMode { get; set; } = "Cloud";                    // Cloud | Local
        public bool SyncEnabled { get; set; } = true;
        public DateTime? LastSyncAt { get; set; }

        public string Plan { get; set; }
        /// <summary>Subscription tier that gates modules: Basic | Analytics | Enterprise.</summary>
        public string TenantTier { get; set; } = "Basic";
        public string SubscriptionStatus { get; set; }   // Active / Expired / Suspended
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }
}
