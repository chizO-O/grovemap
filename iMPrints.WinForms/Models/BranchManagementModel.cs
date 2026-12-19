namespace iMPrints.WinForms.Models
{
    /// <summary>View model for the Branch Management screen (filter state + selection).</summary>
    public class BranchManagementModel
    {
        public string SearchText { get; set; } = string.Empty;
        public int SelectedId { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
    }
}
