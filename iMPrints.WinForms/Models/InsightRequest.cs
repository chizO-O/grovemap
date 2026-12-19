using System;

namespace iMPrints.WinForms.Models
{
    /// <summary>Context passed from a clicked KPI tile, graph point or report row to InsightDialog.</summary>
    public class InsightRequest
    {
        public int? BranchId { get; set; }
        public string SnapshotJson { get; set; }
        public string Code { get; set; } = string.Empty;      // KPI code / G1..G6 / R1..R6
        public string Kind { get; set; } = "G";               // K | G | R
        public string Key { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Implication { get; set; } = string.Empty;
        public int? CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string EvidenceJson { get; set; } = "{}";
        public string TriggerKpiCode { get; set; } = string.Empty;
        /// <summary>Numeric value of the clicked chart point (graph clicks); compared with the drilldown's SelectionValue.</summary>
        public decimal? ExpectedValue { get; set; }
        /// <summary>Text shown on the clicked KPI tile or report row; compared with the drilldown's FinalValue.</summary>
        public string ExpectedText { get; set; } = string.Empty;
        public DateTime From { get; set; }
        public DateTime To { get; set; }
    }
}
