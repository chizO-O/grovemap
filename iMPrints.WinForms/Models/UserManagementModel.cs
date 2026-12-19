using System.Collections.Generic;
using iMPrints.Domain.Dtos;

namespace iMPrints.WinForms.Models
{
    public class UserManagementModel
    {
        public List<UserManagementDto> Rows { get; set; } = new List<UserManagementDto>();
        public string SearchText { get; set; } = string.Empty;
        public string RoleFilter { get; set; } = "All";
        public UserManagementDto Selected { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
    }
}
