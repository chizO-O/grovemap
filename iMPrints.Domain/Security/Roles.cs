namespace iMPrints.Domain.Security
{
    public static class Roles
    {
        public const string SuperAdmin = "SuperAdmin";
        public const string AdminOwner = "AdminOwner";
        public const string Branch = "Branch";       // Company C only
        public const string Manager = "Manager";
        public const string Staff = "Staff";

        /// <summary>Text shown beside a person's name, e.g. John Doe (ADMIN/OWNER).</summary>
        public static string Label(string role)
        {
            switch (role)
            {
                case SuperAdmin: return "SUPER ADMIN";
                case AdminOwner: return "ADMIN/OWNER";
                case Branch: return "BRANCH";
                case Manager: return "MANAGER";
                case Staff: return "STAFF";
                default: return (role ?? "").ToUpperInvariant();
            }
        }
    }
}
