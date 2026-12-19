using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>
    /// TENANT DB. A BI-driven retention/loyalty action. The record documents the problem
    /// found by BI, the solution chosen, the reason (min 20 chars) and the BI evidence
    /// snapshot; the justification is mirrored into the PLATFORM DB AuditLog.
    /// </summary>
    public class RetentionAction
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
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        public Guid SyncId { get; set; }
        public int CustomerId { get; set; }
        public Customer Customer { get; set; }
        public int? PromotionId { get; set; }
        public Promotion Promotion { get; set; }

        public string ActionType { get; set; } = string.Empty;   // Promo / Discount / Callback / Loyalty
        public string Channel { get; set; } = string.Empty;      // SMS / Email / Call / InPerson
        public string TriggerType { get; set; } = string.Empty;  // Inactivity / LowVolume / ReturnSpike
        public string TriggerKpiCode { get; set; } = string.Empty;
        public int? BiSnapshotId { get; set; }
        public DashboardKpiSnapshot BiSnapshot { get; set; }
        public string BiEvidenceJson { get; set; } = string.Empty;

        /// <summary>What the BI evidence found (the problem), e.g. "Customer X inactive 112 days, revenue down 18%".</summary>
        public string ProblemStatement { get; set; } = string.Empty;
        /// <summary>What the business does about it, e.g. "Send 15% comeback voucher by SMS".</summary>
        public string SolutionStatement { get; set; } = string.Empty;
        /// <summary>Expected measurable result, e.g. "Win back within 30 days, recover P2,500 monthly spend".</summary>
        public string ExpectedOutcome { get; set; } = string.Empty;

        public string Reason { get; set; } = string.Empty;       // Required, min 20 chars (API enforced)
        public string Status { get; set; } = "Planned";         // Planned / Approved / Sent / Converted / Closed
        public string CorrelationId { get; set; } = string.Empty;
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public DateTime? SentAt { get; set; }
        public string ConversionOutcome { get; set; } = string.Empty;
        public int AuditLogId { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
