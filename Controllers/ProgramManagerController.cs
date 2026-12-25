using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using EmployeeManagementApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;
namespace EmployeeManagementApp.Controllers
{
    [Authorize(Roles = $"{AppRoles.AsstManagerProgram},{AppRoles.AsstPlanningManager}, {AppRoles.ManagerProgram}, {AppRoles.SnrProgramManager}, {AppRoles.PlanningManager}")]
    [Route("ProgramManager")]
    public class ProgramManagerController : Controller
    {
        private readonly IApprovalService _approvalService;
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<ProgramManagerController> _logger;
        public ProgramManagerController(IApprovalService approvalService, ApplicationDbContext context, IEmailService emailService, ILogger<ProgramManagerController> logger)
        {
            _approvalService = approvalService;
            _context = context;
            _emailService = emailService;
            _logger = logger;
        }
        [HttpGet("ApprovalDashboard")]
        public async Task<IActionResult> ApprovalDashboard()
        {
            var approverRole = User.FindFirstValue(ClaimTypes.Role);
            var approverId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(approverRole) || string.IsNullOrEmpty(approverId))
            {
                return Unauthorized();
            }
            var viewModel = await _approvalService.GetDashboardViewModelAsync(approverRole, approverId);
            return View(viewModel);
        }
        [HttpGet("OvertimeDetails/{id}")]
        public async Task<IActionResult> OvertimeDetails(int id)
        {
            var approverId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var approverRole = User.FindFirstValue(ClaimTypes.Role);
            if (string.IsNullOrEmpty(approverId) || string.IsNullOrEmpty(approverRole))
            {
                return Unauthorized("User identity cannot be determined.");
            }
            var request = await _approvalService.GetRequestForProcessingAsync(id, "Overtime", approverRole, approverId);
            if (request == null)
            {
                return Content("<div class='alert alert-danger'>Overtime request not found or you are not authorized.</div>");
            }
            return PartialView("~/Views/Shared/_OvertimeRequestDetailsPartial.cshtml", request as OvertimeRequest);
        }
        [HttpPost("ApproveRequest")]
        [ValidateAntiForgeryToken]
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
        [HttpGet("Dashboard")]
        public async Task<IActionResult> Dashboard()
        {
            var managerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var managerRole = User.FindFirstValue(ClaimTypes.Role); 
            if (string.IsNullOrEmpty(managerId) || string.IsNullOrEmpty(managerRole))
            {
                return Unauthorized();
            }
            IQueryable<Employee> teamQuery;
            if (managerRole == AppRoles.SnrProgramManager || managerRole == AppRoles.PlanningManager)
            {
                teamQuery = _context.Employees
                   .Where(e => e.Department == "Program/PPIC" && e.EmployeeID != managerId && e.IsActive);
            }
            else
            {
                                teamQuery = _context.Employees
                    .Where(e => e.ReportsToEmployeeID == managerId && e.IsActive);
            }
            var teamMembersModels = await teamQuery.OrderBy(e => e.FullName).ToListAsync();
            var teamMemberIds = teamMembersModels.Select(tm => tm.EmployeeID).ToList();
            if (!teamMemberIds.Any())
            {
                return View(new ProgramDashboardViewModel { TeamMembers = new List<TeamMemberViewModel>() });
            }
            var firstDayOfMonth = new DateTime(DateTime.Now.Year, DateTime.Now.Month, 1);
            var relevantOvertimeRequests = await _context.OvertimeRequests
                .Include(ot => ot.Employee)
                .Where(ot => teamMemberIds.Contains(ot.EmployeeID) &&
                             ot.OvertimeDate >= firstDayOfMonth &&
                             ot.Status == RequestStatus.Approved)
                .ToListAsync();
            var overtimeSummaries = relevantOvertimeRequests
                .GroupBy(ot => ot.EmployeeID)
                .ToDictionary(
                    g => g.Key,
                    g => g.Sum(ot => ot.CalculatedOvertimeHours)
                );
            var teamMembersViewModel = teamMembersModels.Select(e => new TeamMemberViewModel
            {
                EmployeeID = e.EmployeeID,
                FullName = e.FullName,
                Position = e.Position,
                TotalOvertimeThisMonth = overtimeSummaries.GetValueOrDefault(e.EmployeeID, 0)
            }).ToList();
            var viewModel = new ProgramDashboardViewModel
            {
                TeamMembers = teamMembersViewModel
            };
            return View(viewModel);
        }
        [HttpGet("RequestShiftChange")]
        public async Task<IActionResult> RequestShiftChange()
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = await _context.Employees
                                         .AsNoTracking()
                                         .FirstOrDefaultAsync(e => e.EmployeeID == employeeId);
            if (employee == null) return Unauthorized();
            if (string.IsNullOrEmpty(employee.ReportsToEmployeeID))
            {
                TempData["ErrorMessage"] = "You have to set the superior first...";
                return RedirectToAction("Dashboard");
            }
            var approverRoles = new List<string> { AppRoles.ManagerProgram, AppRoles.SnrProgramManager, AppRoles.OperationalManager, AppRoles.HRManager };
            var availableApprovers = await _context.Employees
                .Where(e => e.EmployeeID != employeeId && e.Role != null && approverRoles.Contains(e.Role) && e.IsActive)
                .OrderBy(e => e.FullName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeID,
                    Text = $"{e.FullName} ({e.Role})"
                }).ToListAsync();
            var viewModel = new ShiftChangeRequestViewModel
            {
                EmployeeID = employee.EmployeeID,
                EmployeeInfo = $"{employee.FullName} - {employee.Position}",
                ShiftBefore = employee.Shift,
                SelectedApproverId = employee.ReportsToEmployeeID,
                ShowApproverSelection = true,
                AvailableApprovers = availableApprovers
            };
            ViewBag.ShiftOptions = new List<SelectListItem>
    {
        new SelectListItem { Value = "1", Text = "Shift 1" },
        new SelectListItem { Value = "2", Text = "Shift 2" },
        new SelectListItem { Value = "3", Text = "Shift 3" }
    };
            return View(viewModel);
        }
        [HttpPost("RequestShiftChange")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestShiftChange(ShiftChangeRequestViewModel viewModel)
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return Unauthorized();

            if (string.IsNullOrEmpty(viewModel.SelectedApproverId))
            {
                ModelState.AddModelError(nameof(viewModel.SelectedApproverId), "You must select an approver.");
            }

            if (ModelState.IsValid)
            {
                var approver = await _context.Employees.AsNoTracking()
                    .FirstOrDefaultAsync(e => e.EmployeeID == viewModel.SelectedApproverId && e.IsActive);

                if (approver == null || string.IsNullOrEmpty(approver.Role))
                {
                    ModelState.AddModelError(nameof(viewModel.SelectedApproverId), "The selected approver is invalid.");
                }
                else
                {
                    try
                    {
                        var request = new ShiftChangeRequest
                        {
                            EmployeeID = employeeId,
                            RequestorID = employeeId,
                            RequestDate = DateTime.Now,
                            ShiftBefore = viewModel.ShiftBefore,
                            StartTimeBefore = viewModel.StartTimeBefore,
                            EndTimeBefore = viewModel.EndTimeBefore,
                            RequestedShift = viewModel.RequestedShift,
                            StartTimeAfter = viewModel.StartTimeAfter,
                            EndTimeAfter = viewModel.EndTimeAfter,
                            EffectiveDate = viewModel.EffectiveDate,
                            Reason = viewModel.Reason,
                            Status = RequestStatus.Pending,
                            LastNotifiedUtc = DateTime.UtcNow,
                            SelectedApproverId = viewModel.SelectedApproverId,
                            CurrentApprovalLevel = approver.Role
                        };

                        _context.ShiftChangeRequests.Add(request);
                        await _context.SaveChangesAsync();

                        if (!string.IsNullOrEmpty(approver.Email))
                        {
                            var subject = "New Shift Change Request for Approval";
                            var body = $"<p>Hello {approver.FullName},</p><p>A new shift change request from {employee.FullName} is awaiting your approval.</p>";
                            await _emailService.SendEmailAsync(approver.Email, subject, body);
                        }

                        TempData["SuccessMessage"] = "Permintaan perubahan shift berhasil diajukan.";
                        return RedirectToAction(nameof(MyRequestHistory));
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error saving shift change request");
                        ModelState.AddModelError("", "Terjadi kesalahan saat menyimpan data.");
                    }
                }
            }

            await PopulateApproverDropdown(viewModel, employeeId, employee);
            return View(viewModel);
        }
        private async Task PopulateApproverDropdown(ShiftChangeRequestViewModel viewModel, string employeeId, Employee employee)
        {
            var approverRoles = new List<string> { AppRoles.ManagerProgram, AppRoles.SnrProgramManager, AppRoles.OperationalManager, AppRoles.HRManager };
            viewModel.AvailableApprovers = await _context.Employees
               .Where(e => e.EmployeeID != employeeId && e.Role != null && approverRoles.Contains(e.Role) && e.IsActive)
               .OrderBy(e => e.FullName)
               .Select(e => new SelectListItem
               {
                   Value = e.EmployeeID,
                   Text = $"{e.FullName} ({e.Role})"
               }).ToListAsync();
            viewModel.EmployeeInfo = $"{employee.FullName} - {employee.Position}";
        }
        [HttpGet("MyRequestHistory")]
        public async Task<IActionResult> MyRequestHistory()
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId))
            {
                return Unauthorized();
            }
            var shiftChanges = await _context.ShiftChangeRequests
                .Include(r => r.SelectedApprover)
                .Where(r => r.EmployeeID == employeeId)
                .OrderByDescending(r => r.RequestDate)
                .Select(r => new MyRequestItemViewModel
                {
                    RequestID = r.RequestID,
                    RequestType = "Shift Change",
                    RequestDate = r.RequestDate,
                    EffectiveDate = r.EffectiveDate,
                    Details = $"From {r.ShiftBefore} to {r.RequestedShift}",
                    Status = r.Status,
                    Reason = r.Reason,
                    PendingWith = r.SelectedApprover == null ? r.CurrentApprovalLevel : r.SelectedApprover.FullName ?? r.CurrentApprovalLevel ?? "N/A",
                    CanBeEdited = r.Status == RequestStatus.Pending || (r.Status == RequestStatus.Approved && r.EffectiveDate.Date >= DateTime.Today),
                    CanBeCancelled = r.Status == RequestStatus.Pending || (r.Status == RequestStatus.Approved && r.EffectiveDate.Date >= DateTime.Today),
                    ShiftBefore = r.ShiftBefore,
                    StartTimeBefore = r.StartTimeBefore,
                    EndTimeBefore = r.EndTimeBefore,
                    RequestedShift = r.RequestedShift,
                    StartTimeAfter = r.StartTimeAfter,
                    EndTimeAfter = r.EndTimeAfter,
                })
                .ToListAsync();
            var viewModel = new MyRequestsViewModel
            {
                ShiftChangeRequests = shiftChanges
            };
            return View(viewModel);
        }
        [HttpGet("EditShiftChangeRequest/{id}")]
        public async Task<IActionResult> EditShiftChangeRequest(int id)
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var request = await _context.ShiftChangeRequests
                .Include(r => r.Employee)                 
                .FirstOrDefaultAsync(r => r.RequestID == id);
            if (request == null || request.EmployeeID != employeeId)
            {
                TempData["ErrorMessage"] = "Request not found.";
                return RedirectToAction(nameof(MyRequestHistory));
            }
                        bool isEditable = request.Status == RequestStatus.Pending ||
                              (request.Status == RequestStatus.Approved && request.EffectiveDate.Date >= DateTime.Today);
            if (!isEditable)
            {
                TempData["ErrorMessage"] = "Request cannot be edited because its status is not pending/approved or the effective date has passed.";
                return RedirectToAction(nameof(MyRequestHistory));
            }
            var approverRoles = new List<string> { AppRoles.ManagerProgram, AppRoles.SnrProgramManager, AppRoles.OperationalManager, AppRoles.HRManager };
            var availableApprovers = await _context.Employees
                .Where(e => e.EmployeeID != employeeId && e.Role != null && approverRoles.Contains(e.Role) && e.IsActive)
                .OrderBy(e => e.FullName)
                .Select(e => new SelectListItem
                {
                    Value = e.EmployeeID,
                    Text = $"{e.FullName} ({e.Role})"
                }).ToListAsync();
            var viewModel = new ShiftChangeRequestViewModel
            {
                RequestID = request.RequestID,
                EmployeeID = request.EmployeeID,
                EmployeeInfo = $"{request.Employee.FullName} - {request.Employee.Position}",
                ShiftBefore = request.ShiftBefore,
                StartTimeBefore = request.StartTimeBefore,
                EndTimeBefore = request.EndTimeBefore,
                RequestedShift = request.RequestedShift,
                StartTimeAfter = request.StartTimeAfter,
                EndTimeAfter = request.EndTimeAfter,
                EffectiveDate = request.EffectiveDate,
                Reason = request.Reason,
                SelectedApproverId = request.SelectedApproverId,
                ShowApproverSelection = true,
                AvailableApprovers = availableApprovers
            };
            ViewBag.ShiftOptions = new List<SelectListItem>
        {
            new SelectListItem { Value = "1", Text = "Shift 1" },
            new SelectListItem { Value = "2", Text = "Shift 2" },
            new SelectListItem { Value = "3", Text = "Shift 3" }
        };
                        return View("RequestShiftChange", viewModel);
        }
        [HttpPost("EditShiftChangeRequest/{id}")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditShiftChangeRequest(int id, ShiftChangeRequestViewModel viewModel)
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var requestToUpdate = await _context.ShiftChangeRequests
                .Include(r => r.SelectedApprover)
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == id);
                        if (requestToUpdate == null || requestToUpdate.EmployeeID != employeeId)
            {
                return NotFound();
            }
                        bool isEditable = requestToUpdate.Status == RequestStatus.Pending ||
                              (requestToUpdate.Status == RequestStatus.Approved && requestToUpdate.EffectiveDate.Date >= DateTime.Today);
            if (!isEditable)
            {
                TempData["ErrorMessage"] = "Request cannot be edited anymore.";
                return RedirectToAction(nameof(MyRequestHistory));
            }
                        var originalStatus = requestToUpdate.Status;
            if (ModelState.IsValid)
            {
                                requestToUpdate.ShiftBefore = viewModel.ShiftBefore;
                requestToUpdate.StartTimeBefore = viewModel.StartTimeBefore;
                requestToUpdate.EndTimeBefore = viewModel.EndTimeBefore;
                requestToUpdate.RequestedShift = viewModel.RequestedShift;
                requestToUpdate.StartTimeAfter = viewModel.StartTimeAfter;
                requestToUpdate.EndTimeAfter = viewModel.EndTimeAfter;
                requestToUpdate.EffectiveDate = viewModel.EffectiveDate;
                requestToUpdate.Reason = viewModel.Reason;
                requestToUpdate.IsRevised = true;
                                if (originalStatus == RequestStatus.Approved)
                {
                                        requestToUpdate.Status = RequestStatus.Pending;
                    requestToUpdate.LastNotifiedUtc = DateTime.UtcNow;
                    var approver = requestToUpdate.SelectedApprover;
                    if (approver != null && !string.IsNullOrEmpty(approver.Email))
                    {
                        var subject = $"REVISED: Shift Change Request for Approval";
                        var body = $@"<p>Hello {approver.FullName},</p>
                              <p>Please note that a previously approved shift change request from {requestToUpdate.Employee.FullName} has been revised and is now awaiting your approval again.</p>
                              <p>Please log in to the application to review the new details.</p>";
                        await _emailService.SendEmailAsync(approver.Email, subject, body);
                    }
                }
                _context.Update(requestToUpdate);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Shift change request has been updated and sent for re-approval.";
                return RedirectToAction(nameof(MyRequestHistory));
            }
            return View("RequestShiftChange", viewModel);
        }
        [HttpPost("CancelRequest")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelRequest(int requestId)
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var request = await _context.ShiftChangeRequests
                .FirstOrDefaultAsync(r => r.RequestID == requestId && r.EmployeeID == employeeId);
            if (request == null)
            {
                TempData["ErrorMessage"] = "Request not found.";
                return RedirectToAction(nameof(MyRequestHistory));
            }
            bool isCancellable = request.Status == RequestStatus.Pending ||
                                 (request.Status == RequestStatus.Approved && request.EffectiveDate.Date >= DateTime.Today);
            if (!isCancellable)
            {
                TempData["ErrorMessage"] = "This request cannot be cancelled.";
                return RedirectToAction(nameof(MyRequestHistory));
            }
            request.Status = RequestStatus.Canceled; 
            _context.Update(request);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Request has been successfully cancelled.";
            return RedirectToAction(nameof(MyRequestHistory));
        }
        #region User Activation
        [HttpGet("UserActivation")] 
        public async Task<IActionResult> UserActivation()
        {
            var inactiveUsers = await _context.Employees
                .Where(e => !e.IsActive &&
                            e.Department == "Program/PPIC" &&
                            e.Role == "Staff")
                .OrderBy(e => e.FullName)
                .ToListAsync();
            return View(inactiveUsers);
        }
        [HttpPost("ActivateUser")] 
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ActivateUser(string employeeId)
        {
            if (string.IsNullOrEmpty(employeeId)) return BadRequest();
            var userToActivate = await _context.Employees.FindAsync(employeeId);
            if (userToActivate != null &&
                !userToActivate.IsActive &&
                userToActivate.Department == "Program/PPIC" &&
                userToActivate.Role == "Staff")
            {
                userToActivate.IsActive = true;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"User {userToActivate.FullName} has been activated successfully.";
            }
            else if (userToActivate == null)
            {
                TempData["ErrorMessage"] = "User not found.";
            }
            else
            {
                TempData["ErrorMessage"] = "This user cannot be activated from this page.";
            }
            return RedirectToAction(nameof(UserActivation));
        }
        #endregion
    }
}