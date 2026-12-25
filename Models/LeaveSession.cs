using System.ComponentModel.DataAnnotations;

namespace EmployeeManagementApp.Models
{
    public enum LeaveSession
    {
        [Display(Name = "Sehari Penuh")]
        FullDay,

        [Display(Name = "Sesi Pagi (Setengah Hari)")]
        Morning,

        [Display(Name = "Sesi Siang (Setengah Hari)")]
        Afternoon
    }
}