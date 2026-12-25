using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeManagementApp.Migrations
{

    public partial class AddApproverRoleAndReasonToLeaves : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApproverRole",
                table: "ShiftChangeRequests");

            migrationBuilder.DropColumn(
                name: "ApproverRole",
                table: "OvertimeRequests");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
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
        }
    }
}
