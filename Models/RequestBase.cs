using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeManagementApp.Models
{

    public abstract class RequestBase
    {
        [Key]
        public int RequestID { get; set; }

        [Required]
        [Column(TypeName = "nvarchar(50)")]
        public string EmployeeID { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "nvarchar(50)")]
        public string RequestorID { get; set; } = string.Empty;

        [Required]
        public DateTime RequestDate { get; set; }

        [Required]
        public RequestStatus Status { get; set; }

        [Column(TypeName = "nvarchar(50)")]
        public string? CurrentApprovalLevel { get; set; }
        [Column(TypeName = "nvarchar(50)")]
        public string? SelectedApproverId { get; set; }

        [Column(TypeName = "nvarchar(50)")]
        public string? ApprovedBy { get; set; }
        public DateTime? ApprovalDate { get; set; }

        [Column(TypeName = "nvarchar(50)")]
        public string? DeptMgrApprovedByID { get; set; }
        public DateTime? DeptMgrApprovalDate { get; set; }

        [Column(TypeName = "nvarchar(50)")]
        public string? OMApprovedByID { get; set; }
        public DateTime? OMApprovalDate { get; set; }

        [ForeignKey("EmployeeID")]
        public virtual Employee? Employee { get; set; }
        [ForeignKey("RequestorID")]
        public virtual Employee? Requestor { get; set; }
        [ForeignKey("DeptMgrApprovedByID")]
        public virtual Employee? DeptMgrApprovedBy { get; set; }
        [ForeignKey("OMApprovedByID")]
        public virtual Employee? OMApprovedBy { get; set; }

        [ForeignKey("SelectedApproverId")]
        public virtual Employee? SelectedApprover { get; set; }

        [StringLength(500)]
        public string? Reason { get; set; }

        public DateTime? LastNotifiedUtc { get; set; }

        [Required]
        [DefaultValue(false)]
        public bool IsRevised { get; set; }
    }
}