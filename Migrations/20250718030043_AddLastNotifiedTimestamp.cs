using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeManagementApp.Migrations
{

    public partial class AddLastNotifiedTimestamp : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "LastNotifiedUtc",
                table: "ShiftChangeRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastNotifiedUtc",
                table: "OvertimeRequests",
                type: "datetime2",
                nullable: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LastNotifiedUtc",
                table: "ShiftChangeRequests");

            migrationBuilder.DropColumn(
                name: "LastNotifiedUtc",
                table: "OvertimeRequests");
        }
    }
}
