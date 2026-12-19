using System.Collections.Generic;

namespace iMPrints.Domain.Dtos
{
    /// <summary>Authorized detail sections for the selected order or lead.</summary>
    public sealed class TransactionDetail
    {
        public string Title { get; set; }
        public string Summary { get; set; }
        public int? CustomerId { get; set; }
        public string Customer { get; set; }
        public Dictionary<string, List<Dictionary<string, string>>> Sections { get; set; } = new Dictionary<string, List<Dictionary<string, string>>>();
    }
}