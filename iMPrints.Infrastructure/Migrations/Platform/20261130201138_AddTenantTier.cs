using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace iMPrints.Infrastructure.Migrations.Platform
{
    /// <inheritdoc />
    public partial class AddTenantTier : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TenantTier",
                table: "Tenants",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Basic");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TenantTier",
                table: "Tenants");
        }
    }
}
