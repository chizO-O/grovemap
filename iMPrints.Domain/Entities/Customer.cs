using System;

namespace iMPrints.Domain.Entities
{
    public class Customer
    {
        public int Id { get; set; }
        public Guid SyncId { get; set; }
        public string CustomerCode { get; set; } = string.Empty;
        // FullName and Address are database-generated display values, not writable identity data.
        public string FullName { get; set; } = string.Empty;
        // Imported unstructured records remain exactly as entered until individually reviewed.
        public string LegacyFullName { get; set; }
        public string LegacyAddress { get; set; }
        public string FirstName { get; set; }
        public string MiddleName { get; set; }
        public string LastName { get; set; }
        public string Suffix { get; set; }
        public string HouseUnit { get; set; }
        public string StreetName { get; set; }
        public string Barangay { get; set; }
        public string City { get; set; }
        public string Province { get; set; }
        public string PostalCode { get; set; }
        public string Country { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string Address { get; set; } = string.Empty;
        public int? BranchId { get; set; }
        public Branch Branch { get; set; }
        public bool IsActive { get; set; } = true;
        public DateTime? LastOrderAt { get; set; }       // drives the inactivity retention trigger
        public decimal LifetimeValue { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        public int Version { get; set; }
    }
}
