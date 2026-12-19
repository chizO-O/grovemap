namespace iMPrints.Domain.Constants
{
    public static partial class Lookups
    {
        public static readonly string[] ServiceTypes =
        {
            "Document Printing", "Tarpaulin", "Customized Stickers", "Invitations", "Other Personalized Printing"
        };

        public static readonly string[] InquiryStatuses = { "Open", "In Progress", "Resolved", "Closed" };

        // CRM "main transactions" from the professor's slide: Inquiry, Complaints, Feedback.
        // Returns belongs to the Returns & Feedback module in the rationale.
        public static readonly string[] FeedbackTypes = { "Return", "Complaint", "Feedback" };

        public static readonly string[] FeedbackStatuses = { "Pending", "In Review", "Resolved", "Closed" };
    }
}
