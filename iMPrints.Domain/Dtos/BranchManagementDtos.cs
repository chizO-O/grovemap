namespace iMPrints.Domain.Dtos
{
    public class LegacyBranchRecordDto
    {
        public int Id { get; set; }
        public string Kind { get; set; }
        public string Name { get; set; }
    }

    public class BranchDto
    {
        public int Id { get; set; }
        public string Code { get; set; }
        public string Name { get; set; }
        public string Address { get; set; }
        public bool IsActive { get; set; }
        public int CustomerCount { get; set; }
        public int EmployeeCount { get; set; }
        public int OrderCount { get; set; }
    }
}
