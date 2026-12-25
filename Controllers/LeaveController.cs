using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using EmployeeManagementApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
namespace EmployeeManagementApp.Controllers
{
    [Authorize]
    public class LeaveController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILeaveCalculationService _leaveCalcService;
        private static readonly List<string> EngineerRoles = new List<string> { "Engineer", "SeniorEngineer", "ExecutiveEngineer" };
        public LeaveController(ApplicationDbContext context, ILeaveCalculationService leaveCalcService)
        {
            _context = context;
            _leaveCalcService = leaveCalcService;
        }
        [HttpGet]
        public async Task<IActionResult> RequestLeave()
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var currentUserRole = User.FindFirstValue(ClaimTypes.Role);
            if (string.IsNullOrEmpty(employeeId) || string.IsNullOrEmpty(currentUserRole)) return Unauthorized();
            var currentUser = await _context.Employees.FindAsync(employeeId);
            bool isUserAnEngineer = EngineerRoles.Contains(currentUserRole);
            var viewModel = new AnnualLeaveRequestViewModel
            {
                EmployeeID = currentUser?.EmployeeID,
                FullName = currentUser?.FullName,
                Position = currentUser?.Role,
                Department = currentUser?.Department,
                JoinDate = currentUser?.JoinDate,
                StartDate = System.DateTime.Today.AddDays(1),
                EndDate = System.DateTime.Today.AddDays(1),
                TotalDays = 1,
                LeaveSession = LeaveSession.FullDay,
                LeaveType = LeaveType.Annual,
                ShowApproverDropdown = !isUserAnEngineer
            };
            var today = System.DateTime.Today;
            viewModel.PublicHolidayDates = await _context.PublicHolidays
                .Where(h => h.HolidayDate.Year >= today.Year && h.HolidayDate.Year <= today.Year + 1)
                .Select(h => h.HolidayDate.ToString("yyyy-MM-dd"))
                .ToListAsync();
            if (viewModel.ShowApproverDropdown)
            {
                viewModel.AvailableApprovers = await _context.Employees
                    .Where(e => e.IsActive && EngineerRoles.Contains(e.Role))
                    .Select(e => new SelectListItem { Value = e.EmployeeID, Text = e.FullName })
                    .ToListAsync();
            }
            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestLeave(AnnualLeaveRequestViewModel viewModel)
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var currentUserRole = User.FindFirstValue(ClaimTypes.Role);
            if (string.IsNullOrEmpty(employeeId) || string.IsNullOrEmpty(currentUserRole)) return Unauthorized();
            bool isUserAnEngineer = EngineerRoles.Contains(currentUserRole);
            if (!isUserAnEngineer && string.IsNullOrEmpty(viewModel.SelectedApprover1Id)) ModelState.AddModelError("SelectedApprover1Id", "You must select a first-level approver.");
            if (ModelState.IsValid)
            {
                decimal calculatedDays = await _leaveCalcService.CalculateBusinessDaysAsync(viewModel.StartDate, viewModel.EndDate);
                if (viewModel.TotalDays < 1 && viewModel.StartDate.Date == viewModel.EndDate.Date)
                {
                    calculatedDays = viewModel.TotalDays;
                }
                else
                {
                    viewModel.TotalDays = calculatedDays;
                }
                var request = new AnnualLeaveRequest
                {
                    EmployeeID = employeeId,
                    RequestorID = employeeId,
                    RequestDate = System.DateTime.Now,
                    StartDate = viewModel.StartDate,
                    EndDate = viewModel.EndDate,
                    TotalDays = viewModel.TotalDays,
                    LeaveSession = viewModel.LeaveSession,
                    LeaveType = viewModel.LeaveType,
                    OtherReason = viewModel.LeaveType == LeaveType.Other ? viewModel.OtherReason : null,
                    Status = RequestStatus.Pending,
                };
                if (isUserAnEngineer)
                {
                    request.Approval1ById = null;
                    request.Approval1Date = System.DateTime.Now;
                    request.CurrentApprovalLevel = AppRoles.OperationalManager;
                    TempData["SuccessMessage"] = "Your leave request has been successfully submitted directly to the Manager.";
                }
                else
                {
                    request.Approval1ById = viewModel.SelectedApprover1Id;
                    request.CurrentApprovalLevel = null;
                    TempData["SuccessMessage"] = "Your leave request has been successfully submitted to an Engineer for approval.";
                }
                _context.AnnualLeaveRequests.Add(request);
                await _context.SaveChangesAsync();
                return RedirectToAction("MyRequests", "Employee");
            }
            if (!isUserAnEngineer)
            {
                viewModel.AvailableApprovers = await _context.Employees
                   .Where(e => e.IsActive && EngineerRoles.Contains(e.Role))
                   .Select(e => new SelectListItem { Value = e.EmployeeID, Text = e.FullName })
                   .ToListAsync();
            }
            return View(viewModel);
        }
    }
}