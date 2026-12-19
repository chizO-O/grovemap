using System.Collections.Generic;

namespace iMPrints.Domain.Dtos
{
    /// <summary>Authentication / login payloads (shared by AuthController and the login form).</summary>
    public class LoginRequest
    {
        public string Username { get; set; }
        public string Password { get; set; }
    }

    public class LoginResponse
    {
        public int? BranchId { get; set; }
        public string Token { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public string DisplayName { get; set; }   // e.g. John Doe (ADMIN/OWNER)
        public string Company { get; set; }
        public string Tier { get; set; }          // Basic | Analytics | Enterprise | Platform
        public List<string> Modules { get; set; } = new List<string>();
    }
}
