using System;
using Microsoft.EntityFrameworkCore.Migrations;

namespace iMPrints.Infrastructure.Migrations.Tenant
{
    public partial class AddCampaignEvidenceGovernance : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "BranchId", table: "Promotions", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "CampaignScopeKey", table: "Promotions", type: "nvarchar(80)", nullable: true, maxLength: 80);
            migrationBuilder.AddColumn<string>(name: "BasisType", table: "Promotions", type: "nvarchar(10)", nullable: true, maxLength: 10);
            migrationBuilder.AddColumn<string>(name: "BasisKey", table: "Promotions", type: "nvarchar(50)", nullable: true, maxLength: 50);
            migrationBuilder.AddColumn<string>(name: "BasisTitle", table: "Promotions", type: "nvarchar(200)", nullable: true, maxLength: 200);
            migrationBuilder.AddColumn<int>(name: "BasisDefinitionVersion", table: "Promotions", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "BasisMetricSnapshot", table: "Promotions", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "BasisFilterJson", table: "Promotions", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "BasisEvidenceRowsJson", table: "Promotions", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "BasisCapturedAtUtc", table: "Promotions", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<string>(name: "EvidenceStatus", table: "Promotions", type: "nvarchar(30)", nullable: true, maxLength: 30);
            migrationBuilder.AddColumn<int>(name: "CreatedByUserId", table: "Promotions", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "CreatedByName", table: "Promotions", type: "nvarchar(256)", nullable: true, maxLength: 256);
            migrationBuilder.AddColumn<string>(name: "CreatedByRole", table: "Promotions", type: "nvarchar(50)", nullable: true, maxLength: 50);
            migrationBuilder.AddColumn<DateTime>(name: "CreatedAtUtc", table: "Promotions", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ApprovalStatus", table: "Promotions", type: "nvarchar(30)", nullable: true, maxLength: 30);
            migrationBuilder.AddColumn<int>(name: "ApprovedByUserId", table: "Promotions", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ApprovedByName", table: "Promotions", type: "nvarchar(256)", nullable: true, maxLength: 256);
            migrationBuilder.AddColumn<string>(name: "ApprovedByRole", table: "Promotions", type: "nvarchar(50)", nullable: true, maxLength: 50);
            migrationBuilder.AddColumn<DateTime>(name: "ApprovedAtUtc", table: "Promotions", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ApprovalNotes", table: "Promotions", type: "nvarchar(2000)", nullable: true, maxLength: 2000);
            migrationBuilder.AddColumn<string>(name: "ApprovalSyncStatus", table: "Promotions", type: "nvarchar(30)", nullable: true, maxLength: 30);
            migrationBuilder.AddColumn<Guid>(name: "ApprovalOperationId", table: "Promotions", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "ApprovalServerConfirmedAtUtc", table: "Promotions", type: "datetime2", nullable: true);
            migrationBuilder.CreateIndex("IX_Promotions_BranchId", "Promotions", "BranchId");
            migrationBuilder.AddForeignKey("FK_Promotions_Branches_BranchId", "Promotions", "BranchId", "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
            migrationBuilder.AddColumn<int>(name: "BranchId", table: "RetentionActions", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "CampaignScopeKey", table: "RetentionActions", type: "nvarchar(80)", nullable: true, maxLength: 80);
            migrationBuilder.AddColumn<string>(name: "BasisType", table: "RetentionActions", type: "nvarchar(10)", nullable: true, maxLength: 10);
            migrationBuilder.AddColumn<string>(name: "BasisKey", table: "RetentionActions", type: "nvarchar(50)", nullable: true, maxLength: 50);
            migrationBuilder.AddColumn<string>(name: "BasisTitle", table: "RetentionActions", type: "nvarchar(200)", nullable: true, maxLength: 200);
            migrationBuilder.AddColumn<int>(name: "BasisDefinitionVersion", table: "RetentionActions", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "BasisMetricSnapshot", table: "RetentionActions", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "BasisFilterJson", table: "RetentionActions", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<string>(name: "BasisEvidenceRowsJson", table: "RetentionActions", type: "nvarchar(max)", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "BasisCapturedAtUtc", table: "RetentionActions", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<string>(name: "EvidenceStatus", table: "RetentionActions", type: "nvarchar(30)", nullable: true, maxLength: 30);
            migrationBuilder.AddColumn<int>(name: "CreatedByUserId", table: "RetentionActions", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "CreatedByName", table: "RetentionActions", type: "nvarchar(256)", nullable: true, maxLength: 256);
            migrationBuilder.AddColumn<string>(name: "CreatedByRole", table: "RetentionActions", type: "nvarchar(50)", nullable: true, maxLength: 50);
            migrationBuilder.AddColumn<DateTime>(name: "CreatedAtUtc", table: "RetentionActions", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ApprovalStatus", table: "RetentionActions", type: "nvarchar(30)", nullable: true, maxLength: 30);
            migrationBuilder.AddColumn<int>(name: "ApprovedByUserId", table: "RetentionActions", type: "int", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ApprovedByName", table: "RetentionActions", type: "nvarchar(256)", nullable: true, maxLength: 256);
            migrationBuilder.AddColumn<string>(name: "ApprovedByRole", table: "RetentionActions", type: "nvarchar(50)", nullable: true, maxLength: 50);
            migrationBuilder.AddColumn<DateTime>(name: "ApprovedAtUtc", table: "RetentionActions", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<string>(name: "ApprovalNotes", table: "RetentionActions", type: "nvarchar(2000)", nullable: true, maxLength: 2000);
            migrationBuilder.AddColumn<string>(name: "ApprovalSyncStatus", table: "RetentionActions", type: "nvarchar(30)", nullable: true, maxLength: 30);
            migrationBuilder.AddColumn<Guid>(name: "ApprovalOperationId", table: "RetentionActions", type: "uniqueidentifier", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "ApprovalServerConfirmedAtUtc", table: "RetentionActions", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "StartDate", table: "RetentionActions", type: "datetime2", nullable: true);
            migrationBuilder.AddColumn<DateTime>(name: "EndDate", table: "RetentionActions", type: "datetime2", nullable: true);
            migrationBuilder.CreateIndex("IX_RetentionActions_BranchId", "RetentionActions", "BranchId");
            migrationBuilder.AddForeignKey("FK_RetentionActions_Branches_BranchId", "RetentionActions", "BranchId", "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
            migrationBuilder.Sql("UPDATE [Promotions] SET [EvidenceStatus] = 'LegacyUnverified', [ApprovalStatus] = 'Draft', [ApprovalSyncStatus] = 'NotSubmitted'");
            migrationBuilder.Sql("UPDATE [RetentionActions] SET [EvidenceStatus] = 'LegacyUnverified', [ApprovalStatus] = 'Draft', [ApprovalSyncStatus] = 'NotSubmitted'");
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey("FK_RetentionActions_Branches_BranchId", "RetentionActions");
            migrationBuilder.DropIndex("IX_RetentionActions_BranchId", "RetentionActions");
            migrationBuilder.DropForeignKey("FK_Promotions_Branches_BranchId", "Promotions");
            migrationBuilder.DropIndex("IX_Promotions_BranchId", "Promotions");
            migrationBuilder.DropColumn("BranchId", "Promotions");
            migrationBuilder.DropColumn("CampaignScopeKey", "Promotions");
            migrationBuilder.DropColumn("BasisType", "Promotions");
            migrationBuilder.DropColumn("BasisKey", "Promotions");
            migrationBuilder.DropColumn("BasisTitle", "Promotions");
            migrationBuilder.DropColumn("BasisDefinitionVersion", "Promotions");
            migrationBuilder.DropColumn("BasisMetricSnapshot", "Promotions");
            migrationBuilder.DropColumn("BasisFilterJson", "Promotions");
            migrationBuilder.DropColumn("BasisEvidenceRowsJson", "Promotions");
            migrationBuilder.DropColumn("BasisCapturedAtUtc", "Promotions");
            migrationBuilder.DropColumn("EvidenceStatus", "Promotions");
            migrationBuilder.DropColumn("CreatedByUserId", "Promotions");
            migrationBuilder.DropColumn("CreatedByName", "Promotions");
            migrationBuilder.DropColumn("CreatedByRole", "Promotions");
            migrationBuilder.DropColumn("CreatedAtUtc", "Promotions");
            migrationBuilder.DropColumn("ApprovalStatus", "Promotions");
            migrationBuilder.DropColumn("ApprovedByUserId", "Promotions");
            migrationBuilder.DropColumn("ApprovedByName", "Promotions");
            migrationBuilder.DropColumn("ApprovedByRole", "Promotions");
            migrationBuilder.DropColumn("ApprovedAtUtc", "Promotions");
            migrationBuilder.DropColumn("ApprovalNotes", "Promotions");
            migrationBuilder.DropColumn("ApprovalSyncStatus", "Promotions");
            migrationBuilder.DropColumn("ApprovalOperationId", "Promotions");
            migrationBuilder.DropColumn("ApprovalServerConfirmedAtUtc", "Promotions");
            migrationBuilder.DropColumn("BranchId", "RetentionActions");
            migrationBuilder.DropColumn("CampaignScopeKey", "RetentionActions");
            migrationBuilder.DropColumn("BasisType", "RetentionActions");
            migrationBuilder.DropColumn("BasisKey", "RetentionActions");
            migrationBuilder.DropColumn("BasisTitle", "RetentionActions");
            migrationBuilder.DropColumn("BasisDefinitionVersion", "RetentionActions");
            migrationBuilder.DropColumn("BasisMetricSnapshot", "RetentionActions");
            migrationBuilder.DropColumn("BasisFilterJson", "RetentionActions");
            migrationBuilder.DropColumn("BasisEvidenceRowsJson", "RetentionActions");
            migrationBuilder.DropColumn("BasisCapturedAtUtc", "RetentionActions");
            migrationBuilder.DropColumn("EvidenceStatus", "RetentionActions");
            migrationBuilder.DropColumn("CreatedByUserId", "RetentionActions");
            migrationBuilder.DropColumn("CreatedByName", "RetentionActions");
            migrationBuilder.DropColumn("CreatedByRole", "RetentionActions");
            migrationBuilder.DropColumn("CreatedAtUtc", "RetentionActions");
            migrationBuilder.DropColumn("ApprovalStatus", "RetentionActions");
            migrationBuilder.DropColumn("ApprovedByUserId", "RetentionActions");
            migrationBuilder.DropColumn("ApprovedByName", "RetentionActions");
            migrationBuilder.DropColumn("ApprovedByRole", "RetentionActions");
            migrationBuilder.DropColumn("ApprovedAtUtc", "RetentionActions");
            migrationBuilder.DropColumn("ApprovalNotes", "RetentionActions");
            migrationBuilder.DropColumn("ApprovalSyncStatus", "RetentionActions");
            migrationBuilder.DropColumn("ApprovalOperationId", "RetentionActions");
            migrationBuilder.DropColumn("ApprovalServerConfirmedAtUtc", "RetentionActions");
            migrationBuilder.DropColumn("StartDate", "RetentionActions");
            migrationBuilder.DropColumn("EndDate", "RetentionActions");
        }
    }
}
