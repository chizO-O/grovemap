using System;

namespace iMPrints.Domain.Dtos
{
    public class InquiryDto
    {
        public int Id { get; set; }
        public int? BranchId { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string ServiceRequested { get; set; }
        public DateTime InquiryDate { get; set; }
        public string Description { get; set; }
        public string Status { get; set; }
        public string RecordedBy { get; set; }
    }
}
