
using System;
using EmployeeManagementApp.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace EmployeeManagementApp.Migrations
{
    [DbContext(typeof(ApplicationDbContext))]
    [Migration("20250923113142_AddCurrentApproverToAnnualLeave")]
    partial class AddCurrentApproverToAnnualLeave
    {

        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "9.0.6")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("EmployeeManagementApp.Models.AnnualLeaveRequest", b =>
                {
                    b.Property<int>("RequestID")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("RequestID"));

                    b.Property<string>("Approval1ById")
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime?>("Approval1Date")
                        .HasColumnType("datetime2");

                    b.Property<DateTime?>("ApprovalDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("ApprovedBy")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("ApproverRole")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("CurrentApprovalLevel")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("CurrentApproverId")
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime?>("DeptMgrApprovalDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("DeptMgrApprovedByID")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("EmployeeID")
                        .IsRequired()
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime>("EndDate")
                        .HasColumnType("datetime2");

                    b.Property<bool>("IsPrinted")
                        .HasColumnType("bit");

                    b.Property<bool>("IsRevised")
                        .HasColumnType("bit");

                    b.Property<DateTime?>("LastNotifiedUtc")
                        .HasColumnType("datetime2");

                    b.Property<int>("LeaveSession")
                        .HasColumnType("int");

                    b.Property<int>("LeaveType")
                        .HasColumnType("int");

                    b.Property<DateTime?>("OMApprovalDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("OMApprovedByID")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("OtherReason")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Reason")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<DateTime>("RequestDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("RequestorID")
                        .IsRequired()
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime>("StartDate")
                        .HasColumnType("datetime2");

                    b.Property<int>("Status")
                        .HasColumnType("int");

                    b.Property<decimal>("TotalDays")
                        .HasColumnType("decimal(3, 1)");

                    b.HasKey("RequestID");

                    b.HasIndex("Approval1ById");

                    b.HasIndex("CurrentApproverId");

                    b.HasIndex("DeptMgrApprovedByID");

                    b.HasIndex("EmployeeID");

                    b.HasIndex("OMApprovedByID");

                    b.HasIndex("RequestorID");

                    b.ToTable("AnnualLeaveRequests");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.Employee", b =>
                {
                    b.Property<string>("EmployeeID")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("Department")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("Email")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("FullName")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<bool>("IsActive")
                        .HasColumnType("bit");

                    b.Property<DateTime?>("JoinDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("PasswordHash")
                        .IsRequired()
                        .HasColumnType("nvarchar(256)");

                    b.Property<string>("Position")
                        .HasColumnType("nvarchar(100)");

                    b.Property<string>("ReportsToEmployeeID")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("ResetPasswordToken")
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime?>("ResetPasswordTokenExpiry")
                        .HasColumnType("datetime2");

                    b.Property<string>("Role")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("Shift")
                        .HasColumnType("nvarchar(10)");

                    b.Property<string>("Username")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("nvarchar(50)");

                    b.HasKey("EmployeeID");

                    b.HasIndex("ReportsToEmployeeID");

                    b.ToTable("Employees");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.OvertimeRequest", b =>
                {
                    b.Property<int>("RequestID")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("RequestID"));

                    b.Property<DateTime?>("ApprovalDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("ApprovedBy")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("CurrentApprovalLevel")
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime?>("DeptMgrApprovalDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("DeptMgrApprovedByID")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("EmployeeID")
                        .IsRequired()
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime?>("EndDate")
                        .HasColumnType("date");

                    b.Property<TimeSpan>("EndTime")
                        .HasColumnType("time");

                    b.Property<bool>("IsPrinted")
                        .HasColumnType("bit");

                    b.Property<bool>("IsRevised")
                        .HasColumnType("bit");

                    b.Property<DateTime?>("LastNotifiedUtc")
                        .HasColumnType("datetime2");

                    b.Property<string>("LotSize")
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime?>("OMApprovalDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("OMApprovedByID")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("OTClassification")
                        .IsRequired()
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime>("OvertimeDate")
                        .HasColumnType("date");

                    b.Property<string>("ProjectName")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("ProjectNumber")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Reason")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime>("RequestDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("RequestorID")
                        .IsRequired()
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("SONumber")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Shift")
                        .IsRequired()
                        .HasColumnType("nvarchar(10)");

                    b.Property<TimeSpan>("StartTime")
                        .HasColumnType("time");

                    b.Property<int>("Status")
                        .HasColumnType("int");

                    b.Property<string>("TargetUPH")
                        .HasColumnType("nvarchar(max)");

                    b.HasKey("RequestID");

                    b.HasIndex("DeptMgrApprovedByID");

                    b.HasIndex("EmployeeID");

                    b.HasIndex("OMApprovedByID");

                    b.HasIndex("RequestorID");

                    b.ToTable("OvertimeRequests");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.PublicHoliday", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<DateTime>("HolidayDate")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.ToTable("PublicHolidays");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.RequestEditHistory", b =>
                {
                    b.Property<int>("HistoryId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("HistoryId"));

                    b.Property<DateTime>("ChangeTimestampUtc")
                        .HasColumnType("datetime2");

                    b.Property<string>("ChangedByEmployeeId")
                        .IsRequired()
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("FieldName")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("NewValue")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("OldValue")
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("RequestId")
                        .HasColumnType("int");

                    b.Property<string>("RequestType")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.HasKey("HistoryId");

                    b.HasIndex("ChangedByEmployeeId");

                    b.ToTable("RequestEditHistories");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.ShiftChangeRequest", b =>
                {
                    b.Property<int>("RequestID")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("RequestID"));

                    b.Property<DateTime?>("ApprovalDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("ApprovedBy")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("CurrentApprovalLevel")
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime?>("DeptMgrApprovalDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("DeptMgrApprovedByID")
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime>("EffectiveDate")
                        .HasColumnType("date");

                    b.Property<string>("EmployeeID")
                        .IsRequired()
                        .HasColumnType("nvarchar(50)");

                    b.Property<TimeSpan>("EndTimeAfter")
                        .HasColumnType("time");

                    b.Property<TimeSpan>("EndTimeBefore")
                        .HasColumnType("time");

                    b.Property<bool>("IsPrinted")
                        .HasColumnType("bit");

                    b.Property<bool>("IsRevised")
                        .HasColumnType("bit");

                    b.Property<DateTime?>("LastNotifiedUtc")
                        .HasColumnType("datetime2");

                    b.Property<DateTime?>("OMApprovalDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("OMApprovedByID")
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("Reason")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime>("RequestDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("RequestedShift")
                        .IsRequired()
                        .HasColumnType("nvarchar(10)");

                    b.Property<string>("RequestorID")
                        .IsRequired()
                        .HasColumnType("nvarchar(50)");

                    b.Property<string>("ShiftBefore")
                        .IsRequired()
                        .HasColumnType("nvarchar(50)");

                    b.Property<TimeSpan>("StartTimeAfter")
                        .HasColumnType("time");

                    b.Property<TimeSpan>("StartTimeBefore")
                        .HasColumnType("time");

                    b.Property<int>("Status")
                        .HasColumnType("int");

                    b.HasKey("RequestID");

                    b.HasIndex("DeptMgrApprovedByID");

                    b.HasIndex("EmployeeID");

                    b.HasIndex("OMApprovedByID");

                    b.HasIndex("RequestorID");

                    b.ToTable("ShiftChangeRequests");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.AnnualLeaveRequest", b =>
                {
                    b.HasOne("EmployeeManagementApp.Models.Employee", "Approval1By")
                        .WithMany()
                        .HasForeignKey("Approval1ById");

                    b.HasOne("EmployeeManagementApp.Models.Employee", "CurrentApprover")
                        .WithMany()
                        .HasForeignKey("CurrentApproverId");

                    b.HasOne("EmployeeManagementApp.Models.Employee", "DeptMgrApprovedBy")
                        .WithMany()
                        .HasForeignKey("DeptMgrApprovedByID");

                    b.HasOne("EmployeeManagementApp.Models.Employee", "Employee")
                        .WithMany()
                        .HasForeignKey("EmployeeID")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("EmployeeManagementApp.Models.Employee", "OMApprovedBy")
                        .WithMany()
                        .HasForeignKey("OMApprovedByID");

                    b.HasOne("EmployeeManagementApp.Models.Employee", "Requestor")
                        .WithMany()
                        .HasForeignKey("RequestorID")
                        .OnDelete(DeleteBehavior.NoAction)
                        .IsRequired();

                    b.Navigation("Approval1By");

                    b.Navigation("CurrentApprover");

                    b.Navigation("DeptMgrApprovedBy");

                    b.Navigation("Employee");

                    b.Navigation("OMApprovedBy");

                    b.Navigation("Requestor");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.Employee", b =>
                {
                    b.HasOne("EmployeeManagementApp.Models.Employee", "ReportsTo")
                        .WithMany("DirectReports")
                        .HasForeignKey("ReportsToEmployeeID")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.Navigation("ReportsTo");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.OvertimeRequest", b =>
                {
                    b.HasOne("EmployeeManagementApp.Models.Employee", "DeptMgrApprovedBy")
                        .WithMany()
                        .HasForeignKey("DeptMgrApprovedByID")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("EmployeeManagementApp.Models.Employee", "Employee")
                        .WithMany()
                        .HasForeignKey("EmployeeID")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("EmployeeManagementApp.Models.Employee", "OMApprovedBy")
                        .WithMany()
                        .HasForeignKey("OMApprovedByID")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("EmployeeManagementApp.Models.Employee", "Requestor")
                        .WithMany()
                        .HasForeignKey("RequestorID")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("DeptMgrApprovedBy");

                    b.Navigation("Employee");

                    b.Navigation("OMApprovedBy");

                    b.Navigation("Requestor");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.RequestEditHistory", b =>
                {
                    b.HasOne("EmployeeManagementApp.Models.Employee", "ChangedByEmployee")
                        .WithMany()
                        .HasForeignKey("ChangedByEmployeeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("ChangedByEmployee");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.ShiftChangeRequest", b =>
                {
                    b.HasOne("EmployeeManagementApp.Models.Employee", "DeptMgrApprovedBy")
                        .WithMany()
                        .HasForeignKey("DeptMgrApprovedByID")
                        .OnDelete(DeleteBehavior.Restrict);

                    b.HasOne("EmployeeManagementApp.Models.Employee", "Employee")
                        .WithMany()
                        .HasForeignKey("EmployeeID")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.HasOne("EmployeeManagementApp.Models.Employee", "OMApprovedBy")
                        .WithMany()
                        .HasForeignKey("OMApprovedByID");

                    b.HasOne("EmployeeManagementApp.Models.Employee", "Requestor")
                        .WithMany()
                        .HasForeignKey("RequestorID")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.Navigation("DeptMgrApprovedBy");

                    b.Navigation("Employee");

                    b.Navigation("OMApprovedBy");

                    b.Navigation("Requestor");
                });

            modelBuilder.Entity("EmployeeManagementApp.Models.Employee", b =>
                {
                    b.Navigation("DirectReports");
                });
#pragma warning restore 612, 618
        }
    }
}
