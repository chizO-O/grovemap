namespace iMPrints.Domain.Security
{
    /// <summary>
    /// Subscription tiers. Stored on the Tenant row in the Platform database and
    /// copied into the JWT at login so the UI can show the plan.
    /// </summary>
    public static class TenantTiers
    {
        public const string Platform = "Platform";     // Super Admin - not a customer tenant
        public const string Basic = "Basic";           // Tenant A
        public const string Analytics = "Analytics";   // Tenant B
        public const string Enterprise = "Enterprise"; // Tenant C

        /// <summary>Unknown or blank tiers fail closed to Basic.</summary>
        public static string Normalize(string tier)
        {
            if (string.IsNullOrWhiteSpace(tier)) return Basic;

            switch (tier.Trim().ToLowerInvariant())
            {
                case "analytics": return Analytics;
                case "enterprise": return Enterprise;
                case "platform": return Platform;
                case "basic":
                default: return Basic;
            }
        }

        public static string Label(string tier)
        {
            var normalized = Normalize(tier);
            return normalized == Basic ? "BASIC" : normalized.ToUpperInvariant();
        }
    }
}
