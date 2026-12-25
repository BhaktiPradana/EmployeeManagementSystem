using System;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeManagementApp.Models
{
    public class ShiftChangeRequest : RequestBase
    {
        [Required]
        [Column(TypeName = "nvarchar(50)")]
        public string ShiftBefore { get; set; } = string.Empty;

        [Required, Column(TypeName = "time")]
        public TimeSpan StartTimeBefore { get; set; }

        [Required, Column(TypeName = "time")]
        public TimeSpan EndTimeBefore { get; set; }

        [Required(ErrorMessage = "New Shift number is required.")]
        [Column(TypeName = "nvarchar(10)")]
        public string RequestedShift { get; set; } = string.Empty;

        [Required(ErrorMessage = "New Start Time is required.")]
        [Column(TypeName = "time")]
        public TimeSpan StartTimeAfter { get; set; }

        [Required(ErrorMessage = "New End Time is required.")]
        [Column(TypeName = "time")]
        public TimeSpan EndTimeAfter { get; set; }

        [Required(ErrorMessage = "Effective Date is required.")]
        [Column(TypeName = "date")]
        public DateTime EffectiveDate { get; set; }

        [Required(ErrorMessage = "A reason for the shift change is required.")]
        [Column(TypeName = "nvarchar(max)")]
        public string Reason { get; set; } = string.Empty;

        [Required]
        [DefaultValue(false)]
        public bool IsRevised { get; set; }

        public bool IsPrinted { get; set; } = false;

        public string? SelectedApproverId { get; set; }

        [ForeignKey("SelectedApproverId")]
        public virtual Employee? SelectedApprover { get; set; }
    }
}