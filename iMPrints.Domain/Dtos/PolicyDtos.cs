using System;
using System.Collections.Generic;

namespace iMPrints.Domain.Dtos
{
    public class PolicyDto
    {
        public int Version { get; set; }
        public bool CanWrite { get; set; }
        public string StoreMode { get; set; }
        public DateTime? CachedAtUtc { get; set; }
        public string Notice { get; set; }
        public string Terms { get; set; }
        public string Privacy { get; set; }
        public DateTime? PublishedAtUtc { get; set; }
        public string PublishedBy { get; set; }
        public DateTime? AcknowledgedAtUtc { get; set; }
        public string AcknowledgedBy { get; set; }
        public string Tier { get; set; }
        public List<string> Modules { get; set; } = new List<string>();
    }
    public class PolicyPublishDto
    {
        public string Terms { get; set; }
        public string Privacy { get; set; }
    }
    public class PolicyAcknowledgementDto
    {
        public string TenantCode { get; set; }
        public string Company { get; set; }
        public int Version { get; set; }
        public string AcceptedBy { get; set; }
        public DateTime? AcceptedAtUtc { get; set; }
    }
    public class SubscriptionPlanDetailsDto
    {
        public string TenantCode { get; set; }
        public string Company { get; set; }
        public string Plan { get; set; }
        public string Tier { get; set; }
        public string Status { get; set; }
        public DateTime EndDate { get; set; }
        public int SeatLimit { get; set; }
        public Dictionary<string, List<string>> ModulesByRole { get; set; } = new Dictionary<string, List<string>>();
    }
}
