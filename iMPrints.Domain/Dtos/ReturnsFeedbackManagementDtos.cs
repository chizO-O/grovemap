using System;

namespace iMPrints.Domain.Dtos
{
    public class FeedbackOrderDto
    {
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string OrderNumber { get; set; }
        public DateTime OrderDate { get; set; }
        public string Status { get; set; }
        public string DisplayLabel => $"{OrderNumber} | {OrderDate:MMM dd, yyyy} | {Status}";
    }

    public class ReturnFeedbackDto
    {
        public int Id { get; set; }
        public int? PrintOrderId { get; set; }
        public string OrderNumber { get; set; }
        public int? BranchId { get; set; }
        public string OrderLinkStatus { get; set; }
        // Server-recognized original lab fixture; null for operational/unknown records.
        public string DemoFixtureKind { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public string Type { get; set; }
        public string Subject { get; set; }
        public string Details { get; set; }
        public int Rating { get; set; }
        public string Status { get; set; }
        public DateTime DateRecorded { get; set; }
        public string RecordedBy { get; set; }
    }
}
