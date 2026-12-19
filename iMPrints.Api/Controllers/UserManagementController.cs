using iMPrints.Api.Filters;
using iMPrints.Api.Services;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Identity;
using iMPrints.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

/// <summary>
/// User Management. Route api/users.
/// Super Admin maintains platform Super Admin accounts; Admin/Owner maintains their own tenant
/// users (Admin/Owner, Manager, Staff, Branch). Every change is audited.
/// </summary>
[ApiController]
[Route("api/users")]
[ModuleAccess(Modules.UserManagement)]
public class UserManagementController : TenantControllerBase
{
    private readonly PlatformDbContext _platform;
    private readonly IPasswordHasher<ApplicationUser> _hasher;

    public UserManagementController(PlatformDbContext platform, TenantDbProvider tenants,
        AuditService audit, ITenantDbContextFactory factory, IPasswordHasher<ApplicationUser> hasher)
        : base(tenants, audit, factory)
    {
        _platform = platform;
        _hasher = hasher;
    }

    private bool IsSuperAdmin => Role == Roles.SuperAdmin;

    [HttpGet]
    public async Task<ActionResult<List<UserManagementDto>>> GetAll()
    {
        if (IsSuperAdmin)
        {
            var rows = await (from u in _platform.Users.AsNoTracking()
                              from ur in _platform.UserRoles.AsNoTracking().Where(x => x.UserId == u.Id).DefaultIfEmpty()
                              from r in _platform.Roles.AsNoTracking().Where(x => x.Id == ur.RoleId).DefaultIfEmpty()
                              select new UserManagementDto
                              {
                                  Id = u.Id,
                                  BranchId = u.BranchId,
                                  Username = u.UserName ?? "",
                                  FullName = u.FullName,
                                  Role = r.Name ?? "",
                                  Email = u.Email ?? "",
                                  JobTitle = u.JobTitle,
                                  IsActive = u.IsActive,
                                  TenantCode = u.TenantCode,
                                  LastLoginAt = u.LastLoginAt
                              }).ToListAsync();
            return rows.OrderBy(r => r.Username).ToList();
        }

        var db = await GetDbAsync();
        var tenantRows = await (from u in db.Users.AsNoTracking()
                                from ur in db.UserRoles.AsNoTracking().Where(x => x.UserId == u.Id).DefaultIfEmpty()
                                from r in db.Roles.AsNoTracking().Where(x => x.Id == ur.RoleId).DefaultIfEmpty()
                                select new UserManagementDto
                                {
                                    Id = u.Id,
                                  BranchId = u.BranchId,
                                    Username = u.UserName ?? "",
                                    FullName = u.FullName,
                                    Role = r.Name ?? "",
                                    Email = u.Email ?? "",
                                    JobTitle = u.JobTitle,
                                    IsActive = u.IsActive,
                                    TenantCode = TenantCode,
                                    LastLoginAt = u.LastLoginAt
                                }).ToListAsync();
        if (IsEnterpriseTenant)
        {
            var branches = await db.Branches.AsNoTracking().ToDictionaryAsync(b => b.Id, b => b.Name);
            foreach (var row in tenantRows)
                row.BranchName = row.BranchId.HasValue && branches.TryGetValue(row.BranchId.Value, out var name)
                    ? name : row.Role == Roles.AdminOwner ? "All branches" : "Unassigned";
        }
        return tenantRows.OrderBy(r => r.Username).ToList();
    }

    [HttpPost]
    public async Task<ActionResult<UserManagementDto>> Create([FromBody] UserCreateDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Username) || string.IsNullOrWhiteSpace(dto.FullName))
            return BadRequest(new { message = "Username and full name are required." });
        if (string.IsNullOrWhiteSpace(dto.Password) || dto.Password.Length < 8)
            return BadRequest(new { message = "Password must be at least 8 characters." });

        var allowed = IsSuperAdmin
            ? new[] { Roles.SuperAdmin }
            : IsEnterpriseTenant ? new[] { Roles.AdminOwner, Roles.Manager, Roles.Staff, Roles.Branch }
                : new[] { Roles.AdminOwner, Roles.Manager, Roles.Staff };
        if (string.IsNullOrWhiteSpace(dto.Role) || !allowed.Contains(dto.Role))
            return BadRequest(new { message = $"Role must be one of: {string.Join(", ", allowed)}." });

        if (IsSuperAdmin)
        {
            if (dto.BranchId.HasValue) return BadRequest(new { message = "Platform users do not belong to tenant branches." });
            var normalized = dto.Username.Trim().ToUpperInvariant();
            if (await _platform.Users.AnyAsync(u => u.NormalizedUserName == normalized))
                return BadRequest(new { message = "Username already exists." });

            var user = new ApplicationUser
            {
                UserName = dto.Username.Trim(),
                NormalizedUserName = normalized,
                FullName = dto.FullName.Trim(),
                Email = dto.Email?.Trim() ?? "",
                TenantCode = "PLATFORM",
                IsActive = true,
                JobTitle = "Super Admin"
            };
            user.PasswordHash = _hasher.HashPassword(user, dto.Password);
            _platform.Users.Add(user);
            await _platform.SaveChangesAsync();

            var role = await _platform.Roles.FirstOrDefaultAsync(r => r.Name == dto.Role);
            if (role == null) return BadRequest(new { message = "Role definition missing in platform database." });
            _platform.UserRoles.Add(new IdentityUserRole<int> { UserId = user.Id, RoleId = role.Id });
            await _platform.SaveChangesAsync();

            await Audit.LogAsync(user.UserName!, "PLATFORM", Roles.SuperAdmin, "CreateUser", "User", user.Id,
                $"Created platform Super Admin user {user.FullName}.", "User created from User Management.", null, "USR-" + user.Id);
            return Ok(ToDto(user, dto.Role, "PLATFORM"));
        }
        else
        {
            var db = await GetDbAsync();
            var normalized = dto.Username.Trim().ToUpperInvariant();
            if (await db.Users.AnyAsync(u => u.NormalizedUserName == normalized))
                return BadRequest(new { message = "Username already exists in this tenant." });

            var tier = User.FindFirst("tier")?.Value ?? TenantTiers.Basic;
            var needsBranch = BranchScopePolicy.RequiresAssignedBranch(tier, dto.Role);
            if (needsBranch != dto.BranchId.HasValue ||
                (dto.BranchId.HasValue && !await db.Branches.AnyAsync(b => b.Id == dto.BranchId && b.IsActive)))
                return BadRequest(new { message = needsBranch ? "Select an active branch for this role." : "This role does not use branch assignment." });
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Name == dto.Role);
            if (role == null) return BadRequest(new { message = "Role definition missing in tenant database." });

            var user = new ApplicationUser
            {
                BranchId = dto.BranchId,
                UserName = dto.Username.Trim(),
                NormalizedUserName = normalized,
                FullName = dto.FullName.Trim(),
                Email = dto.Email?.Trim() ?? "",
                TenantCode = TenantCode,
                IsActive = true,
                JobTitle = dto.Role
            };
            user.PasswordHash = _hasher.HashPassword(user, dto.Password);
            await using (var tx = await db.Database.BeginTransactionAsync())
            {
                db.Users.Add(user);
                await db.SaveChangesAsync();
                db.UserRoles.Add(new IdentityUserRole<int> { UserId = user.Id, RoleId = role.Id });
                await db.SaveChangesAsync();
                await tx.CommitAsync();
            }

            await Audit.LogAsync(Username, TenantCode, Role, "CreateUser", "User", user.Id,
                $"Created tenant user {user.FullName} with role {dto.Role}; branch {user.BranchId?.ToString() ?? "none"}.", "User created from User Management.", null, "USR-" + user.Id);
            return Ok(ToDto(user, dto.Role, TenantCode));
        }
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UserUpdateDto dto)
    {
        if (!string.IsNullOrEmpty(dto.NewPassword) && (string.IsNullOrWhiteSpace(dto.NewPassword) || dto.NewPassword.Length < 8))
            return BadRequest(new { message = "New password must contain at least 8 characters, or be left blank to keep the current password." });
        if (IsSuperAdmin)
        {
            var user = await _platform.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "User not found." });
            if (!dto.IsActive && int.TryParse(User.FindFirst("uid")?.Value, out var self) && self == id) return BadRequest(new { message = "You cannot deactivate your own account." });
            if (!string.IsNullOrWhiteSpace(dto.FullName)) user.FullName = dto.FullName.Trim();
            if (dto.Email != null) user.Email = dto.Email.Trim();
            user.IsActive = dto.IsActive;
            if (!string.IsNullOrWhiteSpace(dto.NewPassword) && dto.NewPassword.Length >= 8)
                user.PasswordHash = _hasher.HashPassword(user, dto.NewPassword);
            await _platform.SaveChangesAsync();
            await Audit.LogAsync(Username, "PLATFORM", Roles.SuperAdmin, "UpdateUser", "User", id,
                $"Updated platform user {user.FullName}; active={user.IsActive}.", "User profile updated.", null, "USR-" + id);
            return Ok(new { success = true });
        }

        var db = await GetDbAsync();
        var tenantUser = await db.Users.FindAsync(id);
        if (tenantUser == null) return NotFound(new { message = "User not found." });
        var memberships = await db.UserRoles.Where(x => x.UserId == id).ToListAsync();
        var currentRole = memberships.Count == 1
            ? await db.Roles.Where(r => r.Id == memberships[0].RoleId).Select(r => r.Name).SingleOrDefaultAsync()
            : null;
        var requestedRole = string.IsNullOrWhiteSpace(dto.Role) ? currentRole : dto.Role;
        var tier = User.FindFirst("tier")?.Value ?? TenantTiers.Basic;
        var needsBranch = BranchScopePolicy.RequiresAssignedBranch(tier, requestedRole ?? "");
        var selectedBranch = needsBranch ? dto.BranchId ?? tenantUser.BranchId : null;
        var activeBranch = selectedBranch.HasValue && await db.Branches.AnyAsync(b => b.Id == selectedBranch && b.IsActive);
        if (!BranchScopePolicy.CanSignIn(tier, requestedRole ?? "", selectedBranch, activeBranch) ||
            (!needsBranch && dto.BranchId.HasValue))
            return BadRequest(new { message = "The role or active branch assignment is not valid for this tenant." });
        var newRole = await db.Roles.FirstOrDefaultAsync(r => r.Name == requestedRole);
        if (newRole == null) return BadRequest(new { message = "Role definition missing." });
        if (int.TryParse(User.FindFirst("uid")?.Value, out var actor) && actor == id &&
            (!dto.IsActive || requestedRole != Roles.AdminOwner))
            return BadRequest(new { message = "You cannot deactivate or demote your own owner account." });

        if (!string.IsNullOrWhiteSpace(dto.FullName)) tenantUser.FullName = dto.FullName.Trim();
        if (dto.Email != null) tenantUser.Email = dto.Email.Trim();
        tenantUser.IsActive = dto.IsActive;
        tenantUser.BranchId = selectedBranch;
        tenantUser.JobTitle = requestedRole!;
        if (!string.IsNullOrWhiteSpace(dto.NewPassword) && dto.NewPassword.Length >= 8)
            tenantUser.PasswordHash = _hasher.HashPassword(tenantUser, dto.NewPassword);

        // EF identity membership keys cannot be modified in place.
        db.UserRoles.RemoveRange(memberships.Where(x => x.RoleId != newRole.Id));
        if (!memberships.Any(x => x.RoleId == newRole.Id))
            db.UserRoles.Add(new IdentityUserRole<int> { UserId = id, RoleId = newRole.Id });
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "UpdateUser", "User", id,
            $"Updated tenant user {tenantUser.FullName}; active={tenantUser.IsActive}; branch={tenantUser.BranchId?.ToString() ?? "none"}.", "User profile updated.", null, "USR-" + id);
        return Ok(new { success = true });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Deactivate(int id)
    {
        if (int.TryParse(User.FindFirst("uid")?.Value, out var self) && self == id) return BadRequest(new { message = "You cannot deactivate your own account." });
        if (IsSuperAdmin)
        {
            var user = await _platform.Users.FindAsync(id);
            if (user == null) return NotFound(new { message = "User not found." });
            user.IsActive = false;
            await _platform.SaveChangesAsync();
            await Audit.LogAsync(Username, "PLATFORM", Roles.SuperAdmin, "DeactivateUser", "User", id,
                $"Deactivated platform user {user.FullName}.", "Account disabled from User Management.", null, "USR-" + id);
            return Ok(new { success = true, mode = "deactivated" });
        }

        var db = await GetDbAsync();
        if (int.TryParse(User.FindFirst("uid")?.Value, out var actor) && actor == id)
            return BadRequest(new { message = "You cannot deactivate your own owner account." });
        var tenantUser = await db.Users.FindAsync(id);
        if (tenantUser == null) return NotFound(new { message = "User not found." });
        tenantUser.IsActive = false;
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "DeactivateUser", "User", id,
            $"Deactivated tenant user {tenantUser.FullName}.", "Account disabled from User Management.", null, "USR-" + id);
        return Ok(new { success = true, mode = "deactivated" });
    }

    [HttpPost("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id)
    {
        if (IsSuperAdmin)
        {
            var user = await _platform.Users.FindAsync(id);
            if (user == null) return NotFound();
            user.IsActive = true;
            await _platform.SaveChangesAsync();
        }
        else
        {
            var db = await GetDbAsync();
            var user = await db.Users.FindAsync(id);
            if (user == null) return NotFound();
            var roles = await db.UserRoles.Where(r => r.UserId == id)
                .Join(db.Roles, r => r.RoleId, r => r.Id, (ur, r) => r.Name).ToListAsync();
            var tier = User.FindFirst("tier")?.Value ?? TenantTiers.Basic;
            var activeBranch = user.BranchId.HasValue && await db.Branches.AnyAsync(b => b.Id == user.BranchId && b.IsActive);
            if (roles.Count != 1 || !BranchScopePolicy.CanSignIn(tier, roles[0] ?? "", user.BranchId, activeBranch))
                return BadRequest(new { message = "Assign the employee to an eligible active branch and role first." });
            user.IsActive = true;
            await db.SaveChangesAsync();
        }
        await Audit.LogAsync(Username, TenantCode, "Activate", "User", $"Activated user #{id}");
        return Ok(new { success = true });
    }

    private static UserManagementDto ToDto(ApplicationUser u, string role, string tenantCode) => new()
    {
        Id = u.Id,
        BranchId = u.BranchId,
        Username = u.UserName ?? "",
        FullName = u.FullName,
        Role = role,
        Email = u.Email ?? "",
        JobTitle = u.JobTitle,
        IsActive = u.IsActive,
        TenantCode = tenantCode,
        LastLoginAt = u.LastLoginAt
    };
}
