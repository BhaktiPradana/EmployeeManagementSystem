using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeManagementApp.Migrations
{

    public partial class FinalCleanup : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OvertimeRequests_Employees_VPApprovedByID",
                table: "OvertimeRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ShiftChangeRequests_Employees_OMApprovedByID",
                table: "ShiftChangeRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_ShiftChangeRequests_Employees_VPApprovedByID",
                table: "ShiftChangeRequests");

            migrationBuilder.DropIndex(
                name: "IX_ShiftChangeRequests_VPApprovedByID",
                table: "ShiftChangeRequests");

            migrationBuilder.DropIndex(
                name: "IX_OvertimeRequests_VPApprovedByID",
                table: "OvertimeRequests");

            migrationBuilder.DropColumn(
                name: "VPApprovalDate",
                table: "ShiftChangeRequests");

            migrationBuilder.DropColumn(
                name: "VPApprovedByID",
                table: "ShiftChangeRequests");

            migrationBuilder.DropColumn(
                name: "VPApprovalDate",
                table: "OvertimeRequests");

            migrationBuilder.DropColumn(
                name: "VPApprovedByID",
                table: "OvertimeRequests");

            migrationBuilder.AddColumn<string>(
                name: "ResetPasswordToken",
                table: "Employees",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResetPasswordTokenExpiry",
                table: "Employees",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftChangeRequests_Employees_OMApprovedByID",
                table: "ShiftChangeRequests",
                column: "OMApprovedByID",
                principalTable: "Employees",
                principalColumn: "EmployeeID");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ShiftChangeRequests_Employees_OMApprovedByID",
                table: "ShiftChangeRequests");

            migrationBuilder.DropColumn(
                name: "IsRevised",
                table: "ShiftChangeRequests");

            migrationBuilder.DropColumn(
                name: "ResetPasswordToken",
                table: "Employees");

            migrationBuilder.DropColumn(
                name: "ResetPasswordTokenExpiry",
                table: "Employees");

            migrationBuilder.AddColumn<DateTime>(
                name: "VPApprovalDate",
                table: "ShiftChangeRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VPApprovedByID",
                table: "ShiftChangeRequests",
                type: "nvarchar(50)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VPApprovalDate",
                table: "OvertimeRequests",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VPApprovedByID",
                table: "OvertimeRequests",
                type: "nvarchar(50)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ShiftChangeRequests_VPApprovedByID",
                table: "ShiftChangeRequests",
                column: "VPApprovedByID");

            migrationBuilder.CreateIndex(
                name: "IX_OvertimeRequests_VPApprovedByID",
                table: "OvertimeRequests",
                column: "VPApprovedByID");

            migrationBuilder.AddForeignKey(
                name: "FK_OvertimeRequests_Employees_VPApprovedByID",
                table: "OvertimeRequests",
                column: "VPApprovedByID",
                principalTable: "Employees",
                principalColumn: "EmployeeID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftChangeRequests_Employees_OMApprovedByID",
                table: "ShiftChangeRequests",
                column: "OMApprovedByID",
                principalTable: "Employees",
                principalColumn: "EmployeeID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ShiftChangeRequests_Employees_VPApprovedByID",
                table: "ShiftChangeRequests",
                column: "VPApprovedByID",
                principalTable: "Employees",
                principalColumn: "EmployeeID",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
