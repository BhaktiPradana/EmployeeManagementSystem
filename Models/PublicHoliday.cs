using System;
using System.ComponentModel.DataAnnotations;

namespace EmployeeManagementApp.Models
{
    public class PublicHoliday
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime HolidayDate { get; set; }

        [Required]
        [MaxLength(100)]
        public string Description { get; set; }
    }
}