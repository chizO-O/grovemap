using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>TENANT DB. One computed KPI value - the source of a clickable dashboard card.</summary>
    public class DashboardKpiSnapshot
    {
        public int Id { get; set; }
        public Guid SyncId { get; set; }
        public string KpiCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public decimal Value { get; set; }
        public decimal Target { get; set; }
        public string Period { get; set; } = string.Empty;      // 2026-11
        public int? BranchId { get; set; }
        public string DrilldownJson { get; set; } = string.Empty;
        public DateTime ComputedAt { get; set; }
    }

    /// <summary>TENANT DB. Text shown in the clickable graph modal - data driven, not hard-coded UI.</summary>
    public class DashboardGraphDefinition
    {
        public int Id { get; set; }
        public string GraphCode { get; set; } = string.Empty;   // G1 .. G6
        public string Title { get; set; } = string.Empty;
        public string ChartType { get; set; } = string.Empty;   // Line / Donut / Bar / Funnel / Heatmap
        public string QueryKey { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string BusinessImplication { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }
}
