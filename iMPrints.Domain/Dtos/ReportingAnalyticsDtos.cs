using System;
using System.Collections.Generic;

namespace iMPrints.Domain.Dtos
{
    // ---------------------------------------------------------------- Reporting & Analytics

    public class DashboardKpiDto
    {
        public int Id { get; set; }
        public string KpiCode { get; set; }
        public string Title { get; set; }
        public decimal Value { get; set; }
        public bool IsAvailable { get; set; } = true;
        public decimal Target { get; set; }
        public string Period { get; set; }
        public string Description { get; set; }
        public string BusinessImplication { get; set; }
        public string DrilldownJson { get; set; }

        // ---- Enhancement pass: delta vs previous equal-length period + sparkline trend ----
        /// <summary>Value for the previous period of equal length.</summary>
        public decimal PreviousValue { get; set; }
        /// <summary>Percentage change vs previous period (signed; null when previous had no baseline).</summary>
        public decimal? DeltaPercent { get; set; }
        /// <summary>"Up" | "Down" | "Flat" relative to the previous period.</summary>
        public string TrendDirection { get; set; } = "Flat";
        /// <summary>True when a higher value is healthy (revenue, volume, uptime, conversion). False for risk KPIs.</summary>
        public bool HigherIsBetter { get; set; } = true;
        /// <summary>True when the tile should render as a semicircular gauge against its target.</summary>
        public bool IsGauge { get; set; }
        /// <summary>Short unit label shown beside the value, e.g. "%", "units", "₱".</summary>
        public string Unit { get; set; } = string.Empty;
        /// <summary>Monthly/weekly bucket values used to draw the tile sparkline.</summary>
        public List<decimal> Sparkline { get; set; } = new List<decimal>();
    }

    public class DashboardPointDto
    {
        public string Label { get; set; }
        public decimal Value { get; set; }
        public string Description { get; set; }
        public string BusinessImplication { get; set; }
        public string DrilldownJson { get; set; }
        public string EvidenceKey { get; set; }
        public int? CustomerId { get; set; }
        public int? SnapshotId { get; set; }
        public string TriggerKpiCode { get; set; }
        public string TriggerType { get; set; }

        // ---- Enhancement pass: bubble size + inactive band + secondary value (e.g. LTV) ----
        public decimal? Size { get; set; }
        public string Band { get; set; }
        public decimal? SecondaryValue { get; set; }
    }

    public class DashboardGraphDto
    {
        public string GraphCode { get; set; }
        public string Title { get; set; }
        public string ChartType { get; set; }
        public string Subtitle { get; set; }
        public string Description { get; set; }
        public string BusinessImplication { get; set; }
        /// <summary>The single KPI this graph is mathematically aligned with.</summary>
        public string KpiCode { get; set; }
        public List<DashboardPointDto> Points { get; set; } = new List<DashboardPointDto>();
    }

    public class DashboardReportDto
    {
        public string ReportCode { get; set; }
        public string Title { get; set; }
        public string Summary { get; set; }
        public string Value { get; set; }
        public string BusinessImplication { get; set; }
        public string DrilldownJson { get; set; }
        public DateTime GeneratedAt { get; set; }
    }

    /// <summary>The active (and previous) date range shown on the Command Center.</summary>
    public class DashboardRangeDto
    {
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public DateTime PreviousFrom { get; set; }
        public DateTime PreviousTo { get; set; }
        public string Label { get; set; } = string.Empty;
    }

    public class DashboardDataDto
    {
        public string TenantCode { get; set; }
        public int? BranchId { get; set; }
        public string Scope { get; set; }
        public string DatabaseMode { get; set; }
        public bool IsOfflineFallback { get; set; }
        public string Period { get; set; }
        public DashboardRangeDto Range { get; set; } = new DashboardRangeDto();
        public List<DashboardKpiDto> Kpis { get; set; } = new List<DashboardKpiDto>();
        public List<DashboardGraphDto> Graphs { get; set; } = new List<DashboardGraphDto>();
        public List<DashboardReportDto> Reports { get; set; } = new List<DashboardReportDto>();
    }

    // ------------------------------------------------------- typed drilldown (Requirement C)

    public class DrilldownColumnDto
    {
        public string Name { get; set; }
        public string Header { get; set; }
    }

    public class DrilldownRowDto
    {
        public Dictionary<string, string> Cells { get; set; } = new Dictionary<string, string>();
    }

    public class DrilldownTotalDto
    {
        public string Label { get; set; }
        public string Value { get; set; }
    }

    public class DrilldownPointDto
    {
        public string Label { get; set; }
        public double Value { get; set; }
        public double Size { get; set; }
        public string Color { get; set; }
    }

    /// <summary>
    /// Typed result of GET api/dashboard/drilldown: the rows behind one KPI, graph point
    /// or report, with totals, the formula used, source tables and row count. The final
    /// number reconciles exactly with the chart/KPI value that opened it.
    /// </summary>
    public class DashboardDrilldownDto
    {
        public ReportVisual Visual {get;set;}
        public bool CanPropose {get;set;}
        public bool Balanced {get;set;}
        public string GroupTotal {get;set;}
        public string Code { get; set; }
        public string Title { get; set; }
        /// <summary>"KPI" | "G" | "R" - where the drilldown was opened from.</summary>
        public string Kind { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }
        public string RangeLabel { get; set; }

        public string AnalysisText { get; set; }
        public string ImplicationText { get; set; }
        public string RecommendedAction { get; set; }

        public string FormulaText { get; set; }
        public List<string> SourceTables { get; set; } = new List<string>();
        public int RowCount { get; set; }
        public int BasisDefinitionVersion { get; set; }
        public int? BranchId { get; set; }

        /// <summary>The number shown on the chart/KPI, formatted exactly as on the tile/card.</summary>
        public string FinalValue { get; set; }
        public string ReconcilesWith { get; set; }

        /// <summary>When a single chart point was clicked: its label and the exact value the drilldown computed for it.</summary>
        public string SelectionLabel { get; set; }
        public decimal? SelectionValue { get; set; }

        public List<DrilldownColumnDto> Columns { get; set; } = new List<DrilldownColumnDto>();
        public List<DrilldownRowDto> Rows { get; set; } = new List<DrilldownRowDto>();
        public List<DrilldownTotalDto> Totals { get; set; } = new List<DrilldownTotalDto>();

        /// <summary>A supporting breakdown chart (different from the main one).</summary>
        public string SupportChartType { get; set; }
        public List<DrilldownPointDto> SupportPoints { get; set; } = new List<DrilldownPointDto>();
    }
}
