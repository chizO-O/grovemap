namespace iMPrints.WinForms.Models
{
    /// <summary>View model for the Inquiry Management screen (filter state + selection).</summary>
    public class InquiryManagementModel
    {
        public string SearchText { get; set; } = string.Empty;
        public string StatusFilter { get; set; } = "All";
        public int SelectedId { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
    }
}
