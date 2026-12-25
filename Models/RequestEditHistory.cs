using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EmployeeManagementApp.Models
{
    public class RequestEditHistory
    {
        [Key]
        public int HistoryId { get; set; }

        [Required]
        public int RequestId { get; set; } 

        [Required]
        public string RequestType { get; set; } 

        [Required]
        public string FieldName { get; set; }

        public string? OldValue { get; set; }
        public string? NewValue { get; set; }

        [Required]
        public string ChangedByEmployeeId { get; set; }

        [ForeignKey("ChangedByEmployeeId")]
        public Employee? ChangedByEmployee { get; set; }

        public DateTime ChangeTimestampUtc { get; set; } = DateTime.UtcNow;
    }
}