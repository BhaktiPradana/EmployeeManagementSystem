using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace EmployeeManagementApp.Models
{
    public class SetSuperiorViewModel
    {
        public string? CurrentSuperiorName { get; set; }

        [Required(ErrorMessage = "You have to choose a superior.")]
        [Display(Name = "Choose Your Superior")]
        public string SelectedReportsToEmployeeID { get; set; } 

        public IEnumerable<SelectListItem> AvailableSuperiors { get; set; } = new List<SelectListItem>();
    }
}