using iMPrints.Domain;
using iMPrints.Domain.Dtos;
using iMPrints.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Api.Controllers;

public partial class PromotionsRetentionsManagementController
{
    public record Measurement(int? CustomerId, DateTime? Redeemed, decimal? Spend, decimal? MarginPercent);

    [HttpPost("analysis/{kind}/{id:int}")]
    public async Task<IActionResult> RecordMeasurement(string kind, int id, Measurement input)
    {
        if (!CanWrite) return Forbid();
        var db = await GetDbAsync();
        var promo = kind == "promotion" ? await db.Promotions.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id) : null;
        var retention = kind == "retention" ? await db.RetentionActions.AsNoTracking().SingleOrDefaultAsync(r => r.Id == id) : null;
        if (promo == null && retention == null) return NotFound();
        if (!await ValidScope(db, promo?.BranchId ?? retention?.BranchId)) return Forbid();
        bool saved;
        string action;
        if (input.CustomerId.HasValue)
        {
            if (promo == null || promo.ApprovalStatus != "Approved" || !promo.IsActive)
                return BadRequest(new { message = "Select an approved active promotion." });
            if (!await db.Customers.AnyAsync(c => c.Id == input.CustomerId && c.BranchId == promo.BranchId && c.IsActive)) return Forbid();
            var date = input.Redeemed?.Date;
            if (date.HasValue && (promo.ApprovalSyncStatus != "Confirmed" || UsedFallback || DatabaseMode != "Cloud"))
                return BadRequest(new { message = "Redemption is blocked until server-confirmed approval." });
            if (date > DateTime.Today || date < promo.ValidFrom.Date || date > promo.ValidTo.Date)
                return BadRequest(new { message = "Use a redemption date inside the promotion period, no later than today." });
            saved = await ReportingFacts.AddMemberAsync(db, id, input.CustomerId.Value, date);
            action = (date.HasValue ? "Redeemed" : "Eligible") + " customer #" + input.CustomerId;
        }
        else
        {
            if (input.Spend is not (> 0 and < 10000000000000000m) || input.MarginPercent is not (>= 0 and <= 100))
                return BadRequest(new { message = "Enter a positive spend and a contribution margin between 0 and 100 percent." });
            saved = await ReportingFacts.AddInvestmentAsync(db, promo?.Id, retention?.Id, input.Spend.Value, input.MarginPercent.Value / 100m);
            action = "Recorded investment";
        }
        if (!saved) return Conflict(new { message = "Check the analytics extension and existing entries. Redemption requires a previously eligible customer. Duplicate entries are blocked." });
        await Audit.LogAsync(Username, TenantCode, "Measure", kind, $"Campaign #{id}: {action}");
        return Ok(id);
    }

    /// <summary>Observe an identified audience against the preceding equal-length interval.</summary>
    [HttpGet("analysis/{kind}/{id:int}")]
    public async Task<ActionResult<CampaignAnalysis>> Analysis(string kind, int id)
    {
        var db = await GetDbAsync();
        var result = new CampaignAnalysis();
        DateTime? start, finish;
        int? branch;
        int[] ids;
        int? redeemed = null;
        bool promo = kind == "promotion";
        string cohort;
        if (promo)
        {
            var p = await ScopeToBranch(db.Promotions.AsNoTracking()).SingleOrDefaultAsync(x => x.Id == id);
            if (p == null) return NotFound();
            branch = p.BranchId;
            start = p.ValidFrom;
            finish = p.ValidTo;
            cohort = p.TargetSegment;
            ids = [];
        }
        else if (kind == "retention")
        {
            var r = await ScopeToBranch(db.RetentionActions.AsNoTracking()).SingleOrDefaultAsync(x => x.Id == id);
            if (r == null) return NotFound();
            start = r.StartDate;
            finish = r.EndDate;
            branch = r.BranchId;
            cohort = r.Channel;
            ids = [r.CustomerId];
        }
        else return BadRequest();
        if (await Enterprise() && (BranchId.HasValue && branch != BranchId || Role != iMPrints.Domain.Security.Roles.AdminOwner && !BranchId.HasValue)) return Forbid();
        result.BranchId = branch;
        if (start == null || finish == null || finish.Value.Date < start.Value.Date || start.Value.Date > DateTime.Today)
        {
            result.Narrative = "No elapsed campaign window. Open the original evidence to inspect the decision.";
            return result;
        }
        var from = start.Value.Date;
        var end = (finish.Value.Date > DateTime.Today ? DateTime.Today : finish.Value.Date).AddDays(1);
        var before = from - (end - from);
        if (promo)
        {
            var audience = (await ReportingFacts.ReadAsync(db, from, end, branch)).Members.Where(x => x.PromotionId == id).ToList();
            ids = audience.Select(x => x.CustomerId).Distinct().ToArray();
            redeemed = audience.Count(x => x.Redeemed.HasValue);
        }
        if (ids.Length == 0)
        {
            result.Narrative = "No recorded eligible audience. Redemption, revenue lift and ROI cannot be estimated. Review the original evidence and record eligibility before evaluating results.";
            return result;
        }
        var query = db.PrintOrders.AsNoTracking().Where(o => ids.Contains(o.CustomerId) && o.OrderDate >= before && o.OrderDate < end);
        if (branch.HasValue) query = query.Where(o => (o.BranchId ?? o.Customer.BranchId) == branch && o.Customer.BranchId == branch);
        var orders = await query.Select(o => new { o.Id, o.OrderDate, o.CustomerId, o.TotalAmount }).ToListAsync();
        var current = orders.Where(o => o.OrderDate >= from).ToList();
        var prior = orders.Where(o => o.OrderDate < from).ToList();
        var sales = current.Sum(x => x.TotalAmount);
        var baseline = prior.Sum(x => x.TotalAmount);
        var delta = sales - baseline;
        var difference = current.Count - prior.Count;
        var spend = await ReportingFacts.InvestmentAsync(db, promo ? id : null, promo ? null : id);
        string source = promo ? "PromotionAudience" : "RetentionActions";
        string predicate = promo ? $"PromotionId={id}" : $"Id={id}";
        var refreshed = DateTime.UtcNow.ToString("u");
        string scope = branch.HasValue ? $" AND Customers.BranchId={branch} AND COALESCE(PrintOrders.BranchId, Customers.BranchId)={branch}" : "";
        void Metric(string name, string value, string tables, string columns, string filter, string join, string aggregation, DateTime a, DateTime b)
        {
            result.Origins.Add(new()
            {
                ["Metric"] = name,
                ["Value"] = value,
                ["Source tables"] = tables,
                ["Source columns"] = columns,
                ["Filter"] = filter,
                ["Join path"] = join,
                ["Aggregation"] = aggregation,
                ["Date range"] = $"{a:yyyy-MM-dd} through {b.AddDays(-1):yyyy-MM-dd}",
                ["Last refreshed UTC"] = refreshed
            });
        }
        Metric("Audience", ids.Length.ToString(), source, "CustomerId", predicate, "Direct", "COUNT DISTINCT CustomerId", from, end);
        if (promo)
            Metric("Redemption", ReportingMath.Percent(redeemed!.Value, ids.Length) + "%", source + ", Promotions", "CustomerId, Redeemed, ValidFrom, ValidTo",
                predicate + $" AND Redeemed BETWEEN '{from:yyyy-MM-dd}' AND '{end.AddDays(-1):yyyy-MM-dd}' (numerator)", "PromotionId = Promotions.Id",
                "100 × distinct redeemers / audience", from, end);
        void SalesMetric(string name, string value, string op, DateTime a, DateTime b, bool investment = false)
        {
            Metric(name, value, source + ", PrintOrders, Customers" + (investment ? ", CampaignInvestment" : ""),
                "CustomerId, OrderDate, TotalAmount" + (investment ? ", Spend, ContributionMargin" : ""),
                predicate + $" AND OrderDate >= '{a:yyyy-MM-dd}' AND OrderDate < '{b:yyyy-MM-dd}'" + scope,
                source + ".CustomerId = PrintOrders.CustomerId = Customers.Id" + (investment ? (promo ? " • CampaignInvestment.PromotionId = PromotionAudience.PromotionId" : " • CampaignInvestment.RetentionActionId = RetentionActions.Id") : ""),
                op, a, b);
        }
        SalesMetric("Baseline revenue", baseline.ToString("N2"), "SUM(TotalAmount)", before, from);
        SalesMetric("Campaign revenue", sales.ToString("N2"), "SUM(TotalAmount)", from, end);
        SalesMetric("Revenue lift", delta.ToString("N2"), $"SUM(current) − SUM(prior), split {from:yyyy-MM-dd}", before, end);
        SalesMetric("Incremental orders", difference.ToString(), $"COUNT(current) − COUNT(prior), split {from:yyyy-MM-dd}", before, end);
        SalesMetric("Estimated ROI", spend == null ? "N/A" : ((delta * spend.ContributionMargin - spend.Spend) * 100 / spend.Spend).ToString("N2") + "%",
            "100 × (lift × contribution margin − spend) / spend", before, end, true);
        foreach (var o in orders.OrderByDescending(o => o.OrderDate))
            result.Orders.Add(new()
            {
                ["Period"] = o.OrderDate < from ? "Baseline" : "Campaign",
                ["OrderId"] = o.Id.ToString(),
                ["CustomerId"] = o.CustomerId.ToString(),
                ["Date"] = o.OrderDate.ToString("yyyy-MM-dd"),
                ["Revenue"] = o.TotalAmount.ToString("N2")
            });
        result.Narrative = $"{cohort} • Audience of {ids.Length}. Revenue moved from ₱{baseline:N2} to ₱{sales:N2} against the preceding equal window. Order change {difference:+0;-0;0}. " +
            "This is an observational comparison with no control group. Causal confidence is limited. " +
            (delta > 0 ? "Check margin and seasonality before expanding." : "Review targeting and offer cost before repeating.") +
            (spend == null ? " ROI needs spend and contribution margin." : "");
        return result;
    }
}