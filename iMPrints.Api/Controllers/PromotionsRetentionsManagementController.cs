using System.Text.Json;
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

/// <summary>
/// Promotions &amp; Retentions Management (Requirement E).
/// Retention actions: route api/retention-actions (unchanged) with GET/GET{id}/POST/PUT/DELETE/send.
/// Promotions: route api/promotions with full CRUD. Every write mirrors a documented reason +
/// BI evidence snapshot into the Platform Audit Log.
/// </summary>
[ApiController]
[Route("api/retention-actions")]
[ModuleAccess(Modules.PromotionsRetentionsManagement)]
public partial class PromotionsRetentionsManagementController : TenantControllerBase
{
    private static readonly Dictionary<string, string[]> AllowedTransitions = new()
    {
        ["Planned"]   = new[] { "Approved", "Closed" },
        ["Approved"]  = new[] { "Sent", "Closed" },
        ["Sent"]      = new[] { "Converted", "Closed" },
        ["Converted"] = new[] { "Closed" },
        ["Closed"]    = Array.Empty<string>()
    };

    private static readonly string[] ActionTypes = { "Promo", "Discount", "Callback", "Loyalty" };
    private static readonly string[] Channels = { "SMS", "Email", "Call", "InPerson" };
    private static readonly System.Text.RegularExpressions.Regex PromoCodePattern =
        new("^[A-Z0-9_-]{3,20}$", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>True when the caller supplied a new, non-blank value that differs from the stored one.</summary>
    private static bool Changed(string? incoming, string? current) =>
        !string.IsNullOrWhiteSpace(incoming) && incoming.Trim() != (current ?? "").Trim();

    private static string Pick(string? incoming, string? current) =>
        string.IsNullOrWhiteSpace(incoming) ? (current ?? "") : incoming.Trim();

    private readonly TenantDbProvider _provider;
    private readonly ITenantDbContextFactory _factory;
    private int ActorId => int.TryParse(User.FindFirst("uid")?.Value, out var id) ? id : 0;
    private string ActorName => User.FindFirst("fullname")?.Value ?? Username;
    private bool CanWrite => ActorId > 0 && (Role == Roles.AdminOwner || Role == Roles.Manager);
    private bool CanPropose => CanWrite || ActorId > 0 && IsEnterpriseTenant && Role == Roles.Branch;
    private async Task<string> Tier()
    {
        var tier = User.FindFirst("tier")?.Value;
        try { var platform = HttpContext.RequestServices.GetService<PlatformDbContext>();
            if (platform != null) tier = await platform.Tenants.Where(x => x.Code == TenantCode).Select(x => x.TenantTier).FirstOrDefaultAsync() ?? tier;
        } catch { }
        return TenantTiers.Normalize(tier);
    }
    private async Task<bool> Enterprise() => await Tier() == TenantTiers.Enterprise;
    private async Task<bool> ValidScope(TenantDbContext db, int? branch)
    {
        if (!await Enterprise()) return !branch.HasValue && !BranchId.HasValue;
        return branch.HasValue && (Role == Roles.AdminOwner && !BranchId.HasValue || BranchId == branch)
            && await db.Branches.AnyAsync(b => b.Id == branch && b.IsActive);
    }
    private async Task<DashboardDrilldownDto?> Evidence(string? type, string? code, string? key, DateTime? from, DateTime? to, int? branch)
    {
        if (!FeatureAccess.CanAccess(Role, await Tier(), Modules.ReportingAnalytics)) return null;
        if (!from.HasValue || !to.HasValue || string.IsNullOrWhiteSpace(code)) return null;
        var definition = EvidenceBasisCatalog.Find(type ?? "", code);
        if (definition == null || !definition.CampaignEligible) return null;
        if (type == "Graph" && string.IsNullOrWhiteSpace(key)) return null;
        var reporting = new ReportingAnalyticsController(_provider, Audit, _factory) { ControllerContext = ControllerContext };
        var result = await reporting.Drilldown(code, type == "KPI" ? "K" : "G", key, from, to, branch);
        var e = result.Value ?? (result.Result as ObjectResult)?.Value as DashboardDrilldownDto;
        return e != null && (e.Visual==null || e.Balanced && e.CanPropose) && e.BranchId == branch && e.BasisDefinitionVersion == definition.Version && e.SelectionValue.HasValue && e.RowCount > 0 ? e : null;
    }
    internal static string EvidenceDigest(DashboardDrilldownDto d) => JsonSerializer.Serialize(new { d.Code,d.Title,d.FinalValue,d.RowCount,d.From,d.To,d.BranchId,d.SelectionValue,d.SelectionLabel,d.BasisDefinitionVersion });

    private static string Trigger(string code) => code switch { "V1" or "V2"=>"M1", "V3" or "V6"=>"M3", "V4" or "V5"=>"M4", "G1" or "G3" => "KPI_AOV", "G2" => "KPI_FULFILLMENT", "G4" => "KPI_RETENTION", "G5" or "G6" => "KPI_LEAD_CONVERSION", _ => code };
    private static string Filter(DashboardDrilldownDto e, string? key) => JsonSerializer.Serialize(new { e.From, e.To, e.BranchId, Key = key });
    public PromotionsRetentionsManagementController(TenantDbProvider tenants, AuditService audit,
        ITenantDbContextFactory factory) : base(tenants, audit, factory) { _provider = tenants; _factory = factory; }

    // ------------------------------------------------------------- retention actions

    [HttpGet]
    public async Task<ActionResult<List<RetentionActionDto>>> GetAll()
    {
        var db = await GetDbAsync();
        if (await Enterprise() && Role != Roles.AdminOwner && !BranchId.HasValue) return Forbid();
        var rows = await ScopeToBranch(db.RetentionActions.AsNoTracking())
            .Include(a => a.Customer)
            .Include(a => a.Promotion)
            .OrderByDescending(a => a.CreatedAt)
            .ToListAsync();
        return rows.Select(ToDto).ToList();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RetentionActionDto>> Get(int id)
    {
        var db = await GetDbAsync();
        var row = await ScopeToBranch(db.RetentionActions.AsNoTracking())
            .Include(a => a.Customer).Include(a => a.Promotion)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (row == null) return NotFound();
        if (await Enterprise() && (BranchId.HasValue && row.BranchId != BranchId || Role != Roles.AdminOwner && !BranchId.HasValue)) return Forbid();
        return ToDto(row);
    }

    [HttpPost]
    public async Task<ActionResult<RetentionActionDto>> Create([FromBody] RetentionActionDto dto)
    {
        var validation = ValidateRetention(dto, requireReason: true);
        if (validation != null) return BadRequest(new { message = validation });

        var db = await GetDbAsync();
        if (!CanPropose || !await ValidScope(db, dto.BranchId)) return Forbid();
        var customer = await db.Customers.FirstOrDefaultAsync(c => c.Id == dto.CustomerId);
        if (customer == null) return BadRequest(new { message = "Select a valid customer for this action." });

        if (dto.PromotionId.HasValue)
        {
            var promo = await db.Promotions.FirstOrDefaultAsync(p => p.Id == dto.PromotionId.Value);
            if (promo == null || !promo.IsActive) return BadRequest(new { message = "Selected promotion is not available." });
        }

        if (!CanPropose || !await ValidScope(db, dto.BranchId)) return Forbid();
        var evidence = await Evidence(dto.BasisType, dto.BasisKey, dto.EvidencePointKey, dto.EvidenceFrom, dto.EvidenceTo, dto.BranchId);
        if (evidence == null) return BadRequest(new { message = "Select valid, nonempty campaign-eligible BI evidence." });
        if (customer.BranchId != dto.BranchId || !customer.IsActive) return BadRequest("Customer is outside campaign scope or inactive.");
        if (!dto.StartDate.HasValue || !dto.EndDate.HasValue || dto.StartDate.Value.Date > dto.EndDate.Value.Date) return BadRequest("Valid campaign dates required.");
        if (!evidence.Rows.Any(row=>row.Cells.TryGetValue("CustomerId",out var id)&&id==dto.CustomerId.ToString())) return BadRequest("Customer evidence must match target customer.");
        if (dto.PromotionId.HasValue && !await db.Promotions.AnyAsync(p => p.Id == dto.PromotionId && p.BranchId == dto.BranchId && p.ApprovalStatus == "Approved" && p.IsActive)) return BadRequest("Linked promotion must be approved, active and in scope.");
        var entity = new RetentionAction
        {
            BranchId = dto.BranchId, CampaignScopeKey = dto.BranchId.HasValue ? "BRANCH:" + dto.BranchId : "SINGLE_SITE",
            BasisType = dto.BasisType, BasisKey = dto.BasisKey, BasisTitle = evidence.Title,
            BasisDefinitionVersion = evidence.BasisDefinitionVersion, BasisMetricSnapshot = evidence.FinalValue,
            BasisFilterJson = Filter(evidence, dto.EvidencePointKey), BasisEvidenceRowsJson = JsonSerializer.Serialize(evidence),
            BasisCapturedAtUtc = DateTime.UtcNow, EvidenceStatus = "Verified", ApprovalStatus = "Pending",
            CreatedByUserId = ActorId, CreatedByName = ActorName, CreatedByRole = Role, CreatedAtUtc = DateTime.UtcNow,
            ApprovalSyncStatus = "NotSubmitted",
            StartDate = dto.StartDate.Value.Date, EndDate = dto.EndDate.Value.Date,
            SyncId = Guid.NewGuid(),
            CustomerId = dto.CustomerId,
            PromotionId = dto.PromotionId,
            ActionType = dto.ActionType?.Trim() ?? "",
            Channel = dto.Channel?.Trim() ?? "",
            TriggerType = dto.TriggerType?.Trim() ?? "BI",
            TriggerKpiCode = Trigger(dto.BasisKey),
            BiEvidenceJson = EvidenceDigest(evidence),
            ProblemStatement = dto.ProblemStatement?.Trim() ?? "",
            SolutionStatement = dto.SolutionStatement?.Trim() ?? "",
            ExpectedOutcome = dto.ExpectedOutcome?.Trim() ?? "",
            Reason = dto.Reason?.Trim() ?? "",
            Status = "Planned",
            CorrelationId = "RET-" + Guid.NewGuid().ToString("N")[..8].ToUpperInvariant(),
            CreatedBy = Username,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.RetentionActions.Add(entity);
        await db.SaveChangesAsync();

        await Audit.LogAsync(Username, TenantCode, Role, "CreateRetentionAction", "RetentionAction", entity.Id,
            $"Retention action '{entity.ActionType}' planned for {customer.FullName}. Problem: {entity.ProblemStatement}",
            entity.Reason, entity.BiEvidenceJson, entity.CorrelationId);

        return Ok(ToDto(await db.RetentionActions.Include(a => a.Customer).Include(a => a.Promotion)
            .FirstAsync(a => a.Id == entity.Id)));
    }

    /// <summary>
    /// Edit a retention action or move it along Planned → Approved → Sent → Converted / Closed.
    /// Editing the documented problem / solution / reason needs a change reason (audited);
    /// once an action is Sent, Converted or Closed its documentation is locked.
    /// </summary>
    [HttpPut("{id:int}")]
    public async Task<ActionResult<RetentionActionDto>> Update(int id, [FromBody] RetentionActionDto dto,
        [FromQuery] string? changeReason)
    {
        var db = await GetDbAsync();
        var entity = await db.RetentionActions.Include(a => a.Customer).Include(a => a.Promotion)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (entity == null) return NotFound(new { message = "Retention action not found." });

        if (!CanWrite || !await ValidScope(db, entity.BranchId)) return Forbid();
        if (entity.Status != "Sent" || dto.Status != "Converted" || string.IsNullOrWhiteSpace(dto.ConversionOutcome) || dto.ConversionOutcome.Trim().Length < 5)
            return BadRequest("Proposals are immutable; close and recreate to revise. Only sent actions can record conversion here.");
        entity.Status = "Converted"; entity.ConversionOutcome = dto.ConversionOutcome.Trim(); entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "ConvertRetentionAction", "RetentionAction", id, entity.ConversionOutcome, entity.ConversionOutcome, entity.BiEvidenceJson, entity.CorrelationId);
        return Ok(ToDto(entity));
    }

    [HttpPost("{id:int}/send")]
    public async Task<ActionResult<RetentionActionDto>> Send(int id, [FromBody] CampaignDecisionDto decision)
    {
        var db = await GetDbAsync();
        var entity = await db.RetentionActions.Include(a => a.Customer).Include(a => a.Promotion)
            .FirstOrDefaultAsync(a => a.Id == id);
        if (entity == null) return NotFound(new { message = "Retention action not found." });
        if (!CanWrite || !await ValidScope(db, entity.BranchId)) return Forbid();
        if (entity.EvidenceStatus != "Verified" || entity.ApprovalStatus != "Approved" || entity.ApprovalSyncStatus != "Confirmed" || UsedFallback || DatabaseMode != "Cloud") return BadRequest("Execution requires server-confirmed approval and online database.");
        if (!entity.StartDate.HasValue || !entity.EndDate.HasValue || DateTime.Today < entity.StartDate.Value.Date || DateTime.Today > entity.EndDate.Value.Date) return BadRequest("Outside campaign dates.");
        if (string.IsNullOrWhiteSpace(decision.Reason) || decision.Reason.Trim().Length < 20) return BadRequest("Execution reason must be at least 20 characters.");
        if (entity.PromotionId.HasValue && !await db.Promotions.AnyAsync(p => p.Id == entity.PromotionId && p.IsActive && p.BranchId == entity.BranchId && p.ApprovalStatus == "Approved" && p.ApprovalSyncStatus == "Confirmed" && p.ValidFrom <= DateTime.Today && p.ValidTo >= DateTime.Today)) return BadRequest("Linked promotion is not executable.");
        if (entity.Status != "Approved")
            return BadRequest(new { message = $"Only an Approved action can be sent (this one is {entity.Status}). Approve it first." });
        if (entity.Reason.Trim().Length < 20 || string.IsNullOrWhiteSpace(entity.ProblemStatement) || string.IsNullOrWhiteSpace(entity.SolutionStatement))
            return BadRequest(new { message = "Complete Problem, Solution and a Reason of at least 20 characters before sending." });

        entity.Status = "Sent";
        entity.SentAt = DateTime.UtcNow;
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        await Audit.LogAsync(Username, TenantCode, Role, "SendRetentionAction", "RetentionAction", entity.Id,
            $"Sent '{entity.ActionType}' via {entity.Channel} to {entity.Customer.FullName}.",
            decision.Reason.Trim(), entity.BiEvidenceJson, entity.CorrelationId);
        return Ok(ToDto(entity));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, [FromQuery] string? reason)
    {
        var db = await GetDbAsync();
        var entity = await db.RetentionActions.Include(a => a.Customer).FirstOrDefaultAsync(a => a.Id == id);
        if (entity == null) return NotFound(new { message = "Retention action not found." });
        if (entity.Status is "Sent" or "Converted")
            return BadRequest(new { message = $"Sent/Converted actions cannot be deleted; mark them Closed instead." });
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10)
            return BadRequest(new { message = "A deletion reason of at least 10 characters is required." });

        var details = $"Deleted {entity.Status} retention action #{entity.Id} for {entity.Customer.FullName}.";
        if (!CanWrite || !await ValidScope(db, entity.BranchId)) return Forbid();
        entity.Status = "Closed"; entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "DeleteRetentionAction", "RetentionAction", id,
            details, reason.Trim(), entity.BiEvidenceJson, entity.CorrelationId);
        return Ok(new { success = true });
    }

    private static string? ValidateRetention(RetentionActionDto dto, bool requireReason)
    {
        if (dto.CustomerId <= 0) return "A customer must be selected.";
        if (string.IsNullOrWhiteSpace(dto.ActionType) || !ActionTypes.Contains(dto.ActionType.Trim()))
            return "Action type must be one of: " + string.Join(" / ", ActionTypes) + ".";
        if (string.IsNullOrWhiteSpace(dto.Channel) || !Channels.Contains(dto.Channel.Trim()))
            return "Channel must be one of: " + string.Join(" / ", Channels) + ".";
        if (string.IsNullOrWhiteSpace(dto.ProblemStatement) || dto.ProblemStatement.Trim().Length < 10)
            return "Problem statement (what BI found) is required, at least 10 characters.";
        if (string.IsNullOrWhiteSpace(dto.SolutionStatement) || dto.SolutionStatement.Trim().Length < 10)
            return "Solution statement (what we do) is required, at least 10 characters.";
        if (requireReason && (string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Trim().Length < 20))
            return "Reason is mandatory and must be at least 20 characters.";
        return null;
    }

    // ---------------------------------------------------------------- promotions

    [HttpGet("/api/promotions")]
    public async Task<ActionResult<List<PromotionDto>>> GetPromotions()
    {
        var db = await GetDbAsync();
        if (await Enterprise() && Role != Roles.AdminOwner && !BranchId.HasValue) return Forbid();
        var rows = await ScopeToBranch(db.Promotions.AsNoTracking()).OrderByDescending(p => p.UpdatedAt).ToListAsync();
        var usage = await ScopeToBranch(db.RetentionActions.AsNoTracking())
            .Where(a => a.PromotionId != null)
            .GroupBy(a => a.PromotionId!.Value)
            .Select(g => new { Id = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Count);
        return rows.Select(p => ToDto(p, usage.TryGetValue(p.Id, out var c) ? c : 0)).ToList();
    }

    [HttpGet("/api/promotions/{id:int}")]
    public async Task<ActionResult<PromotionDto>> GetPromotion(int id)
    {
        var db = await GetDbAsync();
        var row = await ScopeToBranch(db.Promotions.AsNoTracking()).FirstOrDefaultAsync(p => p.Id == id);
        if (row == null) return NotFound(new { message = "Promotion not found." });
        if (await Enterprise() && (BranchId.HasValue && row.BranchId != BranchId || Role != Roles.AdminOwner && !BranchId.HasValue)) return Forbid();
        var usage = await db.RetentionActions.CountAsync(a => a.PromotionId == id);
        return ToDto(row, usage);
    }

    [HttpPost("/api/promotions")]
    public async Task<ActionResult<PromotionDto>> CreatePromotion([FromBody] PromotionDto dto)
    {
        var error = ValidatePromotion(dto, isCreate: true);
        if (error != null) return BadRequest(new { message = error });

        var db = await GetDbAsync();
        if (!CanPropose || !await ValidScope(db, dto.BranchId)) return Forbid();
        var code = dto.Code.Trim().ToUpperInvariant();
        if (await db.Promotions.IgnoreQueryFilters().AnyAsync(p => p.Code == code))
            return BadRequest(new { message = $"Promotion code {code} already exists." });

        if (!CanPropose || !await ValidScope(db, dto.BranchId)) return Forbid();
        var evidence = await Evidence(dto.BasisType, dto.BasisKey, dto.EvidencePointKey, dto.EvidenceFrom, dto.EvidenceTo, dto.BranchId);
        if (evidence == null) return BadRequest(new { message = "Select valid, nonempty campaign-eligible BI evidence." });
        var entity = new Promotion
        {
            BranchId = dto.BranchId, CampaignScopeKey = dto.BranchId.HasValue ? "BRANCH:" + dto.BranchId : "SINGLE_SITE",
            BasisType = dto.BasisType, BasisKey = dto.BasisKey, BasisTitle = evidence.Title,
            BasisDefinitionVersion = evidence.BasisDefinitionVersion, BasisMetricSnapshot = evidence.FinalValue,
            BasisFilterJson = Filter(evidence, dto.EvidencePointKey), BasisEvidenceRowsJson = JsonSerializer.Serialize(evidence),
            BasisCapturedAtUtc = DateTime.UtcNow, EvidenceStatus = "Verified", ApprovalStatus = "Pending",
            CreatedByUserId = ActorId, CreatedByName = ActorName, CreatedByRole = Role, CreatedAtUtc = DateTime.UtcNow,
            ApprovalSyncStatus = "NotSubmitted",
            SyncId = Guid.NewGuid(),
            Code = code,
            Name = dto.Name.Trim(),
            DiscountType = dto.DiscountType?.Trim() == "Fixed" ? "Fixed" : "Percent",
            Value = dto.Value,
            TargetSegment = dto.TargetSegment?.Trim() ?? "AllCustomers",
            ValidFrom = dto.ValidFrom.Date,
            ValidTo = dto.ValidTo.Date,
            IsActive = false,
            Problem = dto.Problem?.Trim() ?? "",
            Solution = dto.Solution?.Trim() ?? "",
            TriggerKpiCode = Trigger(dto.BasisKey),
            BiEvidenceJson = EvidenceDigest(evidence),
            ReasonText = dto.ReasonText?.Trim() ?? "",
            UpdatedAt = DateTime.UtcNow
        };
        db.Promotions.Add(entity);
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "CreatePromotion", "Promotion", entity.Id,
            $"Promotion {entity.Code} '{entity.Name}' created to answer: {entity.Problem}",
            entity.ReasonText, entity.BiEvidenceJson, "PROMO-" + entity.Code);
        return Ok(ToDto(entity, 0));
    }

    [HttpPut("/api/promotions/{id:int}")]
    public async Task<ActionResult<PromotionDto>> UpdatePromotion(int id, [FromBody] PromotionDto dto,
        [FromQuery] string? changeReason)
    {
        var db = await GetDbAsync();
        var entity = await db.Promotions.FirstOrDefaultAsync(p => p.Id == id);
        if (entity == null) return NotFound(new { message = "Promotion not found." });
        if (!CanWrite || !await ValidScope(db, entity.BranchId)) return Forbid();
        return BadRequest("Proposals are immutable; deactivate and recreate to revise.");
    }

    [HttpDelete("/api/promotions/{id:int}")]
    public async Task<IActionResult> DeletePromotion(int id, [FromQuery] string? reason)
    {
        var db = await GetDbAsync();
        var entity = await db.Promotions.FirstOrDefaultAsync(p => p.Id == id);
        if (entity == null) return NotFound(new { message = "Promotion not found." });
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length < 10)
            return BadRequest(new { message = "A deletion reason of at least 10 characters is required." });
        if (!CanWrite || !await ValidScope(db, entity.BranchId)) return Forbid();
        entity.ApprovalStatus = "Rejected";
        // Guarded soft delete: deactivate; rows remain for historical retention evidence.
        entity.IsActive = false;
        entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "DeletePromotion", "Promotion", id,
            $"Promotion {entity.Code} deactivated.", reason.Trim(), entity.BiEvidenceJson, "PROMO-" + entity.Code);
        return Ok(new { success = true, mode = "soft-deleted (IsActive=false)" });
    }

    private static string? ValidatePromotion(PromotionDto dto, bool isCreate)
    {
        if (isCreate && string.IsNullOrWhiteSpace(dto.Code)) return "Promotion code is required.";
        if (isCreate && !PromoCodePattern.IsMatch(dto.Code.Trim().ToUpperInvariant()))
            return "Promotion code must be 3–20 characters: letters, digits, dash or underscore.";
        if (dto.DiscountType != "Percent" && dto.DiscountType != "Fixed") return "Discount type must be Percent or Fixed.";
        if (string.IsNullOrWhiteSpace(dto.Name)) return "Promotion name is required.";
        if (dto.ValidFrom == default || dto.ValidTo == default || dto.ValidFrom.Date > dto.ValidTo.Date) return "Valid From date must be on or before Valid To date.";
        if (dto.DiscountType == "Percent" && (dto.Value < 1m || dto.Value > 100m))
            return "Percentage discount must be between 1 and 100.";
        if (dto.DiscountType != "Percent" && dto.Value < 0m) return "Fixed discount cannot be negative.";
        if (string.IsNullOrWhiteSpace(dto.Problem) || dto.Problem.Trim().Length < 10)
            return "Problem (the BI finding this promotion answers) is required, at least 10 characters.";
        if (string.IsNullOrWhiteSpace(dto.Solution) || dto.Solution.Trim().Length < 10)
            return "Solution (what the promotion offers) is required, at least 10 characters.";
        if (string.IsNullOrWhiteSpace(dto.ReasonText) || dto.ReasonText.Trim().Length < 20)
            return "ReasonText (documented business reason) must be at least 20 characters.";
        
        return null;
    }

    [HttpPost("/api/retention-actions/{id:int}/approve")]
    public async Task<IActionResult> ApproveRetention(int id, [FromBody] CampaignDecisionDto decision)
    {
        if (Role != Roles.AdminOwner || ActorId <= 0) return Forbid();
        var db = await GetDbAsync(); var entity = await db.RetentionActions.FirstOrDefaultAsync(r => r.Id == id);
        if (entity == null) return NotFound();
        if (!await ValidScope(db, entity.BranchId)) return Forbid();
        if (!entity.CreatedByUserId.HasValue || entity.CreatedByUserId == ActorId) return BadRequest("Self approval or unknown maker is prohibited.");
        if (entity.EvidenceStatus != "Verified" || entity.ApprovalStatus != "Pending") return BadRequest("Only verified pending proposals can be approved.");
        if (string.IsNullOrWhiteSpace(decision.Reason) || decision.Reason.Trim().Length < 10) return BadRequest("Approval reason required (10 characters).");
        var online = !UsedFallback && DatabaseMode == "Cloud";
        entity.ApprovalStatus = "Approved"; entity.ApprovalSyncStatus = online ? "Confirmed" : "PendingSync";
        entity.ApprovedByUserId = ActorId; entity.ApprovedByName = ActorName; entity.ApprovedByRole = Role;
        entity.ApprovedAtUtc = DateTime.UtcNow; entity.ApprovalNotes = decision.Reason.Trim();
        entity.ApprovalOperationId = Guid.NewGuid(); entity.ApprovalServerConfirmedAtUtc = online ? DateTime.UtcNow : null;
        entity.Status = "Approved"; entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "ApproveRetention", "RetentionAction", id, entity.ApprovalSyncStatus, decision.Reason.Trim(), entity.BiEvidenceJson, entity.ApprovalOperationId.ToString());
        return Ok(new { entity.Id, entity.ApprovalStatus, entity.ApprovalSyncStatus, entity.ApprovedByName });
    }

    [HttpPost("/api/promotions/{id:int}/approve")]
    public async Task<IActionResult> ApprovePromotion(int id, [FromBody] CampaignDecisionDto decision)
    {
        if (Role != Roles.AdminOwner || ActorId <= 0) return Forbid();
        var db = await GetDbAsync(); var entity = await db.Promotions.FirstOrDefaultAsync(p => p.Id == id);
        if (entity == null) return NotFound();
        if (!await ValidScope(db, entity.BranchId)) return Forbid();
        if (!entity.CreatedByUserId.HasValue || entity.CreatedByUserId == ActorId) return BadRequest("Self approval or unknown maker is prohibited.");
        if (entity.EvidenceStatus != "Verified" || entity.ApprovalStatus != "Pending") return BadRequest("Only verified pending proposals can be approved.");
        if (string.IsNullOrWhiteSpace(decision.Reason) || decision.Reason.Trim().Length < 10) return BadRequest("Approval reason required (10 characters).");
        var online = !UsedFallback && DatabaseMode == "Cloud";
        entity.ApprovalStatus = "Approved"; entity.ApprovalSyncStatus = online ? "Confirmed" : "PendingSync";
        entity.ApprovedByUserId = ActorId; entity.ApprovedByName = ActorName; entity.ApprovedByRole = Role;
        entity.ApprovedAtUtc = DateTime.UtcNow; entity.ApprovalNotes = decision.Reason.Trim();
        entity.ApprovalOperationId = Guid.NewGuid(); entity.ApprovalServerConfirmedAtUtc = online ? DateTime.UtcNow : null;
        entity.IsActive = online; entity.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await Audit.LogAsync(Username, TenantCode, Role, "ApprovePromotion", "Promotion", id, entity.ApprovalSyncStatus, decision.Reason.Trim(), entity.BiEvidenceJson, entity.ApprovalOperationId.ToString());
        return Ok(new { entity.Id, entity.ApprovalStatus, entity.ApprovalSyncStatus, entity.ApprovedByName });
    }

    // ---------------------------------------------------------------- mapping

    private static string SanitizeJson(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return "{}";
        try { using var doc = JsonDocument.Parse(raw); return raw; }
        catch { return "{}"; }
    }

    private static RetentionActionDto ToDto(RetentionAction a) => new()
    {
        Id = a.Id,
        BranchId = a.BranchId,
        BasisType = a.BasisType,
        BasisKey = a.BasisKey,
        BasisTitle = a.BasisTitle,
        BasisDefinitionVersion = a.BasisDefinitionVersion,
        BasisMetricSnapshot = a.BasisMetricSnapshot,
        BasisFilterJson = a.BasisFilterJson,
        BasisEvidenceRowsJson = a.BasisEvidenceRowsJson,
        BasisCapturedAtUtc = a.BasisCapturedAtUtc,
        EvidenceStatus = a.EvidenceStatus,
        CreatedByUserId = a.CreatedByUserId,
        CreatedByName = a.CreatedByName,
        CreatedByRole = a.CreatedByRole,
        CreatedAtUtc = a.CreatedAtUtc,
        ApprovedByUserId = a.ApprovedByUserId,
        ApprovedByName = a.ApprovedByName,
        ApprovedByRole = a.ApprovedByRole,
        ApprovedAtUtc = a.ApprovedAtUtc,
        ApprovalStatus = a.ApprovalStatus,
        ApprovalSyncStatus = a.ApprovalSyncStatus,
        ApprovalNotes = a.ApprovalNotes,
        StartDate = a.StartDate, EndDate = a.EndDate,

        CustomerId = a.CustomerId,
        CustomerName = a.Customer?.FullName,
        PromotionId = a.PromotionId,
        PromotionCode = a.Promotion?.Code,
        PromotionName = a.Promotion?.Name,
        ActionType = a.ActionType,
        Channel = a.Channel,
        TriggerType = a.TriggerType,
        TriggerKpiCode = a.TriggerKpiCode,
        BiSnapshotId = a.BiSnapshotId,
        BiEvidenceJson = a.BiEvidenceJson,
        ProblemStatement = a.ProblemStatement,
        SolutionStatement = a.SolutionStatement,
        ExpectedOutcome = a.ExpectedOutcome,
        Reason = a.Reason,
        Status = a.Status,
        CorrelationId = a.CorrelationId,
        CreatedBy = a.CreatedBy,
        CreatedAt = a.CreatedAt,
        SentAt = a.SentAt,
        ConversionOutcome = a.ConversionOutcome,
        UpdatedAt = a.UpdatedAt
    };

    private static PromotionDto ToDto(Promotion p, int usageCount) => new()
    {
        Id = p.Id,
        BranchId = p.BranchId,
        BasisType = p.BasisType,
        BasisKey = p.BasisKey,
        BasisTitle = p.BasisTitle,
        BasisDefinitionVersion = p.BasisDefinitionVersion,
        BasisMetricSnapshot = p.BasisMetricSnapshot,
        BasisFilterJson = p.BasisFilterJson,
        BasisEvidenceRowsJson = p.BasisEvidenceRowsJson,
        BasisCapturedAtUtc = p.BasisCapturedAtUtc,
        EvidenceStatus = p.EvidenceStatus,
        CreatedByUserId = p.CreatedByUserId,
        CreatedByName = p.CreatedByName,
        CreatedByRole = p.CreatedByRole,
        CreatedAtUtc = p.CreatedAtUtc,
        ApprovedByUserId = p.ApprovedByUserId,
        ApprovedByName = p.ApprovedByName,
        ApprovedByRole = p.ApprovedByRole,
        ApprovedAtUtc = p.ApprovedAtUtc,
        ApprovalStatus = p.ApprovalStatus,
        ApprovalSyncStatus = p.ApprovalSyncStatus,
        ApprovalNotes = p.ApprovalNotes,

        Code = p.Code,
        Name = p.Name,
        DiscountType = p.DiscountType,
        Value = p.Value,
        TargetSegment = p.TargetSegment,
        ValidFrom = p.ValidFrom,
        ValidTo = p.ValidTo,
        IsActive = p.IsActive,
        Problem = p.Problem,
        Solution = p.Solution,
        TriggerKpiCode = p.TriggerKpiCode,
        BiEvidenceJson = p.BiEvidenceJson,
        ReasonText = p.ReasonText,
        UsageCount = usageCount,
        UpdatedAt = p.UpdatedAt
    };
}
