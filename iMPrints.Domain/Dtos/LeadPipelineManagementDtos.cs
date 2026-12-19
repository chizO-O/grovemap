using System;

namespace iMPrints.Domain.Dtos
{
    public class LeadDto
    {
        public int Id { get; set; }
        public int? BranchId { get; set; }
        public string FullName { get; set; }
        public string Contact { get; set; }
        public string ServiceInterest { get; set; }
        public string Source { get; set; }
        public string Stage { get; set; }
        public string Notes { get; set; }
        public DateTime DateAdded { get; set; }
        public string RecordedBy { get; set; }
    }
}
