using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>Platform's recorded collection from a subscribing tenant, not a tenant's print-order revenue.</summary>
    public class SubscriptionPayment
    {
        public int Id { get; set; }
        public Guid PaymentKey { get; set; }
        public int TenantId { get; set; }
        public Tenant Tenant { get; set; }
        public string TenantCode { get; set; }
        public string CompanyAtPayment { get; set; }
        public string TierAtPayment { get; set; }
        public DateTime PaidOn { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; }
        public string Reference { get; set; }
        public string RecordedBy { get; set; }
        public DateTime RecordedAtUtc { get; set; }
        public DateTime? VoidedAtUtc { get; set; }
        public string VoidedBy { get; set; }
        public string VoidReason { get; set; }
    }
}
