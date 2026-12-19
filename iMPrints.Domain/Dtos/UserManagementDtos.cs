using System;

namespace iMPrints.Domain.Dtos
{
    // ------------------------------------------------- User Management

    public class UserManagementDto
    {
        public int? BranchId { get; set; }
        public string BranchName { get; set; }
        public int Id { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public string Email { get; set; }
        public string JobTitle { get; set; }
        public bool IsActive { get; set; }
        public string TenantCode { get; set; }
        public DateTime? LastLoginAt { get; set; }
    }

    public class UserCreateDto
    {
        public int? BranchId { get; set; }
        public string Username { get; set; }
        public string FullName { get; set; }
        public string Password { get; set; }
        public string Role { get; set; }
        public string Email { get; set; }
    }

    public class UserUpdateDto
    {
        public int? BranchId { get; set; }
        public string FullName { get; set; }
        public string Role { get; set; }
        public string Email { get; set; }
        public bool IsActive { get; set; }
        public string NewPassword { get; set; }
    }
}
