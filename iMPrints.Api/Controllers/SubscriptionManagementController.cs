using iMPrints.Api.Filters;
using iMPrints.Api.Services;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Entities;
using iMPrints.Domain.Validation;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

/// <summary>
/// Subscription Management (Super Admin). Route api/subscriptions.
/// Edits the Platform Tenant row plus its Subscription row: tier, status, dates, seats, fee.
/// </summary>
[ApiController]
[Route("api/subscriptions")]
[ModuleAccess(Modules.SubscriptionManagement)]
public class SubscriptionManagementController : TenantControllerBase
{
    private readonly PlatformDbContext _platform;
    private readonly CloudEndpoints _endpoints;
    private bool Authoritative => PlatformStoreAuthority.IsAuthoritative(_endpoints, _platform.Database.GetConnectionString());
    private string StoreMode => PlatformStoreAuthority.Mode(_endpoints, _platform.Database.GetConnectionString());
    private bool IsPlatformAdmin => Role == Roles.SuperAdmin && TenantCode == "PLATFORM";
    private ObjectResult Offline() => StatusCode(503, new { message = "The cloud platform billing store is offline. Reconnect or use a separate local-only deployment; no payments or plan changes can be written to the offline copy." });

    public SubscriptionManagementController(PlatformDbContext platform, TenantDbProvider tenants,
        AuditService audit, ITenantDbContextFactory factory, CloudEndpoints endpoints) : base(tenants, audit, factory)
    {
        _platform = platform; _endpoints = endpoints;
    }

    // One row per tenant. Older databases may contain duplicate historical subscription
    // rows; use the most recently created row consistently for this current fee view.
    private async Task<List<SubscriptionDto>> LoadRows()
    {
        var tenants = await _platform.Tenants.AsNoTracking().OrderBy(t => t.Code).ToListAsync();
        var subs = (await _platform.Subscriptions.AsNoTracking().ToListAsync())
            .GroupBy(s => s.TenantId).ToDictionary(g => g.Key, g => g.OrderByDescending(s => s.Id).First());
        var today = DateTime.Today;
        return tenants.Select(t =>
        {
            subs.TryGetValue(t.Id, out var sub);
            var row = new SubscriptionDto
            {
                Id = t.Id, Code = t.Code, CompanyName = t.CompanyName,
                Plan = sub?.PlanCode ?? t.Plan, TenantTier = TenantTiers.Normalize(t.TenantTier),
                SubscriptionStatus = t.SubscriptionStatus, StartDate = t.StartDate, EndDate = t.EndDate,
                SeatLimit = sub?.SeatLimit ?? 0, MonthlyFee = sub?.MonthlyFee ?? 0m,
                HasSubscription = sub != null, SyncEnabled = t.SyncEnabled, DatabaseMode = t.DatabaseMode
            };
            row.IsCurrentlyActive = PlatformBilling.IsActive(row, today) && (sub == null || sub.Status == "Active");
            return row;
        }).ToList();
    }

    [HttpGet]
    public async Task<ActionResult<List<SubscriptionDto>>> GetAll()
    {
        if (!IsPlatformAdmin) return Forbid();
        return await LoadRows();
    }

    [HttpGet("catalog")]
    public async Task<ActionResult<PlanCatalogDto>> Catalog()
    {
        if (!IsPlatformAdmin) return Forbid();
        var rows = await LoadRows();
        return new PlanCatalogDto { StoreMode = StoreMode, CanWrite = Authoritative, AsOfDate = DateTime.Today,
            Tenants = rows, Plans = PlatformBilling.Plans(rows) };
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SubscriptionDto>> Get(int id)
    {
        if (!IsPlatformAdmin) return Forbid();
        var row = (await LoadRows()).FirstOrDefault(t => t.Id == id);
        if (row == null) return NotFound(new { message = "Subscription not found." });
        return row;
    }

    [HttpGet("{id:int}/features")]
    public async Task<ActionResult<SubscriptionPlanDetailsDto>> Features(int id)
    {
        if (!IsPlatformAdmin) return Forbid();
        var t = await _platform.Tenants.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (t == null) return NotFound();
        var sub = await _platform.Subscriptions.AsNoTracking().Where(x => x.TenantId == id).OrderByDescending(x => x.Id).FirstOrDefaultAsync();
        var tier = TenantTiers.Normalize(t.TenantTier);
        var roles = tier == TenantTiers.Enterprise ? new[] { Roles.AdminOwner, Roles.Manager, Roles.Staff, Roles.Branch } : new[] { Roles.AdminOwner, Roles.Manager, Roles.Staff };
        return new SubscriptionPlanDetailsDto { TenantCode = t.Code, Company = t.CompanyName, Plan = sub?.PlanCode ?? t.Plan,
            Tier = tier, Status = t.SubscriptionStatus, EndDate = t.EndDate, SeatLimit = sub?.SeatLimit ?? 0,
            ModulesByRole = roles.ToDictionary(role => role, role => FeatureAccess.ModulesFor(role, tier)) };
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] SubscriptionUpdateDto dto)
    {
        if (!IsPlatformAdmin) return Forbid();
        if (!Authoritative) return Offline();
        if (dto == null || dto.SeatLimit < 0 || !CrmInputValidation.ValidAmount(dto.MonthlyFee))
            return BadRequest(new { message = "Enter a nonnegative seat limit and a valid monthly fee (up to two decimals)." });
        await using var tx = await _platform.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var t = await _platform.Tenants.FindAsync(id);
        if (t == null) return NotFound(new { message = "Subscription not found." });

        if (!string.IsNullOrWhiteSpace(dto.TenantTier))
        {
            var tier = TenantTiers.Normalize(dto.TenantTier);
            if (tier != TenantTiers.Basic && tier != TenantTiers.Analytics && tier != TenantTiers.Enterprise)
                return BadRequest(new { message = "Tier must be Basic, Analytics or Enterprise." });
            // The three demonstration tenants have distinct fixed capability profiles.
            var required = t.Code switch { "TENANTA" => TenantTiers.Basic, "TENANTB" => TenantTiers.Analytics, "TENANTC" => TenantTiers.Enterprise, _ => tier };
            if (tier != required) return BadRequest(new { message = "This demonstration tenant must retain its assigned capability tier." });
            t.TenantTier = tier;
        }
        if (!string.IsNullOrWhiteSpace(dto.SubscriptionStatus))
        {
            var status = dto.SubscriptionStatus.Trim();
            if (status != "Active" && status != "Suspended" && status != "Expired" && status != "Trial")
                return BadRequest(new { message = "Status must be Active, Suspended, Expired or Trial." });
            t.SubscriptionStatus = status;
        }
        if (dto.StartDate.HasValue) t.StartDate = dto.StartDate.Value.Date;
        if (dto.EndDate.HasValue) t.EndDate = dto.EndDate.Value.Date;
        if (t.EndDate < t.StartDate) return BadRequest(new { message = "End date cannot be before start date." });

        var sub = await _platform.Subscriptions.Where(s => s.TenantId == t.Id).OrderByDescending(s => s.Id).FirstOrDefaultAsync();
        if (sub == null)
        {
            sub = new Domain.Entities.Subscription { TenantId = t.Id, BillingDate = DateTime.UtcNow };
            _platform.Subscriptions.Add(sub);
        }
        sub.PlanCode = t.Plan = t.TenantTier;
        sub.SeatLimit = dto.SeatLimit;
        sub.MonthlyFee = dto.MonthlyFee;
        sub.Status = t.SubscriptionStatus;

        await _platform.SaveChangesAsync();
        await tx.CommitAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "UpdateSubscription", "Tenant", t.Id,
            $"Subscription for {t.CompanyName} ({t.Code}): {t.SubscriptionStatus} / {t.TenantTier}, seats {sub.SeatLimit}, fee {sub.MonthlyFee:N2}.",
            "Super Admin updated the subscription plan, tier and limits.", null, "SUB-" + t.Code);
        return Ok(new { success = true });
    }

    [HttpPost("{id:int}/activate")]
    public async Task<IActionResult> Activate(int id)
    {
        if (!IsPlatformAdmin) return Forbid();
        if (!Authoritative) return Offline();
        var t = await _platform.Tenants.FindAsync(id);
        if (t == null) return NotFound(new { message = "Subscription not found." });
        t.SubscriptionStatus = "Active";
        if (t.EndDate < DateTime.Today) t.EndDate = DateTime.Today.AddYears(1);
        var sub = await _platform.Subscriptions.Where(s => s.TenantId == t.Id).OrderByDescending(s => s.Id).FirstOrDefaultAsync();
        if (sub != null) sub.Status = "Active";
        await _platform.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "ActivateSubscription", "Tenant", t.Id,
            $"Activated subscription for {t.CompanyName} until {t.EndDate:yyyy-MM-dd}.",
            "Subscription renewed and activated by Super Admin.", null, "SUB-" + t.Code);
        return Ok(new { success = true });
    }
    [HttpGet("income")]
    public async Task<ActionResult<SubscriptionIncomeDto>> Income([FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        if (!IsPlatformAdmin) return Forbid();
        if (!Authoritative) return Offline();
        var today = DateTime.Today;
        DateTime first = (from ?? new DateTime(today.Year, today.Month, 1)).Date;
        DateTime last = (to ?? today).Date;
        if (!CrmInputValidation.ValidDate(first) || !CrmInputValidation.ValidDate(last) || first > last || last > today)
            return BadRequest(new { message = "Choose an inclusive reporting period ending on or before today." });
        var payments = await _platform.SubscriptionPayments.AsNoTracking().Where(p => p.PaidOn >= first && p.PaidOn < last.AddDays(1))
            .OrderByDescending(p => p.PaidOn).ThenByDescending(p => p.Id).ToListAsync();
        var report = new SubscriptionIncomeDto { From = first, To = last, AsOfDate = today,
            GeneratedAtUtc = DateTime.UtcNow, StoreMode = StoreMode, Payments = payments.Select(PaymentDto).ToList(),
            ActiveSubscriptions = (await LoadRows()).Where(t => t.IsCurrentlyActive).ToList() };
        PlatformBilling.Calculate(report);
        return report;
    }

    [HttpPost("payments")]
    public async Task<ActionResult<SubscriptionPaymentDto>> RecordPayment(SubscriptionPaymentCreateDto dto)
    {
        if (!IsPlatformAdmin) return Forbid();
        if (!Authoritative) return Offline();
        var error = PlatformBilling.ValidatePayment(dto, DateTime.Today);
        if (error != null) return BadRequest(new { message = error });
        await using var tx = await _platform.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        string reference = dto.Reference.Trim();
        var existing = await _platform.SubscriptionPayments.SingleOrDefaultAsync(p => p.PaymentKey == dto.PaymentKey);
        if (existing != null)
        {
            if (existing.TenantId != dto.TenantId || existing.Amount != dto.Amount || existing.PaidOn.Date != dto.PaidOn.Date ||
                existing.Method != dto.Method || existing.Reference != reference)
                return Conflict(new { message = "This payment request was already used for a different receipt. Refresh and verify before retrying." });
            await tx.CommitAsync();
            return PaymentDto(existing);
        }
        var tenant = await _platform.Tenants.AsNoTracking().SingleOrDefaultAsync(t => t.Id == dto.TenantId);
        if (tenant == null) return NotFound(new { message = "Tenant not found." });
        if (await _platform.SubscriptionPayments.AnyAsync(p => p.TenantId == dto.TenantId && p.Reference == reference))
            return Conflict(new { message = "This receipt reference is already recorded for the selected tenant." });
        var payment = new SubscriptionPayment
        {
            PaymentKey = dto.PaymentKey, TenantId = tenant.Id, TenantCode = tenant.Code,
            CompanyAtPayment = tenant.CompanyName, TierAtPayment = TenantTiers.Normalize(tenant.TenantTier),
            PaidOn = dto.PaidOn.Date, Amount = dto.Amount, Method = dto.Method, Reference = reference,
            RecordedBy = Username, RecordedAtUtc = DateTime.UtcNow
        };
        _platform.SubscriptionPayments.Add(payment);
        await _platform.SaveChangesAsync();
        await tx.CommitAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "RecordSubscriptionPayment", "SubscriptionPayment", payment.Id,
            $"Recorded {payment.Amount:N2} PHP from {payment.TenantCode}; receipt {payment.Reference}.", "Manually recorded collection.", null, "SUBPAY-" + payment.Id);
        return PaymentDto(payment);
    }

    [HttpPost("payments/{id:int}/void")]
    public async Task<ActionResult<SubscriptionPaymentDto>> VoidPayment(int id, SubscriptionPaymentVoidDto dto)
    {
        if (!IsPlatformAdmin) return Forbid();
        if (!Authoritative) return Offline();
        if (string.IsNullOrWhiteSpace(dto?.Reason) || dto.Reason.Trim().Length > 500)
            return BadRequest(new { message = "Enter a correction reason (1–500 characters). Voiding is not a refund." });
        await using var tx = await _platform.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var payment = await _platform.SubscriptionPayments.FindAsync(id);
        if (payment == null) return NotFound(new { message = "Receipt not found." });
        if (payment.VoidedAtUtc.HasValue) { await tx.CommitAsync(); return PaymentDto(payment); }
        payment.VoidedAtUtc = DateTime.UtcNow; payment.VoidedBy = Username; payment.VoidReason = dto.Reason.Trim();
        await _platform.SaveChangesAsync();
        await tx.CommitAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "VoidSubscriptionPayment", "SubscriptionPayment", payment.Id,
            $"Voided receipt {payment.Reference} for {payment.TenantCode}; {payment.Amount:N2} PHP excluded from collections.",
            payment.VoidReason, null, "SUBPAY-" + payment.Id);
        return PaymentDto(payment);
    }

    private static SubscriptionPaymentDto PaymentDto(SubscriptionPayment p) => new()
    {
        Id = p.Id, TenantId = p.TenantId, TenantCode = p.TenantCode, Company = p.CompanyAtPayment, Tier = p.TierAtPayment,
        PaidOn = p.PaidOn, Amount = p.Amount, Method = p.Method, Reference = p.Reference, RecordedBy = p.RecordedBy,
        RecordedAtUtc = p.RecordedAtUtc, VoidedAtUtc = p.VoidedAtUtc, VoidedBy = p.VoidedBy, VoidReason = p.VoidReason
    };

}
