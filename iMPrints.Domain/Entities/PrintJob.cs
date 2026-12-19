using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>
    /// TENANT DB. One production run for a printed item. This is where the
    /// printing-specific metrics (paper stock, ink, waste, downtime) live.
    /// </summary>
    public class PrintJob
    {
        public int Id { get; set; }
        public Guid SyncId { get; set; }
        public int PrintOrderItemId { get; set; }
        public PrintOrderItem PrintOrderItem { get; set; }
        public int EquipmentId { get; set; }
        public Equipment Equipment { get; set; }

        public string JobNumber { get; set; } = string.Empty;
        public string PaperStock { get; set; } = string.Empty;   // Bond 80gsm / Tarpaulin 13oz
        public string PaperSize { get; set; } = string.Empty;    // A4 / A3 / 4x6 ft
        public int SheetsUsed { get; set; }
        public int Copies { get; set; }
        public decimal InkConsumptionMl { get; set; }
        public decimal WasteSheets { get; set; }
        public int? OperatorUserId { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime? CompletedAt { get; set; }
        public int DowntimeMinutes { get; set; }
        public string Status { get; set; } = "Queued";           // Queued / Printing / Done / Failed / Reprint
        public string RecordedBy { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
        public int Version { get; set; }
    }
}
