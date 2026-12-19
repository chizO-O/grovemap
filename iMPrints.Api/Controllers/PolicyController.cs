using iMPrints.Api.Filters;
using iMPrints.Api.Services;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Entities;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

[Route("api/policies")]
[ModuleAccess(Modules.TermsPrivacy)]
public class PolicyController(PlatformDbContext platform, TenantDbProvider tenants, AuditService audit, CloudEndpoints endpoints, ILogger<PolicyController> logger)
    : TenantControllerBase(tenants, audit)
{
    // This is a draft for the school's demonstration, not automatically published legal text.
    private const string DraftTerms = """
    iMPrints CRM — Terms of use (review before publishing)

    SUBSCRIPTION SCOPE
    Basic (Tenant A): customer management, inquiries, purchase orders, order-linked returns/complaints/feedback, follow-ups, and owner employee administration.
    Analytics (Tenant B): Basic services plus reporting/analytics, leads and pipeline, promotions/retentions, inventory, and equipment.
    Enterprise (Tenant C): Analytics services plus branch management, branch-scoped employee assignment, transactions and analytics. One shared tenant database per environment; branch IDs isolate records. The owner may select or administer authorized branches. Managers and staff are restricted to their assigned active branch.
    The subscription and role permission matrix determines exact module access; staff do not acquire owner or manager permissions.

    OBLIGATIONS
    Use assigned accounts only; protect credentials, report unexpected access and promptly deactivate departed employees. Enter accurate transactions and only attach feedback to genuine qualifying orders. Do not access other tenants or branches without authorization. Keep supporting records and evidence; do not fabricate KPI data or offers. Promotions and retention actions require the applicable evidence and independent approval workflow. Respect subscription status and service limits. Use labeled synthetic records only for laboratory demonstrations; do not mix them with real operational data. Report system errors or suspected misuse to the tenant owner and platform administrator.
    """;
    private const string DraftPrivacy = """
    iMPrints CRM — Privacy notice (review before publishing)

    The CRM may process employee account details, customer contact information, orders, payments, inquiries, feedback, leads, campaign evidence and audit activity to operate the service and maintain accountability.
    Access is restricted by tenant, subscription, role and where applicable branch. Do not share credentials, extract another tenant's data, or include unnecessary sensitive personal information. Tenant owners are responsible for collecting data for a legitimate operational purpose and keeping it accurate.
    Local and cloud stores must be secured by the operator. Only authorized personnel should manage backups, exports and synchronization. Report suspected data exposure promptly; investigate and respond through the authorized administrator.
    Retain records only as needed for the stated purpose and applicable organizational obligations. Requests for access, correction or deletion should be directed to the tenant administrator, who must review them against legitimate recordkeeping requirements. Audit and transaction records may need to be retained for accountability.
    These sample terms require institutional review, actual retention periods, contact details and deployment-specific security verification before real customer use.
    """;

    // A configured cloud platform owns the published version sequence and acknowledgements.
    // Do not create divergent policy revisions or receipts in an offline cache.
    private bool AuthoritativeStore => PlatformStoreAuthority.IsAuthoritative(endpoints, platform.Database.GetConnectionString());
    private string StoreMode => PlatformStoreAuthority.Mode(endpoints, platform.Database.GetConnectionString());
    private ObjectResult Unavailable() => StatusCode(503, new { message = "Cloud policy publishing and acknowledgement are paused while offline. You can read the last cached copy. Reconnect or configure a separate local-only lab." });

    // Cache document text only. Tenant acknowledgements remain authoritative; they
    // cannot be carried over from a different store or assumed current offline.
    private async Task CachePublishedAsync(PlatformPolicy? policy)
    {
        if (!PlatformStoreAuthority.UsesCloud(endpoints) || !AuthoritativeStore || policy == null ||
            string.IsNullOrWhiteSpace(endpoints.PlatformLocal)) return;
        try
        {
            var key = PlatformStoreAuthority.PolicyCacheKey(endpoints);
            await using var local = new PlatformDbContext(new DbContextOptionsBuilder<PlatformDbContext>()
                .UseSqlServer(endpoints.PlatformLocal).Options);
            await using var tx = await local.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var cache = await local.PlatformPolicyCaches.FindAsync(key);
            if (cache == null)
            {
                cache = new PlatformPolicyCache { SourceKey = key };
                local.PlatformPolicyCaches.Add(cache);
            }
            if (cache.Version <= policy.Id)
            {
                cache.Version = policy.Id; cache.Terms = policy.Terms; cache.Privacy = policy.Privacy;
                cache.PublishedAtUtc = policy.PublishedAtUtc; cache.PublishedBy = policy.PublishedBy;
                cache.CachedAtUtc = DateTime.UtcNow;
                await local.SaveChangesAsync();
            }
            await tx.CommitAsync();
        }
        catch (Exception ex) { logger.LogWarning(ex, "Could not update the local policy read-only cache."); }
    }

    private async Task<PolicyDto> OfflineCopy()
    {
        PlatformPolicyCache? cached = null;
        try
        {
            var key = PlatformStoreAuthority.PolicyCacheKey(endpoints);
            cached = await platform.PlatformPolicyCaches.AsNoTracking().SingleOrDefaultAsync(p => p.SourceKey == key);
        }
        catch (Exception ex) { logger.LogWarning(ex, "Could not load the offline policy cache."); }
        return cached == null
            ? new PolicyDto { Terms = DraftTerms, Privacy = DraftPrivacy, Version = 0, CanWrite = false,
                StoreMode = StoreMode, Notice = "No published cloud policy has been cached. This is an illustrative draft, not the current published policy. Reconnect to publish or acknowledge." }
            : new PolicyDto { Version = cached.Version, Terms = cached.Terms, Privacy = cached.Privacy,
                PublishedAtUtc = cached.PublishedAtUtc, PublishedBy = cached.PublishedBy, CachedAtUtc = cached.CachedAtUtc,
                CanWrite = false, StoreMode = StoreMode, Notice = "Last cached cloud policy; a newer version may exist. Publishing, receipts and acknowledgement require a connection." };
    }

    [HttpGet]
    public async Task<ActionResult<PolicyDto>> Current()
    {
        PlatformPolicy? latest = null;
        PolicyDto dto;
        if (!AuthoritativeStore) dto = await OfflineCopy();
        else
        {
            latest = await platform.PlatformPolicies.AsNoTracking().OrderByDescending(p => p.Id).FirstOrDefaultAsync();
            dto = latest == null ? new PolicyDto { Version = 0, Terms = DraftTerms, Privacy = DraftPrivacy } : ToDto(latest);
            dto.CanWrite = true; dto.StoreMode = StoreMode;
            await CachePublishedAsync(latest);
        }
        if (TenantCode != "PLATFORM")
        {
            var tenant = await platform.Tenants.AsNoTracking().SingleAsync(t => t.Code == TenantCode);
            dto.Tier = tenant.TenantTier;
            dto.Modules = FeatureAccess.ModulesFor(Role, dto.Tier);
            if (!dto.CanWrite) { /* Never claim a cached receipt is authoritative. */ }
            else if (latest == null) { dto.Terms = "No policy has been published. Contact the platform administrator."; dto.Privacy = ""; }
            else
            {
                var ack = await platform.TenantPolicyAcknowledgements.AsNoTracking().SingleOrDefaultAsync(a => a.TenantId == tenant.Id && a.PolicyVersionId == latest.Id);
                dto.AcknowledgedAtUtc = ack?.AcceptedAtUtc;
                dto.AcknowledgedBy = ack?.AcceptedBy;
            }
        }
        return dto;
    }

    [HttpGet("history")]
    public async Task<ActionResult<List<PolicyDto>>> History()
    {
        if (!AuthoritativeStore) return Unavailable();
        if (Role != Roles.SuperAdmin) return Forbid();
        return (await platform.PlatformPolicies.AsNoTracking().OrderByDescending(p => p.Id).ToListAsync()).Select(ToDto).ToList();
    }

    [HttpGet("{version:int}/acknowledgements")]
    public async Task<ActionResult<List<PolicyAcknowledgementDto>>> Acknowledgements(int version)
    {
        if (!AuthoritativeStore) return Unavailable();
        if (Role != Roles.SuperAdmin) return Forbid();
        if (!await platform.PlatformPolicies.AnyAsync(p => p.Id == version)) return NotFound();
        return await (from t in platform.Tenants.AsNoTracking()
            join a in platform.TenantPolicyAcknowledgements.AsNoTracking().Where(a => a.PolicyVersionId == version) on t.Id equals a.TenantId into receipts
            from receipt in receipts.DefaultIfEmpty()
            orderby t.Code
            select new PolicyAcknowledgementDto { TenantCode = t.Code, Company = t.CompanyName, Version = version,
                AcceptedBy = receipt == null ? "" : receipt.AcceptedBy,
                AcceptedAtUtc = receipt == null ? (DateTime?)null : receipt.AcceptedAtUtc }).ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<PolicyDto>> Publish(PolicyPublishDto dto)
    {
        if (!AuthoritativeStore) return Unavailable();
        if (Role != Roles.SuperAdmin) return Forbid();
        if (string.IsNullOrWhiteSpace(dto.Terms) || string.IsNullOrWhiteSpace(dto.Privacy) || dto.Terms.Length > 50000 || dto.Privacy.Length > 50000)
            return BadRequest(new { message = "Both documents are required, at most 50,000 characters each." });
        var version = new PlatformPolicy { Terms = dto.Terms.Trim(), Privacy = dto.Privacy.Trim(), PublishedBy = Username, PublishedAtUtc = DateTime.UtcNow };
        platform.PlatformPolicies.Add(version);
        await platform.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, "Publish", "Policy", $"Published policy version {version.Id}.");
        await CachePublishedAsync(version);
        var result = ToDto(version); result.CanWrite = true; result.StoreMode = StoreMode;
        return result;
    }

    [HttpPost("{version:int}/acknowledge")]
    public async Task<IActionResult> Acknowledge(int version)
    {
        if (!AuthoritativeStore) return Unavailable();
        if (Role != Roles.AdminOwner || TenantCode == "PLATFORM") return Forbid();
        await using var tx = await platform.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var latest = await platform.PlatformPolicies.OrderByDescending(p => p.Id).FirstOrDefaultAsync();
        if (latest == null || latest.Id != version) return Conflict(new { message = "Policy changed. Reload and review the latest published version." });
        var tenant = await platform.Tenants.SingleAsync(t => t.Code == TenantCode);
        if (!await platform.TenantPolicyAcknowledgements.AnyAsync(a => a.TenantId == tenant.Id && a.PolicyVersionId == version))
        {
            platform.TenantPolicyAcknowledgements.Add(new TenantPolicyAcknowledgement { TenantId = tenant.Id, PolicyVersionId = version,
                AcceptedBy = Username, AcceptedAtUtc = DateTime.UtcNow });
            await platform.SaveChangesAsync();
            await tx.CommitAsync();
            await Audit.LogAsync(Username, TenantCode, "Acknowledge", "Policy", $"Tenant owner acknowledged version {version}.");
        }
        else await tx.CommitAsync();
        return Ok(new { success = true });
    }

    private static PolicyDto ToDto(PlatformPolicy p) => new() { Version = p.Id, Terms = p.Terms, Privacy = p.Privacy,
        PublishedAtUtc = p.PublishedAtUtc, PublishedBy = p.PublishedBy };
}
