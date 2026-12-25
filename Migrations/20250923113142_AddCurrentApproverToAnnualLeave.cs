using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeManagementApp.Migrations
{

    public partial class AddCurrentApproverToAnnualLeave : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CurrentApproverId",
                table: "AnnualLeaveRequests",
                type: "nvarchar(50)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AnnualLeaveRequests_CurrentApproverId",
                table: "AnnualLeaveRequests",
                column: "CurrentApproverId");

            migrationBuilder.AddForeignKey(
                name: "FK_AnnualLeaveRequests_Employees_CurrentApproverId",
                table: "AnnualLeaveRequests",
                column: "CurrentApproverId",
                principalTable: "Employees",
                principalColumn: "EmployeeID");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AnnualLeaveRequests_Employees_CurrentApproverId",
                table: "AnnualLeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_AnnualLeaveRequests_CurrentApproverId",
                table: "AnnualLeaveRequests");

            migrationBuilder.DropColumn(
                name: "CurrentApproverId",
                table: "AnnualLeaveRequests");
        }
    }
}
