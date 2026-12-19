using System.Collections.Generic;
using System.Linq;

namespace iMPrints.Domain.Security
{
    /// <summary>
    /// Subscription-tier feature gate. A module is available only when BOTH the
    /// user's role and the tenant's tier allow it.
    ///
    /// Basic      : Customer, Inquiry, Returns/Feedback, Follow-up, Print Orders
    /// Analytics  : Basic + Reporting/BI, Lead & Pipeline, Promotions & Retentions,
    ///              Product/Inventory, Equipment
    /// Enterprise : Analytics + Branch Management (and the Branch role)
    /// </summary>
    public static class FeatureAccess
    {
        // Tenant administration is available to every plan; the role matrix still applies.
        private static readonly HashSet<string> UntieredModules = new HashSet<string>
        {
            Modules.UserManagement, Modules.TermsPrivacy
        };

        private static readonly HashSet<string> BasicModules = new HashSet<string>
        {
            Modules.CustomerManagement,
            Modules.InquiryManagement,
            Modules.ReturnsFeedbackManagement,
            Modules.FollowUpManagement,
            Modules.PrintOrderManagement
        };

        private static readonly HashSet<string> AnalyticsModules = new HashSet<string>(BasicModules)
        {
            Modules.ReportingAnalytics,
            Modules.LeadPipelineManagement,
            Modules.PromotionsRetentionsManagement,
            Modules.ProductInventoryManagement,
            Modules.EquipmentManagement
        };

        /// <summary>Does the subscription tier include this module?</summary>
        public static bool TierAllows(string tier, string module)
        {
            var normalized = TenantTiers.Normalize(tier);

            // The platform (Super Admin) is not a customer tenant; only the role matrix applies.
            if (normalized == TenantTiers.Platform) return true;
            if (UntieredModules.Contains(module)) return true;

            if (normalized == TenantTiers.Basic)
                return BasicModules.Contains(module);
            if (normalized == TenantTiers.Analytics)
                return AnalyticsModules.Contains(module);
            if (normalized == TenantTiers.Enterprise)
                return true;

            return false;
        }

        /// <summary>Role access AND tier access. The Branch role exists only on Enterprise.</summary>
        public static bool CanAccess(string role, string tier, string module)
        {
            if (!RoleAccess.CanAccess(role, module)) return false;

            var normalized = TenantTiers.Normalize(tier);
            if (normalized != TenantTiers.Platform &&
                role == Roles.Branch &&
                normalized != TenantTiers.Enterprise)
                return false;

            return TierAllows(normalized, module);
        }

        /// <summary>The sidebar list: role-allowed modules filtered by the tenant tier.</summary>
        public static List<string> ModulesFor(string role, string tier)
        {
            return RoleAccess.ModulesFor(role)
                .Where(module => CanAccess(role, tier, module))
                .ToList();
        }

        /// <summary>Human-readable explanation used by the API's 403 responses.</summary>
        public static string DenialReason(string role, string tier, string module)
        {
            if (!RoleAccess.CanAccess(role, module))
                return "Your role does not have permission to access this module.";

            var normalized = TenantTiers.Normalize(tier);
            if (role == Roles.Branch && normalized != TenantTiers.Enterprise)
                return "The Branch role is only available on the Enterprise tier.";

            return $"{module} is not included in the {normalized} subscription tier.";
        }
    }
}
