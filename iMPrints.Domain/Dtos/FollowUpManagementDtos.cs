using System;

namespace iMPrints.Domain.Dtos
{
    public class FollowUpDto
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string Subject { get; set; }
        public string Notes { get; set; }
        public DateTime DueDate { get; set; }
        public string Status { get; set; }
        public string RecordedBy { get; set; }
    }
}
