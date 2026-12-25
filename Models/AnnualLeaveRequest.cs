using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace EmployeeManagementApp.Models
{
    public class AnnualLeaveRequest : RequestBase
    {
        [Required]
        public LeaveType LeaveType { get; set; }
        public LeaveSession LeaveSession { get; set; }
        public string? OtherReason { get; set; }
        [NotMapped]
        public string DisplayReason => LeaveType == LeaveType.Other ? OtherReason : LeaveType.ToString();
        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }
        [Required]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }
        [Required]
        [Column(TypeName = "decimal(3, 1)")] 
        public decimal TotalDays { get; set; }
        [Column(TypeName = "nvarchar(50)")]
        public string? Approval1ById { get; set; }
        [ForeignKey("Approval1ById")]
        public virtual Employee? Approval1By { get; set; }          
        public DateTime? Approval1Date { get; set; }
        [Column(TypeName = "nvarchar(50)")]
        public string? CurrentApproverId { get; set; }
        [ForeignKey("CurrentApproverId")]
        public virtual Employee? CurrentApprover { get; set; }
        public string? ApproverRole { get; set; }
        public bool IsPrinted { get; set; } = false; 
    }
}