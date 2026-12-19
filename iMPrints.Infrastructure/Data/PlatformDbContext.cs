using iMPrints.Domain.Entities;
using iMPrints.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace iMPrints.Infrastructure.Data;

/// <summary>Database #1 - Super Admin / platform database.</summary>
public class PlatformDbContext : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>
{
    public PlatformDbContext(DbContextOptions<PlatformDbContext> options) : base(options) { }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<Subscription> Subscriptions => Set<Subscription>();
    public DbSet<SubscriptionPayment> SubscriptionPayments => Set<SubscriptionPayment>();
    public DbSet<PlatformPolicyCache> PlatformPolicyCaches => Set<PlatformPolicyCache>();

    public DbSet<PlatformPolicy> PlatformPolicies => Set<PlatformPolicy>();
    public DbSet<TenantPolicyAcknowledgement> TenantPolicyAcknowledgements => Set<TenantPolicyAcknowledgement>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<PlatformPolicyCache>(e =>
        {
            e.HasKey(x => x.SourceKey);
            e.Property(x => x.SourceKey).HasMaxLength(64);
            e.Property(x => x.Terms).IsRequired();
            e.Property(x => x.Privacy).IsRequired();
            e.Property(x => x.PublishedBy).HasMaxLength(256);
        });

        builder.Entity<SubscriptionPayment>(e =>
        {
            e.HasIndex(x => x.PaymentKey).IsUnique();
            e.HasIndex(x => new { x.TenantId, x.Reference }).IsUnique();
            e.HasIndex(x => x.PaidOn);
            e.Property(x => x.TenantCode).HasMaxLength(30).IsRequired();
            e.Property(x => x.CompanyAtPayment).HasMaxLength(150).IsRequired();
            e.Property(x => x.TierAtPayment).HasMaxLength(20).IsRequired();
            e.Property(x => x.Amount).HasPrecision(18, 2);
            e.Property(x => x.Method).HasMaxLength(30).IsRequired();
            e.Property(x => x.Reference).HasMaxLength(100).IsRequired();
            e.Property(x => x.RecordedBy).HasMaxLength(256).IsRequired();
            e.Property(x => x.VoidedBy).HasMaxLength(256);
            e.Property(x => x.VoidReason).HasMaxLength(500);
            e.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.ToTable(t => t.HasCheckConstraint("CK_SubscriptionPayments_PositiveAmount", "[Amount] > 0"));
        });

        builder.Entity<PlatformPolicy>(e =>
        {
            e.Property(x => x.Terms).IsRequired();
            e.Property(x => x.Privacy).IsRequired();
            e.Property(x => x.PublishedBy).HasMaxLength(256).IsRequired();
        });
        builder.Entity<TenantPolicyAcknowledgement>(e =>
        {
            e.Property(x => x.AcceptedBy).HasMaxLength(256).IsRequired();
            e.HasIndex(x => new { x.TenantId, x.PolicyVersionId }).IsUnique();
            e.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne<PlatformPolicy>().WithMany().HasForeignKey(x => x.PolicyVersionId).OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Tenant>(e =>
        {
            e.Property(x => x.CompanyName).HasMaxLength(150).IsRequired();
            e.Property(x => x.Code).HasMaxLength(30).IsRequired();
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.ConnectionString).HasMaxLength(500).IsRequired();
            e.Property(x => x.LocalConnectionStringKey).HasMaxLength(100);
            e.Property(x => x.CloudConnectionStringKey).HasMaxLength(100);
            e.Property(x => x.CredentialKey).HasMaxLength(100);
            e.Property(x => x.DatabaseMode).HasMaxLength(10).IsRequired();
            e.Property(x => x.Plan).HasMaxLength(50);
            e.Property(x => x.TenantTier).HasMaxLength(20).IsRequired().HasDefaultValue("Basic");
            e.Property(x => x.SubscriptionStatus).HasMaxLength(20).IsRequired();
        });

        builder.Entity<AuditLog>(e =>
        {
            e.HasIndex(x => x.SyncId).IsUnique();
            e.Property(x => x.Username).HasMaxLength(256);
            e.Property(x => x.TenantCode).HasMaxLength(30);
            e.Property(x => x.Role).HasMaxLength(50);
            e.Property(x => x.Action).HasMaxLength(50);
            e.Property(x => x.Entity).HasMaxLength(100);
            e.Property(x => x.Details).HasMaxLength(4000);
            e.Property(x => x.Reason).HasMaxLength(4000);
            e.Property(x => x.BiEvidenceJson).HasMaxLength(4000);
            e.Property(x => x.CorrelationId).HasMaxLength(50);
            e.HasIndex(x => x.CorrelationId);
        });

        builder.Entity<Subscription>(e =>
        {
            e.HasKey(x => x.Id);
            e.Property(x => x.PlanCode).HasMaxLength(50).IsRequired();
            e.Property(x => x.Status).HasMaxLength(20).IsRequired();
            e.Property(x => x.MonthlyFee).HasPrecision(18, 2);
            e.HasOne(x => x.Tenant).WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
