using iMPrints.Domain.Constants;
using iMPrints.Domain.Entities;
using iMPrints.Domain.Pricing;
using iMPrints.Domain.Security;
using iMPrints.Domain.Validation;
using iMPrints.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace iMPrints.Infrastructure.Data;

public static class DbSeeder
{
    public const string DefaultPassword = "Password123!";

    private const string TenantACode = "TENANTA";
    private const string TenantBCode = "TENANTB";
    private const string TenantCCode = "TENANTC";

    private sealed record TenantDefinition(
        string CompanyName, string Code, string LocalKey, string CloudKey,
        string CredentialKey, string Tier);

    // The three demo companies and the subscription tier that gates their modules.
    private static readonly TenantDefinition[] TenantCatalog =
    {
        new("Tenant A", TenantACode, "TenantALocal", "TenantACloud", "TenantA", TenantTiers.Basic),
        new("Tenant B", TenantBCode, "TenantBLocal", "TenantBCloud", "TenantB", TenantTiers.Analytics),
        new("Tenant C", TenantCCode, "TenantCLocal", "TenantCCloud", "TenantC", TenantTiers.Enterprise)
    };

    /// <summary>
    /// The local databases are the offline fallback and must always have the latest schema,
    /// even while the application is running against the cloud. The local platform database
    /// also keeps a copy of every tenant row so B and C can still log in during an outage.
    /// </summary>
    public static async Task EnsureLocalSchemasAsync(IConfiguration configuration)
    {
        var platformLocal = configuration.GetConnectionString("PlatformLocal");
        if (!string.IsNullOrWhiteSpace(platformLocal))
        {
            var options = new DbContextOptionsBuilder<PlatformDbContext>()
                .UseSqlServer(platformLocal)
                .Options;
            await using var platform = new PlatformDbContext(options);
            await platform.Database.MigrateAsync();

            await EnsureTenantRowsAsync(platform, configuration,
                configuration.GetConnectionString("TenantALocal") ?? string.Empty);
        }

        foreach (var definition in TenantCatalog)
        {
            var local = configuration.GetConnectionString(definition.LocalKey);
            if (string.IsNullOrWhiteSpace(local)) continue;

            var options = new DbContextOptionsBuilder<TenantDbContext>()
                .UseSqlServer(local)
                .Options;
            await using var tenant = new TenantDbContext(options);
            await tenant.Database.MigrateAsync();
            await RepairKnownSampleLinksAsync(tenant, definition.Tier == TenantTiers.Enterprise);
        }
    }

    public static async Task SeedAsync(IServiceProvider services, string tenantAConnectionString)
    {
        using var scope = services.CreateScope();
        var platform = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var provider = scope.ServiceProvider.GetRequiredService<TenantDbProvider>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        // ---------- Database 1: Platform (Super Admin) ----------
        await PrepareAsync(platform);
        await SeedIdentityAsync(platform,
            new[] { Roles.SuperAdmin },
            new[] { ("superadmin", "Juan Dela Cruz", Roles.SuperAdmin) });

        // Every tenant is listed, with its subscription tier kept in step.
        await EnsureTenantRowsAsync(platform, configuration, tenantAConnectionString);

        // ---------- Database 2: Tenants A, B and C ----------
        await SeedTenantAsync(platform, provider, configuration, TenantACode,
            new[] { Roles.AdminOwner, Roles.Manager, Roles.Staff },
            new[]
            {
                ("admin", "John Doe", Roles.AdminOwner),
                ("manager", "Jane Doe", Roles.Manager),
                ("staff", "Mark Smith", Roles.Staff)
            },
            seedBranches: false);

        await SeedTenantAsync(platform, provider, configuration, TenantBCode,
            new[] { Roles.AdminOwner, Roles.Manager, Roles.Staff },
            new[]
            {
                ("adminb", "Bianca Cruz", Roles.AdminOwner),
                ("managerb", "Ben Ramos", Roles.Manager),
                ("staffb", "Bella Torres", Roles.Staff)
            },
            seedBranches: false);

        await SeedTenantAsync(platform, provider, configuration, TenantCCode,
            new[] { Roles.AdminOwner, Roles.Branch, Roles.Manager, Roles.Staff },
            new[]
            {
                ("adminc", "Carlos Reyes", Roles.AdminOwner),
                ("branchc", "Catherine Lim", Roles.Branch),
                ("managerc", "Carlo Bautista", Roles.Manager),
                ("staffc", "Celine Cruz", Roles.Staff)
            },
            seedBranches: true);
    }

    /// <summary>Creates or updates the Platform tenant list for all three demo companies.</summary>
    private static async Task EnsureTenantRowsAsync(PlatformDbContext platform,
        IConfiguration configuration, string tenantAConnectionString)
    {
        foreach (var definition in TenantCatalog)
        {
            var local = configuration.GetConnectionString(definition.LocalKey) ?? string.Empty;
            var cloud = configuration.GetConnectionString(definition.CloudKey) ?? string.Empty;

            var connectionString = definition.Code == TenantACode &&
                                   !string.IsNullOrWhiteSpace(tenantAConnectionString)
                ? tenantAConnectionString
                : local;

            var tenant = await platform.Tenants.FirstOrDefaultAsync(t => t.Code == definition.Code);
            if (tenant == null)
            {
                tenant = new Tenant
                {
                    CompanyName = definition.CompanyName,
                    Code = definition.Code,
                    ConnectionString = connectionString,
                    TenantTier = definition.Tier,
                    Plan = definition.Tier,
                    SyncEnabled = true,
                    SubscriptionStatus = "Active",
                    StartDate = DateTime.Today,
                    EndDate = DateTime.Today.AddYears(1)
                };
                platform.Tenants.Add(tenant);
            }

            // These three demonstration tenants define distinct capability profiles.
            // Preserve billing, dates and status, but keep the actual plan entitlement canonical.
            tenant.TenantTier = definition.Tier;
            tenant.Plan = definition.Tier;
            if (tenant.Id > 0)
            {
                var subscription = await platform.Subscriptions.FirstOrDefaultAsync(x => x.TenantId == tenant.Id);
                if (subscription != null) subscription.PlanCode = definition.Tier;
            }
            tenant.LocalConnectionStringKey = definition.LocalKey;
            tenant.CloudConnectionStringKey = definition.CloudKey;
            tenant.CredentialKey = definition.CredentialKey;
            tenant.DatabaseMode = string.IsNullOrWhiteSpace(cloud) ? "Local" : "Cloud";
            // Always keep the stored connection string in step with the database the app actually
            // reads, so demo users are seeded exactly where login looks for them (a stale value from
            // an older database name used to leave TENANTB / TENANTC without their users).
            if (!string.IsNullOrWhiteSpace(connectionString))
                tenant.ConnectionString = connectionString;
            if (string.IsNullOrWhiteSpace(tenant.SubscriptionStatus))
                tenant.SubscriptionStatus = "Active";
            if (tenant.StartDate == default)
                tenant.StartDate = DateTime.Today;
            if (tenant.EndDate == default)
                tenant.EndDate = DateTime.Today.AddYears(1);
        }

        await platform.SaveChangesAsync();
    }

    private static string LocalKeyFor(string tenantCode) =>
        TenantCatalog.First(t => t.Code == tenantCode).LocalKey;

    private static async Task SeedTenantAsync(PlatformDbContext platform, TenantDbProvider provider,
        IConfiguration configuration, string tenantCode, string[] roles,
        (string Username, string FullName, string Role)[] users, bool seedBranches)
    {
        var tenant = await platform.Tenants.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code == tenantCode);
        if (tenant == null) return;

        var connectionString = string.IsNullOrWhiteSpace(tenant.ConnectionString)
            ? configuration.GetConnectionString(LocalKeyFor(tenantCode))
            : tenant.ConnectionString;

        if (string.IsNullOrWhiteSpace(connectionString)) return;

        var db = provider.Create(connectionString);
        await PrepareAsync(db);
        var newDemoDatabase = !await db.Users.AnyAsync() && !await db.Customers.AnyAsync()
            && !await db.Branches.AnyAsync();
        if (newDemoDatabase) await SeedIdentityAsync(db, roles, users);
        else await SeedIdentityAsync(db, roles, Array.Empty<(string Username, string FullName, string Role)>());

        bool branched = seedBranches && TenantTiers.Normalize(tenant.TenantTier) == TenantTiers.Enterprise;
        if (newDemoDatabase)
        {
            await SeedTenantDataAsync(db);
            await SeedBaseDemoDataAsync(db);
            await SeedTransactionDataAsync(db);
            await SeedPrintingDataAsync(db);
            await SeedBiDemoDataAsync(db);
            await SeedBiImprovementDataAsync(db);
        }

        if (branched)
        {
            await SeedBranchDataAsync(db);

            // Only the newly created demo database has known fixture ownership. Never
            // reassign existing accounts or customer records during a normal restart.
            if (newDemoDatabase)
            {
                var branchId = await db.Branches.Where(b => b.Code == "BR-DAVAO")
                    .Select(b => b.Id).SingleAsync();
                await AssignUsersToBranchAsync(db, branchId,
                    users.Where(u => u.Role != Roles.AdminOwner).Select(u => u.Username));
                var tagum = await db.Branches.Where(b => b.Code == "BR-TAGUM").Select(b => b.Id).SingleAsync();
                await SeedIdentityAsync(db, roles, new[] {
                    ("managertagum", "Tagum Demo Manager", Roles.Manager),
                    ("stafftagum", "Tagum Demo Staff", Roles.Staff)
                });
                await AssignUsersToBranchAsync(db, tagum, new[] { "managertagum", "stafftagum" });
                foreach (var customer in await db.Customers.ToListAsync()) customer.BranchId = branchId;
                foreach (var lead in await db.Leads.ToListAsync()) lead.BranchId = branchId;
                foreach (var item in await db.InventoryItems.ToListAsync()) item.BranchId = branchId;
                foreach (var machine in await db.Equipment.ToListAsync()) machine.BranchId = branchId;
                foreach (var order in await db.PrintOrders.ToListAsync()) order.BranchId = branchId;
                foreach (var inquiry in await db.Inquiries.ToListAsync()) inquiry.BranchId = branchId;
                foreach (var followUp in await db.FollowUps.ToListAsync()) followUp.BranchId = branchId;
                foreach (var feedback in await db.ReturnFeedbacks.ToListAsync()) feedback.BranchId = branchId;
                await db.SaveChangesAsync();
            }
        }

        // Only a fresh demo database receives new review fixtures at startup. The PO
        // and its confirmed fixture branch already exist before any review is inserted.
        if (newDemoDatabase) await SeedOrderLinkedFeedbackAsync(db, branched);
        await RepairKnownSampleLinksAsync(db, branched);
    }

    private static async Task SeedOrderLinkedFeedbackAsync(TenantDbContext db, bool enterprise)
    {
        if (await db.ReturnFeedbacks.AnyAsync()) return;
        var orders = (await db.PrintOrders.AsNoTracking().Include(o => o.Customer).Include(o => o.Items)
            .Where(o => o.Status == "Completed" && o.OrderDate <= DateTime.Today).OrderByDescending(o => o.OrderDate).ThenBy(o => o.Id)
            .ToListAsync())
            .Where(o => DemoFeedbackSamples.IsOriginalSampleOrder(o) && o.Items.Count > 0 &&
                enterprise == o.Customer.BranchId.HasValue && (o.BranchId ?? o.Customer.BranchId) == o.Customer.BranchId)
            .Take(12).ToList();
        for (int i = 0; i < orders.Count; i++)
        {
            var order = orders[i];
            var day = order.CompletedAt?.Date ?? order.OrderDate.Date;
            if (day < order.OrderDate.Date) day = order.OrderDate.Date;
            if (day > DateTime.Today) day = DateTime.Today;
            string number = order.OrderNumber;
            db.ReturnFeedbacks.Add(new ReturnFeedback {
                CustomerId = order.CustomerId, BranchId = order.Customer.BranchId, PrintOrderId = order.Id,
                Type = "Complaint", Subject = $"Sample complaint #{i + 1}",
                Details = DemoFeedbackSamples.ComplaintDetails, Rating = 0, Status = "In Review",
                DateRecorded = day, RecordedBy = "manager", CreatedAt = DateTime.Now
            });
            db.ReturnFeedbacks.Add(new ReturnFeedback {
                CustomerId = order.CustomerId, BranchId = order.Customer.BranchId, PrintOrderId = order.Id,
                Type = "Feedback", Subject = $"Sample customer feedback #{i + 1}",
                Details = DemoFeedbackSamples.FeedbackDetails, Rating = 3 + i % 3, Status = "Resolved",
                DateRecorded = day, RecordedBy = "staff", CreatedAt = DateTime.Now
            });
            if (i == 0)
                db.ReturnFeedbacks.Add(new ReturnFeedback {
                    CustomerId = order.CustomerId, BranchId = order.Customer.BranchId, PrintOrderId = order.Id,
                    Type = "Return", Subject = $"Sample return for {number}",
                    Details = "Illustrative return request for a completed sample print order.", Rating = 0,
                    Status = "Pending", DateRecorded = day, RecordedBy = "staff", CreatedAt = DateTime.Now
                });
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Repair only the old shipped, identifiable synthetic review templates.
    /// Reuse only compatible original synthetic purchases; never attach real/unknown
    /// records or fabricate a new purchase at normal startup.</summary>
    private static async Task RepairKnownSampleLinksAsync(TenantDbContext db, bool enterprise)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var unlinked = await db.ReturnFeedbacks.Include(r => r.Customer)
            .Where(r => r.PrintOrderId == null).ToListAsync();
        var fixtures = unlinked.Select(r => (Row: r, Kind: DemoFeedbackSamples.Identify(r.Type, r.Subject, r.Details, r.Customer.Email)))
            .Where(x => x.Kind != null).ToList();
        if (fixtures.Count == 0) { await transaction.CommitAsync(); return; }
        var customerIds = fixtures.Select(f => f.Row.CustomerId).Distinct().ToList();
        var orders = await db.PrintOrders.AsNoTracking().Include(o => o.Items)
            .Where(o => customerIds.Contains(o.CustomerId) && o.Status != "Cancelled").ToListAsync();
        var activeBranches = enterprise
            ? await db.Branches.AsNoTracking().Where(b => b.IsActive).Select(b => b.Id).ToListAsync()
            : new List<int>();
        int repaired = 0;
        foreach (var fixture in fixtures)
        {
            var row = fixture.Row;
            int? branch = row.Customer.BranchId;
            if (enterprise && (!branch.HasValue || !activeBranches.Contains(branch.Value))) continue;
            var match = orders.Where(o => DemoFeedbackSamples.CanPair(row, o, branch, enterprise, fixture.Kind!))
                .OrderByDescending(o => o.Status == "Completed" && o.CompletedAt.HasValue && o.CompletedAt.Value.Date <= row.DateRecorded.Date)
                .ThenByDescending(o => o.OrderDate).ThenBy(o => o.Id).FirstOrDefault();
            if (match == null) continue;
            row.PrintOrderId = match.Id;
            row.BranchId = branch;
            repaired++;
        }
        if (repaired > 0) await db.SaveChangesAsync();
        await transaction.CommitAsync();
        Console.WriteLine($"[iMPrints] {repaired} identifiable demo review(s) associated with existing synthetic purchases; {fixtures.Count - repaired} require a confirmed sample purchase or branch assignment.");
    }

    // Uses migrations if you created them, otherwise creates the tables directly.
    private static async Task PrepareAsync(DbContext db)
    {
        await db.Database.MigrateAsync();
    }

    private static async Task SeedIdentityAsync(
        IdentityDbContext<ApplicationUser, IdentityRole<int>, int> db,
        string[] roles,
        (string Username, string FullName, string Role)[] users)
    {
        foreach (var role in roles)
        {
            if (!await db.Roles.AnyAsync(r => r.Name == role))
                db.Roles.Add(new IdentityRole<int> { Name = role, NormalizedName = role.ToUpperInvariant() });
        }
        await db.SaveChangesAsync();

        var hasher = new PasswordHasher<ApplicationUser>();
        foreach (var (username, fullName, role) in users)
        {
            var normalized = username.ToUpperInvariant();
            if (await db.Users.AnyAsync(u => u.NormalizedUserName == normalized)) continue;

            var user = new ApplicationUser
            {
                UserName = username,
                NormalizedUserName = normalized,
                Email = $"{username}@imprints.local",
                NormalizedEmail = $"{username}@imprints.local".ToUpperInvariant(),
                EmailConfirmed = true,
                FullName = fullName,
                IsActive = true,
                SecurityStamp = Guid.NewGuid().ToString()
            };
            user.PasswordHash = hasher.HashPassword(user, DefaultPassword);
            db.Users.Add(user);
            await db.SaveChangesAsync();

            var roleId = await db.Roles.Where(r => r.Name == role).Select(r => r.Id).FirstAsync();
            db.UserRoles.Add(new IdentityUserRole<int> { UserId = user.Id, RoleId = roleId });
            await db.SaveChangesAsync();
        }
    }

    private static async Task SeedTenantDataAsync(TenantDbContext db)
    {
        if (await db.Customers.AnyAsync()) return;

        var customers = new List<Customer>
        {
            new() { FirstName = "Maria", LastName = "Santos",   Email = "maria.santos@email.com",   Phone = "0917-111-2233", City = "Davao City", CreatedAt = DateTime.Now },
            new() { FirstName = "Pedro", LastName = "Reyes",    Email = "pedro.reyes@email.com",    Phone = "0918-222-3344", City = "Tagum City", CreatedAt = DateTime.Now },
            new() { FirstName = "Ana", LastName = "Dizon",      Email = "ana.dizon@email.com",      Phone = "0919-333-4455", City = "Digos City", CreatedAt = DateTime.Now },
            new() { FirstName = "Carlo", LastName = "Mendoza",  Email = "carlo.mendoza@email.com",  Phone = "0920-444-5566", City = "Davao City", CreatedAt = DateTime.Now },
            new() { FirstName = "Liza", LastName = "Fernandez", Email = "liza.fernandez@email.com", Phone = "0921-555-6677", City = "Panabo City", CreatedAt = DateTime.Now },
        };
        db.Customers.AddRange(customers);
        await db.SaveChangesAsync();

        db.Inquiries.AddRange(
            new Inquiry
            {
                CustomerId = customers[0].Id,
                ServiceRequested = "Tarpaulin",
                InquiryDate = DateTime.Today.AddDays(-3),
                Description = "Asking for the price of a 3x6 ft tarpaulin for a birthday.",
                Status = "Open",
                RecordedBy = "staff",
                CreatedAt = DateTime.Now
            },
            new Inquiry
            {
                CustomerId = customers[1].Id,
                ServiceRequested = "Customized Stickers",
                InquiryDate = DateTime.Today.AddDays(-2),
                Description = "100 pcs vinyl stickers for a small business logo.",
                Status = "In Progress",
                RecordedBy = "staff",
                CreatedAt = DateTime.Now
            },
            new Inquiry
            {
                CustomerId = customers[2].Id,
                ServiceRequested = "Invitations",
                InquiryDate = DateTime.Today.AddDays(-1),
                Description = "50 wedding invitations, needs sample layouts.",
                Status = "Open",
                RecordedBy = "manager",
                CreatedAt = DateTime.Now
            });

        await db.SaveChangesAsync();
    }


    private static async Task SeedTransactionDataAsync(TenantDbContext db)
    {
        var customerIds = await db.Customers
            .OrderBy(c => c.Id)
            .Select(c => c.Id)
            .ToListAsync();

        if (customerIds.Count == 0) return;

        // 100 INQUIRIES
        int inquiryCount = await db.Inquiries.CountAsync();
        int inquiriesToAdd = Math.Max(0, 100 - inquiryCount);

        var services = await db.Inquiries
            .Select(i => i.ServiceRequested)
            .Distinct().ToListAsync();

        var inquiryStatuses = await db.Inquiries
            .Select(i => i.Status)
            .Distinct().ToListAsync();

        if (services.Count == 0) services.Add("Tarpaulin");
        if (inquiryStatuses.Count == 0) inquiryStatuses.Add("Open");

        var inquiries = new List<Inquiry>();

        for (int i = 0; i < inquiriesToAdd; i++)
        {
            inquiries.Add(new Inquiry
            {
                CustomerId = customerIds[i % customerIds.Count],
                ServiceRequested = services[i % services.Count],
                InquiryDate = DateTime.Today.AddDays(-(i % 30)),
                Description = $"Sample inquiry transaction #{inquiryCount + i + 1}. Customer requested a quotation and service information.",
                Status = inquiryStatuses[i % inquiryStatuses.Count],
                RecordedBy = i % 2 == 0 ? "staff" : "manager",
                CreatedAt = DateTime.Now
            });
        }

        db.Inquiries.AddRange(inquiries);

        await db.SaveChangesAsync();
    }


    // ---------- MAIN TRANSACTION: Printing Services (price list + sample print orders) ----------
    // Change this number if your professor wants a different volume of printing transactions.
    private const int TargetPrintOrders = 30;

    private static async Task SeedPrintingDataAsync(TenantDbContext db)
    {
        if (!await db.PrintServices.AnyAsync())
        {
            db.PrintServices.AddRange(
                new PrintService { Name = "Document Printing - Black & White (A4)", Category = "Document Printing", PricingMethod = Lookups.PricingPerPiece, UnitLabel = "page", UnitPrice = 2m, IsActive = true },
                new PrintService { Name = "Document Printing - Colored (A4)", Category = "Document Printing", PricingMethod = Lookups.PricingPerPiece, UnitLabel = "page", UnitPrice = 8m, IsActive = true },
                new PrintService { Name = "Tarpaulin (Glossy)", Category = "Tarpaulin", PricingMethod = Lookups.PricingPerSqFt, UnitLabel = "sq ft", UnitPrice = 15m, IsActive = true },
                new PrintService { Name = "Customized Stickers (Vinyl)", Category = "Customized Stickers", PricingMethod = Lookups.PricingPerPiece, UnitLabel = "pc", UnitPrice = 6m, IsActive = true },
                new PrintService { Name = "Wedding / Event Invitations", Category = "Invitations", PricingMethod = Lookups.PricingPerPiece, UnitLabel = "pc", UnitPrice = 25m, IsActive = true },
                new PrintService { Name = "Mug Printing", Category = "Other Personalized Printing", PricingMethod = Lookups.PricingPerPiece, UnitLabel = "pc", UnitPrice = 150m, IsActive = true },
                new PrintService { Name = "T-shirt Printing", Category = "Other Personalized Printing", PricingMethod = Lookups.PricingPerPiece, UnitLabel = "pc", UnitPrice = 280m, IsActive = true });
            await db.SaveChangesAsync();
        }

        if (await db.PrintOrders.AnyAsync()) return;

        var services = await db.PrintServices.OrderBy(s => s.Id).ToListAsync();
        var customerIds = await db.Customers.OrderBy(c => c.Id).Select(c => c.Id).ToListAsync();
        if (services.Count == 0 || customerIds.Count == 0) return;

        // Spread the sample orders over every workflow stage.
        string[] stages = { "Pending", "In Production", "Ready", "Completed", "Completed", "Cancelled" };
        string[] methods = Lookups.PaymentMethods;
        var orders = new List<PrintOrder>();

        for (int i = 0; i < TargetPrintOrders; i++)
        {
            string stage = stages[i % stages.Length];
            var date = DateTime.Today.AddDays(-(i % 30));
            var order = new PrintOrder
            {
                SyncId = Guid.NewGuid(),
                OrderNumber = $"TMP-{i + 1:D5}",
                CustomerId = customerIds[i % customerIds.Count],
                OrderDate = date,
                DueDate = date.AddDays(3),
                FulfillmentMethod = i % 4 == 0 ? "Delivery" : "Pickup",
                DeliveryAddress = i % 4 == 0 ? "Davao City (sample delivery address)" : "",
                Notes = "Sample print order.",
                Status = stage,
                RecordedBy = i % 2 == 0 ? "staff" : "manager",
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now
            };

            int lineCount = 1 + (i % 3);
            for (int k = 0; k < lineCount; k++)
            {
                var svc = services[(i + k) % services.Count];
                int qty = svc.PricingMethod == Lookups.PricingPerSqFt ? 1 + (i % 3) : 10 * (1 + ((i + k) % 5));
                decimal? w = svc.PricingMethod == Lookups.PricingPerSqFt ? 3m : (decimal?)null;
                decimal? h = svc.PricingMethod == Lookups.PricingPerSqFt ? 2m + (i % 4) : (decimal?)null;
                order.Items.Add(new PrintOrderItem
                {
                    PrintServiceId = svc.Id,
                    ServiceName = svc.Name,
                    Specification = svc.PricingMethod == Lookups.PricingPerSqFt ? "Eyelets on all corners" : "Standard finish",
                    Quantity = qty,
                    Width = w,
                    Height = h,
                    UnitPrice = svc.UnitPrice,
                    LineTotal = PrintPricing.LineTotal(svc.PricingMethod, qty, w, h, svc.UnitPrice)
                });
            }

            order.Subtotal = order.Items.Sum(x => x.LineTotal);
            order.Discount = i % 5 == 0 ? Math.Round(order.Subtotal * 0.05m, 2) : 0m;
            order.TotalAmount = order.Subtotal - order.Discount;

            // Payments that match the stage
            decimal paid = 0m;
            if (stage == "Completed" || (stage == "Ready" && i % 2 == 0)) paid = order.TotalAmount;
            else if (stage == "In Production" || stage == "Ready") paid = Math.Round(order.TotalAmount / 2m, 2);

            if (paid > 0m)
            {
                order.Payments.Add(new Payment
                {
                    SyncId = Guid.NewGuid(),
                    PaymentDate = date.AddHours(10),
                    Amount = paid,
                    Method = methods[i % methods.Length],
                    ReferenceNo = "",
                    ReceivedBy = order.RecordedBy
                });
            }
            order.AmountPaid = paid;
            order.PaymentStatus = PrintPricing.PaymentStatusFor(order.TotalAmount, paid);
            if (stage == "Completed") order.CompletedAt = date.AddDays(2);

            orders.Add(order);
        }

        db.PrintOrders.AddRange(orders);
        await db.SaveChangesAsync();

        foreach (var o in orders)
            o.OrderNumber = $"PO-{o.OrderDate:yyyyMMdd}-{o.Id:D5}";
        await db.SaveChangesAsync();
    }


    /// <summary>
    /// BI demo top-up. The original seeder created customers, orders and leads only, so the
    /// Command Center graphs for equipment downtime, customer recency and stock health were
    /// empty. This method is idempotent and also runs on databases seeded by an older build.
    /// </summary>
    private static async Task SeedBiDemoDataAsync(TenantDbContext db)
    {
        await SeedInventoryAsync(db);
        await SeedEquipmentAsync(db);
        await SeedMaintenanceAsync(db);
        await SeedPrintJobsAsync(db);
        await SeedDormantCustomersAsync(db);
        await EnsureCurrentMonthRevenueAsync(db);
        await BackfillCustomerLoyaltyAsync(db);
    }

    private static async Task SeedInventoryAsync(TenantDbContext db)
    {
        if (await db.InventoryItems.AnyAsync()) return;

        var now = DateTime.UtcNow;
        db.InventoryItems.AddRange(
            new InventoryItem { SyncId = Guid.NewGuid(), ItemCode = "INV-PAPER-A4", Name = "A4 Bond Paper 80gsm", Category = "Paper", Unit = "ream", UnitPrice = 250m, QuantityOnHand = 40m, ReorderLevel = 20m, UpdatedAt = now },
            new InventoryItem { SyncId = Guid.NewGuid(), ItemCode = "INV-PAPER-A3", Name = "A3 Bond Paper 80gsm", Category = "Paper", Unit = "ream", UnitPrice = 420m, QuantityOnHand = 8m, ReorderLevel = 15m, UpdatedAt = now },
            new InventoryItem { SyncId = Guid.NewGuid(), ItemCode = "INV-INK-BK", Name = "Black Ink Bottle 70ml", Category = "Ink", Unit = "bottle", UnitPrice = 480m, QuantityOnHand = 6m, ReorderLevel = 8m, UpdatedAt = now },
            new InventoryItem { SyncId = Guid.NewGuid(), ItemCode = "INV-INK-CM", Name = "Cyan Ink Bottle 70ml", Category = "Ink", Unit = "bottle", UnitPrice = 520m, QuantityOnHand = 14m, ReorderLevel = 8m, UpdatedAt = now },
            new InventoryItem { SyncId = Guid.NewGuid(), ItemCode = "INV-TARP-13", Name = "Tarpaulin Roll 13oz", Category = "Paper", Unit = "roll", UnitPrice = 1800m, QuantityOnHand = 3m, ReorderLevel = 2m, UpdatedAt = now },
            new InventoryItem { SyncId = Guid.NewGuid(), ItemCode = "INV-STICKER", Name = "Vinyl Sticker Sheet", Category = "Consumable", Unit = "sheet", UnitPrice = 18m, QuantityOnHand = 120m, ReorderLevel = 50m, UpdatedAt = now });

        await db.SaveChangesAsync();
    }

    private static async Task SeedEquipmentAsync(TenantDbContext db)
    {
        if (await db.Equipment.AnyAsync()) return;

        var now = DateTime.UtcNow;
        db.Equipment.AddRange(
            new Equipment { SyncId = Guid.NewGuid(), EquipmentCode = "EQ-PRN-01", Name = "Canon imageRUNNER 2530", Type = "Printer", Model = "imageRUNNER 2530", Status = "Operational", MeterBlack = 184250, MeterColor = 42100, LastMaintenanceAt = now.AddDays(-20), NextMaintenanceDue = now.AddDays(10), UpdatedAt = now },
            new Equipment { SyncId = Guid.NewGuid(), EquipmentCode = "EQ-PRN-02", Name = "Epson SureColor P700", Type = "Printer", Model = "SureColor P700", Status = "Operational", MeterBlack = 76200, MeterColor = 51800, LastMaintenanceAt = now.AddDays(-12), NextMaintenanceDue = now.AddDays(18), UpdatedAt = now },
            new Equipment { SyncId = Guid.NewGuid(), EquipmentCode = "EQ-CUT-01", Name = "Graphtec CE7000 Cutter", Type = "Cutter", Model = "CE7000-60", Status = "Maintenance", MeterBlack = 0, MeterColor = 0, LastMaintenanceAt = now.AddDays(-2), NextMaintenanceDue = now.AddDays(28), UpdatedAt = now },
            new Equipment { SyncId = Guid.NewGuid(), EquipmentCode = "EQ-LAM-01", Name = "GBC HeatSeal Laminator", Type = "Laminator", Model = "HeatSeal H310", Status = "Operational", MeterBlack = 0, MeterColor = 0, LastMaintenanceAt = now.AddDays(-30), NextMaintenanceDue = now.AddDays(60), UpdatedAt = now });

        await db.SaveChangesAsync();
    }

    private static async Task SeedMaintenanceAsync(TenantDbContext db)
    {
        if (await db.MaintenanceRecords.AnyAsync()) return;

        var equipment = await db.Equipment.OrderBy(e => e.Id).ToListAsync();
        if (equipment.Count < 3) return;

        // Dated inside the current UTC month so the downtime graph is never empty.
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        db.MaintenanceRecords.AddRange(
            new MaintenanceRecord { SyncId = Guid.NewGuid(), EquipmentId = equipment[1].Id, Type = "Preventive", StartedAt = monthStart.AddHours(6), EndedAt = monthStart.AddHours(7).AddMinutes(30), DowntimeMinutes = 90, Cost = 1500m, Technician = "Tech One", Notes = "Scheduled print-head cleaning and alignment.", UpdatedAt = now },
            new MaintenanceRecord { SyncId = Guid.NewGuid(), EquipmentId = equipment[2].Id, Type = "Repair", StartedAt = monthStart.AddHours(10), EndedAt = monthStart.AddHours(14), DowntimeMinutes = 240, Cost = 4200m, Technician = "Tech Two", Notes = "Cutter blade replacement after a jam.", UpdatedAt = now },
            new MaintenanceRecord { SyncId = Guid.NewGuid(), EquipmentId = equipment[0].Id, Type = "Preventive", StartedAt = monthStart.AddHours(16), EndedAt = monthStart.AddHours(16).AddMinutes(45), DowntimeMinutes = 45, Cost = 800m, Technician = "Tech One", Notes = "Toner and roller inspection.", UpdatedAt = now });

        await db.SaveChangesAsync();
    }

    private static async Task SeedPrintJobsAsync(TenantDbContext db)
    {
        if (await db.PrintJobs.AnyAsync()) return;

        var equipment = await db.Equipment.OrderBy(e => e.Id).ToListAsync();
        if (equipment.Count == 0) return;

        var items = await db.PrintOrderItems.OrderBy(i => i.Id).Take(6).ToListAsync();
        if (items.Count == 0) return;

        var now = DateTime.UtcNow;
        int number = 1;
        foreach (var item in items)
        {
            var machine = equipment[(number - 1) % equipment.Count];
            var started = now.AddDays(-number);
            db.PrintJobs.Add(new PrintJob
            {
                SyncId = Guid.NewGuid(),
                PrintOrderItemId = item.Id,
                EquipmentId = machine.Id,
                JobNumber = $"JOB-{number:D4}",
                PaperStock = "Bond 80gsm",
                PaperSize = "A4",
                SheetsUsed = item.Quantity,
                Copies = 1,
                InkConsumptionMl = 12.5m,
                WasteSheets = 2m,
                StartedAt = started,
                CompletedAt = started.AddHours(2),
                DowntimeMinutes = 0,
                Status = "Done",
                RecordedBy = "staff",
                UpdatedAt = now
            });
            number++;
        }

        await db.SaveChangesAsync();
    }

    private static async Task SeedDormantCustomersAsync(TenantDbContext db)
    {
        // These customers last bought 90+ days ago and deliberately have no recent completed
        // orders, so the Customer Recency graph and the retention flow always have candidates.
        var dormant = new[]
        {
            new { Name = "Ramon Dela Vega", First = "Ramon", Last = "Dela Vega", Email = "ramon.delavega@email.com", Phone = "0925-444-0001", Address = "Davao City", DaysAgo = 130, Ltv = 18500m },
            new { Name = "Grace Tan", First = "Grace", Last = "Tan", Email = "grace.tan@email.com", Phone = "0926-555-0002", Address = "Tagum City", DaysAgo = 210, Ltv = 12300m },
            new { Name = "Ferdinand Uy", First = "Ferdinand", Last = "Uy", Email = "ferdinand.uy@email.com", Phone = "0927-666-0003", Address = "Digos City", DaysAgo = 95, Ltv = 22800m }
        };

        var now = DateTime.UtcNow;
        foreach (var d in dormant)
        {
            if (await db.Customers.AnyAsync(c => c.FullName == d.Name)) continue;

            db.Customers.Add(new Customer
            {
                SyncId = Guid.NewGuid(),
                CustomerCode = "CUST-DORM-" + d.DaysAgo,
                FirstName = d.First,
                LastName = d.Last,
                Email = d.Email,
                Phone = d.Phone,
                City = d.Address,
                IsActive = true,
                CreatedAt = now.AddDays(-400),
                LastOrderAt = now.AddDays(-d.DaysAgo),
                LifetimeValue = d.Ltv,
                UpdatedAt = now
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task EnsureCurrentMonthRevenueAsync(TenantDbContext db)
    {
        var now = DateTime.UtcNow;
        var monthStart = new DateTime(now.Year, now.Month, 1);
        if (await db.PrintOrders.AnyAsync(o => o.Status == "Completed" && o.OrderDate >= monthStart))
            return;

        var services = await db.PrintServices.OrderBy(s => s.Id).ToListAsync();
        var customerId = await db.Customers.OrderBy(c => c.Id).Select(c => (int?)c.Id).FirstOrDefaultAsync();
        if (services.Count == 0 || customerId == null) return;

        var date = now.Date;
        var order = new PrintOrder
        {
            SyncId = Guid.NewGuid(),
            OrderNumber = "NEW-" + now.Ticks,
            CustomerId = customerId.Value,
            OrderDate = date,
            DueDate = date.AddDays(2),
            FulfillmentMethod = "Pickup",
            DeliveryAddress = "",
            Notes = "Completed this month so the revenue KPI and graph are populated.",
            Status = "Completed",
            RecordedBy = "staff",
            CreatedAt = now,
            UpdatedAt = now,
            CompletedAt = date.AddDays(1)
        };

        var doc = services.FirstOrDefault(s => s.Category == "Document Printing") ?? services[0];
        var tarp = services.FirstOrDefault(s => s.Category == "Tarpaulin") ?? services[Math.Min(1, services.Count - 1)];

        order.Items.Add(new PrintOrderItem
        {
            PrintServiceId = doc.Id,
            ServiceName = doc.Name,
            Specification = "Standard finish",
            Quantity = 500,
            UnitPrice = doc.UnitPrice,
            LineTotal = PrintPricing.LineTotal(doc.PricingMethod, 500, null, null, doc.UnitPrice)
        });
        order.Items.Add(new PrintOrderItem
        {
            PrintServiceId = tarp.Id,
            ServiceName = tarp.Name,
            Specification = "Eyelets on all corners",
            Quantity = 1,
            Width = 3m,
            Height = 6m,
            UnitPrice = tarp.UnitPrice,
            LineTotal = PrintPricing.LineTotal(tarp.PricingMethod, 1, 3m, 6m, tarp.UnitPrice)
        });

        order.Subtotal = order.Items.Sum(x => x.LineTotal);
        order.Discount = 0m;
        order.TotalAmount = order.Subtotal;
        order.AmountPaid = order.TotalAmount;
        order.PaymentStatus = PrintPricing.PaymentStatusFor(order.TotalAmount, order.AmountPaid);
        order.Payments.Add(new Payment
        {
            SyncId = Guid.NewGuid(),
            PaymentDate = date.AddHours(10),
            Amount = order.AmountPaid,
            Method = Lookups.PaymentMethods[0],
            ReferenceNo = "",
            ReceivedBy = "staff"
        });

        db.PrintOrders.Add(order);
        await db.SaveChangesAsync();

        order.OrderNumber = $"PO-{order.OrderDate:yyyyMMdd}-{order.Id:D5}";
        await db.SaveChangesAsync();
    }

    private static async Task BackfillCustomerLoyaltyAsync(TenantDbContext db)
    {
        var customers = await db.Customers.ToListAsync();
        var completed = await db.PrintOrders.AsNoTracking()
            .Where(o => o.Status == "Completed")
            .Include(o => o.Items)
            .ToListAsync();

        foreach (var customer in customers)
        {
            var orders = completed.Where(o => o.CustomerId == customer.Id).ToList();
            var lifetime = orders.SelectMany(o => o.Items).Sum(i => i.LineTotal);

            // Preserve the intentional seeded history of dormant customers.
            if (lifetime > 0m) customer.LifetimeValue = lifetime;
            if (customer.LastOrderAt == null && orders.Count > 0)
                customer.LastOrderAt = orders.Max(o => o.OrderDate);
            if (string.IsNullOrWhiteSpace(customer.CustomerCode))
                customer.CustomerCode = $"CUST-{customer.Id:D4}";
            customer.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
    }

    // Leads + follow-ups demo data. Runs on existing databases too.
    private static async Task SeedBaseDemoDataAsync(TenantDbContext db)
    {
        if (!await db.Leads.AnyAsync())
        {
            db.Leads.AddRange(
                new Lead { FullName = "Rico Alvarez", Contact = "0922-111-0001", ServiceInterest = "Tarpaulin", Source = "Walk-in", Stage = "New", Notes = "Asked about event banners.", DateAdded = DateTime.Now.AddDays(-4), RecordedBy = "staff" },
                new Lead { FullName = "Bea Villanueva", Contact = "bea.v@email.com", ServiceInterest = "Invitations", Source = "Social Media", Stage = "Contacted", Notes = "Messaged on Facebook, waiting for reply.", DateAdded = DateTime.Now.AddDays(-3), RecordedBy = "staff" },
                new Lead { FullName = "Noel Garcia", Contact = "0923-222-0002", ServiceInterest = "Customized Stickers", Source = "Phone Call", Stage = "Interested", Notes = "Wants a quotation for 500 stickers.", DateAdded = DateTime.Now.AddDays(-2), RecordedBy = "manager" },
                new Lead { FullName = "Tess Ramirez", Contact = "0924-333-0003", ServiceInterest = "Document Printing", Source = "Referral", Stage = "Converted", Notes = "Became a regular customer.", DateAdded = DateTime.Now.AddDays(-1), RecordedBy = "manager" });
            await db.SaveChangesAsync();
        }

        if (!await db.FollowUps.AnyAsync())
        {
            var ids = await db.Customers.OrderBy(c => c.Id).Select(c => c.Id).Take(3).ToListAsync();
            if (ids.Count == 3)
            {
                db.FollowUps.AddRange(
                    new FollowUp { CustomerId = ids[0], Subject = "Send tarpaulin price quotation", Notes = "3x6 ft, glossy.", DueDate = DateTime.Today.AddDays(-1), Status = "Pending", RecordedBy = "staff" },
                    new FollowUp { CustomerId = ids[1], Subject = "Confirm sticker design approval", Notes = "", DueDate = DateTime.Today.AddDays(1), Status = "Pending", RecordedBy = "staff" },
                    new FollowUp { CustomerId = ids[2], Subject = "Call about invitation samples", Notes = "Already sent samples via Messenger.", DueDate = DateTime.Today.AddDays(-2), Status = "Done", RecordedBy = "manager" });
                await db.SaveChangesAsync();
            }
        }
    }

    // Company C only: branches plus the Admin/Owner -> Branch -> Manager -> Staff hierarchy.
    private static async Task SeedBranchDataAsync(TenantDbContext db)
    {
        if (!await db.Branches.AnyAsync())
        {
            db.Branches.AddRange(
                new Branch
                {
                    SyncId = Guid.NewGuid(),
                    Code = "BR-DAVAO",
                    Name = "Davao Main Branch",
                    Address = "Davao City",
                    IsActive = true,
                    UpdatedAt = DateTime.Now
                },
                new Branch
                {
                    SyncId = Guid.NewGuid(),
                    Code = "BR-TAGUM",
                    Name = "Tagum Branch",
                    Address = "Tagum City",
                    IsActive = true,
                    UpdatedAt = DateTime.Now
                });
            await db.SaveChangesAsync();
        }

    }

    private static async Task AssignUsersToBranchAsync(TenantDbContext db, int branchId,
        IEnumerable<string> usernames)
    {
        var normalized = usernames.Select(u => u.ToUpperInvariant()).ToList();
        var users = await db.Users
            .Where(u => u.NormalizedUserName != null && normalized.Contains(u.NormalizedUserName) && u.BranchId == null)
            .ToListAsync();

        foreach (var user in users)
            user.BranchId = branchId;

        await db.SaveChangesAsync();
    }

    // ---------------------------------------------------------- BI improvement seed
    // Idempotent demo data: several months of completed orders/maintenance so the date filter
    // visibly changes every KPI/graph, plus documented retention actions and promotions.
    private static async Task SeedBiImprovementDataAsync(TenantDbContext db)
    {
        await SeedHistoricalRevenueAsync(db);
        await SeedHistoricalMaintenanceAsync(db);
        await SeedExtraLeadsAsync(db);
        await SeedRetentionActionsAndPromotionsAsync(db);
    }

    private static async Task SeedHistoricalRevenueAsync(TenantDbContext db)
    {
        // Only fill history when no completed order exists before the current month.
        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var hasHistory = await db.PrintOrders.AnyAsync(o => o.Status == "Completed" && o.OrderDate < monthStart);
        if (hasHistory) return;

        var services = await db.PrintServices.OrderBy(s => s.Id).ToListAsync();
        var customerIds = await db.Customers.OrderBy(c => c.Id).Select(c => c.Id).Take(3).ToListAsync();
        if (services.Count == 0 || customerIds.Count == 0) return;

        var orders = new List<PrintOrder>();
        for (int monthsBack = 5; monthsBack >= 1; monthsBack--)
        {
            var month = monthStart.AddMonths(-monthsBack);
            for (int n = 0; n < 2; n++)
            {
                var date = month.AddDays(6 + n * 10);
                var order = new PrintOrder
                {
                    SyncId = Guid.NewGuid(),
                    OrderNumber = $"HIST-{monthsBack:D2}-{n + 1}",
                    CustomerId = customerIds[(monthsBack + n) % customerIds.Count],
                    OrderDate = date,
                    DueDate = date.AddDays(3),
                    FulfillmentMethod = n % 2 == 0 ? "Pickup" : "Delivery",
                    DeliveryAddress = "",
                    Notes = "Historical completed order for BI trend demo.",
                    Status = "Completed",
                    RecordedBy = "manager",
                    CreatedAt = date,
                    UpdatedAt = date,
                    CompletedAt = date.AddDays(1)
                };

                var doc = services.FirstOrDefault(s => s.Category == "Document Printing") ?? services[0];
                var sticker = services.FirstOrDefault(s => s.Category == "Customized Stickers") ?? services[Math.Min(1, services.Count - 1)];
                order.Items.Add(new PrintOrderItem
                {
                    PrintServiceId = doc.Id,
                    ServiceName = doc.Name,
                    Specification = "Standard finish",
                    Quantity = 200 + monthsBack * 40,
                    UnitPrice = doc.UnitPrice,
                    LineTotal = PrintPricing.LineTotal(doc.PricingMethod, 200 + monthsBack * 40, null, null, doc.UnitPrice)
                });
                order.Items.Add(new PrintOrderItem
                {
                    PrintServiceId = sticker.Id,
                    ServiceName = sticker.Name,
                    Specification = "Vinyl cut",
                    Quantity = 80 + monthsBack * 20,
                    UnitPrice = sticker.UnitPrice,
                    LineTotal = PrintPricing.LineTotal(sticker.PricingMethod, 80 + monthsBack * 20, null, null, sticker.UnitPrice)
                });
                order.Subtotal = order.Items.Sum(i => i.LineTotal);
                order.Discount = 0m;
                order.TotalAmount = order.Subtotal;
                order.AmountPaid = order.TotalAmount;
                order.PaymentStatus = PrintPricing.PaymentStatusFor(order.TotalAmount, order.AmountPaid);
                order.Payments.Add(new Payment
                {
                    SyncId = Guid.NewGuid(),
                    PaymentDate = date.AddHours(9),
                    Amount = order.AmountPaid,
                    Method = Lookups.PaymentMethods[0],
                    ReferenceNo = "",
                    ReceivedBy = "manager"
                });
                orders.Add(order);
            }
        }

        db.PrintOrders.AddRange(orders);
        await db.SaveChangesAsync();
    }

    private static async Task SeedHistoricalMaintenanceAsync(TenantDbContext db)
    {
        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);
        var hasHistory = await db.MaintenanceRecords.AnyAsync(m => m.StartedAt < monthStart);
        if (hasHistory) return;

        var equipment = await db.Equipment.OrderBy(e => e.Id).ToListAsync();
        if (equipment.Count < 3) return;

        for (int monthsBack = 4; monthsBack >= 1; monthsBack--)
        {
            var month = monthStart.AddMonths(-monthsBack);
            db.MaintenanceRecords.Add(new MaintenanceRecord
            {
                SyncId = Guid.NewGuid(),
                EquipmentId = equipment[monthsBack % equipment.Count].Id,
                Type = monthsBack % 2 == 0 ? "Repair" : "Preventive",
                StartedAt = month.AddDays(8).AddHours(8),
                EndedAt = month.AddDays(8).AddHours(10),
                DowntimeMinutes = 70 + monthsBack * 25,
                Cost = 1500m + monthsBack * 600m,
                Technician = monthsBack % 2 == 0 ? "Tech One" : "Tech Two",
                Notes = "Historical maintenance for the downtime trend demo.",
                UpdatedAt = DateTime.UtcNow
            });
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedExtraLeadsAsync(TenantDbContext db)
    {
        if (await db.Leads.CountAsync() >= 12) return;

        string[] stages = { "New", "Contacted", "Interested", "Converted", "Lost" };
        for (int i = 0; i < 12; i++)
        {
            db.Leads.Add(new Lead
            {
                FullName = $"Pipeline Sample {i + 1:00}",
                Contact = $"09{100000000 + i * 7}:0000",
                ServiceInterest = new[] { "Tarpaulin", "Stickers", "Invitations", "Document Printing" }[i % 4],
                Source = new[] { "Walk-in", "Social Media", "Phone Call", "Referral" }[i % 4],
                Stage = stages[i % stages.Length],
                Notes = "Sample lead for the conversion funnel trend.",
                DateAdded = DateTime.Today.AddDays(-(i * 4)),
                RecordedBy = i % 2 == 0 ? "staff" : "manager"
            });
        }
        await db.SaveChangesAsync();
    }

    private static async Task SeedRetentionActionsAndPromotionsAsync(TenantDbContext db)
    {
        var customers = await db.Customers.OrderByDescending(c => c.LifetimeValue).Take(6).ToListAsync();
        if (customers.Count == 0) return;

        if (!await db.RetentionActions.AnyAsync())
        {
            var samples = new[]
            {
                new
                {
                    ActionType = "Promo", Channel = "SMS", Trigger = "Inactivity90Days", Kpi = "KPI_CUSTOMER_INACTIVITY",
                    Status = "Planned",
                    Problem = "Customer placed no order for 130+ days while lifetime value was P18,500; monthly revenue from this customer dropped to zero.",
                    Solution = "Send a 15% comeback voucher by SMS with a 30-day validity and a free layout check for the next tarpaulin order.",
                    Reason = "The BI recency graph flags this customer as Critical (90+ days inactive); reactivating a high-LTV customer protects the revenue KPI more cheaply than acquiring a new lead.",
                    Outcome = "Win the customer back within 30 days and recover at least P5,000 in monthly spend.",
                    Conversion = ""
                },
                new
                {
                    ActionType = "Discount", Channel = "Email", Trigger = "LowVolume", Kpi = "KPI_PRINT_VOLUME",
                    Status = "Approved",
                    Problem = "Order volume fell 22% versus the previous equal-length period on the Print Volume trend; fewer completed jobs means idle press capacity.",
                    Solution = "Email a volume bundle offer: 10% off 500+ flyers valid for two weeks to the top recent customers.",
                    Reason = "Volume KPI trending Down; a targeted discount addresses the drop shown on G1 before it affects the Revenue KPI.",
                    Outcome = "Raise completed units in the next period by at least 15% versus this period.",
                    Conversion = ""
                },
                new
                {
                    ActionType = "Callback", Channel = "Call", Trigger = "Inactivity60Days", Kpi = "KPI_CUSTOMER_INACTIVITY",
                    Status = "Sent",
                    Problem = "Customer inactive 60-89 days (Low band) after regular sticker orders; silent churn risk before reaching the 90-day Critical band.",
                    Solution = "Manager calls to ask about upcoming events and offers a free sticker proofing session.",
                    Reason = "Early intervention in the Low band prevents a candidate moving into Critical; the retention list KPI tracks this queue.",
                    Outcome = "Book a follow-up quote within 14 days.",
                    Conversion = "Quote requested; awaiting order."
                },
                new
                {
                    ActionType = "Loyalty", Channel = "InPerson", Trigger = "HighValue", Kpi = "KPI_REVENUE",
                    Status = "Converted",
                    Problem = "High-LTV customer had no repeat order for 45 days while remaining Active; at risk of switching to a competitor.",
                    Solution = "Invite the customer in for a loyalty preview of new materials and a 5% loyalty discount on the next order.",
                    Reason = "Revenue graph G2 shows Personalized Printing as a steady slice; protecting high-value accounts sustains that revenue mix.",
                    Outcome = "Repeat order placed within the month.",
                    Conversion = "Converted: placed a P9,200 mug-and-shirt order."
                }
            };

            int idx = 0;
            foreach (var s in samples)
            {
                var evidence = $"{{\"kpiCode\":\"{s.Kpi}\",\"status\":\"{s.Status}\",\"seed\":true}}";
                db.RetentionActions.Add(new RetentionAction
                {
                    SyncId = Guid.NewGuid(),
                    CustomerId = customers[idx % customers.Count].Id,
                    ActionType = s.ActionType,
                    Channel = s.Channel,
                    TriggerType = s.Trigger,
                    TriggerKpiCode = s.Kpi,
                    BiEvidenceJson = evidence,
                    ProblemStatement = s.Problem,
                    SolutionStatement = s.Solution,
                    ExpectedOutcome = s.Outcome,
                    Reason = s.Reason,
                    Status = s.Status,
                    CorrelationId = "RET-SEED-" + (idx + 1),
                    CreatedBy = "adminb",
                    CreatedAt = DateTime.UtcNow.AddDays(-(idx * 7)),
                    SentAt = s.Status == "Sent" || s.Status == "Converted" ? DateTime.UtcNow.AddDays(-(idx * 7 - 2)) : null,
                    ConversionOutcome = s.Conversion,
                    UpdatedAt = DateTime.UtcNow
                });
                idx++;
            }
            await db.SaveChangesAsync();
        }

        if (!await db.Promotions.AnyAsync())
        {
            db.Promotions.AddRange(
                new Promotion
                {
                    SyncId = Guid.NewGuid(),
                    Code = "COMEBACK15",
                    Name = "Comeback Voucher 15%",
                    DiscountType = "Percent",
                    Value = 15m,
                    TargetSegment = "Inactive90Days",
                    ValidFrom = DateTime.Today.AddDays(-14),
                    ValidTo = DateTime.Today.AddDays(16),
                    IsActive = true,
                    Problem = "Three high-LTV customers have been inactive for 90+ days per the Customer Recency graph; revenue from them fell to zero.",
                    Solution = "15% comeback voucher sent by SMS/Email to 90+ day inactive customers for 30 days.",
                    TriggerKpiCode = "KPI_CUSTOMER_INACTIVITY",
                    BiEvidenceJson = "{\"graph\":\"G5\",\"band\":\"Critical\",\"seed\":true}",
                    ReasonText = "Retention candidates on KPI_CUSTOMER_INACTIVITY justify a monetary win-back offer; cost of discount is lower than replacing a lost high-LTV customer.",
                    UpdatedAt = DateTime.UtcNow
                },
                new Promotion
                {
                    SyncId = Guid.NewGuid(),
                    Code = "VOLUME10",
                    Name = "Volume Bundle 10%",
                    DiscountType = "Percent",
                    Value = 10m,
                    TargetSegment = "AllCustomers",
                    ValidFrom = DateTime.Today.AddDays(-7),
                    ValidTo = DateTime.Today.AddDays(23),
                    IsActive = true,
                    Problem = "Completed print volume trended down versus the previous period on the Print Volume Over Time graph; press capacity is underused.",
                    Solution = "10% off orders of 500+ flyers or pages for two weeks.",
                    TriggerKpiCode = "KPI_PRINT_VOLUME",
                    BiEvidenceJson = "{\"graph\":\"G1\",\"metric\":\"units\",\"seed\":true}",
                    ReasonText = "A volume-driven discount responds to the Down trend on KPI_PRINT_VOLUME and protects machine utilisation before revenue follows it down.",
                    UpdatedAt = DateTime.UtcNow
                },
                new Promotion
                {
                    SyncId = Guid.NewGuid(),
                    Code = "LOYALTY500",
                    Name = "Loyalty Fixed Discount P500",
                    DiscountType = "Fixed",
                    Value = 500m,
                    TargetSegment = "HighValue",
                    ValidFrom = DateTime.Today.AddDays(-30),
                    ValidTo = DateTime.Today.AddDays(60),
                    IsActive = true,
                    Problem = "High-LTV customers' repeat frequency slipped; the Revenue by Category mix relies on repeat Personalized Printing orders.",
                    Solution = "P500 loyalty credit on the next order for customers above the lifetime-value threshold.",
                    TriggerKpiCode = "KPI_REVENUE",
                    BiEvidenceJson = "{\"graph\":\"G2\",\"segment\":\"HighValue\",\"seed\":true}",
                    ReasonText = "Retaining proven spenders supports KPI_REVENUE; the fixed credit targets the accounts that contribute most to the top revenue categories.",
                    UpdatedAt = DateTime.UtcNow
                });
            await db.SaveChangesAsync();
        }
    }
}
