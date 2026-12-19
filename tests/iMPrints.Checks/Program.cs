using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using iMPrints.Domain;
using iMPrints.Domain.Dtos;
using iMPrints.Domain.Validation;
using iMPrints.Domain.Constants;
using iMPrints.Api.Services;
using iMPrints.Domain.Entities;
using iMPrints.Domain.Security;
using Microsoft.EntityFrameworkCore;
using iMPrints.Infrastructure.Data;
using iMPrints.Infrastructure.Services;
using static iMPrints.Api.Controllers.ReportingAnalyticsController;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using System.Net;

void Check(string name, bool ok)
{
    if (!ok) throw new InvalidOperationException(name);
    Console.WriteLine("PASS " + name);
}

// Exam rubric: exercise the same entry rules used by the API and desktop form.
var validCustomer = new CustomerDto { FirstName = "LAB", LastName = "O'Connor", Email = "owner@example.com", Phone = "09123456789", City = "Lab" };
Check("Valid structured customer", CrmInputValidation.Validate(validCustomer) == null);
Check("Missing surname rejected", CrmInputValidation.Validate(new CustomerDto { FirstName = "Lab" }) != null);
Check("New customer cannot keep legacy name", CrmInputValidation.Validate(new CustomerDto { KeepLegacyName = true }) != null);
Check("Existing customer can explicitly retain original name", CrmInputValidation.Validate(new CustomerDto { Id = 1, KeepLegacyName = true }) == null);
validCustomer.Email = "not-an-email@";
Check("Malformed email rejected", CrmInputValidation.Validate(validCustomer) != null);
validCustomer.Email = "";
Check("Optional email may be blank", CrmInputValidation.Validate(validCustomer) == null);
validCustomer.Phone = new string('1', 31);
Check("Oversized phone rejected", CrmInputValidation.Validate(validCustomer) != null);
Check("Missing inquiry date rejected", CrmInputValidation.Validate(new InquiryDto { CustomerId = 1, ServiceRequested = Lookups.ServiceTypes[0], Status = "Open" }) != null);
Check("Future inquiry date rejected", CrmInputValidation.Validate(new InquiryDto { CustomerId = 1, ServiceRequested = Lookups.ServiceTypes[0], Status = "Open", InquiryDate = DateTime.Today.AddDays(1) }) != null);
Check("Future follow-up valid", CrmInputValidation.Validate(new FollowUpDto { CustomerId = 1, Subject = "Lab", Notes = "", Status = "Pending", DueDate = DateTime.Today.AddDays(2) }) == null);
Check("Oversized lead contact rejected", CrmInputValidation.Validate(new LeadDto { FullName = "Lab", Contact = new string('x', 151), Source = Lookups.LeadSources[0], ServiceInterest = Lookups.ServiceTypes[0], Stage = "New" }) != null);
Check("Negative stock rejected", CrmInputValidation.Validate(new InventoryItemDto { ItemCode = "LAB01", Name = "Lab", QuantityOnHand = -1 }) != null);
Check("Excess decimal precision rejected", !CrmInputValidation.ValidAmount(1.001m) && CrmInputValidation.ValidAmount(1.01m));
Check("Excess numeric range rejected", !CrmInputValidation.ValidAmount(10000000000000000m));
Check("Oversized equipment model rejected", CrmInputValidation.Validate(new EquipmentDto { EquipmentCode = "LAB01", Name = "Lab", Model = new string('x', 101) }) != null);
var feedback = new ReturnFeedbackDto { CustomerId = 1, Type = "Feedback", Subject = "Lab", Status = "Pending", Rating = 5, DateRecorded = DateTime.Today };
Check("Feedback without a purchase order rejected", CrmInputValidation.Validate(feedback) != null);
feedback.PrintOrderId = 1;
Check("Valid feedback entry, subject to authoritative order lookup", CrmInputValidation.Validate(feedback) == null);
var originalSample = new ReturnFeedback { CustomerId = 4, Type = "Complaint", Subject = "Sample complaint #35",
    Details = DemoFeedbackSamples.ComplaintDetails, DateRecorded = DateTime.Today.AddDays(-5), BranchId = 7 };
var sampleKind = DemoFeedbackSamples.Identify(originalSample.Type, originalSample.Subject, originalSample.Details, "");
Check("Original generated review identified by exact template", sampleKind == "SampleComplaint");
Check("Ordinary customer complaint is never classified as sample", DemoFeedbackSamples.Identify("Complaint", "Sample complaint #35", "Actual customer evidence", "") == null);
Check("Named original sample needs exact fixture customer email", DemoFeedbackSamples.Identify("Complaint", "Late delivery",
    "Order was promised on Monday but delivered on Thursday.", "real@example.com") == null);
var demoPurchase = new PrintOrder { Id = 10, CustomerId = 4, BranchId = 7, OrderNumber = "PO-20261201-00010",
    OrderDate = DateTime.Today.AddDays(-6), Status = "Completed", Notes = "Sample print order.",
    Items = new List<PrintOrderItem> { new PrintOrderItem { ServiceName = "Document Printing" } } };
Check("Eligible existing sample PO can be associated", DemoFeedbackSamples.CanPair(originalSample, demoPurchase, 7, true, sampleKind));
demoPurchase.BranchId = 8;
Check("Cross-branch sample linking rejected", !DemoFeedbackSamples.CanPair(originalSample, demoPurchase, 7, true, sampleKind));
demoPurchase.BranchId = 7;
demoPurchase.CustomerId = 5;
Check("Other customer's sample PO rejected", !DemoFeedbackSamples.CanPair(originalSample, demoPurchase, 7, true, sampleKind));
demoPurchase.CustomerId = 4;
demoPurchase.Status = "Cancelled";
Check("Cancelled sample PO rejected", !DemoFeedbackSamples.CanPair(originalSample, demoPurchase, 7, true, sampleKind));
demoPurchase.Status = "Completed";
demoPurchase.OrderDate = DateTime.Today;
Check("Purchase newer than review rejected", !DemoFeedbackSamples.CanPair(originalSample, demoPurchase, 7, true, sampleKind));
demoPurchase.OrderDate = originalSample.DateRecorded.Date;
demoPurchase.Notes = "Ordinary customer order";
Check("Real order never guessed as sample evidence", !DemoFeedbackSamples.CanPair(originalSample, demoPurchase, 7, true, sampleKind));
demoPurchase.Notes = "Sample print order.";
originalSample.PrintOrderId = 44;
Check("Previously linked review never overwritten", !DemoFeedbackSamples.CanPair(originalSample, demoPurchase, 7, true, sampleKind));
originalSample.PrintOrderId = null;
Check("Named wrong-size sample requires matching tarpaulin work", !DemoFeedbackSamples.CanPair(originalSample, demoPurchase, 7, true, "WrongSize"));
var failure = ApiExceptionHandlingMiddleware.Describe(new InvalidOperationException("sensitive diagnostic"));
Check("Unexpected errors sanitized", failure.Status == 500 && !failure.Message.Contains("sensitive diagnostic"));
Check("Concurrency conflict is actionable", ApiExceptionHandlingMiddleware.Describe(new DbUpdateConcurrencyException()).Status == 409);
Check("Uncertain audit result distinguished from business failure", ApiExceptionHandlingMiddleware.Describe(new AuditWriteException(new Exception("internal"))).Status == 503);

// Platform policies and receipts: authority is based on the actual platform scope, never tenant health.
const string localPlatform = @"Server=(localdb)\MSSQLLocalDB;Database=PlatformLab;Trusted_Connection=True;";
const string cloudPlatform = "Server=tcp:example.invalid,1433;Database=PlatformCloud;User Id=test;Password=not-a-secret;";
var policyEndpoints = new CloudEndpoints { PlatformLocal = localPlatform, PlatformCloud = cloudPlatform, CloudFirst = true };
Check("Configured cloud cannot publish from offline local copy", !PlatformStoreAuthority.IsAuthoritative(policyEndpoints, localPlatform));
Check("Actual cloud database remains authoritative after password redaction", PlatformStoreAuthority.IsAuthoritative(policyEndpoints, "Server=tcp:example.invalid,1433;Database=PlatformCloud;User Id=test;"));
var cacheKey = PlatformStoreAuthority.PolicyCacheKey(policyEndpoints);
Check("Cache key is scoped and contains no connection details", cacheKey.Length == 64 && !cacheKey.Contains("test"));
policyEndpoints.PlatformCloud = cloudPlatform.Replace("Database=PlatformCloud", "Database=OtherPlatform");
Check("Different cloud database uses a different cache", PlatformStoreAuthority.PolicyCacheKey(policyEndpoints) != cacheKey);
policyEndpoints.CloudFirst = false;
Check("Deliberate local mode is authoritative even with saved cloud credentials", PlatformStoreAuthority.IsAuthoritative(policyEndpoints, localPlatform));
policyEndpoints.CloudFirst = true;
policyEndpoints.PlatformCloud = "";
Check("Local-only deployment is authoritative", PlatformStoreAuthority.IsAuthoritative(policyEndpoints, localPlatform));

var billingToday = DateTime.Today;
var billingTenants = new List<SubscriptionDto> {
    new SubscriptionDto { Id = 1, Code = "TENANTA", TenantTier = TenantTiers.Basic, SubscriptionStatus = "Active", StartDate = billingToday.AddDays(-1), EndDate = billingToday.AddDays(1), HasSubscription = true, MonthlyFee = 100m, IsCurrentlyActive = true },
    new SubscriptionDto { Id = 2, Code = "TENANTB", TenantTier = TenantTiers.Analytics, SubscriptionStatus = "Suspended", HasSubscription = true, MonthlyFee = 200m },
    new SubscriptionDto { Id = 3, Code = "TENANTC", TenantTier = TenantTiers.Enterprise, SubscriptionStatus = "Active", StartDate = billingToday, EndDate = billingToday, IsCurrentlyActive = true }
};
var plans = PlatformBilling.Plans(billingTenants);
Check("All three plans show live server entitlements", plans.Count == 3 && plans.All(p => p.IncludedModules.SequenceEqual(FeatureAccess.ModulesFor(Roles.AdminOwner, p.Tier))));
Check("Plan active subscribers and fees are separate", plans[0].ActiveCount == 1 && plans[1].ActiveCount == 0 && plans[2].UnconfiguredActiveCount == 1 && plans.Sum(p => p.ProjectedMonthlyFee) == 100m);
Check("Subscription date bounds inclusive", PlatformBilling.IsActive(billingTenants[2], billingToday) && !PlatformBilling.IsActive(billingTenants[2], billingToday.AddDays(1)));
var incomeFixture = new SubscriptionIncomeDto {
    From = billingToday, To = billingToday, AsOfDate = billingToday, GeneratedAtUtc = DateTime.UtcNow, StoreMode = "Local (authoritative)",
    ActiveSubscriptions = billingTenants.Where(t => t.IsCurrentlyActive).ToList(),
    Payments = new List<SubscriptionPaymentDto> {
        new SubscriptionPaymentDto { Id = 1, TenantId = 1, Tier = TenantTiers.Basic, PaidOn = billingToday, Amount = 35.50m, Reference = "LAB-A" },
        new SubscriptionPaymentDto { Id = 2, TenantId = 2, Tier = TenantTiers.Analytics, PaidOn = billingToday, Amount = 20m, Reference = "LAB-B", VoidedAtUtc = DateTime.UtcNow }
    }
};
PlatformBilling.Calculate(incomeFixture);
Check("Actual receipt total excludes voided entries, never adds fee projections", incomeFixture.CollectedTotal == 35.50m && incomeFixture.CollectedCount == 1 && incomeFixture.VoidedTotal == 20m && incomeFixture.ProjectedMonthlyFee == 100m);
var incomeEvidence = PlatformBilling.Evidence(incomeFixture);
Check("Income PDF evidence retains both receipt types and all active fee rows", incomeEvidence.Balanced && incomeEvidence.RowCount == 4 && incomeEvidence.Rows.Count == 4 && incomeEvidence.FinalValue == "PHP 35.50");
var receiptInput = new SubscriptionPaymentCreateDto { PaymentKey = Guid.NewGuid(), TenantId = 1, PaidOn = billingToday, Amount = 35.50m, Method = "Cash", Reference = "LAB-1" };
Check("Valid receipt", PlatformBilling.ValidatePayment(receiptInput, billingToday) == null);
receiptInput.Amount = -1m;
Check("Reject negative receipt", PlatformBilling.ValidatePayment(receiptInput, billingToday) != null);
receiptInput.Amount = 35.50m; receiptInput.PaidOn = billingToday.AddDays(1);
Check("Reject future receipt", PlatformBilling.ValidatePayment(receiptInput, billingToday) != null);
Check("Only platform role can access subscription management", FeatureAccess.CanAccess(Roles.SuperAdmin, TenantTiers.Platform, Modules.SubscriptionManagement) && plans.All(p => !FeatureAccess.CanAccess(Roles.AdminOwner, p.Tier, Modules.SubscriptionManagement)));

// Phase 1 branch policy: no database connection is required.
foreach (var tier in new[] { TenantTiers.Basic, TenantTiers.Analytics, TenantTiers.Enterprise })
{
    Check(tier + " owner can administer employees", FeatureAccess.CanAccess(Roles.AdminOwner, tier, Modules.UserManagement));
    Check(tier + " staff cannot administer employees", !FeatureAccess.CanAccess(Roles.Staff, tier, Modules.UserManagement));
    Check(tier + " owner can acknowledge policy", FeatureAccess.CanAccess(Roles.AdminOwner, tier, Modules.TermsPrivacy));
}
Check("Platform can administer policies", FeatureAccess.CanAccess(Roles.SuperAdmin, TenantTiers.Platform, Modules.TermsPrivacy));
Check("C branch manager has B manager privileges", FeatureAccess.ModulesFor(Roles.Manager, TenantTiers.Analytics).All(m => FeatureAccess.CanAccess(Roles.Manager, TenantTiers.Enterprise, m)));
Check("Basic cannot access paid reporting", !FeatureAccess.CanAccess(Roles.AdminOwner, TenantTiers.Basic, Modules.ReportingAnalytics));
Check("Basic manager remains single-site", BranchScopePolicy.CanSignIn(TenantTiers.Basic, Roles.Manager, null, false));
Check("Analytics staff remains single-site", BranchScopePolicy.CanSignIn(TenantTiers.Analytics, Roles.Staff, null, false));
Check("Basic refuses Branch role", !BranchScopePolicy.CanSignIn(TenantTiers.Basic, Roles.Branch, 1, true));
Check("Analytics refuses Branch role", !BranchScopePolicy.CanSignIn(TenantTiers.Analytics, Roles.Branch, 1, true));
Check("Enterprise owner is tenant-wide", BranchScopePolicy.CanSignIn(TenantTiers.Enterprise, Roles.AdminOwner, null, false));
Check("Owner ignores obsolete assignment", BranchScopePolicy.EffectiveBranch(TenantTiers.Enterprise, Roles.AdminOwner, 1) == null);
Check("Manager needs active branch", !BranchScopePolicy.CanSignIn(TenantTiers.Enterprise, Roles.Manager, null, false));
Check("Staff needs active branch", !BranchScopePolicy.CanSignIn(TenantTiers.Enterprise, Roles.Staff, 2, false));
Check("Branch user needs positive branch", !BranchScopePolicy.CanSignIn(TenantTiers.Enterprise, Roles.Branch, 0, true));
Check("Branch user valid", BranchScopePolicy.CanSignIn(TenantTiers.Enterprise, Roles.Branch, 1, true));
Check("Other branch refused", !BranchScopePolicy.AllowsRequestedBranch(TenantTiers.Enterprise, Roles.Manager, 1, true, 2));
Check("Own branch allowed", BranchScopePolicy.AllowsRequestedBranch(TenantTiers.Enterprise, Roles.Manager, 1, true, 1));
Check("Missing filter uses own scope", BranchScopePolicy.AllowsRequestedBranch(TenantTiers.Enterprise, Roles.Manager, 1, true, null));
Check("Owner may request another branch", BranchScopePolicy.AllowsRequestedBranch(TenantTiers.Enterprise, Roles.AdminOwner, null, false, 2));
Check("Single-site refuses branch filter", !BranchScopePolicy.AllowsRequestedBranch(TenantTiers.Analytics, Roles.Manager, null, false, 1));

var modelOptions = new DbContextOptionsBuilder<TenantDbContext>()
    .UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=iMPrints_BranchModelOnly;Trusted_Connection=True;TrustServerCertificate=True;").Options;
using (var modelDb = new TenantDbContext(modelOptions))
{
    foreach (var type in new[] { typeof(Lead), typeof(PrintOrder), typeof(Inquiry), typeof(FollowUp),
        typeof(ReturnFeedback), typeof(Equipment), typeof(InventoryItem), typeof(DashboardKpiSnapshot),
        typeof(iMPrints.Infrastructure.Identity.ApplicationUser) })
    {
        var entity = modelDb.Model.FindEntityType(type)!;
        Check(type.Name + " nullable BranchId", entity.FindProperty("BranchId")?.IsNullable == true);
        Check(type.Name + " branch FK", entity.GetForeignKeys().Any(fk =>
            fk.PrincipalEntityType.ClrType == typeof(Branch) &&
            fk.Properties.Count == 1 && fk.Properties[0].Name == "BranchId"));
    }
    Check("Branch foundation migration registered", modelDb.Database.GetMigrations()
        .Contains("20261216100000_AddBranchFoundation"));

    // ToQueryString compiles the SQL and its parameters without opening a connection.
    modelDb.RequestBranchId = 1;
    var sql1 = modelDb.Customers.ToQueryString();
    var childSql = modelDb.PrintOrders.Include(x => x.Items).ToQueryString();
    modelDb.RequestBranchId = 2;
    var sql2 = modelDb.Customers.ToQueryString();
    Check("Customer query changes when branch scope changes", sql1.Contains("BranchId") && sql2.Contains("BranchId") && sql1 != sql2);
    Check("Order query has branch predicate", childSql.Contains("BranchId") && childSql.Contains("WHERE", StringComparison.OrdinalIgnoreCase));
    Check("Feedback order FK", modelDb.Model.FindEntityType(typeof(ReturnFeedback))!.GetForeignKeys().Any(f => f.PrincipalEntityType.ClrType == typeof(PrintOrder) && f.Properties.Single().Name == "PrintOrderId"));
    Check("Feedback link migration registered", modelDb.Database.GetMigrations().Contains("20261217100000_LinkFeedbackToPrintOrders"));
    Check("Feedback link SQL resolves scoped order", modelDb.ReturnFeedbacks.Where(r => r.PrintOrderId != null && r.PrintOrder.CustomerId == r.CustomerId).ToQueryString().Contains("PrintOrders"));
    Check("Customer normalization migration registered", modelDb.Database.GetMigrations().Contains("20261217180000_NormalizeCustomerIdentity"));
    var customerModel = modelDb.Model.FindEntityType(typeof(Customer))!;
    Check("Customer name and address are calculated columns", customerModel.FindProperty("FullName")!.GetComputedColumnSql() != null && customerModel.FindProperty("Address")!.GetComputedColumnSql() != null);
    Check("Atomic name and address fields mapped", new[] { "FirstName", "MiddleName", "LastName", "Suffix", "HouseUnit", "StreetName", "Barangay", "City", "Province", "PostalCode", "Country" }.All(f => customerModel.FindProperty(f) != null));
    Check("Tenant model matches migration snapshot", !modelDb.Database.HasPendingModelChanges());
}

var platformOptions = new DbContextOptionsBuilder<PlatformDbContext>().UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=iMPrints_PolicyModelOnly;Trusted_Connection=True;TrustServerCertificate=True;").Options;
using (var platformDb = new PlatformDbContext(platformOptions))
{
    Check("Policy migration registered", platformDb.Database.GetMigrations().Contains("20261217100100_AddPlatformPolicies"));
    Check("Policy acknowledgement unique per tenant/version", platformDb.Model.FindEntityType(typeof(TenantPolicyAcknowledgement))!.GetIndexes().Any(i => i.IsUnique && i.Properties.Select(p => p.Name).SequenceEqual(new[] { "TenantId", "PolicyVersionId" })));
    Check("Platform billing migration registered", platformDb.Database.GetMigrations().Contains("20261218023000_AddPlatformBillingAndPolicyCache"));
    Check("Payment duplicate guards mapped", platformDb.Model.FindEntityType(typeof(SubscriptionPayment))!.GetIndexes().Count(i => i.IsUnique) == 2);
    Check("Offline cloud policy cache has separate key", platformDb.Model.FindEntityType(typeof(PlatformPolicyCache))!.FindPrimaryKey()!.Properties.Single().Name == "SourceKey");
    Check("Platform model matches migration snapshot", !platformDb.Database.HasPendingModelChanges());
}
Check("Undefined rate", ReportingMath.Percent(0, 0) == null);
Check("Interpolated percentile", ReportingMath.Quantile([10, 20, 30, 40], .25m) == 17.5m);
Check("Single order", ReportingMath.Quantile([15], .99m) == 15);
Check("Maker cannot approve", !CampaignGovernance.SeparateActors(1, 1));
Check("Schedule bounds", !CampaignGovernance.ValidSchedule(DateTime.Today, DateTime.Today.AddDays(-1)));
var a = new DateTime(2026, 1, 1);
var p = new Period(a, a.AddMonths(2));
var data = new Data([new(1,1,"A",a,100),new(2,1,"A",a,200),new(3,2,"B",a.AddMonths(1),600),
    new(4,2,"B",a.AddYears(-2),20)], [new(1, a, "Converted", "Referral"), new(2, a, "Lost", "Referral")], true,
    new([new(1, a, a, a), new(2, a, a, a.AddDays(2))], [new(1, 1, a, 1), new(2, 2, a, null)],
        [new(1, 1, a), new(2, 1, a), new(1, 2, null)]));
var all = Calculate(data, p);
Check("Six KPI results", all.Count(x => x.Code.StartsWith("KPI_")) == 6);
Check("Six chart families", all.Where(x => x.Code.StartsWith("G")).Select(x => x.Code).Distinct().Count() == 6);
decimal[] expected = [50, 300, 50, 50, 50, 50];
for (int i = 0; i < 6; i++) Check(all[i].Code, all[i].Value == expected[i]);
Check("Box median", all.Single(x => x.Code == "G1" && x.Key == "P50").Value == 200);
Check("Histogram population", all.Where(x => x.Code == "G2" && x.Band == "Count").Sum(x => x.Value) == 2);
Check("Revenue growth", all.Last(x => x.Code == "G3").Band == "100%");
Check("First-ever acquisition", all.Where(x => x.Code == "G4").Sum(x => x.Value) == 1);
Check("Lost excluded from funnel", all.Where(x => x.Code == "G5").Sum(x => x.Value) == 1);
Check("Source counts reconcile", all.Where(x => x.Code == "G6").Sum(x => x.Value) == 2);
Check("Branch-attributed lead data enables conversion/funnel/source",
    Calculate(new([], [new(11, p.From, "Converted", "Walk-in")], true, new([], [], [])), p).Any(x => x.Code == "G5" && x.Value == 1)
    && Calculate(new([], [new(11, p.From, "Converted", "Walk-in")], true, new([], [], [])), p).Any(x => x.Code == "G6" && x.Value == 1));
var emptyBranch = new Data([], [], true, new([], [], []));
Check("Empty attributed branch returns KPI N/A", Calculate(emptyBranch, p).Take(6).All(x => x.Value == null));
Check("Empty attributed branch does not invent source counts", !Calculate(emptyBranch, p).Any(x => x.Code == "G6"));
Check("Unavailable lead guard (legacy fixtures)", Calculate(new([], [], false, new([], [], [])), p).All(x => x.Code != "G5" && x.Code != "G6"));
Check("No activity", Calculate(new([], [], false, new([], [], [])), p).Take(6).All(x => x.Value == null));

Check("Histogram overlay avoids double counting", SupportingRows(all.Where(x => x.Code == "G2").ToList()).Count == 2);
Check("Box sample avoids double counting", SupportingRows(all.Where(x => x.Code == "G1").ToList()).Count == 3);
Check("Zero baseline has no growth rate", Calculate(data with { Orders = [new(9, 1, "A", a.AddMonths(1), 99)] }, p).Last(x => x.Code == "G3").Band == "N/A");
// Exercise actual MVC routes and authentication without database setup, seeding or sync.
var builder = WebApplication.CreateBuilder();
builder.Logging.ClearProviders();
builder.WebHost.UseUrls("http://127.0.0.1:0");
builder.Services.AddControllers().AddApplicationPart(typeof(iMPrints.Api.Controllers.ReportingAnalyticsController).Assembly);
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddAuthorization();
await using var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
await app.StartAsync();
using var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
foreach (var path in new[] { "/api/branches/workspace", "/api/branches/unassigned", "/api/dashboard", "/api/dashboard/overview", "/api/dashboard/customers/1/history", "/api/dashboard/drilldown?code=G1", "/api/dashboard/reports/R1", "/api/dashboard/orders/1", "/api/dashboard/leads/1", "/api/printorders/quotes", "/api/retention-actions/analysis/promotion/1", "/api/subscriptions/catalog", "/api/subscriptions/income", "/api/policies" })
    Check("Unauthenticated " + path, (await client.GetAsync(path)).StatusCode == HttpStatusCode.Unauthorized);
await app.StopAsync();

// A deterministic population exercises the production projection without using a tenant.
var span = new Period(a, a.AddMonths(12));
var salesOrders = new List<Order>();
var lines = new List<Sale>();
var channels = new[] { "Referral", "Walk-in", "Online" };
var jobs = new[] { "Signage", "Stationery", "Shirts", "Stickers" };
var prospects = new List<LeadRow>();
var log = new List<Journey>();
var deliveries = new List<ReportingFacts.Delivery>();
var reviews = new List<Rating>();
var random = new Random(23);
for (int customer = 1; customer <= 121; customer++)
{
    var first = a.AddDays(random.Next(0, 350));
    var count = customer % 3 == 1 ? 1 : random.Next(2, 7);
    for (int j = 0; j < count; j++)
    {
        var date = first.AddDays(j * random.Next(6, 48));
        if (date >= span.End) break;
        var amount = Math.Round(11000m / (1 + customer / 10m) + random.Next(50, 500), 2);
        int id = salesOrders.Count + 1;
        salesOrders.Add(new(id, customer, "Studio " + customer, date, amount));
        lines.Add(new(id, jobs[random.Next(4)], random.Next(1, 10), amount));
        deliveries.Add(new(id, date, date.AddDays(3), date.AddDays(id % 11 == 0 ? 4 : 2)));
        reviews.Add(new(id, customer, date, id % 4 == 0 ? random.Next(1, 5) : 5, id % 29 == 0 ? "Return" : "Feedback"));
    }
}
for (int i = 1; i <= 180; i++)
{
    var date = a.AddDays(random.Next(350));
    prospects.Add(new(i, date, i % 4 == 0 ? "Converted" : "New", channels[i % 3]));
    if (i % 5 != 1) log.Add(new(i, date.AddHours(2), "Contacted"));
    if (i % 2 == 0) log.Add(new(i, date.AddDays(1), "Quoted"));
    if (i % 4 == 0) log.Add(new(i, date.AddDays(2), "Converted"));
}
var population = new Population(new(salesOrders, prospects, true, new(deliveries, [], [])), lines, reviews,
    [new(1, "Press", 20000), new(2, "Finishing", 7200), new(3, "Cutter", 73000)], 1, 1, log, 975000);
var (overview, selectedGroup) = BuildOverview(population, span, "V3", "top");
overview.Scope = "All branches";
Check("Overview includes six metrics and six charts", overview.Cards.Count == 12);
Check("Top buyer group uses ceiling and distinct buyers", selectedGroup!.RowCount == 25 && selectedGroup.Balanced);
Check("Compact audit evidence", iMPrints.Api.Controllers.PromotionsRetentionsManagementController.EvidenceDigest(selectedGroup).Length < 4000 && System.Text.Json.JsonSerializer.Serialize(selectedGroup).Length > 4000);
Check("Cumulative share reaches 100", overview.Cards[8].Points.Last().SecondaryValue == 100);
Check("Current-stage funnel reconciles without inventing history", BuildOverview(population with { Events = [] }, span, "V4", null).Overview.Cards[9].Points.Sum(x => x.Value) == population.Data.Leads.Count);
var changed = prospects.Select(l => l.Id == 1 ? l with { Stage = "Converted" } : l).ToList();
var changedPopulation = population with { Data = population.Data with { Leads = changed } };
var updated = BuildOverview(changedPopulation, span, "V4", "Converted");
Check("Lead mutation changes live converted count by one", updated.Overview.Cards[9].Points.Single(x => x.EvidenceKey == "Converted").Value ==
    overview.Cards[9].Points.Single(x => x.EvidenceKey == "Converted").Value + 1);
Check("Lead mutation also changes KPI", updated.Overview.Cards[3].Level > overview.Cards[3].Level);
Check("Changed-stage evidence reconciles", updated.Detail!.Balanced && updated.Detail.BasisDefinitionVersion == 4);
Check("No configured target", BuildOverview(population with { Target = null }, span, null, null).Overview.Cards[0].Level == null);
foreach (var c in overview.Cards.Concat(overview.Additional))
{
    var summary = BuildOverview(population, span, c.Code, null).Detail!;
    Check("Reconcile " + c.Code, summary.Balanced);
    if (c.Code.StartsWith("V")) foreach (var mark in c.Points)
    {
        var selected = BuildOverview(population, span, c.Code, mark.EvidenceKey).Detail!;
        if (selected == null || (selected.RowCount > 0 && !selected.Balanced)) throw new InvalidOperationException(c.Code + " " + mark.EvidenceKey);
    }
}
if (args.Contains("--visual-check"))
{
    var root = Environment.GetEnvironmentVariable("IMPRINTS_RENDER_PATH")!;
    await File.WriteAllTextAsync(Path.Combine(root, "overview.json"), System.Text.Json.JsonSerializer.Serialize(overview));
    selectedGroup.CanPropose = true;
    await File.WriteAllTextAsync(Path.Combine(root, "group.json"), System.Text.Json.JsonSerializer.Serialize(selectedGroup));
}
