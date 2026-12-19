using System;
using System.Collections.Generic;

namespace iMPrints.Domain.Entities
{
    /// <summary>TENANT DB. Printers, copiers, cutters and laminators.</summary>
    public class Equipment
    {
        public int Id { get; set; }
        public Guid SyncId { get; set; }
        public string EquipmentCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;       // Printer / Copier / Cutter / Laminator
        public string Model { get; set; } = string.Empty;
        public int? BranchId { get; set; }
        public string Status { get; set; } = "Operational";    // Operational / Down / Maintenance
        public long MeterBlack { get; set; }
        public long MeterColor { get; set; }
        public DateTime? LastMaintenanceAt { get; set; }
        public DateTime? NextMaintenanceDue { get; set; }
        public DateTime UpdatedAt { get; set; }
        public ICollection<MaintenanceRecord> MaintenanceRecords { get; set; } = new List<MaintenanceRecord>();
    }

    public class MaintenanceRecord
    {
        public int Id { get; set; }
        public Guid SyncId { get; set; }
        public int EquipmentId { get; set; }
        public Equipment Equipment { get; set; }
        public string Type { get; set; } = string.Empty;       // Preventive / Repair / Replacement
        public DateTime StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public int DowntimeMinutes { get; set; }
        public decimal Cost { get; set; }
        public string Technician { get; set; } = string.Empty;
        public string Notes { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
    }
}
