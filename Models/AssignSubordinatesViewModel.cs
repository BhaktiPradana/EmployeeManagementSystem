using System.Collections.Generic;
namespace EmployeeManagementApp.Models
{
    public class AssignSubordinatesViewModel
    {
                public List<Employee> CurrentSubordinates { get; set; } = new List<Employee>();
                public List<Employee> UnassignedEmployees { get; set; } = new List<Employee>();
                public List<string> SelectedEmployeeIds { get; set; } = new List<string>();
    }
}