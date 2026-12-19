using System;

namespace iMPrints.Domain.Entities
{
    public class FollowUp
    {
        public int Id { get; set; }
        // Null for single-site or legacy records whose branch is not yet established.
        public int? BranchId { get; set; }
        public int CustomerId { get; set; }
        public Customer Customer { get; set; }
        public string Subject { get; set; }
        public string Notes { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; }      // Pending / Done
        public string RecordedBy { get; set; }
    }
}
