namespace iMPrints.WinForms.Models
{
    /// <summary>View model for the Print Order Management screen (filter state + selection).</summary>
    public class PrintOrderManagementModel
    {
        public string SearchText { get; set; } = string.Empty;
        public string StatusFilter { get; set; } = "All";
        public int SelectedId { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
    }
}
