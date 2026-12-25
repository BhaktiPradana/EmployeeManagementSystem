using Microsoft.EntityFrameworkCore;
using EmployeeManagementApp.Models;
using Microsoft.EntityFrameworkCore.Metadata;
namespace EmployeeManagementApp.Data
{
    public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : DbContext(options)
    {
        public DbSet<Employee> Employees { get; set; }
        public DbSet<OvertimeRequest> OvertimeRequests { get; set; }
        public DbSet<ShiftChangeRequest> ShiftChangeRequests { get; set; }
        public DbSet<RequestEditHistory> RequestEditHistories { get; set; }
        public DbSet<AnnualLeaveRequest> AnnualLeaveRequests { get; set; }
        public DbSet<PublicHoliday> PublicHolidays { get; set; }
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<AnnualLeaveRequest>()
                .Ignore(p => p.SelectedApproverId)
                .Ignore(p => p.SelectedApprover);
            modelBuilder.Entity<Employee>(entity =>
            {
                entity.HasOne(e => e.ReportsTo)
                      .WithMany(m => m.DirectReports) 
                      .HasForeignKey(e => e.ReportsToEmployeeID)
                      .IsRequired(false)
                      .OnDelete(DeleteBehavior.Restrict); 
            });
            modelBuilder.Entity<OvertimeRequest>(entity =>
            {
                entity.HasOne(o => o.Employee)
                      .WithMany()
                      .HasForeignKey(o => o.EmployeeID)
                      .IsRequired()
                      .OnDelete(DeleteBehavior.Cascade); 
                entity.HasOne(o => o.Requestor)
                      .WithMany()
                      .HasForeignKey(o => o.RequestorID)
                      .IsRequired()
                      .OnDelete(DeleteBehavior.Restrict); 
                entity.HasOne(o => o.DeptMgrApprovedBy)
                      .WithMany()
                      .HasForeignKey(o => o.DeptMgrApprovedByID)
                      .IsRequired(false)
                      .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(o => o.OMApprovedBy)
                      .WithMany()
                      .HasForeignKey(o => o.OMApprovedByID)
                      .IsRequired(false)
                      .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<ShiftChangeRequest>(entity =>
            {
                entity.HasOne(s => s.Employee)
                      .WithMany()
                      .HasForeignKey(s => s.EmployeeID)
                      .IsRequired()
                      .OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(s => s.Requestor)
                      .WithMany()
                      .HasForeignKey(s => s.RequestorID)
                      .IsRequired()
                      .OnDelete(DeleteBehavior.Restrict);
                entity.HasOne(s => s.DeptMgrApprovedBy)
                      .WithMany()
                      .HasForeignKey(s => s.DeptMgrApprovedByID)
                      .IsRequired(false)
                      .OnDelete(DeleteBehavior.Restrict);
            });
            modelBuilder.Entity<AnnualLeaveRequest>()
                .HasOne(r => r.Requestor) 
                .WithMany() 
                .HasForeignKey(r => r.RequestorID)
                .OnDelete(DeleteBehavior.NoAction); 
            modelBuilder.Entity<AnnualLeaveRequest>()
                .HasOne(r => r.Employee)
                .WithMany()
                .HasForeignKey(r => r.EmployeeID)
                .OnDelete(DeleteBehavior.Cascade); 
        }
    }
}