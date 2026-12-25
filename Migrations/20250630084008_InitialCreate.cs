using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EmployeeManagementApp.Migrations
{
    public partial class InitialCreate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Employees",
                columns: table => new
                {
                    EmployeeID = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(256)", nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(100)", nullable: false),
                    Department = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    Role = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    Shift = table.Column<string>(type: "nvarchar(10)", nullable: true),
                    Position = table.Column<string>(type: "nvarchar(100)", nullable: true),
                    ReportsToEmployeeID = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Employees", x => x.EmployeeID);
                    table.ForeignKey(
                        name: "FK_Employees_Employees_ReportsToEmployeeID",
                        column: x => x.ReportsToEmployeeID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OvertimeRequests",
                columns: table => new
                {
                    RequestID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OvertimeDate = table.Column<DateTime>(type: "date", nullable: false),
                    StartTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    EndTime = table.Column<TimeSpan>(type: "time", nullable: false),
                    Shift = table.Column<string>(type: "nvarchar(10)", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    OTClassification = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    ProjectNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ProjectName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    LotSize = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SONumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    TargetUPH = table.Column<string>(type: "nvarchar(max)", nullable: true),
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
                    VPApprovedByID = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    VPApprovalDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OvertimeRequests", x => x.RequestID);
                    table.ForeignKey(
                        name: "FK_OvertimeRequests_Employees_DeptMgrApprovedByID",
                        column: x => x.DeptMgrApprovedByID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OvertimeRequests_Employees_EmployeeID",
                        column: x => x.EmployeeID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_OvertimeRequests_Employees_OMApprovedByID",
                        column: x => x.OMApprovedByID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OvertimeRequests_Employees_RequestorID",
                        column: x => x.RequestorID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OvertimeRequests_Employees_VPApprovedByID",
                        column: x => x.VPApprovedByID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ShiftChangeRequests",
                columns: table => new
                {
                    RequestID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ShiftBefore = table.Column<string>(type: "nvarchar(50)", nullable: false),
                    StartTimeBefore = table.Column<TimeSpan>(type: "time", nullable: false),
                    EndTimeBefore = table.Column<TimeSpan>(type: "time", nullable: false),
                    RequestedShift = table.Column<string>(type: "nvarchar(10)", nullable: false),
                    StartTimeAfter = table.Column<TimeSpan>(type: "time", nullable: false),
                    EndTimeAfter = table.Column<TimeSpan>(type: "time", nullable: false),
                    EffectiveDate = table.Column<DateTime>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(max)", nullable: false),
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
                    VPApprovedByID = table.Column<string>(type: "nvarchar(50)", nullable: true),
                    VPApprovalDate = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ShiftChangeRequests", x => x.RequestID);
                    table.ForeignKey(
                        name: "FK_ShiftChangeRequests_Employees_DeptMgrApprovedByID",
                        column: x => x.DeptMgrApprovedByID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShiftChangeRequests_Employees_EmployeeID",
                        column: x => x.EmployeeID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ShiftChangeRequests_Employees_OMApprovedByID",
                        column: x => x.OMApprovedByID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShiftChangeRequests_Employees_RequestorID",
                        column: x => x.RequestorID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ShiftChangeRequests_Employees_VPApprovedByID",
                        column: x => x.VPApprovedByID,
                        principalTable: "Employees",
                        principalColumn: "EmployeeID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Employees_ReportsToEmployeeID",
                table: "Employees",
                column: "ReportsToEmployeeID");

            migrationBuilder.CreateIndex(
                name: "IX_OvertimeRequests_DeptMgrApprovedByID",
                table: "OvertimeRequests",
                column: "DeptMgrApprovedByID");

            migrationBuilder.CreateIndex(
                name: "IX_OvertimeRequests_EmployeeID",
                table: "OvertimeRequests",
                column: "EmployeeID");

            migrationBuilder.CreateIndex(
                name: "IX_OvertimeRequests_OMApprovedByID",
                table: "OvertimeRequests",
                column: "OMApprovedByID");

            migrationBuilder.CreateIndex(
                name: "IX_OvertimeRequests_RequestorID",
                table: "OvertimeRequests",
                column: "RequestorID");

            migrationBuilder.CreateIndex(
                name: "IX_OvertimeRequests_VPApprovedByID",
                table: "OvertimeRequests",
                column: "VPApprovedByID");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftChangeRequests_DeptMgrApprovedByID",
                table: "ShiftChangeRequests",
                column: "DeptMgrApprovedByID");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftChangeRequests_EmployeeID",
                table: "ShiftChangeRequests",
                column: "EmployeeID");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftChangeRequests_OMApprovedByID",
                table: "ShiftChangeRequests",
                column: "OMApprovedByID");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftChangeRequests_RequestorID",
                table: "ShiftChangeRequests",
                column: "RequestorID");

            migrationBuilder.CreateIndex(
                name: "IX_ShiftChangeRequests_VPApprovedByID",
                table: "ShiftChangeRequests",
                column: "VPApprovedByID");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OvertimeRequests");

            migrationBuilder.DropTable(
                name: "ShiftChangeRequests");

            migrationBuilder.DropTable(
                name: "Employees");
        }
    }
}
