using System.Collections.Generic;

namespace iMPrints.Domain.Security
{
    /// <summary>Module names are copied word-for-word from the use case diagram ovals.</summary>
    public static class Modules
    {
        public const string SubscriptionManagement = "Subscription Management";
        public const string TermsPrivacy = "Terms & Privacy";
        public const string AuditLog = "Audit Log";
        public const string UserManagement = "User Management";
        public const string BranchManagement = "Branch Management";
        public const string CustomerManagement = "Customer Management";
        public const string PromotionsRetentionsManagement = "Promotions & Retentions Management";
        public const string LeadPipelineManagement = "Lead & Pipeline Management";
        public const string ReturnsFeedbackManagement = "Returns & Feedback Management";
        public const string ReportingAnalytics = "Reporting and Analytics";
        public const string InquiryManagement = "Inquiry Management";
        public const string ProductInventoryManagement = "Product and Inventory Management";
        public const string EquipmentManagement = "Equipment Management";
        public const string FollowUpManagement = "Follow-up Management";
        public const string PrintOrderManagement = "Print Order Management";   // main printing transaction

        /// <summary>Sidebar order = top-to-bottom order of the use case diagram.</summary>
        public static readonly IReadOnlyList<string> All = new List<string>
        {
            SubscriptionManagement, TermsPrivacy, AuditLog, UserManagement, BranchManagement,
            PrintOrderManagement, CustomerManagement, PromotionsRetentionsManagement, LeadPipelineManagement,
            ReturnsFeedbackManagement, ReportingAnalytics, InquiryManagement,
            ProductInventoryManagement, EquipmentManagement, FollowUpManagement
        };
    }
}
