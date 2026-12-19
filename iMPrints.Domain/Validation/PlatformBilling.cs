using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using iMPrints.Domain.Constants;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Security;

namespace iMPrints.Domain.Validation
{
    // The same entitlement and calculation rules drive the cards, live totals, and PDF evidence.
    public static class PlatformBilling
    {
        public static string Money(decimal value) => "PHP " + value.ToString("N2", CultureInfo.InvariantCulture);

        public static bool IsActive(SubscriptionDto row, DateTime date) =>
            row.SubscriptionStatus == "Active" && row.StartDate.Date <= date.Date && row.EndDate.Date >= date.Date;

        public static List<PlanTierDto> Plans(IEnumerable<SubscriptionDto> subscriptions)
        {
            var result = new List<PlanTierDto>();
            foreach (var tier in new[] { TenantTiers.Basic, TenantTiers.Analytics, TenantTiers.Enterprise })
            {
                var rows = subscriptions.Where(x => TenantTiers.Normalize(x.TenantTier) == tier).ToList();
                var active = rows.Where(x => x.IsCurrentlyActive).ToList();
                result.Add(new PlanTierDto
                {
                    Tier = tier,
                    Title = tier == TenantTiers.Basic ? "A / Basic" : tier == TenantTiers.Analytics ? "B / Analytics" : "C / Enterprise",
                    Description = tier == TenantTiers.Basic ? "Single-site customer and order operations." :
                        tier == TenantTiers.Analytics ? "Basic services plus business intelligence and evidence-based campaigns." :
                        "Analytics services plus branch workspaces and branch-specific management.",
                    IncludedModules = FeatureAccess.ModulesFor(Roles.AdminOwner, tier),
                    Subscribers = rows,
                    ActiveCount = active.Count,
                    UnconfiguredActiveCount = active.Count(x => !x.HasSubscription),
                    ProjectedMonthlyFee = active.Where(x => x.HasSubscription).Sum(x => x.MonthlyFee)
                });
            }
            return result;
        }

        public static string ValidatePayment(SubscriptionPaymentCreateDto dto, DateTime today)
        {
            if (dto == null || dto.PaymentKey == Guid.Empty) return "A payment request identifier is required.";
            if (dto.TenantId <= 0) return "Select a subscribing tenant.";
            if (!CrmInputValidation.ValidDate(dto.PaidOn) || dto.PaidOn.Date > today.Date) return "Select a valid payment date no later than today.";
            if (dto.Amount <= 0 || !CrmInputValidation.ValidAmount(dto.Amount)) return "Enter a positive amount with at most two decimal places.";
            if (!Lookups.PaymentMethods.Contains(dto.Method)) return "Select a valid payment method.";
            if (string.IsNullOrWhiteSpace(dto.Reference) || dto.Reference.Trim().Length > 100) return "Enter a receipt/reference number (1–100 characters).";
            return null;
        }

        public static void Calculate(SubscriptionIncomeDto report)
        {
            var actual = report.Payments.Where(x => !x.VoidedAtUtc.HasValue).ToList();
            report.CollectedTotal = actual.Sum(x => x.Amount);
            report.CollectedCount = actual.Count;
            report.VoidedTotal = report.Payments.Where(x => x.VoidedAtUtc.HasValue).Sum(x => x.Amount);
            report.ProjectedMonthlyFee = report.ActiveSubscriptions.Where(x => x.HasSubscription).Sum(x => x.MonthlyFee);
            report.UnconfiguredActiveCount = report.ActiveSubscriptions.Count(x => !x.HasSubscription);
        }

        public static DashboardDrilldownDto Evidence(SubscriptionIncomeDto report)
        {
            if (report == null) throw new ArgumentNullException(nameof(report));
            var columns = new[] { "Record type", "Date", "Tenant", "Tier", "Amount (PHP)", "Status", "Reference", "Method", "Recorded by", "Notes" };
            var rows = new List<DrilldownRowDto>();
            void Add(params string[] cells) => rows.Add(new DrilldownRowDto
            {
                Cells = columns.Select((c,i) => new { c, value = cells[i] ?? "" }).ToDictionary(x => x.c, x => x.value)
            });
            foreach (var p in report.Payments)
                Add("Receipt #" + p.Id, p.PaidOn.ToString("yyyy-MM-dd"), p.TenantCode + " / " + p.Company,
                    p.Tier, p.Amount.ToString("N2", CultureInfo.InvariantCulture), p.Status, p.Reference, p.Method,
                    p.RecordedBy + " / " + p.RecordedAtUtc.ToString("u"), p.VoidedAtUtc.HasValue
                        ? "Voided " + p.VoidedAtUtc.Value.ToString("u") + " by " + p.VoidedBy + ": " + p.VoidReason : "Recorded collection");
            foreach (var t in report.ActiveSubscriptions)
                Add("Monthly fee projection", report.AsOfDate.ToString("yyyy-MM-dd"), t.Code + " / " + t.CompanyName,
                    t.TenantTier, t.HasSubscription ? t.MonthlyFee.ToString("N2", CultureInfo.InvariantCulture) : "Not configured",
                    "Active", "", "", "", "Current fee only; not proof of payment. Subscription ends " + t.EndDate.ToString("yyyy-MM-dd"));

            var totals = new List<DrilldownTotalDto> {
                new DrilldownTotalDto { Label = "Collected subscription income", Value = Money(report.CollectedTotal) },
                new DrilldownTotalDto { Label = "Receipt count (not voided)", Value = report.CollectedCount.ToString() },
                new DrilldownTotalDto { Label = "Voided entries excluded", Value = Money(report.VoidedTotal) },
                new DrilldownTotalDto { Label = "Current projected monthly fees (not collected)", Value = Money(report.ProjectedMonthlyFee) },
                new DrilldownTotalDto { Label = "Active tenants without configured fee", Value = report.UnconfiguredActiveCount.ToString() },
                new DrilldownTotalDto { Label = "Loaded from", Value = report.StoreMode + " · " + report.GeneratedAtUtc.ToString("u") }
            };
            foreach (var tier in new[] { TenantTiers.Basic, TenantTiers.Analytics, TenantTiers.Enterprise })
            {
                totals.Add(new DrilldownTotalDto { Label = tier + " — collected in period",
                    Value = Money(report.Payments.Where(p => p.Tier == tier && !p.VoidedAtUtc.HasValue).Sum(p => p.Amount)) });
                totals.Add(new DrilldownTotalDto { Label = tier + " — current monthly projection",
                    Value = Money(report.ActiveSubscriptions.Where(t => t.TenantTier == tier && t.HasSubscription).Sum(t => t.MonthlyFee)) });
            }
            return new DashboardDrilldownDto
            {
                Code = "PLATFORM-INCOME", Title = "Platform subscription income", Kind = "R",
                From = report.From, To = report.To, BasisDefinitionVersion = 1,
                FinalValue = Money(report.CollectedTotal), RowCount = rows.Count, Rows = rows,
                Balanced = report.CollectedTotal == report.Payments.Where(p => !p.VoidedAtUtc.HasValue).Sum(p => p.Amount) &&
                    report.ProjectedMonthlyFee == report.ActiveSubscriptions.Where(t => t.HasSubscription).Sum(t => t.MonthlyFee),
                Columns = columns.Select(c => new DrilldownColumnDto { Name = c, Header = c }).ToList(),
                Totals = totals, SourceTables = new List<string> { "SubscriptionPayments", "Subscriptions", "Tenants" },
                FormulaText = "Collected income = sum of non-voided recorded subscription receipts with payment date inside the inclusive report period. Projection = sum of current configured monthly fees of active tenants on " + report.AsOfDate.ToString("yyyy-MM-dd") + ". These are separate totals, never added together.",
                ReconcilesWith = "Receipt rows and current fee projection rows reconcile separately; voided receipts remain visible but excluded.",
                AnalysisText = "This report covers platform subscription collections, not the individual tenants' printing or other sales. No payment is inferred from a fee or activation.",
                ImplicationText = "The collected amount is recorded cash receipts, not net profit or an independently verified bank balance.",
                RecommendedAction = "Reconcile receipt references with actual collections, and configure missing monthly fees."
            };
        }
    }
}
