using System;

namespace iMPrints.Domain.Entities
{
    /// <summary>TENANT DB. Used by Company C (Admin/Owner -&gt; Branch -&gt; Manager -&gt; Staff).</summary>
    public class Branch
    {
        public int Id { get; set; }
        public Guid SyncId { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
        public DateTime UpdatedAt { get; set; }
    }
}
