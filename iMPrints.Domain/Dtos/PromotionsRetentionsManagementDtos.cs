using System;
using System.Collections.Generic;

namespace iMPrints.Domain.Dtos
{
    /// <summary>
    /// BI-driven retention action. ProblemStatement/SolutionStatement/Reason document
    /// the full rationale; the BI evidence JSON and KPI code are stored with the record
    /// and mirrored to the Audit Log.
    /// </summary>
    public class CampaignDecisionDto { public string Reason { get; set; } }

    public class RetentionActionDto
    {
        public int? BranchId { get; set; }
        public string BasisType { get; set; }
        public string BasisKey { get; set; }
        public string EvidencePointKey { get; set; }
        public DateTime? EvidenceFrom { get; set; }
        public DateTime? EvidenceTo { get; set; }
        public string BasisTitle { get; set; }
        public int? BasisDefinitionVersion { get; set; }
        public string BasisMetricSnapshot { get; set; }
        public string BasisFilterJson { get; set; }
        public string BasisEvidenceRowsJson { get; set; }
        public DateTime? BasisCapturedAtUtc { get; set; }
        public string EvidenceStatus { get; set; }
        public int? CreatedByUserId { get; set; }
        public string CreatedByName { get; set; }
        public string CreatedByRole { get; set; }
        public DateTime? CreatedAtUtc { get; set; }
        public int? ApprovedByUserId { get; set; }
        public string ApprovedByName { get; set; }
        public string ApprovedByRole { get; set; }
        public DateTime? ApprovedAtUtc { get; set; }
        public string ApprovalStatus { get; set; }
        public string ApprovalSyncStatus { get; set; }
        public string ApprovalNotes { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int Id { get; set; }
        public int CustomerId { get; set; }
        public string CustomerName { get; set; }
        public int? PromotionId { get; set; }
        public string PromotionCode { get; set; }
        public string PromotionName { get; set; }

        public string ActionType { get; set; }
        public string Channel { get; set; }
        public string TriggerType { get; set; }
        public string TriggerKpiCode { get; set; }
        public int? BiSnapshotId { get; set; }
        public string BiEvidenceJson { get; set; }

        public string ProblemStatement { get; set; }
        public string SolutionStatement { get; set; }
        public string ExpectedOutcome { get; set; }

        public string Reason { get; set; }
        public string Status { get; set; }
        public string CorrelationId { get; set; }
        public string CreatedBy { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? SentAt { get; set; }
        public string ConversionOutcome { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    /// <summary>Promotion launched from a BI KPI/graph with a documented problem and reason.</summary>
    public class PromotionDto
    {
        public int? BranchId { get; set; }
        public string BasisType { get; set; }
        public string BasisKey { get; set; }
        public string EvidencePointKey { get; set; }
        public DateTime? EvidenceFrom { get; set; }
        public DateTime? EvidenceTo { get; set; }
        public string BasisTitle { get; set; }
        public int? BasisDefinitionVersion { get; set; }
        public string BasisMetricSnapshot { get; set; }
        public string BasisFilterJson { get; set; }
        public string BasisEvidenceRowsJson { get; set; }
        public DateTime? BasisCapturedAtUtc { get; set; }
        public string EvidenceStatus { get; set; }
        public int? CreatedByUserId { get; set; }
        public string CreatedByName { get; set; }
        public string CreatedByRole { get; set; }
        public DateTime? CreatedAtUtc { get; set; }
        public int? ApprovedByUserId { get; set; }
        public string ApprovedByName { get; set; }
        public string ApprovedByRole { get; set; }
        public DateTime? ApprovedAtUtc { get; set; }
        public string ApprovalStatus { get; set; }
        public string ApprovalSyncStatus { get; set; }
        public string ApprovalNotes { get; set; }

        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string DiscountType { get; set; }      // Percent | Fixed
        public decimal Value { get; set; }
        public string TargetSegment { get; set; }
        public DateTime ValidFrom { get; set; }
        public DateTime ValidTo { get; set; }
        public bool IsActive { get; set; }

        public string Problem { get; set; }
        public string Solution { get; set; }
        public string TriggerKpiCode { get; set; }
        public string BiEvidenceJson { get; set; }
        public string ReasonText { get; set; }

        public int UsageCount { get; set; }
        public DateTime UpdatedAt { get; set; }
    }
}
