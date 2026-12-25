using System.ComponentModel.DataAnnotations;
namespace EmployeeManagementApp.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Employee ID is required.")]
        [Display(Name = "Employee ID")]
        public string EmployeeId { get; set; } = string.Empty;
        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
    public class RegisterViewModel
    {
        [Required]
        [StringLength(50)]
        [Display(Name = "Employee ID")]
        public string EmployeeID { get; set; } = string.Empty;
        [Required]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;
        [Required]
        [StringLength(50)]
        [Display(Name = "Username")]
        public string Username { get; set; } = string.Empty;
        [Required]
        [StringLength(100)]
        [EmailAddress]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;
        [Required(ErrorMessage = "Please select a department.")]
        public string Department { get; set; } = string.Empty;
        [Required(ErrorMessage = "Please select a role.")]
        public string Role { get; set; } = string.Empty;
        [Required(ErrorMessage = "Position is required.")]
        [StringLength(100)]
        public string Position { get; set; } = string.Empty;
        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; } = string.Empty;
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
        [Required(ErrorMessage = "Please select the work week type.")]
        [Display(Name = "Work Week Type")]
        public WorkWeekType WorkWeekType { get; set; }
    }
    public class UpdateProfileModel
    {
        [Required]
        public string EmployeeID { get; set; }
        [Required]
        public string Department { get; set; }
        [Required]
        public string Role { get; set; }
    }
}