using iMPrints.Domain;
using Microsoft.Extensions.Logging;
using System.Globalization;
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

[Route("api/dashboard")]
[ModuleAccess(Modules.ReportingAnalytics)]
public partial class ReportingAnalyticsController : TenantControllerBase
{
    public ReportingAnalyticsController(TenantDbProvider tenants, AuditService audit,
        ITenantDbContextFactory factory) : base(tenants, audit, factory) { }

    internal sealed record Period(DateTime From, DateTime End)
    {
        public DateTime To => End.AddDays(-1);
        public string Label => $"{From:yyyy-MM-dd} to {To:yyyy-MM-dd}";
    }
    internal sealed record Order(int Id, int CustomerId, string Customer, DateTime Date, decimal Total);
    internal sealed record LeadRow(int Id, DateTime Date, string Stage, string Source);
    internal sealed record Data(List<Order> Orders, List<LeadRow> Leads, bool LeadsAvailable, ReportingFacts.Facts Facts);
    internal sealed record Evidence(string Code, string Title, string Formula, string Source, string Implication, decimal? Value,
        List<Dictionary<string, string>> Rows, string Unit, string? Key, string? Band = null, decimal? Overlay = null);
    private static readonly string[] KpiCodes = EvidenceBasisCatalog.All.Take(6).Select(x => x.Key).ToArray();
    private static readonly string[] GraphCodes = EvidenceBasisCatalog.All.Skip(6).Select(x => x.Key).ToArray();
    private static readonly string[] Charts = { "BoxPlot", "Histogram", "Line", "Area", "Funnel", "StackedBar" };
    private static readonly decimal[] Targets = { 95, 250, 40, 65, 25, 30 };
    private static string F(decimal n) => n.ToString("0.##", CultureInfo.InvariantCulture);
    private static string D(DateTime n) => n.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static Dictionary<string, string> Row(params (string Key, string Value)[] cells) => cells.ToDictionary(x => x.Key, x => x.Value);
    private static decimal? Rate(int n, int d) => ReportingMath.Percent(n, d);
    private static bool In(DateTime d, Period p) => d >= p.From && d < p.End;
    private static string Display(Evidence e) => e.Value.HasValue ? F(e.Value.Value) + (e.Unit == "%" ? "%" : "") : "N/A";
    private static Period? Resolve(DateTime? from, DateTime? to)
    {
        var today = DateTime.Today;
        if (from.HasValue != to.HasValue) return null;
        var a = from?.Date ?? new DateTime(today.Year, today.Month, 1);
        var b = to?.Date ?? today;
        return a < new DateTime(2000, 1, 1) || b < a || b > today || (b - a).Days >= 1825 ? null : new Period(a, b.AddDays(1));
    }
    // Branch attribution is based on the current customer branch; leads have no branch field.
    // Non-owner enterprise users without a branch fail closed. A signed branch claim is never overridden.
    private async Task<(bool Allowed, int? Branch)> ScopeAsync(TenantDbContext db, int? requested)
    {
        var tier = TenantTiers.Normalize(User.FindFirst("tier")?.Value);
        // Match the live subscription lookup used by ModuleAccess.
        var platform = HttpContext.RequestServices.GetService<PlatformDbContext>();
        if (platform != null)
        {
            try { var stored = await platform.Tenants.AsNoTracking().Where(t => t.Code == TenantCode).Select(t => t.TenantTier).FirstOrDefaultAsync(); if (!string.IsNullOrWhiteSpace(stored)) tier = TenantTiers.Normalize(stored); }
            catch (Exception ex) { HttpContext.RequestServices.GetService<ILogger<ReportingAnalyticsController>>()?.LogWarning(ex, "Using signed tier claim"); }
        }
        var activeAssignedBranch = BranchId.HasValue &&
            await db.Branches.AsNoTracking().AnyAsync(b => b.Id == BranchId && b.IsActive);
        if (!BranchScopePolicy.AllowsRequestedBranch(tier, Role, BranchId, activeAssignedBranch, requested))
            return (false, null);
        if (tier != TenantTiers.Enterprise) return (true, null);
        if (BranchId.HasValue && requested.HasValue && BranchId != requested) return (false, null);
        var branch = BranchId ?? requested;
        if (branch.HasValue && !await db.Branches.AnyAsync(b => b.Id == branch && b.IsActive)) return (false, null);
        db.RequestBranchId = branch;
        return (true, branch);
    }
    private static async Task<Data> Load(TenantDbContext db, Period p, int? branch)
    {
        var orders = db.PrintOrders.AsNoTracking().Where(o => o.OrderDate < p.End);
        if (branch.HasValue) orders = orders.Where(o => (o.BranchId ?? o.Customer.BranchId) == branch && o.Customer.BranchId == branch);
        var history = await orders.Select(o => new Order(o.Id, o.CustomerId, o.Customer.FullName, o.OrderDate, o.TotalAmount)).ToListAsync();
        var leads = await db.Leads.AsNoTracking()
            .Where(l => l.DateAdded >= p.From && l.DateAdded < p.End && (!branch.HasValue || l.BranchId == branch))
            .Select(l => new LeadRow(l.Id, l.DateAdded, l.Stage, l.Source)).ToListAsync();
        return new(history, leads, true, await ReportingFacts.ReadAsync(db, p.From, p.End, branch));
    }

    internal static List<Evidence> Calculate(Data data, Period p)
    {
        var result = new List<Evidence>();
        void Add(int index, decimal? value, List<Dictionary<string, string>> rows, string? title = null,
            string? key = null, string? band = null, decimal? overlay = null, string extra = "")
        {
            var def = EvidenceBasisCatalog.All[index];
            var unit = index switch { 1 or 6 or 8 => "₱", < 6 => "%", _ => "" };
            var note = value == null ? "Insufficient source records or inaccessible scope." :
                index < 6 ? $"Target ≥ {Targets[index]}{unit}. " + (value >= Targets[index] ? "Target met." : "Below target.") :
                "Inspect the source records before acting on this result.";
            result.Add(new(def.Key, title ?? def.Title, def.Formula + extra, def.ReportColumns, note, value, rows, unit, key, band, overlay));
        }
        Dictionary<string, string> OrderRow(Order o) => Row(("OrderId", o.Id.ToString()), ("CustomerId", o.CustomerId.ToString()),
            ("Customer", o.Customer), ("OrderDate", D(o.Date)), ("TotalAmount", F(o.Total)));
        Dictionary<string, string> LeadRecord(LeadRow l) => Row(("LeadId", l.Id.ToString()), ("Date", D(l.Date)), ("Stage", l.Stage), ("Source", l.Source));
        Dictionary<string, string> DeliveryRow(ReportingFacts.Delivery x) => Row(("OrderId", x.OrderId.ToString()),
            ("Confirmed", D(x.ConfirmedDate)), ("Promised", D(x.PromisedDate)), ("Delivered", D(x.DeliveredDate)));
        var deliveries = data.Facts.Deliveries;
        var orders = data.Orders.Where(o => In(o.Date, p)).OrderBy(o => o.Total).ThenBy(o => o.Id).ToList();
        var quotes = data.Facts.Quotes;
        var trailing = data.Orders.Where(o => o.Date >= p.End.AddMonths(-12) && o.Date < p.End).ToList();
        var customers = trailing.GroupBy(o => o.CustomerId).ToList();
        var members = data.Facts.Members;
        Add(0, Rate(deliveries.Count(x => x.DeliveredDate <= x.PromisedDate), deliveries.Count), deliveries.Select(DeliveryRow).ToList());
        Add(1, orders.Count == 0 ? null : Math.Round(orders.Average(o => o.Total), 2), orders.Select(OrderRow).ToList());
        Add(2, Rate(quotes.Count(q => q.OrderId.HasValue), quotes.Count), quotes.Select(q => Row(("QuoteId", q.Id.ToString()),
            ("CustomerId", q.CustomerId.ToString()), ("Issued", D(q.Issued)), ("OrderId", q.OrderId?.ToString() ?? ""))).ToList());
        Add(3, Rate(customers.Count(g => g.Count() >= 2), customers.Count), trailing.Select(OrderRow).ToList(), extra: $" from {D(p.End.AddMonths(-12))} through {D(p.To)}");
        Add(4, Rate(data.Leads.Count(l => l.Stage == "Converted"), data.Leads.Count), data.Leads.Select(LeadRecord).ToList());
        Add(5, Rate(members.Where(a => a.Redeemed.HasValue).Select(a => a.CustomerId).Distinct().Count(), members.Select(a => a.CustomerId).Distinct().Count()),
            members.Select(a => Row(("PromotionId", a.PromotionId.ToString()), ("CustomerId", a.CustomerId.ToString()), ("Redeemed", a.Redeemed.HasValue ? D(a.Redeemed.Value) : ""))).ToList());

        var values = orders.Select(o => o.Total).ToList();
        var days = deliveries.Select(x => (decimal)(x.DeliveredDate.Date - x.ConfirmedDate.Date).Days).OrderBy(x => x).ToList();
        foreach (var pct in new[] { 0, 25, 50, 75, 90, 99, 100 })
        {
            var label = "P" + pct;
            if (values.Count > 0) Add(6, ReportingMath.Quantile(values, pct / 100m), result[1].Rows, label, label, extra: " at " + label);
            if (days.Count > 0 && pct > 0 && pct < 100) Add(7, ReportingMath.Quantile(days, pct / 100m), result[0].Rows, label, label, "Percentile",
                extra: ". " + label + " is the continuous quantile of elapsed days across all deliveries.");
        }
        foreach (var g in deliveries.GroupBy(x => (x.DeliveredDate.Date - x.ConfirmedDate.Date).Days).OrderBy(g => g.Key))
            Add(7, g.Count(), g.Select(DeliveryRow).ToList(), g.Key + " d", "D" + g.Key, "Count", extra: $" = {g.Key} days");
        var first = data.Orders.GroupBy(o => o.CustomerId).Select(g => g.OrderBy(o => o.Date).ThenBy(o => o.Id).First()).ToList();
        var months = new List<(DateTime Start, DateTime End, decimal Sales)>();
        for (var a = p.From; a < p.End;)
        {
            var b = new DateTime(a.Year, a.Month, 1).AddMonths(1);
            if (b > p.End) b = p.End;
            months.Add((a, b, orders.Where(o => o.Date >= a && o.Date < b).Sum(o => o.Total)));
            a = b;
        }
        decimal center = (months.Count - 1) / 2m, mean = months.Average(m => m.Sales);
        decimal slope = months.Count < 2 ? 0 : months.Select((m, i) => (i - center) * (m.Sales - mean)).Sum() / months.Select((m, i) => (i - center) * (i - center)).Sum();
        for (int i = 0; i < months.Count; i++)
        {
            var (a, b, sales) = months[i];
            var label = a.ToString("yyyy-MM");
            var mom = i == 0 || months[i - 1].Sales == 0 ? "N/A" : F(100 * (sales - months[i - 1].Sales) / months[i - 1].Sales) + "%";
            bool Inside(Order o) => o.Date >= a && o.Date < b;
            Add(8, sales, orders.Where(Inside).Select(OrderRow).ToList(), label, label, mom, mean + slope * (i - center), $". {label} MoM {mom}");
            var newBuyers = first.Where(Inside).Select(OrderRow).ToList();
            Add(9, newBuyers.Count, newBuyers, label, label);
        }
        if (!data.LeadsAvailable) return result;
        var stages = new List<string> { "New", "Contacted", "Qualified", "Quoted", "Converted" };
        if (data.Leads.Any(l => l.Stage == "Interested")) stages.Insert(2, "Interested");
        foreach (var stage in stages)
        {
            var group = data.Leads.Where(l => l.Stage == stage).Select(LeadRecord).ToList();
            Add(10, group.Count, group, stage, stage, extra: ". Stage = " + stage);
        }
        foreach (var source in data.Leads.GroupBy(l => l.Source).OrderBy(g => g.Key))
            foreach (var outcome in new[] { "Converted", "Lost", "Active" })
            {
                var group = source.Where(l => (l.Stage is "Converted" or "Lost" ? l.Stage : "Active") == outcome).Select(LeadRecord).ToList();
                Add(11, group.Count, group, source.Key, source.Key + "|" + outcome, outcome, extra: $". {source.Key} / {outcome}");
            }
        return result;
    }
    private static string Metadata(Evidence e, Period p, int? branch) => JsonSerializer.Serialize(new { basisKey = e.Code, basisDefinitionVersion = 3, key = e.Key, from = D(p.From), to = D(p.To), branchId = branch, formula = e.Formula });
    [HttpGet]
    public async Task<ActionResult<DashboardDataDto>> Get(DateTime? from, DateTime? to, int? branchId)
    {
        var p = Resolve(from, to); if (p == null) return BadRequest("Invalid date range (both dates, maximum 1825 days, no future dates).");
        var lease = await GetLeaseAsync(); var scope = await ScopeAsync(lease.Db, branchId); if (!scope.Allowed) return Forbid();
        HttpContext.RequestServices.GetService<ILogger<ReportingAnalyticsController>>()?.LogInformation("Reporting tenant {TenantCode}, database {Database}, mode {Mode}", TenantCode, lease.Db.Database.GetDbConnection().Database, lease.Mode);
        var data = await Load(lease.Db, p, scope.Branch); var all = Calculate(data, p);
        var prev = new Period(p.From - (p.End - p.From), p.From); var previous = Calculate(await Load(lease.Db, prev, scope.Branch), prev);
        var scopeName = scope.Branch.HasValue ? await lease.Db.Branches.Where(b => b.Id == scope.Branch).Select(b => b.Name).SingleAsync()
            : IsEnterpriseTenant ? "All branches + unassigned" : "Single site";
        var dto = new DashboardDataDto { BranchId = scope.Branch, Scope = scopeName, TenantCode = TenantCode, DatabaseMode = lease.Mode, IsOfflineFallback = lease.IsFallback, Period = p.Label, Range = new DashboardRangeDto { From = p.From, To = p.To, PreviousFrom = prev.From, PreviousTo = prev.To, Label = p.Label } };
        foreach (var code in KpiCodes)
        {
            var e = all.Single(x => x.Code == code);
            var old = previous.Single(x => x.Code == code);
            var comparable = e.Value.HasValue && old.Value.HasValue;
            dto.Kpis.Add(new DashboardKpiDto
            {
                KpiCode = code, Title = e.Title, Value = e.Value ?? 0, IsAvailable = e.Value.HasValue,
                PreviousValue = old.Value ?? 0,
                TrendDirection = !comparable ? "Unavailable" : e.Value > old.Value ? "Up" : e.Value < old.Value ? "Down" : "Flat",
                DeltaPercent = comparable && old.Value != 0 ? Math.Round((e.Value!.Value-old.Value!.Value)/Math.Abs(old.Value.Value)*100,2) : null,
                Unit = e.Unit, Period = p.Label, Description = e.Formula, BusinessImplication = e.Implication,
                DrilldownJson = Metadata(e,p,scope.Branch), IsGauge = code == KpiCodes[0],
                Sparkline = code==KpiCodes[1] ? data.Orders.Where(o=>In(o.Date,p)).GroupBy(o=>o.Date.Date)
                    .OrderBy(g=>g.Key).Select(g=>g.Average(o=>o.Total)).ToList() : new(),
                HigherIsBetter = true, Target = Targets[Array.IndexOf(KpiCodes,code)]
            });
        }
        for (int i = 0; i < GraphCodes.Length; i++)
        {
            var code = GraphCodes[i];
            var def = EvidenceBasisCatalog.All[i + 6];
            var graph = new DashboardGraphDto
            {
                GraphCode = code,
                Title = def.Title,
                ChartType = Charts[i],
                KpiCode = KpiCodes[new[] { 1, 0, 1, 3, 4, 4 }[i]],
                Subtitle = p.Label,
                Description = def.Formula
            };
            foreach (var e in all.Where(x => x.Code == code))
                graph.Points.Add(new DashboardPointDto
                {
                    Label = e.Title,
                    Value = e.Value ?? 0,
                    Band = e.Band,
                    SecondaryValue = e.Overlay,
                    Description = e.Formula,
                    BusinessImplication = e.Implication,
                    DrilldownJson = Metadata(e, p, scope.Branch),
                    EvidenceKey = e.Key,
                    TriggerKpiCode = graph.KpiCode
                });
            dto.Graphs.Add(graph);
        }
        for (int i = 0; i < KpiCodes.Length; i++) { var e = all.Single(x => x.Code == KpiCodes[new[] { 1, 0, 2, 3, 4, 5 }[i]]); dto.Reports.Add(new DashboardReportDto { ReportCode = "R" + (i + 1), Title = e.Title + " Report", Summary = e.Formula, Value = Display(e), BusinessImplication = e.Implication, GeneratedAt = DateTime.UtcNow, DrilldownJson = Metadata(e, p, scope.Branch) }); }
        return dto;
    }
    internal static List<Dictionary<string,string>> SupportingRows(List<Evidence> points)
    {
        // Percentiles share the population. Histogram bins and overlay also refer to the same orders.
        if (points[0].Code=="G2")
            return points.SelectMany(e=>e.Rows).DistinctBy(row=>row["OrderId"]).ToList();
        return points.SelectMany(e=>e.Rows).Distinct().ToList();
    }

    private static string Derivation(string code,Period p,int? branch)
    {
        string query=code switch
        {
            "KPI_FULFILLMENT" or "G2" => "DeliveryEvents d JOIN PrintOrders o ON o.Id=d.OrderId JOIN Customers c ON c.Id=o.CustomerId WHERE d.DeliveredDate>=@from AND d.DeliveredDate<@end",
            "KPI_AOV" or "G1" or "G3" => "PrintOrders o JOIN Customers c ON c.Id=o.CustomerId WHERE o.OrderDate>=@from AND o.OrderDate<@end",
            "KPI_QUOTE" => "Quotations q JOIN Customers c ON c.Id=q.CustomerId LEFT JOIN PrintOrders o ON o.Id=q.OrderId AND o.CustomerId=q.CustomerId" + (branch.HasValue ? " AND COALESCE(o.BranchId,c.BranchId)=" + branch : "") + " WHERE q.Issued>=@from AND q.Issued<@end",
            "KPI_RETENTION" => "PrintOrders o JOIN Customers c ON c.Id=o.CustomerId WHERE o.OrderDate>=DATEADD(month,-12,@end) AND o.OrderDate<@end",
            "KPI_LEAD_CONVERSION" or "G5" or "G6" => "Leads l WHERE l.DateAdded>=@from AND l.DateAdded<@end",
            "KPI_REDEMPTION" => "PromotionAudience a JOIN Promotions p ON p.Id=a.PromotionId JOIN Customers c ON c.Id=a.CustomerId WHERE p.ValidFrom<@end AND p.ValidTo>=@from",
            "G4" => "PrintOrders o JOIN Customers c ON c.Id=o.CustomerId WHERE o.OrderDate<@end",
            _ => throw new ArgumentException(nameof(code))
        };
        if(branch.HasValue)
        {
            if (code is "G5" or "G6" or "KPI_LEAD_CONVERSION") query += " AND l.BranchId=" + branch;
            else
            {
                query += " AND c.BranchId=" + branch;
                if (code == "KPI_REDEMPTION") query += " AND p.BranchId=" + branch;
                else if (code != "KPI_QUOTE") query += " AND COALESCE(o.BranchId,c.BranchId)=" + branch;
            }
        }
        return query.Replace("@from","'"+D(p.From)+"'").Replace("@end","'"+D(p.End)+"'") + (code switch
        {
            "G4"=>" • ROW_NUMBER by CustomerId ordered by OrderDate, Id. Keep row 1 in the selected window.",
            "G3"=>" • MoM = 100 × (current − previous) / previous. No prior or zero gives N/A. Trend uses least squares.",
            "G2"=>" • DATEDIFF(day,ConfirmedDate,DeliveredDate). Percentiles use linear interpolation at (N−1) × p.",
            "KPI_REDEMPTION"=>" • Redeemed must fall inside the promotion dates and before the exclusive report end.",
            _=>""
        });
    }

    [HttpGet("drilldown")]
    public async Task<ActionResult<DashboardDrilldownDto>> Drilldown(string code, string? kind, string? key, DateTime? from, DateTime? to, int? branchId)
    {
        var p = Resolve(from, to); if (p == null) return BadRequest("Invalid date range.");
        var db = await GetDbAsync(); var scope = await ScopeAsync(db, branchId); if (!scope.Allowed) return Forbid();
        if (IsPrimary(code)) return await PrimaryEvidence(db,p,scope.Branch,code,key,kind);
        kind ??= KpiCodes.Contains(code) ? "K" : "G";
        if (kind != "K" && kind != "G" && kind != "R") return BadRequest("Unknown evidence kind.");
        if ((kind == "K" && !KpiCodes.Contains(code)) || (kind == "G" && !GraphCodes.Contains(code))) return BadRequest("Evidence kind and code do not match.");
        if (kind != "G" && !string.IsNullOrEmpty(key)) return BadRequest("Only graph evidence supports a point key.");
        var original = code; if (kind == "R" && code.Length == 2 && code[0] == 'R' && code[1] >= '1' && code[1] <= '6') code = KpiCodes[new[] { 1, 0, 2, 3, 4, 5 }[code[1] - '1']];
        if (kind == "R" && original == code) return BadRequest("Unknown report code.");
        if (!KpiCodes.Contains(code) && !GraphCodes.Contains(code)) return BadRequest("Unknown evidence code.");
        var all = Calculate(await Load(db, p, scope.Branch), p); var selected = all.Where(e => e.Code == code && (string.IsNullOrEmpty(key) || e.Key == key)).ToList();
        if (selected.Count == 0) return NotFound("No matching evidence in authorized scope.");
        var rows = SupportingRows(selected);
        var single = !string.IsNullOrEmpty(key) || kind != "G" ? selected[0] : null;
        var definition = EvidenceBasisCatalog.All.Single(x => x.Key == code);
        var total = single != null ? Display(single) : code=="G3" ? "₱"+F(selected.Sum(e=>e.Value??0)) : rows.Count+" supporting records";
        var description = (single==null ? definition.Formula : single.Formula) + Environment.NewLine +
            Derivation(code,p,scope.Branch);
        var interpretation = (Observation: $"{definition.Title} • {key ?? p.Label} • {total}",
            Implication: single?.Implication ?? "Open a point to examine its contributing records.",
            Action: rows.Count == 0 ? "Check source coverage before making a decision." : "Compare with the prior period and review the supporting records.");
        var dto = new DashboardDrilldownDto { Code = original, Kind = kind ?? "G", Title = single?.Title ?? definition.Title, From = p.From, To = p.To, RangeLabel = p.Label, FormulaText = description + "\n" + p.Label + " | " + (scope.Branch.HasValue ? "Customer branch " + scope.Branch : "All authorized branches"), SourceTables = selected[0].Source.Split(',').Select(s => s.Trim()).ToList(), AnalysisText = interpretation.Observation, ImplicationText = interpretation.Implication, RecommendedAction = interpretation.Action, FinalValue = total, SelectionLabel = single?.Key, SelectionValue = single?.Value, RowCount = rows.Count, ReconcilesWith = "Live calculation; data may change between requests.", BasisDefinitionVersion = 3, BranchId = scope.Branch };
        dto.Columns = rows.SelectMany(r => r.Keys).Distinct().Select(k => new DrilldownColumnDto { Name = k, Header = k }).ToList(); dto.Rows = rows.Select(r => new DrilldownRowDto { Cells = r }).ToList(); dto.Totals = selected.Select(e => new DrilldownTotalDto { Label = e.Code == "G6" ? e.Key : e.Title, Value = Display(e) }).ToList(); return dto;
    }
    [HttpGet("orders/{id:int}")]
    [ModuleAccess(Modules.PrintOrderManagement)]
    public async Task<ActionResult<TransactionDetail>> OrderDetail(int id, int? branchId)
    {
        var db = await GetDbAsync();
        var scope = await ScopeAsync(db, branchId);
        if (!scope.Allowed) return Forbid();
        var query = db.PrintOrders.AsNoTracking().Where(o => o.Id == id);
        if (scope.Branch.HasValue) query = query.Where(o => (o.BranchId ?? o.Customer.BranchId) == scope.Branch && o.Customer.BranchId == scope.Branch);
        var o = await query.Include(x => x.Customer).Include(x => x.Items).Include(x => x.Payments).AsSplitQuery().SingleOrDefaultAsync();
        if (o == null) return NotFound();
        var detail = new TransactionDetail
        {
            Title = o.OrderNumber,
            CustomerId = o.CustomerId,
            Customer = o.Customer.FullName,
            Summary = $"{o.Customer.FullName} • {D(o.OrderDate)} • {o.Status} • {o.PaymentStatus} • ₱{F(o.TotalAmount)}"
        };
        detail.Sections["Order"] = new(){Row(("Order",o.OrderNumber),("Customer",o.Customer.CustomerCode),
            ("Due",o.DueDate?.ToString("yyyy-MM-dd")??""),("Subtotal",F(o.Subtotal)),("Discount",F(o.Discount)),
            ("Paid",F(o.AmountPaid)),("Method",o.FulfillmentMethod),("Notes",o.Notes))};
        detail.Sections["Line items"] = o.Items.Select(x => Row(("Service", x.ServiceName), ("Specification", x.Specification),
            ("Quantity", x.Quantity.ToString()), ("Unit price", F(x.UnitPrice)), ("Total", F(x.LineTotal)))).ToList();
        detail.Sections["Payments"] = o.Payments.Select(x => Row(("Date", D(x.PaymentDate)), ("Amount", F(x.Amount)),
            ("Method", x.Method), ("Reference", x.ReferenceNo), ("Received by", x.ReceivedBy))).ToList();
        await AppendAudit(detail, "PrintOrder", id, "Order " + o.OrderNumber);
        return detail;
    }

    [HttpGet("leads/{id:int}")]
    [ModuleAccess(Modules.LeadPipelineManagement)]
    public async Task<ActionResult<TransactionDetail>> LeadDetail(int id, int? branchId)
    {
        var db = await GetDbAsync();
        var scope = await ScopeAsync(db, branchId);
        if (!scope.Allowed) return Forbid();
        var l = await db.Leads.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id);
        if (l == null) return NotFound();
        var detail = new TransactionDetail { Title = "Lead #" + id, Summary = l.FullName + " • " + l.Stage + " • " + l.Source };
        detail.Sections["Lead"] = new(){Row(("Added",D(l.DateAdded)),("Contact",l.Contact),("Interest",l.ServiceInterest),
            ("Notes",l.Notes),("Recorded by",l.RecordedBy))};
        await AppendAudit(detail, "Lead", id, "Lead #" + id);
        return detail;
    }

    private async Task AppendAudit(TransactionDetail detail, string entity, int id, string prefix)
    {
        var platform = HttpContext.RequestServices.GetRequiredService<PlatformDbContext>();
        var tier = await platform.Tenants.Where(x => x.Code == TenantCode).Select(x => x.TenantTier).FirstOrDefaultAsync();
        if (!FeatureAccess.CanAccess(Role, tier, Modules.AuditLog)) return;
        var events = await platform.AuditLogs.AsNoTracking().Where(x => x.TenantCode == TenantCode && x.Entity == entity &&
            (x.EntityId == id || (x.EntityId == 0 && (x.Details.StartsWith(prefix + " ") || x.Details.StartsWith(prefix + ":")))))
            .OrderByDescending(x => x.Timestamp).Select(x => new { x.Timestamp, x.Username, x.Action, x.Details }).ToListAsync();
        detail.Sections["Audit trail"] = events.Select(x => Row(("Time", x.Timestamp.ToString("s")), ("User", x.Username),
            ("Action", x.Action), ("Details", x.Details))).ToList();
    }

    [HttpGet("reports/{code}")]
    public Task<ActionResult<DashboardDrilldownDto>> Report(string code, DateTime? from, DateTime? to, int? branchId) => Drilldown(code, "R", null, from, to, branchId);
}
