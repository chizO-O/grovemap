using System.Collections.Generic;
using System.Linq;

namespace iMPrints.Domain.Security
{
    /// <summary>
    /// Single source of truth for RBAC. Used by the API (to enforce)
    /// and by the WinForms sidebar (to display).
    /// </summary>
    public static class RoleAccess
    {
        private static readonly Dictionary<string, HashSet<string>> Matrix =
            new Dictionary<string, HashSet<string>>
            {
                { Roles.SuperAdmin, new HashSet<string> {
                    Modules.TermsPrivacy, Modules.SubscriptionManagement, Modules.AuditLog, Modules.UserManagement } },

                { Roles.AdminOwner, new HashSet<string> {
                    Modules.TermsPrivacy, Modules.UserManagement, Modules.BranchManagement, Modules.CustomerManagement,
                    Modules.PromotionsRetentionsManagement, Modules.LeadPipelineManagement,
                    Modules.ReturnsFeedbackManagement, Modules.ReportingAnalytics,
                    Modules.InquiryManagement, Modules.ProductInventoryManagement,
                    Modules.EquipmentManagement, Modules.FollowUpManagement,
                    Modules.PrintOrderManagement } },

                { Roles.Branch, new HashSet<string> {
                    Modules.TermsPrivacy, Modules.CustomerManagement, Modules.PromotionsRetentionsManagement,
                    Modules.LeadPipelineManagement, Modules.ReturnsFeedbackManagement,
                    Modules.ReportingAnalytics, Modules.InquiryManagement,
                    Modules.ProductInventoryManagement, Modules.EquipmentManagement,
                    Modules.FollowUpManagement,
                    Modules.PrintOrderManagement } },

                { Roles.Manager, new HashSet<string> {
                    Modules.TermsPrivacy, Modules.CustomerManagement, Modules.PromotionsRetentionsManagement,
                    Modules.LeadPipelineManagement, Modules.ReturnsFeedbackManagement,
                    Modules.ReportingAnalytics, Modules.InquiryManagement,
                    Modules.ProductInventoryManagement, Modules.EquipmentManagement,
                    Modules.FollowUpManagement,
                    Modules.PrintOrderManagement } },

                { Roles.Staff, new HashSet<string> {
                    Modules.TermsPrivacy, Modules.CustomerManagement, Modules.LeadPipelineManagement,
                    Modules.ReturnsFeedbackManagement, Modules.InquiryManagement,
                    Modules.ProductInventoryManagement, Modules.EquipmentManagement,
                    Modules.FollowUpManagement,
                    Modules.PrintOrderManagement } }
            };

        // Staff can only VIEW these (add/edit/delete are blocked).
        private static readonly HashSet<string> StaffViewOnly = new HashSet<string>
        {
            Modules.ProductInventoryManagement, Modules.EquipmentManagement
        };

        public static List<string> ModulesFor(string role)
        {
            HashSet<string> set;
            if (role == null || !Matrix.TryGetValue(role, out set)) return new List<string>();
            return Modules.All.Where(m => set.Contains(m)).ToList();
        }

        public static bool CanAccess(string role, string module)
        {
            HashSet<string> set;
            return role != null && Matrix.TryGetValue(role, out set) && set.Contains(module);
        }

        public static bool IsReadOnly(string role, string module)
        {
            return role == Roles.Staff && StaffViewOnly.Contains(module);
        }
    }
}
