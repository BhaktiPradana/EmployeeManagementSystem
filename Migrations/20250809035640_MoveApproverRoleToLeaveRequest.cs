using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeManagementApp.Migrations
{

    public partial class MoveApproverRoleToLeaveRequest : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApproverRole",
                table: "ShiftChangeRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApproverRole",
                table: "OvertimeRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApproverRole",
                table: "AnnualLeaveRequests",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Reason",
                table: "AnnualLeaveRequests",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                defaultValue: "");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApproverRole",
                table: "ShiftChangeRequests");

            migrationBuilder.DropColumn(
                name: "ApproverRole",
                table: "OvertimeRequests");

            migrationBuilder.DropColumn(
                name: "ApproverRole",
                table: "AnnualLeaveRequests");

            migrationBuilder.DropColumn(
                name: "Reason",
                table: "AnnualLeaveRequests");
        }
    }
}
