using System;

namespace iMPrints.Domain.Dtos
{
    public class EquipmentDto
    {
        public int Id { get; set; }
        public int? BranchId { get; set; }
        public string EquipmentCode { get; set; }
        public string Name { get; set; }
        public string Type { get; set; }
        public string Model { get; set; }
        public string Status { get; set; }
        public DateTime? NextMaintenanceDue { get; set; }
    }
}
