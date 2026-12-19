using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace iMPrints.Infrastructure.Migrations.Platform
{
    public partial class AddPlatformPolicies : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(name: "PlatformPolicies", columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                Terms = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Privacy = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                PublishedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
            }, constraints: table => table.PrimaryKey("PK_PlatformPolicies", x => x.Id));
            migrationBuilder.CreateTable(name: "TenantPolicyAcknowledgements", columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                TenantId = table.Column<int>(type: "int", nullable: false),
                PolicyVersionId = table.Column<int>(type: "int", nullable: false),
                AcceptedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                AcceptedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            }, constraints: table =>
            {
                table.PrimaryKey("PK_TenantPolicyAcknowledgements", x => x.Id);
                table.ForeignKey("FK_TenantPolicyAcknowledgements_Tenants_TenantId", x => x.TenantId, "Tenants", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_TenantPolicyAcknowledgements_PlatformPolicies_PolicyVersionId", x => x.PolicyVersionId, "PlatformPolicies", "Id", onDelete: ReferentialAction.Restrict);
            });
            migrationBuilder.CreateIndex("IX_TenantPolicyAcknowledgements_PolicyVersionId", "TenantPolicyAcknowledgements", "PolicyVersionId");
            migrationBuilder.CreateIndex("IX_TenantPolicyAcknowledgements_TenantId_PolicyVersionId", "TenantPolicyAcknowledgements", new[] { "TenantId", "PolicyVersionId" }, unique: true);
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable("TenantPolicyAcknowledgements");
            migrationBuilder.DropTable("PlatformPolicies");
        }
    }
}
