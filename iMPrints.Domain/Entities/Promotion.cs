using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>
    /// TENANT DB. A promotion launched from the BI / retentions module. Every promotion
    /// must be traceable to the KPI/graph that justified it (TriggerKpiCode + BiEvidenceJson)
    /// and documents the problem it answers and the solution offered.
    /// </summary>
    public class Promotion
    {
        public int Id { get; set; }

        public int? BranchId { get; set; }
        public string CampaignScopeKey { get; set; }
        public string BasisType { get; set; }
        public string BasisKey { get; set; }
        public string BasisTitle { get; set; }
        public int? BasisDefinitionVersion { get; set; }
        public string BasisMetricSnapshot { get; set; }
        public string BasisFilterJson { get; set; }
        public string BasisEvidenceRowsJson { get; set; }
        public DateTime? BasisCapturedAtUtc { get; set; }
        public string EvidenceStatus { get; set; } = "LegacyUnverified";
        public int? CreatedByUserId { get; set; }
        public string CreatedByName { get; set; }
        public string CreatedByRole { get; set; }
        public DateTime? CreatedAtUtc { get; set; }
        public string ApprovalStatus { get; set; } = "Draft";
        public int? ApprovedByUserId { get; set; }
        public string ApprovedByName { get; set; }
        public string ApprovedByRole { get; set; }
        public DateTime? ApprovedAtUtc { get; set; }
        public string ApprovalNotes { get; set; }
        public string ApprovalSyncStatus { get; set; } = "NotSubmitted";
        public Guid? ApprovalOperationId { get; set; }
        public DateTime? ApprovalServerConfirmedAtUtc { get; set; }

        public Guid SyncId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DiscountType { get; set; } = string.Empty;  // Percent / Fixed
        public decimal Value { get; set; }
        public string TargetSegment { get; set; } = string.Empty; // Inactive90Days / HighValue / AllCustomers
        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }
        public bool IsActive { get; set; } = true;

        /// <summary>BI problem this promotion answers, e.g. "12 customers inactive 90+ days; monthly revenue down".</summary>
        public string Problem { get; set; } = string.Empty;
        /// <summary>Solution offered, e.g. "15% comeback voucher to inactive customers for 30 days".</summary>
        public string Solution { get; set; } = string.Empty;
        /// <summary>KPI code that justified the promotion, e.g. KPI_CUSTOMER_INACTIVITY.</summary>
        public string TriggerKpiCode { get; set; } = string.Empty;
        /// <summary>Raw BI evidence snapshot (JSON) attached when the promotion was created.</summary>
        public string BiEvidenceJson { get; set; } = "{}";
        /// <summary>Documented business reason (min 20 chars), mirrored to the Audit Log.</summary>
        public string ReasonText { get; set; } = string.Empty;

        public DateTime UpdatedAt { get; set; }
    }
}
