namespace iMPrints.Domain.Dtos
{
    /// <summary>Customer Management - full record plus the lightweight lookup used by other modules.</summary>
    public class CustomerDto
    {
        public int Id { get; set; }
        public int? BranchId { get; set; }
        // Display values returned by the API. Writes use separate components.
        public string FullName { get; set; }
        public string LegacyFullName { get; set; }
        public string LegacyAddress { get; set; }
        // Explicit update intent: retain the original, server-owned legacy value.
        public bool KeepLegacyName { get; set; }
        public bool KeepLegacyAddress { get; set; }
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
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Address { get; set; }
    }

    public class CustomerLookupDto
    {
        public int Id { get; set; }
        public string FullName { get; set; }
    }
}
