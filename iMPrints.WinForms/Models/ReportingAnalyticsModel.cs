using System;
using System.Collections.Generic;
using iMPrints.Domain.Dtos;

namespace iMPrints.WinForms.Models
{
    /// <summary>View model for ReportingAnalyticsForm (Command Center): filter state + loaded payload.</summary>
    public class ReportingAnalyticsModel
    {
        public DateTime From { get; set; } = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        public DateTime To { get; set; } = DateTime.Today;
        public string Preset { get; set; } = "This Month";
        public string PeriodLabel { get; set; } = string.Empty;
        public bool IsLoading { get; set; }
        public string StatusMessage { get; set; } = string.Empty;

        public DashboardDataDto Data { get; set; } = new DashboardDataDto();
        public List<DashboardKpiDto> Kpis => Data?.Kpis ?? new List<DashboardKpiDto>();
        public List<DashboardGraphDto> Graphs => Data?.Graphs ?? new List<DashboardGraphDto>();
        public List<DashboardReportDto> Reports => Data?.Reports ?? new List<DashboardReportDto>();

        /// <summary>Context kept when opening a point/KPI so the drilldown reuses the active range.</summary>
        public string DrilldownCode { get; set; } = string.Empty;
        public string DrilldownKind { get; set; } = "G";
        public string DrilldownKey { get; set; } = string.Empty;
    }
}
