using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>PLATFORM DB. Super Admin subscription record for a tenant.</summary>
    public class Subscription
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; }
        public string PlanCode { get; set; } = string.Empty;
        public int SeatLimit { get; set; }
        public decimal MonthlyFee { get; set; }
        public string Status { get; set; } = "Active";
        public DateTime BillingDate { get; set; }
    }
}
