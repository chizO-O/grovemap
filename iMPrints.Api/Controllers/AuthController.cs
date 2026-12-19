using iMPrints.Api.Services;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Identity;
using iMPrints.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly PlatformDbContext _platform;
    private readonly ITenantDbContextFactory _tenants;
    private readonly IPasswordHasher<ApplicationUser> _hasher;
    private readonly TokenService _tokens;
    private readonly AuditService _audit;
    private readonly IIdentityReplicationService _identity;

    public AuthController(PlatformDbContext platform, ITenantDbContextFactory tenants,
        IPasswordHasher<ApplicationUser> hasher, TokenService tokens, AuditService audit,
        IIdentityReplicationService identity)
    {
        _platform = platform;
        _tenants = tenants;
        _hasher = hasher;
        _tokens = tokens;
        _audit = audit;
        _identity = identity;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrEmpty(request.Password))
            return BadRequest(new { message = "Username and password are required." });

        var normalized = request.Username.Trim().ToUpperInvariant();

        // 1) Super Admin lives in the Platform database.
        var platformUser = await _platform.Users.FirstOrDefaultAsync(u => u.NormalizedUserName == normalized);
        if (platformUser != null)
        {
            if (!PasswordOk(platformUser, request.Password) || !platformUser.IsActive) return InvalidLogin();
            var role = await RoleOfAsync(_platform, platformUser.Id);
            if (role != Roles.SuperAdmin) return InvalidLogin();
            return await SuccessAsync(platformUser, role, "PLATFORM", "iMPrints Platform",
                TenantTiers.Platform);
        }

        // 2) Everyone else lives in a tenant database.
        var tenants = await _platform.Tenants.AsNoTracking().ToListAsync();
        foreach (var tenant in tenants)
        {
            // A tenant row whose database is not configured (or cannot be opened) must never block
            // everyone else's login, so it is skipped instead of crashing the request.
            TenantDbLease lease;
            try { lease = await _tenants.CreateAsync(tenant.Code); }
            catch (Exception ex)
            {
                Console.WriteLine($"[iMPrints] Login skipped tenant {tenant.Code}: {ex.Message}");
                continue;
            }

            await using (lease)
            {
                var db = lease.Db;
                ApplicationUser? user;
                try { user = await db.Users.FirstOrDefaultAsync(u => u.NormalizedUserName == normalized); }
                catch (Exception ex)
                {
                    Console.WriteLine($"[iMPrints] Login could not read users of tenant {tenant.Code}: {ex.Message}");
                    continue;
                }
                if (user == null) continue;

                if (!PasswordOk(user, request.Password) || !user.IsActive) return InvalidLogin();

                if (tenant.SubscriptionStatus != "Active" || tenant.EndDate.Date < DateTime.Today)
                    return StatusCode(403, new { message = $"{tenant.CompanyName}'s subscription is not active. Please contact the Super Admin." });

                var role = await RoleOfAsync(db, user.Id);
                var tier = TenantTiers.Normalize(tenant.TenantTier);

                var branch = BranchScopePolicy.EffectiveBranch(tier, role, user.BranchId);
                var branchActive = branch.HasValue && await db.Branches.AsNoTracking()
                    .AnyAsync(b => b.Id == branch.Value && b.IsActive);
                if (tier == TenantTiers.Platform || !BranchScopePolicy.CanSignIn(tier, role, user.BranchId, branchActive))
                    return StatusCode(403, new
                    {
                        message = "This role requires an active authorized branch assignment. Contact the owner."
                    });

                return await SuccessAsync(user, role, tenant.Code, tenant.CompanyName, tier);
            }
        }

        return InvalidLogin();
    }

    private bool PasswordOk(ApplicationUser user, string password) =>
        user.PasswordHash != null &&
        _hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;

    private IActionResult InvalidLogin() => Unauthorized(new { message = "Invalid username or password." });

    private static async Task<string> RoleOfAsync(IdentityDbContext<ApplicationUser, IdentityRole<int>, int> db, int userId)
    {
        var roles = await db.UserRoles
            .Where(ur => ur.UserId == userId)
            .Join(db.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
            .ToListAsync();
        return roles.Count == 1 ? roles[0] ?? string.Empty : string.Empty;
    }

    private async Task<IActionResult> SuccessAsync(ApplicationUser user, string role, string tenantCode,
        string company, string tier)
    {
        var normalizedTier = TenantTiers.Normalize(tier);

        var token = _tokens.Create(user.Id, user.UserName!, user.FullName, role, tenantCode,
            normalizedTier, BranchScopePolicy.EffectiveBranch(normalizedTier, role, user.BranchId));
        await _audit.LogAsync(user.UserName!, tenantCode, "Login", "Session",
            $"{user.FullName} logged in as {Roles.Label(role)} on the {normalizedTier} tier");

        // Refresh this scope's LocalDB identity cache while the cloud is reachable, so the
        // same account can log in during a later outage. Never blocks or fails the login.
        try
        {
            if (tenantCode == "PLATFORM")
                await _identity.ReplicatePlatformAsync();
            else
                await _identity.ReplicateTenantAsync(tenantCode);
        }
        catch
        {
            // Identity replication is best-effort; the user is already signed in.
        }

        return Ok(new LoginResponse
        {
            Token = token,
            BranchId = BranchScopePolicy.EffectiveBranch(normalizedTier, role, user.BranchId),
            Username = user.UserName!,
            FullName = user.FullName,
            Role = role,
            DisplayName = $"{user.FullName} ({Roles.Label(role)})",
            Company = company,
            Tier = normalizedTier,
            // The sidebar is the intersection of role access and subscription-tier access.
            Modules = FeatureAccess.ModulesFor(role, normalizedTier)
        });
    }
}
