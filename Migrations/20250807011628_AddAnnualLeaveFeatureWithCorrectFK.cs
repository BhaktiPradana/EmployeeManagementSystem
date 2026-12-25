using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeManagementApp.Migrations
{

    public partial class AddAnnualLeaveFeatureWithCorrectFK : Migration
    {

        protected override void Up(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.AddColumn<DateTime>(
                name: "JoinDate",
                table: "Employees",
                type: "datetime2",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "AnnualLeaveRequests",
                columns: table => new
                {
                    RequestID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    LeaveType = table.Column<int>(type: "int", nullable: false),
                    OtherReason = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    StartDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TotalDays = table.Column<int>(type: "int", nullable: false),
                    EmployeeID = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    RequestorID = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    RequestDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CurrentApprovalLevel = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    ApprovedBy = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    ApprovalDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DeptMgrApprovedByID = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    DeptMgrApprovalDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OMApprovedByID = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    OMApprovalDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastNotifiedUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsRevised = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AnnualLeaveRequests", x => x.RequestID);
                    table.ForeignKey(
                        name: "FK_AnnualLeaveRequests_Employees_DeptMgrApprovedByID",
                        column: x => x.DeptMgrApprovedByID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID");
                    table.ForeignKey(
                        name: "FK_AnnualLeaveRequests_Employees_EmployeeID",
                        column: x => x.EmployeeID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AnnualLeaveRequests_Employees_OMApprovedByID",
                        column: x => x.OMApprovedByID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID");
                    table.ForeignKey(
                        name: "FK_AnnualLeaveRequests_Employees_RequestorID",
                        column: x => x.RequestorID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID");
                });

            migrationBuilder.CreateIndex(
                name: "IX_AnnualLeaveRequests_DeptMgrApprovedByID",
                table: "AnnualLeaveRequests",
                column: "DeptMgrApprovedByID");

            migrationBuilder.CreateIndex(
                name: "IX_AnnualLeaveRequests_EmployeeID",
                table: "AnnualLeaveRequests",
                column: "EmployeeID");

            migrationBuilder.CreateIndex(
                name: "IX_AnnualLeaveRequests_OMApprovedByID",
                table: "AnnualLeaveRequests",
                column: "OMApprovedByID");

            migrationBuilder.CreateIndex(
                name: "IX_AnnualLeaveRequests_RequestorID",
                table: "AnnualLeaveRequests",
                column: "RequestorID");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AnnualLeaveRequests");

            migrationBuilder.DropColumn(
                name: "JoinDate",
                table: "Employees");
        }
    }
}
