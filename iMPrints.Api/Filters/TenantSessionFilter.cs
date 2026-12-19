using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Filters;

/// <summary>Validate the current account and branch from the same database lease the
/// controller uses. A stale token may not retain a previous role or branch. This runs
/// for authenticated API actions, including routes without a ModuleAccess attribute.</summary>
public sealed class TenantSessionFilter : IAsyncActionFilter
{
    internal const string LeaseKey = "TenantLease";
    internal const string BranchKey = "ValidatedBranch";
    private readonly PlatformDbContext _platform;
    private readonly ITenantDbContextFactory _factory;
    private readonly ILogger<TenantSessionFilter> _logger;

    public TenantSessionFilter(PlatformDbContext platform, ITenantDbContextFactory factory,
        ILogger<TenantSessionFilter> logger)
    {
        _platform = platform;
        _factory = factory;
        _logger = logger;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var principal = http.User;
        if (context.Controller is iMPrints.Api.Controllers.AuthController ||
            principal.Identity?.IsAuthenticated != true)
        {
            // Login and anonymous endpoints retain their existing behavior.
            await next();
            return;
        }

        var tenantCode = principal.FindFirst("tenant")?.Value;
        var role = principal.FindFirst("role")?.Value;
        if (string.IsNullOrWhiteSpace(tenantCode) || string.IsNullOrWhiteSpace(role) ||
            !int.TryParse(principal.FindFirst("uid")?.Value, out var userId) || userId <= 0)
        {
            context.Result = Denied("Invalid session. Please sign in again.");
            return;
        }

        // Platform identity remains separate; platform users never enter a tenant lease.
        if (tenantCode == "PLATFORM")
        {
            var username = principal.FindFirst("username")?.Value;
            if (role != Roles.SuperAdmin || string.IsNullOrWhiteSpace(username) || !await _platform.Users.AsNoTracking().AnyAsync(u => u.Id == userId && u.IsActive && u.UserName == username) ||
                !await _platform.UserRoles.Where(x => x.UserId == userId).Join(_platform.Roles, x => x.RoleId, r => r.Id, (x, r) => r.Name).AnyAsync(r => r == Roles.SuperAdmin))
            { context.Result = Denied("Invalid platform session."); return; }
            await next();
            return;
        }

        TenantDbLease? lease = null;
        try
        {
            var ct = http.RequestAborted;
            var tenant = await _platform.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.Code == tenantCode, ct);
            if (tenant == null || tenant.SubscriptionStatus != "Active" || tenant.EndDate.Date < DateTime.Today)
            {
                context.Result = Denied("This tenant subscription is not active.");
                return;
            }
            var tier = TenantTiers.Normalize(tenant.TenantTier);
            if (tier == TenantTiers.Platform || tier != TenantTiers.Normalize(principal.FindFirst("tier")?.Value))
            {
                context.Result = Denied("Your subscription has changed. Please sign in again.");
                return;
            }

            lease = await _factory.CreateAsync(tenantCode, ct: ct);
            var db = lease.Db;
            var user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Id == userId, ct);
            if (user == null || !user.IsActive ||
                !string.Equals(user.UserName, principal.FindFirst("username")?.Value, StringComparison.OrdinalIgnoreCase))
            {
                context.Result = Denied("This account is unavailable. Please sign in again.");
                return;
            }
            var roles = await db.UserRoles.Where(x => x.UserId == userId)
                .Join(db.Roles, x => x.RoleId, r => r.Id, (x, r) => r.Name).ToListAsync(ct);
            if (roles.Count != 1 || roles[0] != role)
            {
                context.Result = Denied("Your role has changed. Please sign in again.");
                return;
            }

            var effective = BranchScopePolicy.EffectiveBranch(tier, role, user.BranchId);
            var branchActive = effective.HasValue && await db.Branches.AsNoTracking()
                .AnyAsync(b => b.Id == effective.Value && b.IsActive, ct);
            if (!BranchScopePolicy.CanSignIn(tier, role, user.BranchId, branchActive))
            {
                context.Result = Denied("Your account requires an active branch assignment. Contact the owner.");
                return;
            }
            var rawBranch = principal.FindFirst("branch")?.Value;
            int? signedBranch = int.TryParse(rawBranch, out var id) ? id : null;
            if (signedBranch != effective || (!string.IsNullOrEmpty(rawBranch) && !signedBranch.HasValue))
            {
                context.Result = Denied("Your branch assignment has changed. Please sign in again.");
                return;
            }

            // The owner can select an active workspace without changing their identity/role.
            // Never allow a scoped employee to override the branch assigned at login.
            var values = http.Request.Headers["X-Branch-Id"];
            int? requested = null;
            if (values.Count > 0)
            {
                if (values.Count != 1 || !int.TryParse(values[0], out var selected) || selected <= 0 ||
                    tier != TenantTiers.Enterprise || (effective.HasValue && effective != selected))
                {
                    context.Result = Denied("Invalid branch workspace.");
                    return;
                }
                requested = selected;
                if (!await db.Branches.AsNoTracking().AnyAsync(b => b.Id == selected && b.IsActive, ct))
                {
                    context.Result = Denied("The selected branch is inactive or unavailable.");
                    return;
                }
            }
            // Branch administration and employee assignment are always tenant-wide for the owner.
            bool administration = context.Controller is iMPrints.Api.Controllers.BranchManagementController
                or iMPrints.Api.Controllers.UserManagementController
                or iMPrints.Api.Controllers.SubscriptionManagementController
                or iMPrints.Api.Controllers.PolicyController
                or iMPrints.Api.Controllers.SyncController
                or iMPrints.Api.Controllers.AuditLogController;
            var workspace = administration ? effective : effective ?? requested;
            db.RequestBranchId = workspace;
            http.Items[LeaseKey] = lease;
            http.Items[BranchKey] = workspace;
            http.Response.RegisterForDisposeAsync(lease);
            lease = null; // the response owns disposal
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogWarning(ex, "Could not verify tenant session for {Tenant}", tenantCode);
            context.Result = new ObjectResult(new { message = "Unable to verify your tenant or branch. Please retry." }) { StatusCode = 503 };
            return;
        }
        finally
        {
            if (lease != null) await lease.DisposeAsync();
        }

        await next();
    }

    private static ObjectResult Denied(string message) => new(new { message }) { StatusCode = 403 };
}
