using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>One table for Returns, Complaints and Feedback (see Lookups.FeedbackTypes).</summary>
    public class ReturnFeedback
    {
        public int Id { get; set; }
        // Null for single-site or legacy records whose branch is not yet established.
        public int? BranchId { get; set; }
        public int? PrintOrderId { get; set; } // Legacy rows remain explicitly unlinked until verified.
        public PrintOrder PrintOrder { get; set; }
        public int CustomerId { get; set; }
        public Customer Customer { get; set; }
        public string Type { get; set; }
        public string Subject { get; set; }
        public string Details { get; set; }
        public int Rating { get; set; }          // 0 = no rating, 1-5 for Feedback
        public string Status { get; set; }
        public DateTime DateRecorded { get; set; }
        public string RecordedBy { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
