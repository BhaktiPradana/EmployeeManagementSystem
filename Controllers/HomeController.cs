using EmployeeManagementApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EmployeeManagementApp.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            if (User.Identity?.IsAuthenticated != true)
            {
                return RedirectToAction("Login", "Account");
            }
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? string.Empty;
            var department = User.FindFirst("Department")?.Value ?? string.Empty;
            var isTestingOrEquipment = department == "Testing" || department == "Equipment";
            if (AppRoles.ManagerGroup.Contains(role))
            {
                return RedirectToAction("ApprovalDashboard", "Manager");
            }
            if (AppRoles.EngineeringSupervisorRoles.Contains(role) && isTestingOrEquipment)
            {
                return RedirectToAction("Dashboard", "Supervisor");
            }
            if (AppRoles.SupervisorGroup.Contains(role))
            {
                return RedirectToAction("Dashboard", "Supervisor");
            }
            if (AppRoles.HRGroup.Contains(role))
            {
                return RedirectToAction("AllRequests", "HR");
            }
            if (AppRoles.EngineerGroup.Contains(role))
            {
                return RedirectToAction("LeaveApprovals", "Engineer");
            }
            if (AppRoles.Employee.Contains(role))
            {
                return RedirectToAction("Dashboard", "Employee");
            }
            return RedirectToAction("Login", "Account");
        }
        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }
    }
}