namespace iMPrints.WinForms.Models
{
    /// <summary>View model for the Lead Pipeline Management screen (filter state + selection).</summary>
    public class LeadPipelineManagementModel
    {
        public string SearchText { get; set; } = string.Empty;
        public string StageFilter { get; set; } = "All";
        public int SelectedId { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
    }
}
