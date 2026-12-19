using System.Collections.Generic;
using iMPrints.Domain.Dtos;

namespace iMPrints.WinForms.Models
{
    /// <summary>View model for PromotionsRetentionsManagementForm (two tabs).</summary>
    public class PromotionsRetentionsManagementModel
    {
        public List<RetentionActionDto> RetentionRows { get; set; } = new List<RetentionActionDto>();
        public List<PromotionDto> PromotionRows { get; set; } = new List<PromotionDto>();

        public string RetentionSearch { get; set; } = string.Empty;
        public string RetentionStatusFilter { get; set; } = "All";
        public string PromotionSearch { get; set; } = string.Empty;

        public RetentionActionDto SelectedRetention { get; set; }
        public PromotionDto SelectedPromotion { get; set; }

        /// <summary>BI evidence box pre-filled when the editor opens from a graph click.</summary>
        public string PrefilledEvidenceJson { get; set; } = "{}";
        public string PrefilledTriggerKpiCode { get; set; } = string.Empty;
        public int? PrefilledCustomerId { get; set; }

        public int SentCount { get; set; }
        public int ConvertedCount { get; set; }
        public int PlannedCount { get; set; }
        public int ApprovedCount { get; set; }
    }
}
