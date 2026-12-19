using System.Collections.Generic;
using iMPrints.Domain.Dtos;

namespace iMPrints.WinForms.Services
{
    /// <summary>Who is logged in and what they are allowed to see.</summary>
    public static class Session
    {
        public static int? AssignedBranchId { get; private set; }
        public static int? WorkspaceBranchId { get; set; }
        public static bool WorkspaceAllBranches { get; set; }
        public static string WorkspaceBranchName { get; set; }
        public static string Username { get; private set; }
        public static string FullName { get; private set; }
        public static string Role { get; private set; }
        public static string DisplayName { get; private set; }   // John Doe (ADMIN/OWNER)
        public static string Company { get; private set; }
        public static string Tier { get; private set; }          // Basic | Analytics | Enterprise | Platform
        public static List<string> AllowedModules { get; private set; } = new List<string>();

        public static void Start(LoginResponse response)
        {
            AssignedBranchId = WorkspaceBranchId = response.BranchId;
            WorkspaceAllBranches = false;
            WorkspaceBranchName = response.BranchId.HasValue ? "Branch " + response.BranchId : null;
            Username = response.Username;
            FullName = response.FullName;
            Role = response.Role;
            DisplayName = response.DisplayName;
            Company = response.Company;
            Tier = response.Tier;
            AllowedModules = response.Modules ?? new List<string>();
            ApiClient.SetToken(response.Token);
        }

        /// <summary>Defensive client-side check that mirrors the server's filtered module list.</summary>
        public static bool CanAccess(string module) => AllowedModules.Contains(module);

        public static void End()
        {
            AssignedBranchId = WorkspaceBranchId = null;
            WorkspaceAllBranches = false;
            WorkspaceBranchName = null;
            Username = FullName = Role = DisplayName = Company = Tier = null;
            AllowedModules = new List<string>();
            ApiClient.SetToken(null);
        }
    }
}
