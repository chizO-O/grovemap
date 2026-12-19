using Microsoft.AspNetCore.Identity;

namespace iMPrints.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<int>
{
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public string TenantCode { get; set; } = string.Empty;
    public int? BranchId { get; set; }
    public string JobTitle { get; set; } = string.Empty;
    public System.DateTime? LastLoginAt { get; set; }
}
