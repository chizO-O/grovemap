using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>TENANT DB. Paper, ink and other printing consumables.</summary>
    public class InventoryItem
    {
        public int Id { get; set; }
        public Guid SyncId { get; set; }
        public string ItemCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;   // Paper / Ink / Consumable
        public string Unit { get; set; } = string.Empty;       // sheet, carton, bottle
        public decimal UnitPrice { get; set; }
        public decimal QuantityOnHand { get; set; }
        public decimal ReorderLevel { get; set; }
        public int? BranchId { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int Version { get; set; }
    }
}
