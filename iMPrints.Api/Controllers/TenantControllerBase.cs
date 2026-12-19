using iMPrints.Api.Services;
using iMPrints.Api.Filters;
using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

[ApiController]
[Authorize]
public abstract class TenantControllerBase : ControllerBase
{
    private readonly ITenantDbContextFactory? _factory;
    protected readonly AuditService Audit;

    protected TenantControllerBase(TenantDbProvider tenants, AuditService audit,
        ITenantDbContextFactory? factory = null)
    {
        Audit = audit;
        _factory = factory;
    }

    protected string Username => User.FindFirst("username")?.Value ?? "";
    protected string Role => User.FindFirst("role")?.Value ?? User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "";
    protected string TenantCode => User.FindFirst("tenant")?.Value ?? "";
    protected int? BranchId => HttpContext.Items.TryGetValue(TenantSessionFilter.BranchKey, out var scope)
        ? (int?)scope
        : (int.TryParse(User.FindFirst("branch")?.Value, out var id) ? id : null);

    protected bool IsEnterpriseTenant => iMPrints.Domain.Security.TenantTiers.Normalize(
        User.FindFirst("tier")?.Value) == iMPrints.Domain.Security.TenantTiers.Enterprise;

    protected bool UsedFallback => (HttpContext.Items["TenantLease"] as TenantDbLease)?.IsFallback ?? false;
    protected string DatabaseMode => (HttpContext.Items["TenantLease"] as TenantDbLease)?.Mode ?? "Unknown";

    /// <summary>Cloud-first lease, falling back to LocalDB only while the cloud is unreachable.</summary>
    protected async Task<TenantDbLease> GetLeaseAsync()
    {
        if (HttpContext.Items["TenantLease"] is TenantDbLease existing) return existing;

        // A normal tenant MVC request must have passed TenantSessionFilter.
        // Prevent future controller code from accidentally opening an unvalidated lease.
        if (TenantCode != "PLATFORM")
            throw new InvalidOperationException("The tenant session has not been validated.");

        var factory = _factory ?? HttpContext.RequestServices.GetRequiredService<ITenantDbContextFactory>();
        var lease = await factory.CreateAsync(TenantCode, ct: HttpContext.RequestAborted);

        HttpContext.Items["TenantLease"] = lease;
        Response.RegisterForDisposeAsync(lease);
        return lease;
    }

    /// <summary>The database of the tenant the logged-in user belongs to.</summary>
    protected async Task<TenantDbContext> GetDbAsync() => (await GetLeaseAsync()).Db;

    /// <summary>Applies Company C branch scoping to a query.</summary>
    protected IQueryable<T> ScopeToBranch<T>(IQueryable<T> query) where T : class
    {
        var property = typeof(T).GetProperty("BranchId");
        if (property == null || BranchId == null) return query;
        return query.Where(x => EF.Property<int?>(x, "BranchId") == BranchId);
    }
}
