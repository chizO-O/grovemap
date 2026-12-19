using iMPrints.Domain.Entities;
using iMPrints.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Infrastructure.Data;

/// <summary>Database #2 - Tenant A's own database (users + CRM data).</summary>
public class TenantDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
{
    public TenantDbContext(DbContextOptions<TenantDbContext> options) : base(options) { }

    /// <summary>Set by TenantDbContextFactory so the outbox interceptor can tag offline writes.</summary>
    public string TenantCode { get; set; } = string.Empty;
    public string DeviceId { get; set; } = string.Empty;

    // Set only by the validated API tenant session. Design-time, seed and sync
    // contexts intentionally leave this null (no request-level branch filter).
    public int? RequestBranchId { get; set; }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Inquiry> Inquiries => Set<Inquiry>();
    public DbSet<ReturnFeedback> ReturnFeedbacks => Set<ReturnFeedback>();
    public DbSet<Lead> Leads => Set<Lead>();
    public DbSet<FollowUp> FollowUps => Set<FollowUp>();
    public DbSet<PrintService> PrintServices => Set<PrintService>();
    public DbSet<PrintOrder> PrintOrders => Set<PrintOrder>();
    public DbSet<PrintOrderItem> PrintOrderItems => Set<PrintOrderItem>();
    public DbSet<Payment> Payments => Set<Payment>();

    public DbSet<Branch> Branches => Set<Branch>();
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();
    public DbSet<Equipment> Equipment => Set<Equipment>();
    public DbSet<MaintenanceRecord> MaintenanceRecords => Set<MaintenanceRecord>();
    public DbSet<Promotion> Promotions => Set<Promotion>();
    public DbSet<PrintJob> PrintJobs => Set<PrintJob>();
    public DbSet<RetentionAction> RetentionActions => Set<RetentionAction>();
    public DbSet<DashboardKpiSnapshot> DashboardKpiSnapshots => Set<DashboardKpiSnapshot>();
    public DbSet<DashboardGraphDefinition> DashboardGraphDefinitions => Set<DashboardGraphDefinition>();
    public DbSet<SyncOutbox> SyncOutbox => Set<SyncOutbox>();
    public DbSet<SyncState> SyncStates => Set<SyncState>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>().HasOne<Branch>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<DashboardKpiSnapshot>().HasOne<Branch>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<InventoryItem>().HasOne<Branch>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Equipment>().HasOne<Branch>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ReturnFeedback>().HasOne<Branch>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PrintOrder>().HasOne<Branch>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Lead>().HasOne<Branch>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Inquiry>().HasOne<Branch>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<FollowUp>().HasOne<Branch>().WithMany()
            .HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);

        // The branch boundary is request-local, not an administrator-provided filter.
        // Legacy customer-linked rows use their existing Customer.BranchId as a
        // temporary attribution until the owner reconciles historical ownership.
        builder.Entity<Branch>().HasQueryFilter(x => RequestBranchId == null || x.Id == RequestBranchId);
        builder.Entity<Customer>().HasQueryFilter(x => RequestBranchId == null || x.BranchId == RequestBranchId);
        builder.Entity<Lead>().HasQueryFilter(x => RequestBranchId == null || x.BranchId == RequestBranchId);
        builder.Entity<InventoryItem>().HasQueryFilter(x => RequestBranchId == null || x.BranchId == RequestBranchId);
        builder.Entity<Equipment>().HasQueryFilter(x => RequestBranchId == null || x.BranchId == RequestBranchId);
        builder.Entity<Promotion>().HasQueryFilter(x => RequestBranchId == null || x.BranchId == RequestBranchId);
        builder.Entity<RetentionAction>().HasQueryFilter(x => RequestBranchId == null ||
            (x.BranchId == RequestBranchId && x.Customer.BranchId == RequestBranchId));
        builder.Entity<DashboardKpiSnapshot>().HasQueryFilter(x => RequestBranchId == null || x.BranchId == RequestBranchId);
        builder.Entity<Inquiry>().HasQueryFilter(x => RequestBranchId == null ||
            ((x.BranchId ?? x.Customer.BranchId) == RequestBranchId && x.Customer.BranchId == RequestBranchId));
        builder.Entity<ReturnFeedback>().HasQueryFilter(x => RequestBranchId == null ||
            ((x.BranchId ?? x.Customer.BranchId) == RequestBranchId && x.Customer.BranchId == RequestBranchId));
        builder.Entity<FollowUp>().HasQueryFilter(x => RequestBranchId == null ||
            ((x.BranchId ?? x.Customer.BranchId) == RequestBranchId && x.Customer.BranchId == RequestBranchId));
        builder.Entity<PrintOrder>().HasQueryFilter(x => RequestBranchId == null ||
            ((x.BranchId ?? x.Customer.BranchId) == RequestBranchId && x.Customer.BranchId == RequestBranchId));
        builder.Entity<PrintOrderItem>().HasQueryFilter(x => RequestBranchId == null ||
            ((x.PrintOrder.BranchId ?? x.PrintOrder.Customer.BranchId) == RequestBranchId && x.PrintOrder.Customer.BranchId == RequestBranchId));
        builder.Entity<Payment>().HasQueryFilter(x => RequestBranchId == null ||
            ((x.PrintOrder.BranchId ?? x.PrintOrder.Customer.BranchId) == RequestBranchId && x.PrintOrder.Customer.BranchId == RequestBranchId));
        builder.Entity<MaintenanceRecord>().HasQueryFilter(x => RequestBranchId == null || x.Equipment.BranchId == RequestBranchId);
        builder.Entity<PrintJob>().HasQueryFilter(x => RequestBranchId == null ||
            (x.Equipment.BranchId == RequestBranchId &&
             (x.PrintOrderItem.PrintOrder.BranchId ?? x.PrintOrderItem.PrintOrder.Customer.BranchId) == RequestBranchId &&
             x.PrintOrderItem.PrintOrder.Customer.BranchId == RequestBranchId));

        builder.Entity<Customer>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(300).IsRequired().HasComputedColumnSql("CONVERT(nvarchar(300), COALESCE([LegacyFullName], CONCAT_WS(N' ', NULLIF([FirstName], N''), NULLIF([MiddleName], N''), NULLIF([LastName], N''), NULLIF([Suffix], N''))))", stored: false);
            e.Property(x => x.Address).HasMaxLength(600).HasComputedColumnSql("CONVERT(nvarchar(600), COALESCE([LegacyAddress], CONCAT_WS(N', ', NULLIF(CONCAT_WS(N' ', NULLIF([HouseUnit], N''), NULLIF([StreetName], N'')), N''), NULLIF([Barangay], N''), NULLIF([City], N''), NULLIF([Province], N''), NULLIF([PostalCode], N''), NULLIF([Country], N''))))", stored: false);
            e.Property(x => x.Email).HasMaxLength(150);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.LegacyFullName).HasMaxLength(150);
            e.Property(x => x.LegacyAddress).HasMaxLength(250);
            e.Property(x => x.FirstName).HasMaxLength(80);
            e.Property(x => x.MiddleName).HasMaxLength(80);
            e.Property(x => x.LastName).HasMaxLength(80);
            e.Property(x => x.Suffix).HasMaxLength(20);
            e.Property(x => x.HouseUnit).HasMaxLength(60);
            e.Property(x => x.StreetName).HasMaxLength(100);
            e.Property(x => x.Barangay).HasMaxLength(80);
            e.Property(x => x.City).HasMaxLength(80);
            e.Property(x => x.Province).HasMaxLength(80);
            e.Property(x => x.PostalCode).HasMaxLength(12);
            e.Property(x => x.Country).HasMaxLength(60);
            e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Customers_NameParts", "([LegacyFullName] IS NOT NULL AND [FirstName] IS NULL AND [MiddleName] IS NULL AND [LastName] IS NULL AND [Suffix] IS NULL) OR ([LegacyFullName] IS NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL)");
                t.HasCheckConstraint("CK_Customers_AddressParts", "[LegacyAddress] IS NULL OR ([HouseUnit] IS NULL AND [StreetName] IS NULL AND [Barangay] IS NULL AND [City] IS NULL AND [Province] IS NULL AND [PostalCode] IS NULL AND [Country] IS NULL)");
            });
        });

        builder.Entity<Inquiry>(e =>
        {
            e.Property(x => x.ServiceRequested).HasMaxLength(100).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(30).IsRequired();
            e.Property(x => x.RecordedBy).HasMaxLength(256);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ReturnFeedback>(e =>
        {
            e.HasOne(x => x.PrintOrder).WithMany().HasForeignKey(x => x.PrintOrderId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.Type).HasMaxLength(30).IsRequired();
            e.Property(x => x.Subject).HasMaxLength(150).IsRequired();
            e.Property(x => x.Details).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(30).IsRequired();
            e.Property(x => x.RecordedBy).HasMaxLength(256);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Lead>(e =>
        {
            e.Property(x => x.FullName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Contact).HasMaxLength(150);
            e.Property(x => x.ServiceInterest).HasMaxLength(100);
            e.Property(x => x.Source).HasMaxLength(50).IsRequired();
            e.Property(x => x.Stage).HasMaxLength(30).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.RecordedBy).HasMaxLength(256);
        });

        builder.Entity<FollowUp>(e =>
        {
            e.Property(x => x.Subject).HasMaxLength(150).IsRequired();
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.RecordedBy).HasMaxLength(256);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });
        builder.Entity<PrintService>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(120).IsRequired();
            e.Property(x => x.Category).HasMaxLength(100).IsRequired();
            e.Property(x => x.PricingMethod).HasMaxLength(20).IsRequired();
            e.Property(x => x.UnitLabel).HasMaxLength(20).IsRequired();
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
        });

        builder.Entity<PrintOrder>(e =>
        {
            e.Property(x => x.OrderNumber).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.OrderNumber).IsUnique();
            e.HasIndex(x => x.SyncId).IsUnique();
            e.Property(x => x.FulfillmentMethod).HasMaxLength(20).IsRequired();
            e.Property(x => x.DeliveryAddress).HasMaxLength(250);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(30).IsRequired();
            e.Property(x => x.PaymentStatus).HasMaxLength(20).IsRequired();
            e.Property(x => x.Subtotal).HasPrecision(18, 2);
            e.Property(x => x.Discount).HasPrecision(18, 2);
            e.Property(x => x.TotalAmount).HasPrecision(18, 2);
            e.Property(x => x.AmountPaid).HasPrecision(18, 2);
            e.Property(x => x.RecordedBy).HasMaxLength(256);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<PrintOrderItem>(e =>
        {
            e.Property(x => x.ServiceName).HasMaxLength(120).IsRequired();
            e.Property(x => x.Specification).HasMaxLength(500);
            e.Property(x => x.Width).HasPrecision(18, 2);
            e.Property(x => x.Height).HasPrecision(18, 2);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.LineTotal).HasPrecision(18, 2);
            e.HasOne(x => x.PrintOrder).WithMany(o => o.Items).HasForeignKey(x => x.PrintOrderId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.PrintService).WithMany().HasForeignKey(x => x.PrintServiceId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Payment>(e =>
        {
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Method).HasMaxLength(30).IsRequired();
            e.Property(x => x.ReferenceNo).HasMaxLength(100);
            e.Property(x => x.ReceivedBy).HasMaxLength(256);
            e.HasIndex(x => x.SyncId).IsUnique();
            e.HasOne(x => x.PrintOrder).WithMany(o => o.Payments).HasForeignKey(x => x.PrintOrderId).OnDelete(DeleteBehavior.Cascade);
        });

        // ---- Added for the printing CRM modules -------------------------------------------------

        builder.Entity<Customer>(e =>
        {
            e.Property(x => x.CustomerCode).HasMaxLength(30);
            e.Property(x => x.LifetimeValue).HasPrecision(18, 2);
            e.HasOne(x => x.Branch).WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Branch>(e =>
        {
            e.HasIndex(x => x.SyncId).IsUnique();
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(30).IsRequired();
            e.Property(x => x.Name).HasMaxLength(150).IsRequired();
            e.Property(x => x.Address).HasMaxLength(250);
        });

        builder.Entity<InventoryItem>(e =>
        {
            e.HasIndex(x => x.SyncId).IsUnique();
            e.HasIndex(x => x.ItemCode).IsUnique();
            e.Property(x => x.ItemCode).HasMaxLength(50).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Category).HasMaxLength(50).IsRequired();
            e.Property(x => x.Unit).HasMaxLength(20);
            e.Property(x => x.UnitPrice).HasPrecision(18, 2);
            e.Property(x => x.QuantityOnHand).HasPrecision(18, 2);
            e.Property(x => x.ReorderLevel).HasPrecision(18, 2);
        });

        builder.Entity<Equipment>(e =>
        {
            e.HasIndex(x => x.SyncId).IsUnique();
            e.HasIndex(x => x.EquipmentCode).IsUnique();
            e.Property(x => x.EquipmentCode).HasMaxLength(50).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.Type).HasMaxLength(50).IsRequired();
            e.Property(x => x.Model).HasMaxLength(100);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
        });

        builder.Entity<MaintenanceRecord>(e =>
        {
            e.HasIndex(x => x.SyncId).IsUnique();
            e.Property(x => x.Type).HasMaxLength(30).IsRequired();
            e.Property(x => x.Technician).HasMaxLength(150);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.Cost).HasPrecision(18, 2);
            e.HasOne(x => x.Equipment).WithMany(x => x.MaintenanceRecords)
                .HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Promotion>(e =>
        {
            e.HasIndex(x => x.BranchId);
            e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.CampaignScopeKey).HasMaxLength(80);
            e.Property(x => x.BasisType).HasMaxLength(10);
            e.Property(x => x.BasisKey).HasMaxLength(50);
            e.Property(x => x.BasisTitle).HasMaxLength(200);
            e.Property(x => x.EvidenceStatus).HasMaxLength(30);
            e.Property(x => x.CreatedByName).HasMaxLength(256);
            e.Property(x => x.CreatedByRole).HasMaxLength(50);
            e.Property(x => x.ApprovalStatus).HasMaxLength(30);
            e.Property(x => x.ApprovedByName).HasMaxLength(256);
            e.Property(x => x.ApprovedByRole).HasMaxLength(50);
            e.Property(x => x.ApprovalNotes).HasMaxLength(2000);
            e.Property(x => x.ApprovalSyncStatus).HasMaxLength(30);

            e.HasIndex(x => x.SyncId).IsUnique();
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(50).IsRequired();
            e.Property(x => x.Name).HasMaxLength(200).IsRequired();
            e.Property(x => x.DiscountType).HasMaxLength(20).IsRequired();
            e.Property(x => x.TargetSegment).HasMaxLength(50);
            e.Property(x => x.Value).HasPrecision(18, 2);
            e.Property(x => x.Problem).HasMaxLength(2000);
            e.Property(x => x.Solution).HasMaxLength(2000);
            e.Property(x => x.TriggerKpiCode).HasMaxLength(50);
            e.Property(x => x.BiEvidenceJson).HasMaxLength(4000);
            e.Property(x => x.ReasonText).HasMaxLength(2000);
        });

        builder.Entity<PrintJob>(e =>
        {
            e.HasIndex(x => x.SyncId).IsUnique();
            e.Property(x => x.JobNumber).HasMaxLength(30).IsRequired();
            e.Property(x => x.PaperStock).HasMaxLength(80).IsRequired();
            e.Property(x => x.PaperSize).HasMaxLength(30).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.RecordedBy).HasMaxLength(256);
            e.Property(x => x.InkConsumptionMl).HasPrecision(18, 2);
            e.Property(x => x.WasteSheets).HasPrecision(18, 2);
            e.HasOne(x => x.PrintOrderItem).WithMany()
                .HasForeignKey(x => x.PrintOrderItemId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Equipment).WithMany()
                .HasForeignKey(x => x.EquipmentId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<RetentionAction>(e =>
        {
            e.HasIndex(x => x.BranchId);
            e.HasOne<Branch>().WithMany().HasForeignKey(x => x.BranchId).OnDelete(DeleteBehavior.Restrict);
            e.Property(x => x.CampaignScopeKey).HasMaxLength(80);
            e.Property(x => x.BasisType).HasMaxLength(10);
            e.Property(x => x.BasisKey).HasMaxLength(50);
            e.Property(x => x.BasisTitle).HasMaxLength(200);
            e.Property(x => x.EvidenceStatus).HasMaxLength(30);
            e.Property(x => x.CreatedByName).HasMaxLength(256);
            e.Property(x => x.CreatedByRole).HasMaxLength(50);
            e.Property(x => x.ApprovalStatus).HasMaxLength(30);
            e.Property(x => x.ApprovedByName).HasMaxLength(256);
            e.Property(x => x.ApprovedByRole).HasMaxLength(50);
            e.Property(x => x.ApprovalNotes).HasMaxLength(2000);
            e.Property(x => x.ApprovalSyncStatus).HasMaxLength(30);

            e.HasIndex(x => x.SyncId).IsUnique();
            e.HasIndex(x => x.CorrelationId);
            e.Property(x => x.ActionType).HasMaxLength(30).IsRequired();
            e.Property(x => x.Channel).HasMaxLength(30).IsRequired();
            e.Property(x => x.TriggerType).HasMaxLength(30).IsRequired();
            e.Property(x => x.TriggerKpiCode).HasMaxLength(50).IsRequired();
            e.Property(x => x.BiEvidenceJson).HasMaxLength(4000).IsRequired();
            e.Property(x => x.Reason).HasMaxLength(4000).IsRequired();
            e.Property(x => x.ProblemStatement).HasMaxLength(2000);
            e.Property(x => x.SolutionStatement).HasMaxLength(2000);
            e.Property(x => x.ExpectedOutcome).HasMaxLength(1000);
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.CorrelationId).HasMaxLength(50).IsRequired();
            e.Property(x => x.CreatedBy).HasMaxLength(256);
            e.Property(x => x.ConversionOutcome).HasMaxLength(200);
            e.HasOne(x => x.Customer).WithMany().HasForeignKey(x => x.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Promotion).WithMany().HasForeignKey(x => x.PromotionId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.BiSnapshot).WithMany().HasForeignKey(x => x.BiSnapshotId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<DashboardKpiSnapshot>(e =>
        {
            e.HasIndex(x => x.SyncId).IsUnique();
            e.HasIndex(x => new { x.KpiCode, x.Period });
            e.Property(x => x.KpiCode).HasMaxLength(50).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.Period).HasMaxLength(20).IsRequired();
            e.Property(x => x.DrilldownJson).HasMaxLength(4000);
        });

        builder.Entity<DashboardGraphDefinition>(e =>
        {
            e.HasIndex(x => x.GraphCode).IsUnique();
            e.Property(x => x.GraphCode).HasMaxLength(10).IsRequired();
            e.Property(x => x.Title).HasMaxLength(200).IsRequired();
            e.Property(x => x.ChartType).HasMaxLength(20).IsRequired();
            e.Property(x => x.QueryKey).HasMaxLength(50).IsRequired();
            e.Property(x => x.Description).HasMaxLength(1000).IsRequired();
            e.Property(x => x.BusinessImplication).HasMaxLength(1000).IsRequired();
        });

        builder.Entity<SyncOutbox>(e =>
        {
            e.HasIndex(x => x.SyncId).IsUnique();
            e.HasIndex(x => new { x.TenantCode, x.PushedAt });
            e.Property(x => x.TenantCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.Entity).HasMaxLength(100).IsRequired();
            e.Property(x => x.Operation).HasMaxLength(20).IsRequired();
            e.Property(x => x.PayloadJson).HasMaxLength(8000).IsRequired();
            e.Property(x => x.DeviceId).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastError).HasMaxLength(1000);
        });

        builder.Entity<SyncState>(e =>
        {
            e.HasIndex(x => new { x.TenantCode, x.DeviceId }).IsUnique();
            e.Property(x => x.TenantCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.DeviceId).HasMaxLength(100).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
        });
    }
}
