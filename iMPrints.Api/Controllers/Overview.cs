using iMPrints.Api.Filters;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Entities;
using iMPrints.Domain.Security;
using iMPrints.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text.RegularExpressions;
using Cells = System.Collections.Generic.Dictionary<string, string>;

namespace iMPrints.Api.Controllers;

public partial class ReportingAnalyticsController
{
    internal record Sale(int OrderId, string Service, int Quantity, decimal Net);
    internal record Rating(int Id, int CustomerId, DateTime Date, int Score, string Type, int? OrderId = null);
    internal record MachineTime(int Id, string Name, int Minutes);
    internal record Journey(int Id, DateTime At, string Stage);
    internal record Population(Data Data, List<Sale> Sales, List<Rating> Ratings, List<MachineTime> Machines,
        int Down, int Critical, List<Journey> Events, decimal? Target);
    private static bool IsPrimary(string code) => code is { Length: 2 } && code[0] is 'V' or 'M' or 'S' && code[1] is >= '1' and <= '6';

    private async Task<Population> PopulationAsync(TenantDbContext db, Period p, int? branch)
    {
        var data = await Load(db, p, branch);
        var completed = db.PrintOrders.AsNoTracking().Where(o => o.Status == "Completed" && o.OrderDate < p.End);
        if (branch.HasValue) completed = completed.Where(o => (o.BranchId ?? o.Customer.BranchId) == branch && o.Customer.BranchId == branch);
        var orders = await completed.Select(o => new Order(o.Id, o.CustomerId, o.Customer.FullName, o.OrderDate, o.TotalAmount)).ToListAsync();
        var lines = await (from l in db.PrintOrderItems.AsNoTracking()
                           join o in completed on l.PrintOrderId equals o.Id
                           where o.OrderDate >= p.From
                           select new { l.PrintOrderId, l.ServiceName, l.Quantity, l.LineTotal, o.TotalAmount }).ToListAsync();
        var sales = new List<Sale>();
        foreach (var g in lines.GroupBy(x => x.PrintOrderId))
        {
            decimal sum = g.Sum(x => x.LineTotal), remaining = g.First().TotalAmount;
            var sorted = g.OrderBy(x => x.LineTotal).ThenBy(x => x.ServiceName).ToList();
            for (int i = 0; i < sorted.Count; i++)
            {
                var l = sorted[i];
                var net = i == sorted.Count - 1 ? remaining : sum == 0 ? 0 : Math.Round(l.TotalAmount * l.LineTotal / sum, 2);
                remaining -= net;
                sales.Add(new(g.Key, l.ServiceName, l.Quantity, net));
            }
        }
        var ratings = await db.ReturnFeedbacks.AsNoTracking().Where(r => r.DateRecorded >= p.From && r.DateRecorded < p.End && r.PrintOrderId != null && r.PrintOrder.CustomerId == r.CustomerId && r.PrintOrder.Status != "Cancelled" && r.PrintOrder.OrderDate.Date <= r.DateRecorded.Date &&
            (r.PrintOrder.BranchId ?? r.PrintOrder.Customer.BranchId) == (r.BranchId ?? r.Customer.BranchId) &&
            (!branch.HasValue || ((r.BranchId ?? r.Customer.BranchId) == branch && r.Customer.BranchId == branch))).Select(r => new Rating(r.Id, r.CustomerId, r.DateRecorded, r.Rating, r.Type, r.PrintOrderId)).ToListAsync();
        var machines = await db.Equipment.AsNoTracking().Where(m => !branch.HasValue || m.BranchId == branch)
            .Select(m => new { m.Id, m.Name, m.Status }).ToListAsync();
        var minutes = await db.MaintenanceRecords.AsNoTracking().Where(x => x.StartedAt >= p.From && x.StartedAt < p.End &&
            (!branch.HasValue || x.Equipment.BranchId == branch)).GroupBy(x => x.EquipmentId).Select(g => new { Id = g.Key, Minutes = g.Sum(x => x.DowntimeMinutes) }).ToDictionaryAsync(x => x.Id, x => x.Minutes);
        int stock = await db.InventoryItems.CountAsync(x => (!branch.HasValue || x.BranchId == branch) && x.QuantityOnHand <= x.ReorderLevel);
        var events = new List<Journey>();
        if (data.Leads.Count > 0)
        {
            var platform = HttpContext.RequestServices.GetRequiredService<PlatformDbContext>();
            var logs = await platform.AuditLogs.AsNoTracking().Where(x => x.TenantCode == TenantCode && x.Entity == "Lead" && x.Timestamp >= p.From && x.Timestamp < p.End && x.Action == "Update")
                .Select(x => new { x.Timestamp, x.Details }).ToListAsync();
            foreach (var log in logs)
            {
                var match = Regex.Match(log.Details ?? "", @"^Lead #(\d+) stage .+ -> (\w+)$");
                if (match.Success && int.TryParse(match.Groups[1].Value, out int lead) && data.Leads.Any(l => l.Id == lead))
                    events.Add(new(lead, log.Timestamp, match.Groups[2].Value));
            }
        }
        var config = HttpContext.RequestServices.GetRequiredService<IConfiguration>();
        var target = config.GetValue<decimal?>($"Reporting:RevenueTargets:{TenantCode}:{branch?.ToString() ?? "All"}:{p.From:yyyyMMdd}-{p.To:yyyyMMdd}");
        return new(data with { Orders = orders }, sales, ratings, machines.Select(m => new MachineTime(m.Id, m.Name, minutes.GetValueOrDefault(m.Id))).ToList(),
            machines.Count(m => m.Status == "Down"), stock, events, target);
    }

    [HttpGet("overview")]
    public async Task<ActionResult<ReportOverview>> Overview(DateTime? from, DateTime? to, int? branchId)
    {
        var p = Resolve(from, to); if (p == null) return BadRequest("Invalid date range.");
        var db = await GetDbAsync(); var scope = await ScopeAsync(db, branchId); if (!scope.Allowed) return Forbid();
        var model = BuildOverview(await PopulationAsync(db, p, scope.Branch), p, null, null).Overview;
        model.BranchId = scope.Branch;
        model.Scope = scope.Branch.HasValue
            ? await db.Branches.Where(b => b.Id == scope.Branch).Select(b => b.Name).SingleAsync()
            : IsEnterpriseTenant ? "All branches + unassigned" : "Single site";
        return model;
    }

    private async Task<ActionResult<DashboardDrilldownDto>> PrimaryEvidence(TenantDbContext db, Period p, int? branch, string code, string? key, string? kind)
    {
        if (kind != (code.StartsWith("M") ? "K" : "G") || (kind == "K" && !string.IsNullOrEmpty(key))) return BadRequest();
        var result = BuildOverview(await PopulationAsync(db, p, branch), p, code, key).Detail;
        if (result == null) return NotFound("Selection no longer exists.");
        result.BranchId = branch;
        result.FormulaText += "\n" + p.Label + " • " + (branch.HasValue ? "Branch " + branch : "All branches");
        var platform = HttpContext.RequestServices.GetRequiredService<PlatformDbContext>();
        var tier = await platform.Tenants.Where(t => t.Code == TenantCode).Select(t => t.TenantTier).FirstOrDefaultAsync();
        result.CanPropose = result.Balanced && result.RowCount > 0 && result.SelectionValue.HasValue && code != "M6" && !code.StartsWith("S") &&
            (kind == "K" || !string.IsNullOrEmpty(key)) && int.TryParse(User.FindFirst("uid")?.Value, out var actor) && actor > 0 &&
            (Role == Roles.AdminOwner || Role == Roles.Manager || Role == Roles.Branch && IsEnterpriseTenant) && tier != null && FeatureAccess.CanAccess(Role, tier, Modules.PromotionsRetentionsManagement) &&
            ((TenantTiers.Normalize(tier) == TenantTiers.Enterprise) == branch.HasValue);
        return result;
    }

    [HttpGet("customers/{id:int}/history")]
    [ModuleAccess(Modules.PrintOrderManagement)]
    public async Task<ActionResult<List<Cells>>> History(int id, int? branchId)
    {
        var db = await GetDbAsync(); var scope = await ScopeAsync(db, branchId); if (!scope.Allowed) return Forbid();
        var rows = await db.PrintOrders.AsNoTracking().Where(o => o.CustomerId == id && (!scope.Branch.HasValue || ((o.BranchId ?? o.Customer.BranchId) == scope.Branch && o.Customer.BranchId == scope.Branch)))
            .OrderByDescending(o => o.OrderDate).Select(o => new { o.Id, o.OrderNumber, o.OrderDate, o.TotalAmount, o.Status }).ToListAsync();
        return rows.Select(o => Row(("OrderId", o.Id.ToString()), ("Order", o.OrderNumber), ("Date", D(o.OrderDate)), ("Status", o.Status), ("Revenue", F(o.TotalAmount)))).ToList();
    }

    internal static (ReportOverview Overview, DashboardDrilldownDto? Detail) BuildOverview(Population input, Period p, string? wanted, string? selected)
    {
        var board = new ReportOverview();
        DashboardDrilldownDto? detail = null;
        var data = input.Data;
        var orders = data.Orders.Where(o => In(o.Date, p)).ToList();
        var leads = data.Leads;
        var revenue = orders.Sum(o => o.Total);
        var customers = orders.GroupBy(o => o.CustomerId).Select(g => new { Id = g.Key, Name = g.First().Customer, Count = g.Count(), Total = g.Sum(o => o.Total), Days = (p.To - g.Max(o => o.Date).Date).Days })
            .OrderByDescending(x => x.Total).ThenBy(x => x.Id).ToList();
        var months = new List<DateTime>();
        for (var m = new DateTime(p.From.Year, p.From.Month, 1); m < p.End; m = m.AddMonths(1)) months.Add(m);
        string Month(DateTime date) => date.ToString("yyyy-MM", CultureInfo.InvariantCulture);
        string Cash(decimal n) => "₱" + n.ToString("N2", CultureInfo.InvariantCulture);
        string Brief(decimal n) => n >= 1000000 ? "₱" + (n / 1000000).ToString("0.##") + "M" : n >= 10000 ? "₱" + (n / 1000).ToString("0.#") + "K" : Cash(n);
        string Pct(decimal? x) => x.HasValue ? x.Value.ToString("0.#", CultureInfo.InvariantCulture) + "%" : "N/A";
        decimal? Share(decimal n) => revenue == 0 ? null : 100 * n / revenue;
        Cells OrderCells(Order o) => Row(("OrderId", o.Id.ToString()), ("CustomerId", o.CustomerId.ToString()), ("Customer", o.Customer), ("Date", D(o.Date)), ("Revenue", F(o.Total)));
        Cells LeadCells(LeadRow l) => Row(("LeadId", l.Id.ToString()), ("Date", D(l.Date)), ("Source", l.Source), ("Stage", l.Stage));
        ReportVisual Card(string code, string basis, string display, string caption, decimal? level = null)
        {
            var card = new ReportVisual
            {
                Code = code,
                Basis = basis,
                Title = EvidenceBasisCatalog.Find(code[0] == 'V' ? "Graph" : "KPI", code)!.Title,
                Display = display,
                Caption = caption,
                Level = level,
                Note = ""
            };
            board.Cards.Add(card); return card;
        }
        void Mark(ReportVisual card, string key, string label, decimal value, decimal? secondary = null, string band = "", string note = "") =>
            card.Points.Add(new() { EvidenceKey = key, Label = label, Value = value, SecondaryValue = secondary, Band = band, Description = note });
        void Detail(ReportVisual card, string? key, string title, decimal? value, List<Cells> rows, string formula, string sources,
            string analysis, string implication, string action, string measure = "Count", string? group = null)
        {
            if (card.Code != wanted || !string.Equals(selected ?? "", key ?? "", StringComparison.Ordinal)) return;
            decimal Sum(string col) => rows.Sum(r => decimal.Parse(r[col], CultureInfo.InvariantCulture));
            decimal? computed = measure switch
            {
                "Units" => Sum("Quantity"),
                "Minutes" => Sum("Downtime"),
                "Revenue" => Sum("Revenue"),
                "Net" => Sum("Change"),
                "Delivery" => Rate(rows.Count(r => r["On time"] == "Yes"), rows.Count),
                "Repeat" => Rate(rows.Count(r => int.Parse(r["Orders"]) >= 2), rows.Count),
                "Converted" => Rate(rows.Count(r => r["Stage"] == "Converted"), rows.Count),
                "Rating" => rows.Count > 0 ? Sum("Rating") / rows.Count : null,
                "Health" => rows.Count > 0 ? 100m * (1 - Sum("Downtime") / Sum("Capacity")) : null,
                _ => rows.Count
            };
            bool ok = rows.Count > 0 && value.HasValue && computed.HasValue && Math.Round(value.Value, 4) == Math.Round(computed.Value, 4);
            string final = value == null ? "N/A" : measure == "Revenue" ? Cash(value.Value) : measure is "Count" or "Net" or "Rating" or "Units" or "Minutes" ? F(value.Value) : Pct(value);
            detail = new()
            {
                Code = card.Code,
                Title = title,
                Kind = card.Code[0] == 'V' ? "G" : "K",
                From = p.From,
                To = p.To,
                RangeLabel = p.Label,
                SelectionValue = value,
                SelectionLabel = key,
                Visual = card,
                FormulaText = formula,
                SourceTables = sources.Split(',').ToList(),
                AnalysisText = analysis,
                ImplicationText = implication,
                RecommendedAction = action,
                RowCount = rows.Count,
                Rows = rows.Select(r => new DrilldownRowDto { Cells = r }).ToList(),
                Columns = rows.SelectMany(r => r.Keys).Distinct().Select(k => new DrilldownColumnDto { Name = k, Header = k }).ToList(),
                FinalValue = final,
                GroupTotal = group ?? final,
                BasisDefinitionVersion = EvidenceBasisCatalog.Find(card.Code.StartsWith("V") ? "Graph" : "KPI", card.Code)?.Version ?? 3,
                Balanced = ok,
                ReconcilesWith = ok ? $"✓  Table result {final} matches the selection" : rows.Count == 0 ? "No supporting observations in this period." : "Check the source records before using this result."
            };
        }

        var prior = data.Orders.Where(o => o.Date >= p.From - (p.End - p.From) && o.Date < p.From).Sum(o => o.Total);
        var r = Card("M1", "Revenue", Brief(revenue), input.Target > 0 ? "Target " + Brief(input.Target.Value) : "Target N/A • not set", input.Target > 0 ? 100 * revenue / input.Target : null);
        r.Note = prior > 0 ? Pct(100 * (revenue - prior) / prior) : "Growth N/A";
        var deliveries = data.Facts.Deliveries;
        var ontime = Rate(deliveries.Count(d => d.DeliveredDate <= d.PromisedDate), deliveries.Count);
        var d = Card("M2", "Delivery", Pct(ontime), deliveries.Count == 0 ? "No delivery records" : $"Avg turnaround {deliveries.Average(x => (x.DeliveredDate - x.ConfirmedDate).TotalDays):0.#} days", ontime);
        var repeat = Rate(customers.Count(c => c.Count > 1), customers.Count);
        var atRisk = data.Orders.GroupBy(o => o.CustomerId).Count(g => (p.To - g.Max(o => o.Date).Date).Days >= 90);
        var rep = Card("M3", "Repeat", Pct(repeat), atRisk + " customers at risk", repeat);
        var converted = Rate(leads.Count(l => l.Stage == "Converted"), leads.Count);
        var responses = (from l in leads join e in input.Events on l.Id equals e.Id where e.Stage == "Contacted" && e.At >= l.Date group (e.At - l.Date).TotalHours by l.Id into g select g.Min()).ToList();
        var lead = Card("M4", "Conversion", Pct(converted), !data.LeadsAvailable ? "No branch attribution" : responses.Count > 0 ? $"Response time {responses.Average():0.#} h" : "Response N/A • no contact log", converted);
        var ratings = input.Ratings.Where(x => x.Score is >= 1 and <= 5).ToList();
        decimal? rating = ratings.Count > 0 ? ratings.Average(x => (decimal)x.Score) : null;
        int returns = input.Ratings.Count(x => x.Type == "Return");
        var sat = Card("M5", "Feedback", rating?.ToString("0.0") ?? "N/A", orders.Count == 0 ? "Return rate N/A" : Pct(Rate(returns, orders.Count)) + " returns / orders", rating);
        for (int i = 1; i <= 5; i++) Mark(sat, i.ToString(), i.ToString(), ratings.Count(x => x.Score == i));
        int capacity = (p.End - p.From).Days * 1440;
        decimal? uptime = input.Machines.Count == 0 ? null : 100m * (1 - input.Machines.Sum(x => (decimal)Math.Clamp(x.Minutes, 0, capacity)) / (capacity * (decimal)input.Machines.Count));
        var health = Card("M6", "Production", Pct(uptime), $"{input.Critical} critical stock · {input.Down} down", uptime);
        Mark(health, "machines", "Machines", input.Machines.Count - input.Down);
        Mark(health, "critical", "Low stock", input.Critical);
        Mark(health, "down", "Down", input.Down);

        const string orderFormula = "Completed PrintOrders by OrderDate in the inclusive period, joined to Customers by CustomerId. Net of recorded discounts.";
        var trend = Card("V1", "Revenue", Brief(revenue), "");
        decimal? last = null;
        foreach (var m in months)
        {
            var bucket = orders.Where(o => Month(o.Date) == Month(m)).ToList();
            var sum = bucket.Sum(o => o.Total);
            var growth = last > 0 ? Pct(100 * (sum - last.Value) / last.Value) : "N/A";
            trend.Note = (last > 0 && sum > last ? "+" : "") + growth + " MoM";
            Mark(trend, Month(m), m.ToString("MMM"), sum, note: Cash(sum));
            Mark(r, Month(m), m.ToString("MMM"), sum);
            var monthly = bucket.GroupBy(o => o.CustomerId).ToList();
            if (monthly.Count > 0) Mark(rep, Month(m), m.ToString("MMM"), Rate(monthly.Count(x => x.Count() > 1), monthly.Count)!.Value);
            if (wanted == "V1" && selected == Month(m)) Detail(trend, selected, m.ToString("MMMM yyyy"), sum, bucket.Select(OrderCells).ToList(), orderFormula + " Sum TotalAmount by order month.", "PrintOrders,Customers",
                $"{bucket.Count} completed orders contributed {Cash(sum)}.\nShare of period sales: {Pct(Share(sum))}.\nChange from previous displayed month: {growth}.",
                $"The two displayed month boundaries may cover partial periods.", "Compare order frequency and order size for the same calendar days.", "Revenue");
            last = sum;
        }
        foreach (var card in new[] { r, trend }) if (wanted == card.Code && string.IsNullOrEmpty(selected))
            Detail(card, null, card.Title, revenue, orders.Select(OrderCells).ToList(), orderFormula + " Growth compares the preceding equal duration. Target is configured per tenant, scope and exact dates.", "PrintOrders,Customers",
                $"{orders.Count} orders from {customers.Count} customers generated {Cash(revenue)}.\nPrevious window: {Cash(prior)}. Change: {r.Note}.\n{r.Caption}.",
                r.Level.HasValue ? Pct(r.Level) + " of the target has been reached." : "No configured target for this range.", "Inspect the largest service contributors before adjusting the sales plan.", "Revenue");
        if (wanted == "M2") Detail(d, null, d.Title, ontime, deliveries.Select(x => Row(("OrderId", x.OrderId.ToString()), ("Promised", D(x.PromisedDate)), ("Delivered", D(x.DeliveredDate)), ("On time", x.DeliveredDate <= x.PromisedDate ? "Yes" : "No"))).ToList(),
            "On-time deliveries divided by all actual deliveries in range. Compare delivered and promised calendar dates.", "DeliveryEvents,PrintOrders", $"{deliveries.Count} deliveries. {d.Caption}.",
            $"{deliveries.Count(x => x.DeliveredDate > x.PromisedDate)} deliveries missed their promise.", "Check the late orders against production handoff dates.", "Delivery");
        if (wanted == "M4") Detail(lead, null, lead.Title, converted, leads.Select(LeadCells).ToList(), "Current Converted status among leads created in range. Response is time to first documented contact.", "Leads,AuditLogs",
            $"{leads.Count(x => x.Stage == "Converted")} conversions among {leads.Count} leads. {lead.Caption}.", $"{leads.Count(l => l.Stage == "Lost")} leads are marked lost.", "Compare source mix and first contact times before increasing acquisition spend.", "Converted");
        if (wanted == "M5") Detail(sat, null, sat.Title, rating, ratings.Select(x => Row(("CustomerId", x.CustomerId.ToString()), ("Feedback", x.Id.ToString()), ("OrderId", x.OrderId?.ToString() ?? ""), ("Date", D(x.Date)), ("Rating", x.Score.ToString()))).ToList(),
            "Mean valid scores 1 to 5 from verified, non-cancelled purchase-order-linked feedback by DateRecorded. Return records divided by period completed orders is a frequency, not a matched return probability.", "ReturnFeedbacks,PrintOrders",
            $"{ratings.Count} ratings and {returns} returns recorded. {sat.Caption}.", $"{ratings.Count(x => x.Score <= 2)} ratings were two stars or below.", "Read low-rated job feedback before choosing a service recovery offer.", "Rating");
        if (wanted == "M6") Detail(health, null, health.Title, uptime, input.Machines.Select(x => Row(("Equipment", x.Name), ("Downtime", Math.Clamp(x.Minutes, 0, capacity).ToString()), ("Capacity", capacity.ToString()))).ToList(),
            "Estimated uptime = 100 × (1 − recorded downtime / current machines' calendar minutes). Maintenance attributed by start date and capped at period length per machine. Stock at or below reorder level is critical.", "MaintenanceRecords,Equipment,InventoryItems",
            $"{input.Machines.Count} machines in scope. {health.Caption}.", "Historical capacity uses today's fleet and reported interruptions only.", "Verify downtime entries against repair logs before rescheduling work.", "Health");

        var service = Card("V2", "Revenue", Brief(revenue), "");
        var services = input.Sales.GroupBy(x => x.Service).OrderByDescending(g => g.Sum(x => x.Net)).ToList();
        var lookup = orders.ToDictionary(o => o.Id);
        foreach (var g in services)
        {
            decimal sum = g.Sum(x => x.Net);
            Mark(service, g.Key, g.Key, sum, Share(sum), note: Pct(Share(sum)));
        }
        if (wanted == "V2" && (string.IsNullOrEmpty(selected) || services.Any(g => g.Key == selected)))
        {
            var lines = input.Sales.Where(x => string.IsNullOrEmpty(selected) || x.Service == selected).ToList();
            var sum = string.IsNullOrEmpty(selected) ? revenue : lines.Sum(x => x.Net);
            Detail(service, selected, selected ?? service.Title, sum, lines.Select(x => Row(("OrderId", x.OrderId.ToString()), ("CustomerId", lookup[x.OrderId].CustomerId.ToString()), ("Customer", lookup[x.OrderId].Customer), ("Service", x.Service), ("Quantity", x.Quantity.ToString()), ("Revenue", F(x.Net)))).ToList(),
                orderFormula + " Allocate each order net total proportionally by LineTotal, rounding the residual into the largest item.", "PrintOrderItems,PrintOrders",
                $"{lines.Count} line items account for {Cash(sum)}, or {Pct(Share(sum))} of total revenue.\nPrint volume: {lines.Sum(l => l.Quantity)} units.",
                $"These units span {lines.Select(x => x.OrderId).Distinct().Count()} distinct jobs.", "Review the mix of high-value jobs before offering a service discount.", "Revenue");
        }
        var pareto = Card("V3", "Repeat", Brief(revenue), "");
        int top = (int)Math.Ceiling(customers.Count * .2m);
        decimal running = 0;
        var buyerRows = new List<Cells>();
        for (int i = 0; i < customers.Count; i++)
        {
            var c = customers[i]; running += c.Total;
            buyerRows.Add(Row(("CustomerId", c.Id.ToString()), ("Customer", c.Name), ("Orders", c.Count.ToString()), ("Days since last order", c.Days.ToString()),
                ("Revenue", F(c.Total)), ("Share", Pct(Share(c.Total))), ("Cumulative", Pct(Share(running))), ("AtRisk", c.Days >= 90 ? "Yes" : "No")));
        }
        int bandSize = Math.Max(1, (int)Math.Ceiling(customers.Count / 10m));
        running = 0;
        for (int i = 0; i < customers.Count;)
        {
            int end = Math.Min(i < top ? top : customers.Count, i + bandSize);
            decimal amount = customers.Skip(i).Take(end - i).Sum(x => x.Total); running += amount;
            string groupKey = i < top ? "top" : "rank" + i;
            Mark(pareto, groupKey, $"Ranks {i + 1}–{end}", amount, Share(running), note: Cash(amount));
            i = end;
        }
        pareto.Caption = "Top 20% of customers = " + Pct(Share(customers.Take(top).Sum(c => c.Total))) + " of revenue";
        if (wanted is "V3" or "M3")
        {
            var mark = pareto.Points.FirstOrDefault(x => x.EvidenceKey == selected);
            int skip = mark != null && selected != "top" ? int.Parse(selected![4..]) : 0;
            int count = mark == null ? customers.Count : selected == "top" ? top : Math.Min(bandSize, customers.Count - skip);
            var cohort = customers.Skip(skip).Take(count).ToList();
            var sum = cohort.Sum(c => c.Total);
            var rest = customers.Count - count;
            var risk = cohort.Where(x => x.Days >= 90).ToList();
            var sentences = new List<string> { $"{count} of {customers.Count} customers ({Pct(Rate(count, customers.Count))}) account for {Cash(sum)} of {Cash(revenue)} revenue ({Pct(Share(sum))})." };
            if (count > 0)
            {
                sentences.Add($"The largest account, {cohort[0].Name}, contributes {Cash(cohort[0].Total)} ({Pct(Share(cohort[0].Total))} of all revenue).");
                sentences.Add($"The leading {Math.Min(5, count)} accounts in this group contribute {Pct(Share(cohort.Take(5).Sum(x => x.Total)))} of all revenue.");
                sentences.Add($"Average revenue is {Cash(sum / count)} per customer" + (rest > 0 ? $" versus {Cash((revenue - sum) / rest)} for the remaining {rest}." : "."));
                sentences.Add($"{risk.Count} accounts last ordered at least 90 days ago" + (risk.Count > 0 ? " including " + string.Join(", ", risk.Take(2).Select(x => x.Name)) : "") + ".");
            }
            if (string.IsNullOrEmpty(selected) || mark != null)
                Detail(wanted == "M3" ? rep : pareto, selected, wanted == "M3" ? rep.Title : (mark == null ? pareto.Title : selected == "top" ? "Top 20% of customers" : mark.Label) + $" · {count} of {customers.Count}",
                    wanted == "M3" ? repeat : mark == null ? revenue : pareto.Points.Where(x => x.EvidenceKey == selected).Sum(x => x.Value),
                    buyerRows.Skip(skip).Take(count).ToList(), orderFormula + " Rank by customer total descending then ID. Top group rounds 20% of buyers up. Cumulative share sums revenue through each rank. Repeat means at least two orders in range. Risk starts at 90 days since last order as of period end.", "PrintOrders,Customers",
                    string.Join("\n", sentences), $"{risk.Count} accounts in this selection meet the inactivity rule.", risk.Count > 0 ? "Prioritize inactive accounts for a personal reorder reminder." : "Use a repeat-order offer only after checking expected purchase cadence.", wanted == "M3" ? "Repeat" : "Revenue", Cash(sum) + "     " + Pct(Share(sum)));
        }

        var funnel = Card("V4", "Conversion", leads.Count.ToString(), "Current recorded stages");
        var sources = Card("V5", "Conversion", leads.Count.ToString(), "");
        if (!data.LeadsAvailable) { sources.Note = funnel.Note = "Unavailable"; sources.Caption = funnel.Caption = "N/A • leads lack branch attribution"; }
        var growthCard = Card("V6", "Repeat", "", "");
        var stageNames = new[] { "New", "Contacted", "Interested", "Qualified", "Quoted", "Converted", "Lost" };
        if (leads.Any(l => !stageNames.Contains(l.Stage))) stageNames = stageNames.Append("Other").ToArray();
        foreach (var stage in stageNames)
        {
            var stageLeads = leads.Where(l => stage == "Other" ? !stageNames.Where(x => x != "Other").Contains(l.Stage) : l.Stage == stage).ToList();
            string text = Pct(Rate(stageLeads.Count, leads.Count));
            if (!data.LeadsAvailable) continue;
            Mark(funnel, stage, stage, stageLeads.Count, note: text);
            Mark(lead, stage, stage, stageLeads.Count);
            if (wanted == "V4" && stage == selected) Detail(funnel, stage, stage, stageLeads.Count, stageLeads.Select(LeadCells).ToList(),
                "Count leads created in the selected period by their recorded current stage, not inferred historical transitions.", "Leads",
                $"{stageLeads.Count} leads currently in {stage}. {text} of the cohort.", "Each lead belongs to one recorded stage; no unlogged transitions are inferred.", "Review actual leads in the selected stage before planning an action.");
        }
        foreach (var g in leads.GroupBy(x => new { Month = Month(x.Date), Source = string.IsNullOrWhiteSpace(x.Source) ? "Unknown" : x.Source }).OrderBy(g => g.Key.Month).ThenBy(g => g.Key.Source))
        {
            var key = g.Key.Month + "|" + g.Key.Source;
            Mark(sources, key, g.Key.Month, g.Count(), band: g.Key.Source);
            if (wanted == "V5" && selected == key) Detail(sources, key, g.Key.Source + " · " + g.Key.Month, g.Count(), g.Select(LeadCells).ToList(),
                "Group DateAdded by calendar month and source.", "Leads", $"{g.Count()} leads entered via {g.Key.Source} in {g.Key.Month}.\n{g.Count(x => x.Stage == "Converted")} are now converted.",
                Pct(Rate(g.Count(), leads.Count)) + " of all leads in the date range came from this segment.", "Compare conversion with adjacent months for this source.");
        }
        if ((wanted == "V4" || wanted == "V5") && string.IsNullOrEmpty(selected))
            Detail(wanted == "V4" ? funnel : sources, null, wanted == "V4" ? funnel.Title : sources.Title, leads.Count, leads.Select(LeadCells).ToList(),
                wanted == "V4" ? "DateAdded in range; each lead counted once in its current recorded stage, including Lost." : "DateAdded in range; month stacks count the recorded source.", "Leads",
                $"{leads.Count} leads from {leads.Select(l => l.Source).Distinct().Count()} sources. {lead.Caption}.", funnel.Caption, "Review the current cohort and documented history before comparing source quality.");
        var lifecycle = new List<Cells>();
        foreach (var buyer in data.Orders.GroupBy(o => o.CustomerId))
        {
            var sequence = buyer.OrderBy(o => o.Date).ToArray();
            void Change(Order o, DateTime date, string reason, int change)
            {
                if (In(date, p)) lifecycle.Add(Row(("CustomerId", o.CustomerId.ToString()), ("Customer", o.Customer), ("Date", D(date)), ("Event", reason), ("Change", change.ToString())));
            }
            Change(sequence[0], sequence[0].Date, "New", 1);
            for (int i = 0; i < sequence.Length; i++)
            {
                var lost = sequence[i].Date.Date.AddDays(90);
                if (i + 1 == sequence.Length || sequence[i + 1].Date.Date > lost)
                {
                    Change(sequence[i], lost, "Lost", -1);
                    if (i + 1 < sequence.Length) Change(sequence[i + 1], sequence[i + 1].Date, "Reactivated", 1);
                }
            }
        }
        const string growthRule = "First completed purchase adds a customer. At the close of day 90 without a new purchase the customer leaves the active base. Later orders reactivate. Net = new + reactivated − lost.";
        foreach (var m in months)
        {
            var group = lifecycle.Where(x => x["Date"].StartsWith(Month(m))).ToList();
            foreach (string type in new[] { "New", "Reactivated", "Lost", "Net" })
            {
                var rows = group.Where(x => type == "Net" || x["Event"] == type).ToList();
                int change = rows.Sum(x => int.Parse(x["Change"]));
                string key = Month(m) + "|" + type;
                Mark(growthCard, key, m.ToString("MMM"), change, band: type);
                if (wanted == "V6" && selected == key) Detail(growthCard, key, type + " · " + Month(m), change, rows, growthRule, "Customers,PrintOrders", $"{rows.Count} customer events contributed a change of {change} in {Month(m)}.",
                    $"{group.Count(x => x["Event"] == "Lost")} accounts crossed the 90-day threshold this month.", "Check later reactivation before contacting customers.", "Net");
            }
        }
        if (wanted == "V6" && string.IsNullOrEmpty(selected)) Detail(growthCard, null, growthCard.Title, lifecycle.Sum(x => int.Parse(x["Change"])), lifecycle, growthRule, "Customers,PrintOrders",
            $"{lifecycle.Count} activity changes in this period.", $"{lifecycle.Count(x => x["Event"] == "Reactivated")} customers returned after a lapse.", "Compare reactivations with losses before adjusting outreach.", "Net");
        var quantity = new ReportVisual { Code = "S1", Title = "Print volume", Basis = "Operations", Note = "Units" };
        var downtime = new ReportVisual { Code = "S2", Title = "Equipment downtime", Basis = "Operations", Note = "Minutes" };
        var retention = new ReportVisual { Code = "S3", Title = "Retention trend", Basis = "Repeat", Note = "Repeat %" };
        board.Additional.AddRange(new[] { quantity, downtime, retention });
        foreach (var month in months)
        {
            var monthly = orders.Where(o => Month(o.Date) == Month(month)).ToList();
            var units = input.Sales.Where(l => Month(lookup[l.OrderId].Date) == Month(month)).Sum(l => l.Quantity);
            Mark(quantity, Month(month), month.ToString("MMM"), units);
            var buyers = monthly.GroupBy(o => o.CustomerId).ToList();
            if (buyers.Count > 0) Mark(retention, Month(month), month.ToString("MMM"), Rate(buyers.Count(g => g.Count() > 1), buyers.Count)!.Value);
        }
        foreach (var machine in input.Machines.OrderByDescending(m => m.Minutes)) Mark(downtime, machine.Id.ToString(), machine.Name, machine.Minutes);
        if (wanted == "S1")
        {
            var items = input.Sales.Where(x => string.IsNullOrEmpty(selected) || Month(lookup[x.OrderId].Date) == selected).ToList();
            Detail(quantity, selected, quantity.Title + " " + selected, items.Sum(x => x.Quantity), items.Select(x => Row(("OrderId", x.OrderId.ToString()), ("Service", x.Service), ("Quantity", x.Quantity.ToString()))).ToList(), orderFormula + " Sum quantities across service lines.", "PrintOrders,PrintOrderItems", $"{items.Count} lines across {items.Select(x => x.Service).Distinct().Count()} services.", "Volumes can mix different service units.", "Compare individual service workloads.", "Units");
        }
        if (wanted == "S2")
        {
            var machines = input.Machines.Where(x => string.IsNullOrEmpty(selected) || x.Id.ToString() == selected).ToList();
            Detail(downtime, selected, downtime.Title, machines.Sum(x => x.Minutes), machines.Select(x => Row(("Equipment", x.Name), ("Downtime", x.Minutes.ToString()))).ToList(), "Sum maintenance downtime minutes by equipment and start date.", "Equipment,MaintenanceRecords", $"{machines.Count} machines account for {machines.Sum(x => x.Minutes)} minutes.", "Overlapping repairs may affect totals.", "Compare recorded repair times with production logs.", "Minutes");
        }
        if (wanted == "S3")
        {
            var buyers = orders.Where(o => string.IsNullOrEmpty(selected) || Month(o.Date) == selected).GroupBy(o => o.CustomerId).ToList();
            Detail(retention, selected, retention.Title + " " + selected, Rate(buyers.Count(x => x.Count() > 1), buyers.Count), buyers.Select(x => Row(("CustomerId", x.Key.ToString()), ("Customer", x.First().Customer), ("Orders", x.Count().ToString()))).ToList(), orderFormula + " Share of purchasing customers who placed two or more completed orders in this bucket.", "Customers,PrintOrders", $"{buyers.Count(x => x.Count() > 1)} of {buyers.Count} buyers returned.", "Each month is evaluated separately.", "Compare one-time and returning cohorts.", "Repeat");
        }
        return (board, detail);
    }
}