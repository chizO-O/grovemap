using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace iMPrints.Infrastructure.Migrations.Tenant
{
    public partial class AddBranchFoundation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Additive only: do not guess the historical ownership of existing records.
            migrationBuilder.AddColumn<int>(name: "BranchId", table: "FollowUps", type: "int", nullable: true);

            migrationBuilder.AddColumn<int>(name: "BranchId", table: "Inquiries", type: "int", nullable: true);

            migrationBuilder.AddColumn<int>(name: "BranchId", table: "Leads", type: "int", nullable: true);

            migrationBuilder.AddColumn<int>(name: "BranchId", table: "PrintOrders", type: "int", nullable: true);

            migrationBuilder.AddColumn<int>(name: "BranchId", table: "ReturnFeedbacks", type: "int", nullable: true);

            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM [Equipment] t LEFT JOIN [Branches] b ON b.[Id]=t.[BranchId] WHERE t.[BranchId] IS NOT NULL AND b.[Id] IS NULL)
                THROW 51000, 'Branch foundation: invalid existing BranchId in Equipment. Correct the assignment before migrating.', 1;");

            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM [InventoryItems] t LEFT JOIN [Branches] b ON b.[Id]=t.[BranchId] WHERE t.[BranchId] IS NOT NULL AND b.[Id] IS NULL)
                THROW 51000, 'Branch foundation: invalid existing BranchId in InventoryItems. Correct the assignment before migrating.', 1;");

            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM [DashboardKpiSnapshots] t LEFT JOIN [Branches] b ON b.[Id]=t.[BranchId] WHERE t.[BranchId] IS NOT NULL AND b.[Id] IS NULL)
                THROW 51000, 'Branch foundation: invalid existing BranchId in DashboardKpiSnapshots. Correct the assignment before migrating.', 1;");

            migrationBuilder.Sql(@"IF EXISTS (SELECT 1 FROM [AspNetUsers] t LEFT JOIN [Branches] b ON b.[Id]=t.[BranchId] WHERE t.[BranchId] IS NOT NULL AND b.[Id] IS NULL)
                THROW 51000, 'Branch foundation: invalid existing BranchId in AspNetUsers. Correct the assignment before migrating.', 1;");

            migrationBuilder.CreateIndex(name: "IX_FollowUps_BranchId", table: "FollowUps", column: "BranchId");
            migrationBuilder.AddForeignKey(name: "FK_FollowUps_Branches_BranchId", table: "FollowUps", column: "BranchId",
                principalTable: "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex(name: "IX_Inquiries_BranchId", table: "Inquiries", column: "BranchId");
            migrationBuilder.AddForeignKey(name: "FK_Inquiries_Branches_BranchId", table: "Inquiries", column: "BranchId",
                principalTable: "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex(name: "IX_Leads_BranchId", table: "Leads", column: "BranchId");
            migrationBuilder.AddForeignKey(name: "FK_Leads_Branches_BranchId", table: "Leads", column: "BranchId",
                principalTable: "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex(name: "IX_PrintOrders_BranchId", table: "PrintOrders", column: "BranchId");
            migrationBuilder.AddForeignKey(name: "FK_PrintOrders_Branches_BranchId", table: "PrintOrders", column: "BranchId",
                principalTable: "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex(name: "IX_ReturnFeedbacks_BranchId", table: "ReturnFeedbacks", column: "BranchId");
            migrationBuilder.AddForeignKey(name: "FK_ReturnFeedbacks_Branches_BranchId", table: "ReturnFeedbacks", column: "BranchId",
                principalTable: "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex(name: "IX_Equipment_BranchId", table: "Equipment", column: "BranchId");
            migrationBuilder.AddForeignKey(name: "FK_Equipment_Branches_BranchId", table: "Equipment", column: "BranchId",
                principalTable: "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex(name: "IX_InventoryItems_BranchId", table: "InventoryItems", column: "BranchId");
            migrationBuilder.AddForeignKey(name: "FK_InventoryItems_Branches_BranchId", table: "InventoryItems", column: "BranchId",
                principalTable: "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex(name: "IX_DashboardKpiSnapshots_BranchId", table: "DashboardKpiSnapshots", column: "BranchId");
            migrationBuilder.AddForeignKey(name: "FK_DashboardKpiSnapshots_Branches_BranchId", table: "DashboardKpiSnapshots", column: "BranchId",
                principalTable: "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex(name: "IX_AspNetUsers_BranchId", table: "AspNetUsers", column: "BranchId");
            migrationBuilder.AddForeignKey(name: "FK_AspNetUsers_Branches_BranchId", table: "AspNetUsers", column: "BranchId",
                principalTable: "Branches", principalColumn: "Id", onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_FollowUps_Branches_BranchId", table: "FollowUps");
            migrationBuilder.DropIndex(name: "IX_FollowUps_BranchId", table: "FollowUps");

            migrationBuilder.DropForeignKey(name: "FK_Inquiries_Branches_BranchId", table: "Inquiries");
            migrationBuilder.DropIndex(name: "IX_Inquiries_BranchId", table: "Inquiries");

            migrationBuilder.DropForeignKey(name: "FK_Leads_Branches_BranchId", table: "Leads");
            migrationBuilder.DropIndex(name: "IX_Leads_BranchId", table: "Leads");

            migrationBuilder.DropForeignKey(name: "FK_PrintOrders_Branches_BranchId", table: "PrintOrders");
            migrationBuilder.DropIndex(name: "IX_PrintOrders_BranchId", table: "PrintOrders");

            migrationBuilder.DropForeignKey(name: "FK_ReturnFeedbacks_Branches_BranchId", table: "ReturnFeedbacks");
            migrationBuilder.DropIndex(name: "IX_ReturnFeedbacks_BranchId", table: "ReturnFeedbacks");

            migrationBuilder.DropForeignKey(name: "FK_Equipment_Branches_BranchId", table: "Equipment");
            migrationBuilder.DropIndex(name: "IX_Equipment_BranchId", table: "Equipment");

            migrationBuilder.DropForeignKey(name: "FK_InventoryItems_Branches_BranchId", table: "InventoryItems");
            migrationBuilder.DropIndex(name: "IX_InventoryItems_BranchId", table: "InventoryItems");

            migrationBuilder.DropForeignKey(name: "FK_DashboardKpiSnapshots_Branches_BranchId", table: "DashboardKpiSnapshots");
            migrationBuilder.DropIndex(name: "IX_DashboardKpiSnapshots_BranchId", table: "DashboardKpiSnapshots");

            migrationBuilder.DropForeignKey(name: "FK_AspNetUsers_Branches_BranchId", table: "AspNetUsers");
            migrationBuilder.DropIndex(name: "IX_AspNetUsers_BranchId", table: "AspNetUsers");

            migrationBuilder.DropColumn(name: "BranchId", table: "FollowUps");

            migrationBuilder.DropColumn(name: "BranchId", table: "Inquiries");

            migrationBuilder.DropColumn(name: "BranchId", table: "Leads");

            migrationBuilder.DropColumn(name: "BranchId", table: "PrintOrders");

            migrationBuilder.DropColumn(name: "BranchId", table: "ReturnFeedbacks");
        }
    }
}
