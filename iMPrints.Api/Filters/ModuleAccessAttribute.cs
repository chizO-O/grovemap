using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Filters;

/// <summary>
/// RBAC + subscription-tier enforcement:
///   [ModuleAccess(Modules.InquiryManagement)]
/// A module is allowed only when the user's role AND the tenant's tier include it.
/// The tenant tier is read live from the Platform database (falling back to the JWT
/// claim while the platform database is offline).
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class ModuleAccessAttribute : Attribute, IAuthorizationFilter
{
    private readonly string _module;

    public ModuleAccessAttribute(string module)
    {
        _module = module;
    }

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var user = context.HttpContext.User;

        // 1. Verify authentication.
        if (user.Identity?.IsAuthenticated != true)
        {
            context.Result = new UnauthorizedObjectResult(
                new { message = "Please log in." });
            return;
        }

        // 2. Retrieve the user's role and tenant from the JWT.
        var role = user.FindFirst("role")?.Value
            ?? user.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        var tenantCode = user.FindFirst("tenant")?.Value ?? string.Empty;
        var claimTier = user.FindFirst("tier")?.Value;

        // 3. Resolve the subscription tier (platform modules are not tier-gated).
        var tier = tenantCode == "PLATFORM"
            ? TenantTiers.Platform
            : ResolveTenantTier(context, tenantCode, claimTier);

        // 4. Verify role access AND tier access.
        if (!FeatureAccess.CanAccess(role, tier, _module))
        {
            context.Result = new ObjectResult(new
            {
                message = FeatureAccess.DenialReason(role, tier, _module),
                tier
            })
            {
                StatusCode = 403
            };
        }
    }

    private static string ResolveTenantTier(AuthorizationFilterContext context, string tenantCode,
        string? claimTier)
    {
        if (!string.IsNullOrWhiteSpace(tenantCode))
        {
            try
            {
                var platform = context.HttpContext.RequestServices
                    .GetService(typeof(PlatformDbContext)) as PlatformDbContext;

                if (platform != null)
                {
                    var storedTier = platform.Tenants.AsNoTracking()
                        .Where(t => t.Code == tenantCode)
                        .Select(t => t.TenantTier)
                        .FirstOrDefault();

                    if (!string.IsNullOrWhiteSpace(storedTier))
                        return TenantTiers.Normalize(storedTier);
                }
            }
            catch
            {
                // The platform database may be briefly unreachable; the signed claim is the fallback.
            }
        }

        return TenantTiers.Normalize(claimTier);
    }
}
