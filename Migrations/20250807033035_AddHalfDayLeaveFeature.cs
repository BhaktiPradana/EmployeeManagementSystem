using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeManagementApp.Migrations
{

    public partial class AddHalfDayLeaveFeature : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "TotalDays",
                table: "AnnualLeaveRequests",
                type: "decimal(3,1)",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.AddColumn<string>(
                name: "Approval1ById",
                table: "AnnualLeaveRequests",
                type: "nvarchar(50)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LeaveSession",
                table: "AnnualLeaveRequests",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_AnnualLeaveRequests_Approval1ById",
                table: "AnnualLeaveRequests",
                column: "Approval1ById");

            migrationBuilder.AddForeignKey(
                name: "FK_AnnualLeaveRequests_Employees_Approval1ById",
                table: "AnnualLeaveRequests",
                column: "Approval1ById",
                principalTable: "Employees",
                principalColumn: "EmployeeID");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AnnualLeaveRequests_Employees_Approval1ById",
                table: "AnnualLeaveRequests");

            migrationBuilder.DropIndex(
                name: "IX_AnnualLeaveRequests_Approval1ById",
                table: "AnnualLeaveRequests");

            migrationBuilder.DropColumn(
                name: "Approval1ById",
                table: "AnnualLeaveRequests");

            migrationBuilder.DropColumn(
                name: "LeaveSession",
                table: "AnnualLeaveRequests");

            migrationBuilder.AlterColumn<int>(
                name: "TotalDays",
                table: "AnnualLeaveRequests",
                type: "int",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(3,1)");
        }
    }
}
