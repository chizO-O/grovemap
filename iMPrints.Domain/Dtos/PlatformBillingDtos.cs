using System;
using System.Collections.Generic;
using System.Linq;

namespace iMPrints.Domain.Dtos
{
    public class PlanCatalogDto
    {
        public string StoreMode { get; set; }
        public bool CanWrite { get; set; }
        public DateTime AsOfDate { get; set; }
        public List<PlanTierDto> Plans { get; set; } = new List<PlanTierDto>();
        public List<SubscriptionDto> Tenants { get; set; } = new List<SubscriptionDto>();
    }

    public class PlanTierDto
    {
        public string Tier { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public List<string> IncludedModules { get; set; } = new List<string>();
        public List<SubscriptionDto> Subscribers { get; set; } = new List<SubscriptionDto>();
        public int ActiveCount { get; set; }
        public int UnconfiguredActiveCount { get; set; }
        public decimal ProjectedMonthlyFee { get; set; }
    }

    public class SubscriptionPaymentDto
    {
        public int Id { get; set; }
        public int TenantId { get; set; }
        public string TenantCode { get; set; }
        public string Company { get; set; }
        public string Tier { get; set; }
        public DateTime PaidOn { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; }
        public string Reference { get; set; }
        public string RecordedBy { get; set; }
        public DateTime RecordedAtUtc { get; set; }
        public DateTime? VoidedAtUtc { get; set; }
        public string VoidedBy { get; set; }
        public string VoidReason { get; set; }
        public string Status => VoidedAtUtc.HasValue ? "Voided" : "Collected";
    }

    public class SubscriptionPaymentCreateDto
    {
        public Guid PaymentKey { get; set; }
        public int TenantId { get; set; }
        public DateTime PaidOn { get; set; }
        public decimal Amount { get; set; }
        public string Method { get; set; }
        public string Reference { get; set; }
    }

    public class SubscriptionPaymentVoidDto
    {
        public string Reason { get; set; }
    }

    public class SubscriptionIncomeDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public DateTime AsOfDate { get; set; }
        public DateTime GeneratedAtUtc { get; set; }
        public string StoreMode { get; set; }
        public List<SubscriptionPaymentDto> Payments { get; set; } = new List<SubscriptionPaymentDto>();
        public List<SubscriptionDto> ActiveSubscriptions { get; set; } = new List<SubscriptionDto>();
        public decimal CollectedTotal { get; set; }
        public decimal VoidedTotal { get; set; }
        public int CollectedCount { get; set; }
        public decimal ProjectedMonthlyFee { get; set; }
        public int UnconfiguredActiveCount { get; set; }
    }
}
