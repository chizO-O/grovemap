namespace iMPrints.Domain.Entities
{
    /// <summary>Price list item, e.g. "Tarpaulin" at 15.00 per sq ft.</summary>
    public class PrintService
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Category { get; set; }        // one of Lookups.ServiceTypes
        public string PricingMethod { get; set; }   // Lookups.PricingPerPiece / PricingPerSqFt
        public string UnitLabel { get; set; }       // pc, page, sq ft
        public decimal UnitPrice { get; set; }
        public bool IsActive { get; set; }
    }
}
