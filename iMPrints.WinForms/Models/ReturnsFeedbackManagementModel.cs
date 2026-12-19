namespace iMPrints.WinForms.Models
{
    /// <summary>View model for the Returns Feedback Management screen (filter state + selection).</summary>
    public class ReturnsFeedbackManagementModel
    {
        public string SearchText { get; set; } = string.Empty;
        public string TypeFilter { get; set; } = "All";
        public int SelectedId { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
    }
}
