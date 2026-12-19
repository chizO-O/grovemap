using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace iMPrints.Infrastructure.Migrations.Tenant
{
    public partial class NormalizeCustomerIdentity : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(name: "FullName", table: "Customers", newName: "LegacyFullName");
            migrationBuilder.RenameColumn(name: "Address", table: "Customers", newName: "LegacyAddress");
            migrationBuilder.AlterColumn<string>(name: "LegacyFullName", table: "Customers",
                type: "nvarchar(150)", maxLength: 150, nullable: true,
                oldClrType: typeof(string), oldType: "nvarchar(150)", oldMaxLength: 150);
            migrationBuilder.AddColumn<string>(name: "FirstName", table: "Customers", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "MiddleName", table: "Customers", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "LastName", table: "Customers", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "Suffix", table: "Customers", type: "nvarchar(20)", maxLength: 20, nullable: true);
            migrationBuilder.AddColumn<string>(name: "HouseUnit", table: "Customers", type: "nvarchar(60)", maxLength: 60, nullable: true);
            migrationBuilder.AddColumn<string>(name: "StreetName", table: "Customers", type: "nvarchar(100)", maxLength: 100, nullable: true);
            migrationBuilder.AddColumn<string>(name: "Barangay", table: "Customers", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "City", table: "Customers", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "Province", table: "Customers", type: "nvarchar(80)", maxLength: 80, nullable: true);
            migrationBuilder.AddColumn<string>(name: "PostalCode", table: "Customers", type: "nvarchar(12)", maxLength: 12, nullable: true);
            migrationBuilder.AddColumn<string>(name: "Country", table: "Customers", type: "nvarchar(60)", maxLength: 60, nullable: true);
            migrationBuilder.AddColumn<string>(name: "FullName", table: "Customers", type: "nvarchar(300)", maxLength: 300,
                nullable: false, computedColumnSql: "CONVERT(nvarchar(300), COALESCE([LegacyFullName], CONCAT_WS(N' ', NULLIF([FirstName], N''), NULLIF([MiddleName], N''), NULLIF([LastName], N''), NULLIF([Suffix], N''))))", stored: false);
            migrationBuilder.AddColumn<string>(name: "Address", table: "Customers", type: "nvarchar(600)", maxLength: 600,
                nullable: true, computedColumnSql: "CONVERT(nvarchar(600), COALESCE([LegacyAddress], CONCAT_WS(N', ', NULLIF(CONCAT_WS(N' ', NULLIF([HouseUnit], N''), NULLIF([StreetName], N'')), N''), NULLIF([Barangay], N''), NULLIF([City], N''), NULLIF([Province], N''), NULLIF([PostalCode], N''), NULLIF([Country], N''))))", stored: false);
            migrationBuilder.AddCheckConstraint(name: "CK_Customers_NameParts", table: "Customers", sql: "([LegacyFullName] IS NOT NULL AND [FirstName] IS NULL AND [MiddleName] IS NULL AND [LastName] IS NULL AND [Suffix] IS NULL) OR ([LegacyFullName] IS NULL AND NULLIF(LTRIM(RTRIM([FirstName])), N'') IS NOT NULL AND NULLIF(LTRIM(RTRIM([LastName])), N'') IS NOT NULL)");
            migrationBuilder.AddCheckConstraint(name: "CK_Customers_AddressParts", table: "Customers", sql: "[LegacyAddress] IS NULL OR ([HouseUnit] IS NULL AND [StreetName] IS NULL AND [Barangay] IS NULL AND [City] IS NULL AND [Province] IS NULL AND [PostalCode] IS NULL AND [Country] IS NULL)");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Refuse destructive rollback rather than truncate a new long structured value.
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [Customers] WHERE LEN([FullName]) > 150 OR LEN([Address]) > 250) THROW 51000, 'Customer display data exceeds the old schema. Back up and resolve before rollback.', 1;");
            migrationBuilder.DropCheckConstraint(name: "CK_Customers_NameParts", table: "Customers");
            migrationBuilder.DropCheckConstraint(name: "CK_Customers_AddressParts", table: "Customers");
            migrationBuilder.Sql("UPDATE [Customers] SET [LegacyFullName] = [FullName], [LegacyAddress] = [Address];");
            migrationBuilder.DropColumn(name: "FullName", table: "Customers");
            migrationBuilder.DropColumn(name: "Address", table: "Customers");
            migrationBuilder.DropColumn(name: "FirstName", table: "Customers");
            migrationBuilder.DropColumn(name: "MiddleName", table: "Customers");
            migrationBuilder.DropColumn(name: "LastName", table: "Customers");
            migrationBuilder.DropColumn(name: "Suffix", table: "Customers");
            migrationBuilder.DropColumn(name: "HouseUnit", table: "Customers");
            migrationBuilder.DropColumn(name: "StreetName", table: "Customers");
            migrationBuilder.DropColumn(name: "Barangay", table: "Customers");
            migrationBuilder.DropColumn(name: "City", table: "Customers");
            migrationBuilder.DropColumn(name: "Province", table: "Customers");
            migrationBuilder.DropColumn(name: "PostalCode", table: "Customers");
            migrationBuilder.DropColumn(name: "Country", table: "Customers");
            migrationBuilder.AlterColumn<string>(name: "LegacyFullName", table: "Customers",
                type: "nvarchar(150)", maxLength: 150, nullable: false,
                oldClrType: typeof(string), oldType: "nvarchar(150)", oldMaxLength: 150, oldNullable: true);
            migrationBuilder.RenameColumn(name: "LegacyFullName", table: "Customers", newName: "FullName");
            migrationBuilder.RenameColumn(name: "LegacyAddress", table: "Customers", newName: "Address");
        }
    }
}
