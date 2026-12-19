using Microsoft.EntityFrameworkCore.Migrations;

namespace iMPrints.Infrastructure.Migrations.Tenant
{
    public partial class LinkFeedbackToPrintOrders : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(name: "PrintOrderId", table: "ReturnFeedbacks", type: "int", nullable: true);
            migrationBuilder.CreateIndex(name: "IX_ReturnFeedbacks_PrintOrderId", table: "ReturnFeedbacks", column: "PrintOrderId");
            migrationBuilder.AddForeignKey(name: "FK_ReturnFeedbacks_PrintOrders_PrintOrderId",
                table: "ReturnFeedbacks", column: "PrintOrderId", principalTable: "PrintOrders", principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_ReturnFeedbacks_PrintOrders_PrintOrderId", table: "ReturnFeedbacks");
            migrationBuilder.DropIndex(name: "IX_ReturnFeedbacks_PrintOrderId", table: "ReturnFeedbacks");
            migrationBuilder.DropColumn(name: "PrintOrderId", table: "ReturnFeedbacks");
        }
    }
}
