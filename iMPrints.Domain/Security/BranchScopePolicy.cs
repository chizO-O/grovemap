namespace iMPrints.Domain.Security
{
    /// <summary>Shared rules for tenant identity and branch scope. A null effective branch
    /// denotes a single-site tenant or an Enterprise owner, never an unassigned branch user.</summary>
    public static class BranchScopePolicy
    {
        public static bool RequiresAssignedBranch(string tier, string role) =>
            TenantTiers.Normalize(tier) == TenantTiers.Enterprise &&
            (role == Roles.Branch || role == Roles.Manager || role == Roles.Staff);

        public static bool CanSignIn(string tier, string role, int? assignedBranchId, bool activeBranch)
        {
            tier = TenantTiers.Normalize(tier);
            if (tier == TenantTiers.Platform) return role == Roles.SuperAdmin;
            if (role != Roles.AdminOwner && role != Roles.Manager &&
                role != Roles.Staff && role != Roles.Branch) return false;
            if (role == Roles.Branch && tier != TenantTiers.Enterprise) return false;
            return !RequiresAssignedBranch(tier, role) ||
                (assignedBranchId.HasValue && assignedBranchId.Value > 0 && activeBranch);
        }

        public static int? EffectiveBranch(string tier, string role, int? assignedBranchId) =>
            RequiresAssignedBranch(tier, role) ? assignedBranchId : null;

        public static bool AllowsRequestedBranch(string tier, string role, int? assignedBranchId,
            bool activeBranch, int? requestedBranchId)
        {
            if (!CanSignIn(tier, role, assignedBranchId, activeBranch)) return false;
            if (TenantTiers.Normalize(tier) != TenantTiers.Enterprise)
                return !requestedBranchId.HasValue;
            var effective = EffectiveBranch(tier, role, assignedBranchId);
            return !requestedBranchId.HasValue ||
                (requestedBranchId.Value > 0 && (!effective.HasValue || requestedBranchId == effective));
        }
    }
}
