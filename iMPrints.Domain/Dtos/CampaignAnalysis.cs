using System.Collections.Generic;

namespace iMPrints.Domain.Dtos
{
    /// <summary>Live comparison, origins and supporting order rows.</summary>
    public class CampaignAnalysis
    {
        public int? BranchId { get; set; }
        public string Narrative { get; set; }
        public List<Dictionary<string, string>> Origins { get; set; } = new List<Dictionary<string, string>>();
        public List<Dictionary<string, string>> Orders { get; set; } = new List<Dictionary<string, string>>();
    }
}