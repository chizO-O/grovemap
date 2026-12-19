namespace iMPrints.Domain.Dtos
{
    public class InventoryItemDto
    {
        public int Id { get; set; }
        public int? BranchId { get; set; }
        public string ItemCode { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }
        public string Unit { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal QuantityOnHand { get; set; }
        public decimal ReorderLevel { get; set; }
    }
}
