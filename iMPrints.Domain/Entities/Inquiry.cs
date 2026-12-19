using System;

namespace iMPrints.Domain.Entities
{
    public class Inquiry
    {
        public int Id { get; set; }
        // Null for single-site or legacy records whose branch is not yet established.
        public int? BranchId { get; set; }
        public int CustomerId { get; set; }
        public Customer Customer { get; set; }
        public string ServiceRequested { get; set; }
        public DateTime InquiryDate { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string RecordedBy { get; set; }
        public DateTime CreatedAt { get; set; }
    }
}
