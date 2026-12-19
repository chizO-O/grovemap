using System;

namespace iMPrints.Domain.Dtos
{
    // ------------------------------------------------- Subscription Management

    public class SubscriptionDto
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string CompanyName { get; set; }
        public string Plan { get; set; }
        public string TenantTier { get; set; }
        public string SubscriptionStatus { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int SeatLimit { get; set; }
        public decimal MonthlyFee { get; set; }
        public bool HasSubscription { get; set; }
        public bool IsCurrentlyActive { get; set; }
        public bool SyncEnabled { get; set; }
        public string DatabaseMode { get; set; }
    }

    public class SubscriptionUpdateDto
    {
        public string TenantTier { get; set; }
        public string SubscriptionStatus { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int SeatLimit { get; set; }
        public decimal MonthlyFee { get; set; }
        public string Plan { get; set; }
    }
}
