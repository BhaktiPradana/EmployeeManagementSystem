using DocumentFormat.OpenXml.InkML;
using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using EmployeeManagementApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Linq;
namespace EmployeeManagementApp.Controllers
{
    [Authorize(Policy = "IsManager")]
    [Route("Manager")]
    public class ManagerController : Controller
    {
        private readonly IApprovalService _approvalService;
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService; 
        public ManagerController(IApprovalService approvalService, ApplicationDbContext context, IEmailService emailService)
        {
            _approvalService = approvalService;
            _context = context;
            _emailService = emailService; 
        }
        [HttpGet("ApprovalDashboard")]
        public async Task<IActionResult> ApprovalDashboard()
        {
            var approverRole = User.FindFirstValue(ClaimTypes.Role);
            var approverId = User.FindFirstValue(ClaimTypes.NameIdentifier); 
            if (string.IsNullOrEmpty(approverRole) || string.IsNullOrEmpty(approverId))             {
                return Unauthorized();
            }
            var viewModel = await _approvalService.GetDashboardViewModelAsync(approverRole, approverId);
            return View(viewModel);
        }
                [HttpGet("LeaveDetails/{id}")] 
        public async Task<IActionResult> LeaveDetails(int id)
        {
            var request = await _context.AnnualLeaveRequests
                .Include(r => r.Employee)
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.RequestID == id);
            if (request == null)
            {
                return NotFound();
            }
            return PartialView("~/Views/Engineer/_LeaveRequestDetailsPartial.cshtml", request);
        }
        [HttpPost("ApproveRequest")]         [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveRequest(int? id, string type)
        {
            var approverId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var approverRole = User.FindFirstValue(ClaimTypes.Role);
            if (string.IsNullOrEmpty(approverId) || string.IsNullOrEmpty(approverRole))
            {
                return Unauthorized();
            }
            (bool Success, string Message) result;
            if (id == null)
            {
                result = await _approvalService.ApproveAllPendingAsync(type, approverId, approverRole);
            }
            else
            {
                result = await _approvalService.ApproveRequestAsync(id.Value, type, approverId, approverRole);
            }
            if (result.Success) TempData["SuccessMessage"] = result.Message;
            else TempData["ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(ApprovalDashboard));
        }
        [HttpPost("RejectRequest")] 
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectRequest(int id, string type)
        {
            var approverId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var approverRole = User.FindFirstValue(ClaimTypes.Role);
            if (string.IsNullOrEmpty(approverId) || string.IsNullOrEmpty(approverRole))
            {
                return Unauthorized();
            }
            var result = await _approvalService.RejectRequestAsync(id, type, approverId, approverRole);
            if (result.Success) TempData["SuccessMessage"] = result.Message;
            else TempData["ErrorMessage"] = result.Message;
            return RedirectToAction(nameof(ApprovalDashboard));
        }
        [HttpGet("RequestShiftChange")]
        public async Task<IActionResult> RequestShiftChange()
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employeeRole = User.FindFirstValue(ClaimTypes.Role);
                        var excludedRoles = new[] { AppRoles.OperationalManager, AppRoles.SnrProgramManager, AppRoles.VicePresident };
            if (string.IsNullOrEmpty(employeeId) || excludedRoles.Contains(employeeRole))
            {
                TempData["ErrorMessage"] = "Fitur ini tidak tersedia untuk role Anda.";
                return RedirectToAction("ApprovalDashboard");
            }
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return Unauthorized();
                        if (string.IsNullOrEmpty(employee.ReportsToEmployeeID))
            {
                TempData["ErrorMessage"] = "Atasan Anda (Reports To) belum diatur di sistem. Silakan hubungi HR.";
                return RedirectToAction("ApprovalDashboard");
            }
            var viewModel = new ShiftChangeRequestViewModel
            {
                EmployeeInfo = $"{employee.FullName} ({employee.Position})",
                ShiftBefore = employee.Shift ?? "1",
                ShowApproverSelection = false             };
            ViewBag.ShiftOptions = new SelectList(AppRoles.Shifts);
                        return View("~/Views/Employee/RequestChangeShift.cshtml", viewModel);
        }
        [HttpPost("RequestShiftChange")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestShiftChange(ShiftChangeRequestViewModel model)
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employeeRole = User.FindFirstValue(ClaimTypes.Role);
            var excludedRoles = new[] { AppRoles.OperationalManager, AppRoles.SnrProgramManager, AppRoles.VicePresident };
            if (string.IsNullOrEmpty(employeeId) || excludedRoles.Contains(employeeRole))
            {
                return Forbid();
            }
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return Unauthorized();
            Employee approver = null;
            if (AppRoles.ManagerLeaveRequesters.Contains(employeeRole))
            {
                approver = await _context.Employees.AsNoTracking()
                    .FirstOrDefaultAsync(e => e.Role == AppRoles.OperationalManager && e.IsActive);
                if (approver == null)
                {
                    ModelState.AddModelError(string.Empty, "Operational Manager tidak ditemukan di sistem. Pengajuan tidak dapat dilanjutkan.");
                }
            }
            else             {
                if (string.IsNullOrEmpty(employee.ReportsToEmployeeID))
                {
                    ModelState.AddModelError(string.Empty, "Atasan Anda belum diatur. Permintaan tidak dapat diajukan.");
                }
                else
                {
                    approver = await _context.Employees.AsNoTracking()
                        .FirstOrDefaultAsync(e => e.EmployeeID == employee.ReportsToEmployeeID);
                }
            }
            if (approver == null && ModelState.ErrorCount == 0)
            {
                ModelState.AddModelError(string.Empty, "Data atasan tidak valid. Silakan hubungi HR.");
            }
            if (ModelState.IsValid)
            {
                var request = new ShiftChangeRequest
                {
                    EmployeeID = employeeId,
                    RequestorID = employeeId,
                    RequestDate = DateTime.Now,
                    Status = RequestStatus.Pending,
                    LastNotifiedUtc = DateTime.UtcNow,
                    ShiftBefore = model.ShiftBefore,
                    StartTimeBefore = model.StartTimeBefore,
                    EndTimeBefore = model.EndTimeBefore,
                    RequestedShift = model.RequestedShift,
                    StartTimeAfter = model.StartTimeAfter,
                    EndTimeAfter = model.EndTimeAfter,
                    EffectiveDate = model.EffectiveDate,
                    Reason = model.Reason,
                    IsRevised = false,
                    SelectedApproverId = approver.EmployeeID,
                    CurrentApprovalLevel = approver.Role
                };
                _context.ShiftChangeRequests.Add(request);
                await _context.SaveChangesAsync();
                if (!string.IsNullOrEmpty(approver.Email))
                {
                    var subject = "New Shift Change Request for Approval";
                    var body = $@"<p>Hello {approver.FullName},</p>
                                  <p>A new shift change request from {employee.FullName} is awaiting your approval.</p>
                                  <p>Please log in to the application to review the details.</p>";
                    await _emailService.SendEmailAsync(approver.Email, subject, body);
                }
                TempData["SuccessMessage"] = "Shift change request has been submitted successfully!";
                return RedirectToAction("ApprovalDashboard");
            }
            model.EmployeeInfo = $"{employee.FullName} ({employee.Position})";
            model.ShowApproverSelection = false;
            ViewBag.ShiftOptions = new SelectList(AppRoles.Shifts);
            return View("~/Views/Employee/RequestChangeShift.cshtml", model);
        }
        [HttpGet("UserActivation")]
        public async Task<IActionResult> UserActivation()
        {
            var managerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var manager = await _context.Employees.FindAsync(managerId);
            if (manager == null || string.IsNullOrEmpty(manager.Role))
            {
                return Unauthorized("Manager data or role not found.");
            }
            var managerRole = manager.Role;
            var accessibleDepts = AppRoles.DepartmentAccessByRole.GetValueOrDefault(managerRole, new List<string>());
            if (!accessibleDepts.Any())
            {
                return View("~/Views/HR/UserActivation.cshtml", new List<Employee>());
            }
            var inactiveUsers = await _context.Employees
                .Where(e => !e.IsActive && accessibleDepts.Contains(e.Department))
                .OrderBy(e => e.FullName)
                .ToListAsync();
            return View("~/Views/HR/UserActivation.cshtml", inactiveUsers);
        }
        [HttpPost("ActivateUser")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateUser(string employeeId)
        {
            if (string.IsNullOrEmpty(employeeId)) return BadRequest();
            var managerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var manager = await _context.Employees.FindAsync(managerId);
            if (manager == null || string.IsNullOrEmpty(manager.Role))
            {
                return Unauthorized("Manager data or role not found.");
            }
            var managerRole = manager.Role;
            var accessibleDepts = AppRoles.DepartmentAccessByRole.GetValueOrDefault(managerRole, new List<string>());
            var userToActivate = await _context.Employees.FindAsync(employeeId);
            if (userToActivate != null)
            {
                if (!accessibleDepts.Contains(userToActivate.Department))
                {
                    TempData["ErrorMessage"] = $"You are not authorized to activate users in the '{userToActivate.Department}' department.";
                    return RedirectToAction(nameof(UserActivation));
                }
                userToActivate.IsActive = true;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"User {userToActivate.FullName} has been activated successfully.";
            }
            else
            {
                TempData["ErrorMessage"] = "User not found.";
            }
            return RedirectToAction(nameof(UserActivation));
        }
        [HttpGet("DailyRequestOverview")]
        public async Task<IActionResult> DailyRequestOverview()
        {
            var role = User.FindFirstValue(ClaimTypes.Role);
            if (role != AppRoles.OperationalManager && role != AppRoles.EngProcessManager)
            {
                return Forbid();
            }

            var today = DateTime.Today;
            var overtimes = await _context.OvertimeRequests
                .Include(r => r.Employee)
                .AsNoTracking()
                .Where(r => r.OvertimeDate.Date == today &&
                            r.Status != RequestStatus.Canceled &&
                            r.Status != RequestStatus.Rejected)
                .ToListAsync();
            var shiftChanges = await _context.ShiftChangeRequests
                .Include(r => r.Employee)
                .AsNoTracking()
                .Where(r => r.EffectiveDate.Date == today &&
                            r.Status != RequestStatus.Canceled &&
                            r.Status != RequestStatus.Rejected)
                .ToListAsync();
            var combinedList = overtimes
                .Where(o => o.Employee != null)
                .Select(o => new UnprintedRequestViewModel
                {
                    RequestId = o.RequestID,
                    RequestType = "Overtime",
                    Date = o.OvertimeDate,
                    Employee = o.Employee!,
                    Reason = o.Reason ?? "-",
                    Status = o.Status.ToString(),
                    RequestDateTime = o.RequestDate,
                    DisplayTime = $"Shift {o.Shift}: {o.StartTime:hh\\:mm} - {o.EndTime:hh\\:mm}"
                }).ToList();

            combinedList.AddRange(shiftChanges
                .Where(s => s.Employee != null)
                .Select(s => new UnprintedRequestViewModel
                {
                    RequestId = s.RequestID,
                    RequestType = "Shift Change",
                    Date = s.EffectiveDate,
                    Employee = s.Employee!,
                    Reason = s.Reason ?? "-",
                    Status = s.Status.ToString(),
                    RequestDateTime = s.RequestDate,
                    DisplayTime = $"Shift {s.ShiftBefore} ({s.StartTimeBefore:hh\\:mm}) ➔ Shift {s.RequestedShift} ({s.StartTimeAfter:hh\\:mm})"
                }));
            var groupedData = combinedList
                .GroupBy(x => x.Employee?.Department ?? "Unassigned")
                .OrderBy(g => g.Key)
                .ToDictionary(g => g.Key, g => g.ToList());

            ViewData["CurrentDate"] = today.ToString("dd MMMM yyyy");
            return View(groupedData);
        }
    }
}