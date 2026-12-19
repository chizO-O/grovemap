namespace iMPrints.Domain.Constants
{
    public static partial class Lookups
    {
        // Stages come from the rationale: New, Contacted, Interested, Converted, Lost
        public static readonly string[] LeadStages = { "New", "Contacted", "Interested", "Qualified", "Quoted", "Converted", "Lost" };
        public static readonly string[] LeadSources = { "Walk-in", "Phone Call", "Social Media", "Referral" };
        public static readonly string[] FollowUpStatuses = { "Pending", "Done" };
    }
}
