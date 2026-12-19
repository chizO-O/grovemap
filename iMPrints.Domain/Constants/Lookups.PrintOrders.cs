namespace iMPrints.Domain.Constants
{
    public static partial class Lookups
    {
        // Main transaction: Printing Services (Print Orders)
        public static readonly string[] PrintOrderStatuses = { "Pending", "In Production", "Ready", "Completed", "Cancelled" };
        public static readonly string[] PaymentStatuses = { "Unpaid", "Partial", "Paid" };
        public static readonly string[] PaymentMethods = { "Cash", "GCash", "Maya", "Bank Transfer", "Check" };
        public static readonly string[] FulfillmentMethods = { "Pickup", "Delivery" };

        public const string PricingPerPiece = "PerPiece";   // quantity x unit price
        public const string PricingPerSqFt = "PerSqFt";     // width x height x quantity x unit price
    }
}
