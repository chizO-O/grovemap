namespace iMPrints.WinForms.Models
{
    /// <summary>View model for the Audit Log screen (filter state + selection).</summary>
    public class AuditLogModel
    {
        public string SearchText { get; set; } = string.Empty;
        public string ActionFilter { get; set; } = "All";
        public string StatusMessage { get; set; } = string.Empty;
    }
}
