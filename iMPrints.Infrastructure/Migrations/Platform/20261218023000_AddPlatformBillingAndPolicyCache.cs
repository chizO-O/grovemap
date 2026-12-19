using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace iMPrints.Infrastructure.Migrations.Platform
{
    public partial class AddPlatformBillingAndPolicyCache : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(name: "PlatformPolicyCaches", columns: table => new
            {
                SourceKey = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                Version = table.Column<int>(type: "int", nullable: false),
                Terms = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Privacy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                PublishedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                CachedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            }, constraints: table => table.PrimaryKey("PK_PlatformPolicyCaches", x => x.SourceKey));

            migrationBuilder.CreateTable(name: "SubscriptionPayments", columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                PaymentKey = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                TenantId = table.Column<int>(type: "int", nullable: false),
                TenantCode = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                CompanyAtPayment = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                TierAtPayment = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PaidOn = table.Column<DateTime>(type: "datetime2", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                Method = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                Reference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                RecordedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                VoidedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                VoidedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                VoidReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
            }, constraints: table =>
            {
                table.PrimaryKey("PK_SubscriptionPayments", x => x.Id);
                table.ForeignKey("FK_SubscriptionPayments_Tenants_TenantId", x => x.TenantId, "Tenants", "Id", onDelete: ReferentialAction.Restrict);
                table.CheckConstraint("CK_SubscriptionPayments_PositiveAmount", "[Amount] > 0");
            });
            migrationBuilder.CreateIndex("IX_SubscriptionPayments_PaymentKey", "SubscriptionPayments", "PaymentKey", unique: true);
            migrationBuilder.CreateIndex("IX_SubscriptionPayments_PaidOn", "SubscriptionPayments", "PaidOn");
            migrationBuilder.CreateIndex("IX_SubscriptionPayments_TenantId_Reference", "SubscriptionPayments", new[] { "TenantId", "Reference" }, unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Never silently discard platform receipt history on rollback.
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [SubscriptionPayments]) THROW 51000, 'Back up and reconcile subscription collections before rollback.', 1;");
            migrationBuilder.DropTable("SubscriptionPayments");
            migrationBuilder.DropTable("PlatformPolicyCaches");
        }
    }
}
