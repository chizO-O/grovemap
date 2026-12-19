using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace iMPrints.Infrastructure.Migrations.Tenant
{
    /// <summary>
    /// Adds the BI-documentation columns used by retentions and promotions.
    /// The ADD/DROP statements are guarded by COL_LENGTH so existing demo databases
    /// (which received the same columns through earlier local runs) upgrade without
    /// a "column already exists" error, while fresh databases apply the full schema.
    /// </summary>
    public partial class AddRetentionPromotionBiDetails : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AddNullableNvarchar(migrationBuilder, "RetentionActions", "ExpectedOutcome", 1000);
            AddNullableNvarchar(migrationBuilder, "RetentionActions", "ProblemStatement", 2000);
            AddNullableNvarchar(migrationBuilder, "RetentionActions", "SolutionStatement", 2000);

            AddNullableNvarchar(migrationBuilder, "Promotions", "BiEvidenceJson", 4000);
            AddNullableNvarchar(migrationBuilder, "Promotions", "Problem", 2000);
            AddNullableNvarchar(migrationBuilder, "Promotions", "ReasonText", 2000);
            AddNullableNvarchar(migrationBuilder, "Promotions", "Solution", 2000);
            AddNullableNvarchar(migrationBuilder, "Promotions", "TriggerKpiCode", 50);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            DropColumnIfExists(migrationBuilder, "RetentionActions", "ExpectedOutcome");
            DropColumnIfExists(migrationBuilder, "RetentionActions", "ProblemStatement");
            DropColumnIfExists(migrationBuilder, "RetentionActions", "SolutionStatement");

            DropColumnIfExists(migrationBuilder, "Promotions", "BiEvidenceJson");
            DropColumnIfExists(migrationBuilder, "Promotions", "Problem");
            DropColumnIfExists(migrationBuilder, "Promotions", "ReasonText");
            DropColumnIfExists(migrationBuilder, "Promotions", "Solution");
            DropColumnIfExists(migrationBuilder, "Promotions", "TriggerKpiCode");
        }

        private static void AddNullableNvarchar(MigrationBuilder migrationBuilder, string table, string column, int maxLength)
        {
            migrationBuilder.Sql($@"IF COL_LENGTH('dbo.[{table}]', N'{column}') IS NULL
ALTER TABLE [{table}] ADD [{column}] nvarchar({maxLength}) NULL;");
        }

        private static void DropColumnIfExists(MigrationBuilder migrationBuilder, string table, string column)
        {
            migrationBuilder.Sql($@"IF COL_LENGTH('dbo.[{table}]', N'{column}') IS NOT NULL
ALTER TABLE [{table}] DROP COLUMN [{column}];");
        }
    }
}
