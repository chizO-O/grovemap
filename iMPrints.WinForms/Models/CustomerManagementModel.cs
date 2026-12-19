namespace iMPrints.WinForms.Models
{
    /// <summary>View model for the Customer Management screen (filter state + selection).</summary>
    public class CustomerManagementModel
    {
        public string SearchText { get; set; } = string.Empty;
        public int SelectedId { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
    }
}
