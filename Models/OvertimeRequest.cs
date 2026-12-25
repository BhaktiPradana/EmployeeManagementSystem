using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace EmployeeManagementApp.Models
{
    public class OvertimeRequest : RequestBase
    {
        [Required, Column(TypeName = "date")]
        public DateTime OvertimeDate { get; set; }
        [Column(TypeName = "date")]
        public DateTime? EndDate { get; set; }
        [Required, Column(TypeName = "time")]
        public TimeSpan StartTime { get; set; }
        [Required, Column(TypeName = "time")]
        public TimeSpan EndTime { get; set; }
        [Required, Column(TypeName = "nvarchar(10)")]
        public string Shift { get; set; } = string.Empty;
        [Required, Column(TypeName = "nvarchar(max)")]
        public string Reason { get; set; } = string.Empty;
        [Required, Column(TypeName = "nvarchar(50)")]
        public string OTClassification { get; set; } = string.Empty;
        public string? ProjectNumber { get; set; }
        public string? ProjectName { get; set; }
        public string? LotSize { get; set; }
        public string? SONumber { get; set; }
        public string? TargetUPH { get; set; }
        [Required]
        [DefaultValue(false)]
        public bool IsRevised { get; set; }
        public bool IsPrinted { get; set; } = false;
        public string? SelectedApproverId { get; set; }
        [ForeignKey("SelectedApproverId")]
        public virtual Employee? SelectedApprover { get; set; }
        [NotMapped]
        public DateTime StartDateTime => OvertimeDate.Add(StartTime);
        [NotMapped]
        public DateTime EndDateTime => (EndDate ?? OvertimeDate).Add(EndTime);
        [NotMapped]
        public double DurationInHours => (EndDateTime - StartDateTime).TotalHours > 0 ? (EndDateTime - StartDateTime).TotalHours : 0;
        [NotMapped]
        public double CalculatedOvertimeHours
        {
            get
            {
                double proposedHours = this.DurationInHours;
                double deductedHours = 0;
                bool isSixDay = this.Employee == null || this.Employee.WorkWeekType == WorkWeekType.SixDay;

                if (isSixDay)
                {
                    switch (OvertimeDate.DayOfWeek)
                    {
                        case DayOfWeek.Monday:
                        case DayOfWeek.Tuesday:
                        case DayOfWeek.Wednesday:
                        case DayOfWeek.Thursday:
                            if (proposedHours >= 4.0) deductedHours = 0.5;
                            break;
                        case DayOfWeek.Friday:
                            if (proposedHours >= 3.5) deductedHours = 0.5;
                            break;
                        case DayOfWeek.Saturday:
                            if (proposedHours >= 3.0) deductedHours = 1.0;
                            break;
                        case DayOfWeek.Sunday:
                            if (proposedHours >= 5.0)
                            {
                                deductedHours = 1.0;
                            }
                            else if (proposedHours >= 4.0) 
                            {
                                deductedHours = 0.5;
                            }
                            break;
                    }
                }
                else
                {
                    switch (OvertimeDate.DayOfWeek)
                    {
                        case DayOfWeek.Saturday:
                        case DayOfWeek.Sunday:
                            if (proposedHours > 4.0)
                            {
                                deductedHours = 1.0;
                            }
                            break;
                        default:
                            deductedHours = 0;
                            break;
                    }
                }

                double calculatedHours = proposedHours - deductedHours;
                return calculatedHours > 0 ? calculatedHours : 0;
            }
        }
    }
}