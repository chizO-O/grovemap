using System.Collections.Generic;
namespace iMPrints.Domain.Dtos
{
    /// <summary>Chart marks carry stable selection keys, independent of screen position.</summary>
    public class ReportVisual
    {
        public string Code { get; set; }
        public string Title { get; set; }
        public string Basis { get; set; }
        public string Display { get; set; }
        public string Caption { get; set; }
        public string Note { get; set; }
        public decimal? Level { get; set; }
        public List<DashboardPointDto> Points { get; set; } = new List<DashboardPointDto>();
    }
    public class ReportOverview
    {
        public string Scope { get; set; }
        public int? BranchId { get; set; }
        public List<ReportVisual> Additional { get; set; } = new List<ReportVisual>();
        public List<ReportVisual> Cards { get; set; } = new List<ReportVisual>();
    }
}