using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace EmployeeManagementApp.Models
{
    public class Employee
    {
        [Key]
        [Column(TypeName = "nvarchar(50)")]
        public string EmployeeID { get; set; } = string.Empty;
        [Required]
        [Column(TypeName = "nvarchar(256)")]
        public string PasswordHash { get; set; } = string.Empty;
        [Required]
        [StringLength(100)]
        [Column(TypeName = "nvarchar(100)")]
        public string FullName { get; set; } = string.Empty;
        [Required]
        [StringLength(50)]
        [Column(TypeName = "nvarchar(50)")]
        public string Username { get; set; } = string.Empty;
        [Required]
        [EmailAddress]
        [StringLength(100)]
        [Column(TypeName = "nvarchar(100)")]
        public string Email { get; set; } = string.Empty;
        [Column(TypeName = "nvarchar(50)")]
        public string? Department { get; set; }
        [Column(TypeName = "nvarchar(50)")]
        public string? Role { get; set; }
        [Column(TypeName = "nvarchar(10)")]
        public string? Shift { get; set; }
        [Column(TypeName = "nvarchar(100)")]
        public string? Position { get; set; }
        [DataType(DataType.Date)]
        public DateTime? JoinDate { get; set; }
        [Column(TypeName = "nvarchar(50)")]
        public string? ReportsToEmployeeID { get; set; }
        [ForeignKey("ReportsToEmployeeID")]
        public virtual Employee? ReportsTo { get; set; }
        public virtual ICollection<Employee> DirectReports { get; set; } = new List<Employee>();
        [Required]
        [DefaultValue(false)]
        public bool IsActive { get; set; }
        public string? ResetPasswordToken { get; set; }
        public DateTime? ResetPasswordTokenExpiry { get; set; }
        [Required]
        [DefaultValue(WorkWeekType.SixDay)]         public WorkWeekType WorkWeekType { get; set; }
        [Required]
        [DefaultValue(EmployeeStatus.Available)]
        public EmployeeStatus Status { get; set; } = EmployeeStatus.Available;
    }
}