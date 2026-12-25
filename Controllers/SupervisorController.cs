using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Text.Json;
using System.Threading.Tasks;
using X.PagedList;
using X.PagedList.Extensions;
using EmployeeManagementApp.Services; 
using Microsoft.Extensions.Logging; 
using Microsoft.Extensions.Configuration; 
namespace EmployeeManagementApp.Controllers
{
    [Authorize(Policy = "IsTeamManager")]
    public class SupervisorController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IApprovalService _approvalService;
        private readonly IEmailService _emailService;
        private readonly ILogger<SupervisorController> _logger;
        private readonly IConfiguration _configuration;
        private static readonly List<string> Shifts = new() { "1", "2", "3" };
        private static readonly List<string> OTClassifications = new() { "Rework", "Material Late", "Additional Project", "FA Run", "QA Support", "Eng. Support", "Repair and Maintenance", "Store / Planning Support", "Testing / Debuging", "Reporting / Admin", "Others (Please Specify)" };
        public SupervisorController(ApplicationDbContext context,IApprovalService approvalService,IEmailService emailService,ILogger<SupervisorController> logger,IConfiguration configuration)
        {
            _context = context;
            _approvalService = approvalService;
            _emailService = emailService;
            _logger = logger;
            _configuration = configuration;
        }
        #region Dashboard & History Views
        [HttpGet]
        public async Task<IActionResult> Dashboard(string searchString, int? page)
        {
            var initiatorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(initiatorId)) return Unauthorized();
            var currentSupervisor = await _context.Employees.FindAsync(initiatorId);
            if (currentSupervisor == null)
            {
                TempData["ErrorMessage"] = "Gagal memuat data dashboard. Profil Anda tidak ditemukan. Silakan hubungi administrator.";
                return RedirectToAction("Index", "Home");
            }
            var subordinateRoles = new List<string>();
            if (AppRoles.DepartmentalSubordinateRoles.TryGetValue(currentSupervisor.Department, out var departmentHierarchy))
            {
                if (departmentHierarchy.TryGetValue(currentSupervisor.Role, out var roles))
                {
                    subordinateRoles = roles;
                }
            }
            var managedEmployeesQuery = _context.Employees
                .Where(e => e.ReportsToEmployeeID == initiatorId ||
                            (e.Department == currentSupervisor.Department && e.Role != null && subordinateRoles.Contains(e.Role)))
                .Distinct(); 
            ViewData["CurrentFilter"] = searchString;
            if (!string.IsNullOrEmpty(searchString))
            {
                managedEmployeesQuery = managedEmployeesQuery.Where(e =>
                    e.FullName.Contains(searchString) ||
                    e.EmployeeID.Contains(searchString));
            }
            var managedEmployees = await managedEmployeesQuery.OrderBy(e => e.FullName).ToListAsync();
            await PopulateAddMemberDropdown();
            if (!managedEmployees.Any())
            {
                var emptyViewModel = new SupervisorDashboardViewModel { CurrentSupervisor = currentSupervisor, ManagedEmployees = new List<TeamMemberViewModel>().ToPagedList(1, 10) };
                return View(emptyViewModel);
            }
            var managedEmployeeIds = managedEmployees.Select(e => e.EmployeeID).ToList();
            var currentMonth = DateTime.Now.Month;
            var currentYear = DateTime.Now.Year;
            var approvedOvertimesData = await _context.OvertimeRequests
                .Where(o => managedEmployeeIds.Contains(o.EmployeeID) &&
                              o.OvertimeDate.Month == currentMonth &&
                              o.OvertimeDate.Year == currentYear &&
                              o.Status == RequestStatus.Approved)
                .ToListAsync(); 
            var teamMemberViewModels = managedEmployees.Select(e => new TeamMemberViewModel
            {
                EmployeeID = e.EmployeeID,
                FullName = e.FullName,
                Position = e.Position,
                TotalOvertimeThisMonth = approvedOvertimesData
                                            .Where(o => o.EmployeeID == e.EmployeeID)
                                            .Sum(o => o.CalculatedOvertimeHours)
            })
            .OrderByDescending(t => t.TotalOvertimeThisMonth)
            .ThenBy(t => t.FullName)
            .ToList();
            var pageNumber = page ?? 1;
            var pageSize = 10;
            var pagedManagedEmployees = teamMemberViewModels.ToPagedList(pageNumber, pageSize);
            var allMyApprovedRequestsForYear = await _context.OvertimeRequests
               .Where(o => o.EmployeeID == currentSupervisor.EmployeeID && o.Status == RequestStatus.Approved && o.OvertimeDate.Year == currentYear)
               .ToListAsync();
            ViewBag.TotalApprovedOvertimeHours = allMyApprovedRequestsForYear
                .Where(o => o.OvertimeDate.Month == currentMonth)
                .Sum(o => o.CalculatedOvertimeHours);
            var monthlySummaryData = allMyApprovedRequestsForYear.GroupBy(o => o.OvertimeDate.Month)
                .Select(g => new { Month = g.Key, TotalHours = g.Sum(o => o.CalculatedOvertimeHours) })
                .OrderBy(r => r.Month).ToList();
            ViewBag.MonthlyOvertimeSummary = monthlySummaryData.Select(item => new {
                MonthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(item.Month),
                TotalHours = item.TotalHours
            }).ToList();
            var viewModel = new SupervisorDashboardViewModel
            {
                CurrentSupervisor = currentSupervisor,
                ManagedEmployees = pagedManagedEmployees,
                SubmittedOvertimeRequests = await _context.OvertimeRequests.Where(o => o.RequestorID == initiatorId).Include(o => o.Employee).OrderByDescending(o => o.RequestDate).Take(5).ToListAsync(),
                SubmittedShiftChangeRequests = await _context.ShiftChangeRequests.Where(s => s.RequestorID == initiatorId).Include(s => s.Employee).OrderByDescending(s => s.RequestDate).Take(5).ToListAsync(),
                MyOvertimeHistory = allMyApprovedRequestsForYear,
                MyShiftChangeHistory = await _context.ShiftChangeRequests.Where(s => s.EmployeeID == currentSupervisor.EmployeeID).OrderByDescending(s => s.RequestDate).Take(10).ToListAsync(),
            };
            return View(viewModel);
        }
        [HttpGet]
        public async Task<IActionResult> MyRequests()
        {
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(supervisorId)) return Unauthorized();
            var overtimeRequests = await _context.OvertimeRequests
                .Where(o => o.EmployeeID == supervisorId)
                .Include(o => o.Employee)
                .OrderByDescending(o => o.RequestDate)
                .ToListAsync();
            var shiftChangeRequests = await _context.ShiftChangeRequests
                .Where(s => s.EmployeeID == supervisorId)
                .Include(s => s.Employee)
                .OrderByDescending(s => s.RequestDate)
                .ToListAsync();
            var annualLeaveRequests = await _context.AnnualLeaveRequests
                .Where(a => a.EmployeeID == supervisorId)
                .Include(a => a.Employee)
                .Include(a => a.CurrentApprover)
                .OrderByDescending(a => a.RequestDate)
                .ToListAsync();
            var managerEmployees = await _context.Employees
                .Where(e => AppRoles.ManagerGroup.Contains(e.Role) && e.IsActive)
                .ToListAsync();
            var managers = managerEmployees
                .GroupBy(e => e.Role)
                .ToDictionary(
                    g => g.Key,
                    g => string.Join(", ", g.Select(e => e.FullName))
                );
            var viewModel = new MyRequestsViewModel
            {
                OvertimeRequests = overtimeRequests.Select(r => new MyRequestItemViewModel
                {
                    RequestID = r.RequestID,
                    RequestType = "Overtime",
                    RequestDate = r.RequestDate,
                    EffectiveDate = r.OvertimeDate,
                    Details = $"{r.Employee.FullName} | {r.StartTime:hh\\:mm} - {r.EndTime:hh\\:mm}",
                    Reason = r.Reason,
                    Status = r.Status,
                    PendingWith = r.Status == RequestStatus.Pending && r.CurrentApprovalLevel != null && managers.ContainsKey(r.CurrentApprovalLevel)
                        ? managers[r.CurrentApprovalLevel]
                        : r.CurrentApprovalLevel,
                    CanBeCancelled = r.Status == RequestStatus.Pending,
                    CanBeEdited = r.Status == RequestStatus.Pending || r.Status == RequestStatus.Rejected
                }),
                ShiftChangeRequests = shiftChangeRequests.Select(s => new MyRequestItemViewModel
                {
                    RequestID = s.RequestID,
                    RequestType = "ShiftChange",
                    RequestDate = s.RequestDate,
                    EffectiveDate = s.EffectiveDate,
                    Details = $"{s.Employee.FullName} | From Shf-{s.ShiftBefore} to Shf-{s.RequestedShift}",
                    Reason = s.Reason,
                    Status = s.Status,
                    PendingWith = s.Status == RequestStatus.Pending && s.CurrentApprovalLevel != null && managers.ContainsKey(s.CurrentApprovalLevel)
                        ? managers[s.CurrentApprovalLevel]
                        : s.CurrentApprovalLevel,
                    CanBeCancelled = s.Status == RequestStatus.Pending,
                    CanBeEdited = s.Status == RequestStatus.Pending || s.Status == RequestStatus.Rejected
                }),
                AnnualLeaveRequests = annualLeaveRequests.Select(a => new MyRequestItemViewModel
                {
                    RequestID = a.RequestID,
                    RequestType = "AnnualLeave",
                    RequestDate = a.RequestDate,
                    EffectiveDate = a.StartDate,
                    Details = $"{a.StartDate:dd MMM} - {a.EndDate:dd MMM yyyy}",
                    TotalDays = a.TotalDays,
                    Reason = a.Reason,
                    Status = a.Status,
                    PendingWith = a.Status == RequestStatus.Pending ? a.CurrentApprover?.FullName ?? "N/A" : string.Empty,
                    CanBeCancelled = a.Status == RequestStatus.Pending,
                    CanBeEdited = a.Status == RequestStatus.Pending || a.Status == RequestStatus.Rejected
                })
            };
            return View(viewModel);
        }
        [HttpGet]
        public async Task<IActionResult> TeamRequests(DateTime? filterDate)
        {
            var initiatorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(initiatorId)) return Unauthorized();
            IQueryable<OvertimeRequest> overtimeQuery = _context.OvertimeRequests
                .AsNoTracking()
                .Include(r => r.Employee) 
                .Where(r => r.RequestorID == initiatorId && r.EmployeeID != initiatorId);

            IQueryable<ShiftChangeRequest> shiftChangeQuery = _context.ShiftChangeRequests
                .AsNoTracking()
                .Include(r => r.Employee)
                .Where(r => r.RequestorID == initiatorId && r.EmployeeID != initiatorId);

            IQueryable<AnnualLeaveRequest> annualLeaveQuery = _context.AnnualLeaveRequests
                .AsNoTracking()
                .Include(r => r.Employee)
                .Include(r => r.CurrentApprover)
                .Where(r => r.RequestorID == initiatorId && r.EmployeeID != initiatorId);

            if (filterDate.HasValue)
            {
                var targetDate = filterDate.Value.Date;
                overtimeQuery = overtimeQuery.Where(r => r.OvertimeDate.Date == targetDate);
                shiftChangeQuery = shiftChangeQuery.Where(r => r.EffectiveDate.Date == targetDate);
                annualLeaveQuery = annualLeaveQuery.Where(r => r.StartDate.Date <= targetDate && r.EndDate.Date >= targetDate);
            }

            var overtimeRequests = await overtimeQuery.ToListAsync();
            var shiftChangeRequests = await shiftChangeQuery.ToListAsync();
            var annualLeaveRequests = await annualLeaveQuery.ToListAsync();
            var managers = await _context.Employees
                .AsNoTracking()
                .Where(e => AppRoles.ManagerGroup.Contains(e.Role) && e.IsActive)
                .GroupBy(e => e.Role)
                .ToDictionaryAsync(
                    g => g.Key,
                    g => string.Join(", ", g.Select(e => e.FullName))
                );
            foreach (var req in overtimeRequests.Where(r => r.Status == RequestStatus.Pending))
            {
                if (req.CurrentApprovalLevel != null)
                    req.CurrentApprovalLevel = managers.GetValueOrDefault(req.CurrentApprovalLevel, req.CurrentApprovalLevel);
            }

            foreach (var req in shiftChangeRequests.Where(r => r.Status == RequestStatus.Pending))
            {
                if (req.CurrentApprovalLevel != null)
                    req.CurrentApprovalLevel = managers.GetValueOrDefault(req.CurrentApprovalLevel, req.CurrentApprovalLevel);
            }

            var viewModel = new TeamRequestsViewModel
            {
                GroupedOvertimeRequests = overtimeRequests.ToLookup(r => r.OvertimeDate.Date),
                ShiftChangeRequests = shiftChangeRequests,
                AnnualLeaveRequests = annualLeaveRequests,
                FilterDate = filterDate
            };

            return View(viewModel);
        }
        #endregion
        #region Overtime Requests
        [HttpGet]
        public async Task<IActionResult> RequestOvertimeForSelf()
        {
            var userRole = User.FindFirstValue(ClaimTypes.Role);
            if (!AppRoles.SelfServiceUsers.Contains(userRole))
            {
                TempData["ErrorMessage"] = "Role Anda tidak terdaftar untuk pengajuan mandiri.";
                return RedirectToAction("Dashboard");
            }
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var supervisor = await _context.Employees.FindAsync(supervisorId);
            if (supervisor == null) return NotFound();

            if (AppRoles.ProductionDepartments.Contains(supervisor.Department) &&
               (supervisor.Role == "Operator" || supervisor.Role == "Leader"))
            {
                TempData["ErrorMessage"] = "Operator/Leader Production harus diajukan oleh atasan.";
                return RedirectToAction("Dashboard");
            }

            var viewModel = new OvertimeRequestViewModel
            {
                EmployeeID = supervisor.EmployeeID,
                EmployeeInfo = $"{supervisor.FullName} ({supervisor.EmployeeID})",
                IsSupervisorRequest = true
            };

            ViewData["ReturnUrl"] = Url.Action("Dashboard", "Supervisor");
            PopulateOvertimeDropdowns(viewModel);
            return View("RequestOvertime", viewModel);
        }
        [HttpGet]
        public async Task<IActionResult> RequestOvertime(string employeeId)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (!await IsValidRequestTarget(employee))
            {
                TempData["ErrorMessage"] = "You are not authorized to create a request for this employee.";
                return RedirectToAction(nameof(Dashboard));
            }
            var viewModel = new OvertimeRequestViewModel
            {
                EmployeeID = employee!.EmployeeID,
                EmployeeInfo = $"{employee.FullName} ({employee.EmployeeID})",
                IsSupervisorRequest = true
            };
            ViewData["ReturnUrl"] = Url.Action("Dashboard", "Supervisor");
            PopulateOvertimeDropdowns(viewModel);
            return View("RequestOvertime", viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestOvertime(OvertimeRequestViewModel model)
        {
            var requestedEmployee = await _context.Employees.FindAsync(model.EmployeeID);
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var initiatorRole = User.FindFirstValue(ClaimTypes.Role);

            if (requestedEmployee == null)
            {
                ModelState.AddModelError("EmployeeID", "Employee not found.");
            }
            else if (requestedEmployee.EmployeeID != supervisorId && !await IsValidRequestTarget(requestedEmployee))
            {
                ModelState.AddModelError("EmployeeID", "Invalid employee selected for this request.");
            }

            if (ModelState.IsValid)
            {
                var initiatorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                RequestStatus status;
                string level;
                if (initiatorRole == AppRoles.ManagerFacility)
                {
                    status = RequestStatus.Pending;
                    level = AppRoles.OperationalManager;
                }
                else
                {
                    var step = GetNextApprovalStep(requestedEmployee.Department, requestedEmployee.Role, "Overtime");
                    status = step.Status;
                    level = step.ApprovalLevel;
                }

                var request = new OvertimeRequest
                {
                    EmployeeID = model.EmployeeID,
                    RequestorID = initiatorId!,
                    RequestDate = DateTime.Now,
                    LastNotifiedUtc = DateTime.UtcNow,
                    Status = status,
                    CurrentApprovalLevel = level,
                    Shift = model.Shift,
                    OvertimeDate = model.StartDate,
                    EndDate = model.EndDate,
                    StartTime = model.StartTime,
                    EndTime = model.EndTime,
                    Reason = model.Reason,
                    OTClassification = model.OTClassification,
                    ProjectNumber = model.ProjectNumber,
                    ProjectName = model.ProjectName,
                    LotSize = model.LotSize,
                    SONumber = model.SONumber,
                    TargetUPH = model.TargetUPH
                };

                _context.Add(request);
                await _context.SaveChangesAsync();
                Employee? finalApprover = await _approvalService.GetFinalApproverAsync(level, level == AppRoles.OperationalManager ? null : requestedEmployee.Department);

                if (finalApprover != null)
                {
                    await SendApprovalNotificationAsync(finalApprover.Role, requestedEmployee, "Overtime", isRevised: false, selectedApproverId: finalApprover.EmployeeID);
                }
                else
                {
                    _logger.LogWarning("Request {RequestId} saved, but no available approver found to send notification for role {Role}", request.RequestID, level);
                }

                TempData["SuccessMessage"] = $"Overtime request for {requestedEmployee!.FullName} submitted successfully!";
                return RedirectToAction(nameof(Dashboard));
            }

            ViewData["ReturnUrl"] = Url.Action("Dashboard", "Supervisor");
            model.EmployeeInfo = $"{requestedEmployee?.FullName} ({requestedEmployee?.EmployeeID})";
            PopulateOvertimeDropdowns(model);
            return View("RequestOvertime", model);
        }
        #endregion
        #region Shift Change Requests
        [HttpGet]
        public async Task<IActionResult> RequestShiftChangeForSelf()
        {
            var userRole = User.FindFirstValue(ClaimTypes.Role);
            bool isAllowedByRole = AppRoles.SelfServiceUsers.Contains(userRole);

            if (!isAllowedByRole)
            {
                TempData["ErrorMessage"] = "Role Anda tidak diizinkan untuk mengajukan perubahan shift secara mandiri.";
                return RedirectToAction("Dashboard");
            }

            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var supervisor = await _context.Employees.FindAsync(supervisorId);
            if (supervisor == null) return NotFound();
            bool isProductionDept = AppRoles.ProductionDepartments.Contains(supervisor.Department);
            bool isRestrictedRole = supervisor.Role == "Operator" || supervisor.Role == "Leader";

            if (isProductionDept && isRestrictedRole)
            {
                TempData["ErrorMessage"] = "Operator dan Leader di departemen Production tidak dapat mengajukan secara mandiri.";
                return RedirectToAction("Dashboard");
            }

            var viewModel = new ShiftChangeRequestViewModel
            {
                EmployeeID = supervisor.EmployeeID,
                EmployeeInfo = $"{supervisor.FullName} ({supervisor.EmployeeID})",
                ShiftBefore = supervisor.Shift ?? "N/A",
                StartTimeBefore = new TimeSpan(8, 0, 0),
                EndTimeBefore = new TimeSpan(17, 0, 0),
                IsSupervisorRequest = true
            };

            ViewData["ReturnUrl"] = Url.Action("Dashboard", "Supervisor");
            PopulateShiftChangeDropdowns(viewModel);
            return View("RequestChangeShift", viewModel);
        }
        [HttpGet]
        public async Task<IActionResult> RequestShiftChangeForEmployee(string employeeId)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (!await IsValidRequestTarget(employee))
            {
                TempData["ErrorMessage"] = "You are not authorized to create a request for this employee.";
                return RedirectToAction(nameof(Dashboard));
            }
            var viewModel = new ShiftChangeRequestViewModel
            {
                EmployeeID = employee!.EmployeeID,
                EmployeeInfo = $"{employee.FullName} ({employee.EmployeeID})",
                ShiftBefore = employee.Shift ?? "N/A",
                StartTimeBefore = new TimeSpan(8, 0, 0),
                EndTimeBefore = new TimeSpan(17, 0, 0),
                IsSupervisorRequest = true
            };
            ViewData["ReturnUrl"] = Url.Action("Dashboard", "Supervisor");
            PopulateShiftChangeDropdowns(viewModel);
            return View("RequestChangeShift", viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestShiftChangeForEmployee(ShiftChangeRequestViewModel model)
        {
            var requestedEmployee = await _context.Employees.FindAsync(model.EmployeeID);
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var initiatorRole = User.FindFirstValue(ClaimTypes.Role);

            if (requestedEmployee == null)
            {
                ModelState.AddModelError("EmployeeID", "Employee not found.");
            }
            else if (requestedEmployee.EmployeeID != supervisorId && !await IsValidRequestTarget(requestedEmployee))
            {
                ModelState.AddModelError("EmployeeID", "Invalid employee selected for this request.");
            }

            if (ModelState.IsValid)
            {
                var initiatorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                RequestStatus status;
                string level;
                if (initiatorRole == AppRoles.ManagerFacility)
                {
                    status = RequestStatus.Pending;
                    level = AppRoles.OperationalManager;
                }
                else
                {
                    var step = GetNextApprovalStep(requestedEmployee.Department, requestedEmployee.Role, "ShiftChange");
                    status = step.Status;
                    level = step.ApprovalLevel;
                }

                var request = new ShiftChangeRequest
                {
                    EmployeeID = model.EmployeeID,
                    RequestorID = initiatorId!,
                    RequestDate = DateTime.Now,
                    LastNotifiedUtc = DateTime.UtcNow,
                    Status = status,
                    CurrentApprovalLevel = level,
                    ShiftBefore = model.ShiftBefore,
                    StartTimeBefore = model.StartTimeBefore,
                    EndTimeBefore = model.EndTimeBefore,
                    RequestedShift = model.RequestedShift,
                    StartTimeAfter = model.StartTimeAfter,
                    EndTimeAfter = model.EndTimeAfter,
                    EffectiveDate = model.EffectiveDate,
                    Reason = model.Reason
                };

                _context.Add(request);
                await _context.SaveChangesAsync();
                Employee? finalApprover = await _approvalService.GetFinalApproverAsync(level, level == AppRoles.OperationalManager ? null : requestedEmployee.Department);

                if (finalApprover != null)
                {
                    await SendApprovalNotificationAsync(finalApprover.Role, requestedEmployee, "Shift Change", isRevised: false, selectedApproverId: finalApprover.EmployeeID);
                }
                else
                {
                    _logger.LogWarning("Request {RequestId} saved, but no available approver found to send notification for role {Role}", request.RequestID, level);
                }

                TempData["SuccessMessage"] = $"Shift change request for {requestedEmployee!.FullName} submitted successfully!";
                return RedirectToAction(nameof(Dashboard));
            }

            ViewData["ReturnUrl"] = Url.Action("Dashboard", "Supervisor");
            model.EmployeeInfo = $"{requestedEmployee?.FullName} ({requestedEmployee?.EmployeeID})";
            PopulateShiftChangeDropdowns(model);
            return View("RequestChangeShift", model);
        }
        #endregion
        #region Annual Leave Requests
        [HttpGet]
        public async Task<IActionResult> RequestAnnualLeaveForSelf()
        {
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var supervisor = await _context.Employees.FindAsync(supervisorId);
            if (supervisor == null) return NotFound();
            var viewModel = new AnnualLeaveRequestViewModel
            {
                EmployeeID = supervisor.EmployeeID,
                FullName = supervisor.FullName,
                Position = supervisor.Position,
                Department = supervisor.Department,
                JoinDate = supervisor.JoinDate,
                IsForSelf = true 
            };
            ViewData["ReturnUrl"] = Url.Action("Dashboard", "Supervisor");
            return View("RequestAnnualLeave", viewModel);
        }
        [HttpGet]
        public async Task<IActionResult> RequestAnnualLeaveForEmployee(string employeeId)
        {
            var employee = await _context.Employees.FindAsync(employeeId);
            if (!await IsValidRequestTarget(employee))
            {
                TempData["ErrorMessage"] = "You are not authorized to create a request for this employee.";
                return RedirectToAction(nameof(Dashboard));
            }
            var viewModel = new AnnualLeaveRequestViewModel
            {
                EmployeeID = employee!.EmployeeID,
                FullName = employee.FullName,
                Position = employee.Position,
                Department = employee.Department,
                JoinDate = employee.JoinDate,
                IsForSelf = false 
            };
            ViewData["ReturnUrl"] = Url.Action("Dashboard", "Supervisor");
            return View("RequestAnnualLeave", viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestAnnualLeave(AnnualLeaveRequestViewModel model)
        {
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = await _context.Employees.FindAsync(model.EmployeeID);
            if (employee == null)
            {
                ModelState.AddModelError("EmployeeID", "Employee not found.");
            }
            if (ModelState.IsValid)
            {
                var managerId = await GetDepartmentManagerIdAsync(employee.Department);
                if (managerId == null)
                {
                    TempData["ErrorMessage"] = $"Manager for department '{employee.Department}' not found. Cannot submit request.";
                    return RedirectToAction(nameof(Dashboard));
                }
                var request = new AnnualLeaveRequest
                {
                    EmployeeID = employee.EmployeeID,
                    RequestDate = DateTime.Now,
                    StartDate = model.StartDate,
                    EndDate = model.EndDate,
                    TotalDays = model.TotalDays,
                    LeaveType = model.LeaveType,
                    LeaveSession = model.LeaveSession,
                    Reason = model.LeaveType == LeaveType.Other ? model.OtherReason : model.LeaveType.ToString(),
                    Status = RequestStatus.Pending,
                    CurrentApproverId = managerId
                };
                if (model.IsForSelf)
                {
                    request.RequestorID = supervisorId;
                    request.Approval1ById = null;
                    request.Approval1Date = null;
                }
                else
                {
                    request.RequestorID = employee.EmployeeID;
                    request.Approval1ById = supervisorId;
                    request.Approval1Date = DateTime.Now;
                }
                _context.AnnualLeaveRequests.Add(request);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Annual leave request for {employee.FullName} has been submitted successfully.";
                return RedirectToAction(nameof(Dashboard));
            }
            ViewData["ReturnUrl"] = Url.Action("Dashboard", "Supervisor");
            return View("RequestAnnualLeave", model);
        }
        #endregion
        #region Team Management
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddTeamMember(AddTeamMemberViewModel model)
        {
            if (!IsAllowedToManageTeam())
            {
                return Forbid(); 
            }
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var supervisorDepartment = User.FindFirstValue("Department");
            if (ModelState.IsValid)
            {
                var existingEmployee = await _context.Employees.FindAsync(model.EmployeeID);
                if (existingEmployee != null)
                {
                    TempData["ErrorMessage"] = $"Employee with ID {model.EmployeeID} already exists.";
                    return RedirectToAction(nameof(Dashboard));
                }
                var newMember = new Employee
                {
                    EmployeeID = model.EmployeeID,
                    FullName = model.FullName,
                    Position = model.Position,
                    Role = model.Role,
                    Department = supervisorDepartment,
                    Username = model.EmployeeID,
                    Email = $"{model.EmployeeID}@placeholder.local",
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(Guid.NewGuid().ToString()),
                    IsActive = true,
                    ReportsToEmployeeID = supervisorId
                };
                _context.Employees.Add(newMember);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Team member '{model.FullName}' has been added successfully.";
                return RedirectToAction(nameof(Dashboard));
            }
            TempData["ErrorMessage"] = "Failed to add team member. Please ensure all fields are filled correctly.";
            return RedirectToAction(nameof(Dashboard));
        }
        [HttpGet]
        public async Task<IActionResult> EditTeamMember(string id)
        {
            if (!IsAllowedToManageTeam())
            {
                return Forbid();
            }
            if (string.IsNullOrEmpty(id))
            {
                return BadRequest();
            }
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null || employee.ReportsToEmployeeID != supervisorId)
            {
                TempData["ErrorMessage"] = "Team member not found or you are not authorized to edit this member.";
                return RedirectToAction(nameof(Dashboard));
            }
            var viewModel = new EditTeamMemberViewModel
            {
                EmployeeID = employee.EmployeeID,
                FullName = employee.FullName,
                Position = employee.Position,
                Role = employee.Role
            };
            await PopulateAddMemberDropdown();
            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditTeamMember(string id, EditTeamMemberViewModel model)
        {
            if (!IsAllowedToManageTeam())
            {
                return Forbid();
            }
            if (id != model.EmployeeID)
            {
                return BadRequest();
            }
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employeeToUpdate = await _context.Employees.FindAsync(id);
            if (employeeToUpdate == null || employeeToUpdate.ReportsToEmployeeID != supervisorId)
            {
                TempData["ErrorMessage"] = "Team member not found or you are not authorized to edit this member.";
                return RedirectToAction(nameof(Dashboard));
            }
            if (ModelState.IsValid)
            {
                try
                {
                    employeeToUpdate.FullName = model.FullName;
                    employeeToUpdate.Position = model.Position;
                    employeeToUpdate.Role = model.Role;
                    _context.Update(employeeToUpdate);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = $"Team member '{model.FullName}' has been updated successfully.";
                    return RedirectToAction(nameof(Dashboard));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Employees.Any(e => e.EmployeeID == model.EmployeeID))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            await PopulateAddMemberDropdown();
            return View(model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveTeamMember(string id)
        {
            if (!IsAllowedToManageTeam())
            {
                return Forbid();
            }
            if (string.IsNullOrEmpty(id))
            {
                return BadRequest();
            }
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var employee = await _context.Employees.FindAsync(id);
            if (employee == null || employee.ReportsToEmployeeID != supervisorId)
            {
                TempData["ErrorMessage"] = "Team member not found or you are not authorized to remove this member.";
                return RedirectToAction(nameof(Dashboard));
            }
            employee.ReportsToEmployeeID = null;
            _context.Update(employee);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = $"Team member '{employee.FullName}' has been removed from your team.";
            return RedirectToAction(nameof(Dashboard));
        }
        #endregion
        #region Mass Requests
        [HttpGet]
        public IActionResult InitMassOvertime()
        {
            return View(); 
        }
        [HttpGet]
        public async Task<IActionResult> RequestMassOvertime(int count = 1)
        {
            if (count < 1 || count > 50)
            {
                TempData["ErrorMessage"] = "Number of members must be between 1 and 50.";
                return RedirectToAction("Dashboard");
            }
            var viewModel = new MassOvertimeViewModel();
            for (int i = 0; i < count; i++)
            {
                viewModel.OvertimeRequests.Add(new OvertimeRequestViewModel { StartDate = DateTime.Today, EndDate = DateTime.Today });
            }
            await PopulateManagedEmployeesDropdown();
            PopulateOvertimeDropdowns();
            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestMassOvertime(MassOvertimeViewModel model)
        {
            var initiatorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var initiatorDepartment = User.FindFirstValue("Department");
            model.OvertimeRequests.RemoveAll(r => string.IsNullOrEmpty(r.EmployeeID));
            if (!ModelState.IsValid || !model.OvertimeRequests.Any())
            {
                TempData["ErrorMessage"] = "Submission failed. Please check the form for errors and ensure at least one request is entered.";
                await PopulateManagedEmployeesDropdown();
                PopulateOvertimeDropdowns();
                return View(model);
            }
            var (status, level) = GetNextApprovalStep(initiatorDepartment, User.FindFirstValue(ClaimTypes.Role), "Overtime");
            var requestsToSave = new List<OvertimeRequest>();
            foreach (var requestModel in model.OvertimeRequests)
            {
                var employee = await _context.Employees.FindAsync(requestModel.EmployeeID);
                if (employee == null || !await IsValidRequestTarget(employee)) continue;
                requestsToSave.Add(new OvertimeRequest
                {
                    EmployeeID = requestModel.EmployeeID,
                    RequestorID = initiatorId!,
                    RequestDate = DateTime.Now,
                    LastNotifiedUtc = DateTime.UtcNow,
                    Status = status,
                    CurrentApprovalLevel = level,
                    Shift = requestModel.Shift,
                    OvertimeDate = requestModel.StartDate,
                    EndDate = requestModel.EndDate,
                    StartTime = requestModel.StartTime,
                    EndTime = requestModel.EndTime,
                    Reason = requestModel.Reason,
                    OTClassification = requestModel.OTClassification,
                    ProjectNumber = requestModel.ProjectNumber,
                    ProjectName = requestModel.ProjectName,
                    LotSize = requestModel.LotSize,
                    SONumber = requestModel.SONumber,
                    TargetUPH = requestModel.TargetUPH
                });
            }
            if (requestsToSave.Any())
            {
                _context.OvertimeRequests.AddRange(requestsToSave);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{requestsToSave.Count} overtime request(s) submitted successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = "No valid requests were submitted.";
            }
            return RedirectToAction(nameof(Dashboard));
        }
        [HttpGet]
        public IActionResult InitMassShiftChange() => View();
        [HttpGet]
        public async Task<IActionResult> RequestMassShiftChange(int count = 1)
        {
            if (count is < 1 or > 50)
            {
                TempData["ErrorMessage"] = "Number of members must be between 1 and 50.";
                return RedirectToAction("Dashboard");
            }
            var viewModel = new MassShiftChangeViewModel();
            for (int i = 0; i < count; i++)
            {
                viewModel.ShiftChangeRequests.Add(new ShiftChangeRequestViewModel { EffectiveDate = DateTime.Today });
            }
            await PopulateManagedEmployeesDropdown(true); 
            PopulateShiftChangeDropdowns();
            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestMassShiftChange(MassShiftChangeViewModel model)
        {
            var initiatorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var initiatorDepartment = User.FindFirstValue("Department");
            model.ShiftChangeRequests.RemoveAll(r => string.IsNullOrEmpty(r.EmployeeID));
            if (!ModelState.IsValid || !model.ShiftChangeRequests.Any())
            {
                TempData["ErrorMessage"] = "Submission failed. Please check the form for errors.";
                await PopulateManagedEmployeesDropdown(true);
                PopulateShiftChangeDropdowns();
                return View(model);
            }
            var (status, level) = GetNextApprovalStep(initiatorDepartment, User.FindFirstValue(ClaimTypes.Role), "ShiftChange");
            var requestsToSave = new List<ShiftChangeRequest>();
            foreach (var requestModel in model.ShiftChangeRequests)
            {
                var employee = await _context.Employees.FindAsync(requestModel.EmployeeID);
                if (employee == null || !await IsValidRequestTarget(employee)) continue;
                requestsToSave.Add(new ShiftChangeRequest
                {
                    EmployeeID = requestModel.EmployeeID,
                    RequestorID = initiatorId!,
                    RequestDate = DateTime.Now,
                    LastNotifiedUtc = DateTime.UtcNow,
                    Status = status,
                    CurrentApprovalLevel = level,
                    ShiftBefore = requestModel.ShiftBefore,
                    StartTimeBefore = requestModel.StartTimeBefore,
                    EndTimeBefore = requestModel.EndTimeBefore,
                    RequestedShift = requestModel.RequestedShift,
                    StartTimeAfter = requestModel.StartTimeAfter,
                    EndTimeAfter = requestModel.EndTimeAfter,
                    EffectiveDate = requestModel.EffectiveDate,
                    Reason = requestModel.Reason
                });
            }
            if (requestsToSave.Any())
            {
                _context.ShiftChangeRequests.AddRange(requestsToSave);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{requestsToSave.Count} shift change request(s) submitted successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = "No valid requests were submitted.";
            }
            return RedirectToAction(nameof(Dashboard));
        }
        [HttpGet]
        public IActionResult InitMassAnnualLeave() => View();
        [HttpGet]
        public async Task<IActionResult> RequestMassAnnualLeave(int count = 1)
        {
            if (count is < 1 or > 50)
            {
                TempData["ErrorMessage"] = "Number of members must be between 1 and 50.";
                return RedirectToAction("Dashboard");
            }
            var viewModel = new MassAnnualLeaveViewModel();
            for (int i = 0; i < count; i++)
            {
                viewModel.AnnualLeaveRequests.Add(new AnnualLeaveRequestViewModel { StartDate = DateTime.Today, EndDate = DateTime.Today, TotalDays = 1 });
            }
            await PopulateManagedEmployeesDropdown();
            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestMassAnnualLeave(MassAnnualLeaveViewModel model)
        {
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            model.AnnualLeaveRequests.RemoveAll(r => string.IsNullOrEmpty(r.EmployeeID));
            if (!ModelState.IsValid || !model.AnnualLeaveRequests.Any())
            {
                TempData["ErrorMessage"] = "Submission failed. Please check the form for errors.";
                await PopulateManagedEmployeesDropdown();
                return View(model);
            }
            var managerId = await GetDepartmentManagerIdAsync(User.FindFirstValue("Department"));
            if (managerId == null)
            {
                TempData["ErrorMessage"] = "Department Manager not found. Cannot submit requests.";
                return RedirectToAction(nameof(Dashboard));
            }
            var requestsToSave = new List<AnnualLeaveRequest>();
            foreach (var requestModel in model.AnnualLeaveRequests)
            {
                var employee = await _context.Employees.FindAsync(requestModel.EmployeeID);
                if (employee == null || !await IsValidRequestTarget(employee)) continue;
                requestsToSave.Add(new AnnualLeaveRequest
                {
                    EmployeeID = requestModel.EmployeeID,
                    RequestorID = supervisorId!, 
                    RequestDate = DateTime.Now,
                    StartDate = requestModel.StartDate,
                    EndDate = requestModel.EndDate,
                    TotalDays = requestModel.TotalDays,
                    LeaveType = requestModel.LeaveType,
                    LeaveSession = requestModel.LeaveSession,
                    Reason = requestModel.LeaveType == LeaveType.Other ? requestModel.OtherReason : requestModel.LeaveType.ToString(),
                    Status = RequestStatus.Pending,
                    CurrentApproverId = managerId,
                    Approval1ById = supervisorId, 
                    Approval1Date = DateTime.Now
                });
            }
            if (requestsToSave.Any())
            {
                _context.AnnualLeaveRequests.AddRange(requestsToSave);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{requestsToSave.Count} annual leave request(s) submitted successfully!";
            }
            else
            {
                TempData["ErrorMessage"] = "No valid requests were submitted.";
            }
            return RedirectToAction(nameof(Dashboard));
        }
        #endregion
        #region Edit & Cancel Requests
        [HttpGet]
        public async Task<IActionResult> EditOvertimeRequest(int id)
        {
            var request = await _context.OvertimeRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == id);
            if (request == null) return NotFound();
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (request.RequestorID != currentUserId) return Forbid();
            if (request.Status == RequestStatus.Canceled)
            {
                TempData["ErrorMessage"] = "Cancelled requests cannot be edited.";
                return RedirectToAction(request.EmployeeID == currentUserId ? "MyRequests" : "TeamRequests");
            }
            var model = new OvertimeRequestViewModel
            {
                RequestID = request.RequestID,
                EmployeeID = request.EmployeeID,
                EmployeeInfo = $"{request.Employee.FullName} ({request.Employee.EmployeeID})",
                Shift = request.Shift,
                StartDate = request.OvertimeDate,
                EndDate = request.EndDate ?? request.OvertimeDate,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Reason = request.Reason,
                OTClassification = request.OTClassification,
                ProjectNumber = request.ProjectNumber,
                ProjectName = request.ProjectName,
                LotSize = request.LotSize,
                SONumber = request.SONumber,
                TargetUPH = request.TargetUPH
            };
            PopulateOvertimeDropdowns(model);
            ViewData["ReturnUrl"] = request.EmployeeID == currentUserId ? Url.Action("MyRequests") : Url.Action("TeamRequests");
            return View("RequestOvertime", model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditOvertimeRequest(int id, OvertimeRequestViewModel model)
        {
            if (id != model.RequestID) return BadRequest();
            var requestToUpdate = await _context.OvertimeRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == id);
            if (requestToUpdate == null) return NotFound();
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (requestToUpdate.RequestorID != currentUserId) return Forbid();
            if (requestToUpdate.Status == RequestStatus.Canceled)
            {
                TempData["ErrorMessage"] = "Cannot update a cancelled request.";
                return RedirectToAction(requestToUpdate.EmployeeID == currentUserId ? "MyRequests" : "TeamRequests");
            }
            if (ModelState.IsValid)
            {
                requestToUpdate.Shift = model.Shift;
                requestToUpdate.OvertimeDate = model.StartDate;
                requestToUpdate.EndDate = model.EndDate;
                requestToUpdate.StartTime = model.StartTime;
                requestToUpdate.EndTime = model.EndTime;
                requestToUpdate.Reason = model.Reason;
                requestToUpdate.OTClassification = model.OTClassification;
                requestToUpdate.ProjectNumber = model.ProjectNumber;
                requestToUpdate.ProjectName = model.ProjectName;
                requestToUpdate.LotSize = model.LotSize;
                requestToUpdate.SONumber = model.SONumber;
                requestToUpdate.TargetUPH = model.TargetUPH;
                if (requestToUpdate.Status == RequestStatus.Approved || requestToUpdate.Status == RequestStatus.Rejected)
                {
                    var (newStatus, newLevel) = GetNextApprovalStep(requestToUpdate.Employee.Department, requestToUpdate.Employee.Role, "Overtime");
                    requestToUpdate.Status = newStatus;
                    requestToUpdate.CurrentApprovalLevel = newLevel;
                    requestToUpdate.DeptMgrApprovedByID = null;
                    requestToUpdate.DeptMgrApprovalDate = null;
                    requestToUpdate.OMApprovedByID = null;
                    requestToUpdate.OMApprovalDate = null;
                }
                requestToUpdate.IsRevised = true;
                _context.Update(requestToUpdate);
                await _context.SaveChangesAsync();
                Employee? finalApprover = await _approvalService.GetFinalApproverAsync(requestToUpdate.CurrentApprovalLevel, requestToUpdate.Employee.Department);
                if (finalApprover != null)
                {
                    await SendApprovalNotificationAsync(finalApprover.Role, requestToUpdate.Employee, "Overtime", isRevised: true, selectedApproverId: finalApprover.EmployeeID);
                }
                TempData["SuccessMessage"] = "Request has been updated and resubmitted for re-approval.";
                string returnAction = requestToUpdate.EmployeeID == currentUserId ? "MyRequests" : "TeamRequests";
                return RedirectToAction(returnAction);
            }
            PopulateOvertimeDropdowns(model);
            var employee = await _context.Employees.FindAsync(model.EmployeeID);
            model.EmployeeInfo = $"{employee?.FullName} ({employee?.EmployeeID})";
            ViewData["ReturnUrl"] = Url.Action("MyRequests", "Supervisor");
            return View("RequestOvertime", model);
        }
        [HttpGet]
        public async Task<IActionResult> EditShiftChangeRequest(int id)
        {
            var request = await _context.ShiftChangeRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == id);
            if (request == null) return NotFound();
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (request.RequestorID != currentUserId) return Forbid();
            if (request.Status == RequestStatus.Canceled)
            {
                TempData["ErrorMessage"] = "Cancelled requests cannot be edited.";
                return RedirectToAction(request.EmployeeID == currentUserId ? "MyRequests" : "TeamRequests");
            }
            var model = new ShiftChangeRequestViewModel
            {
                RequestID = request.RequestID,
                EmployeeID = request.EmployeeID,
                EmployeeInfo = $"{request.Employee.FullName} ({request.Employee.EmployeeID})",
                ShiftBefore = request.ShiftBefore,
                StartTimeBefore = request.StartTimeBefore,
                EndTimeBefore = request.EndTimeBefore,
                RequestedShift = request.RequestedShift,
                StartTimeAfter = request.StartTimeAfter,
                EndTimeAfter = request.EndTimeAfter,
                EffectiveDate = request.EffectiveDate,
                Reason = request.Reason
            };
            PopulateShiftChangeDropdowns(model);
            ViewData["ReturnUrl"] = request.EmployeeID == currentUserId ? Url.Action("MyRequests") : Url.Action("TeamRequests");
            return View("RequestChangeShift", model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditShiftChangeRequest(int id, ShiftChangeRequestViewModel model)
        {
            if (id != model.RequestID) return BadRequest();
            var requestToUpdate = await _context.ShiftChangeRequests
              .Include(r => r.Employee)
              .FirstOrDefaultAsync(r => r.RequestID == id);
            if (requestToUpdate == null) return NotFound();
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (requestToUpdate.RequestorID != currentUserId) return Forbid();
            if (requestToUpdate.Status == RequestStatus.Canceled)
            {
                TempData["ErrorMessage"] = "Cannot update a cancelled request.";
                return RedirectToAction(requestToUpdate.EmployeeID == currentUserId ? "MyRequests" : "TeamRequests");
            }
            if (ModelState.IsValid)
            {
                requestToUpdate.RequestedShift = model.RequestedShift;
                requestToUpdate.StartTimeAfter = model.StartTimeAfter;
                requestToUpdate.EndTimeAfter = model.EndTimeAfter;
                requestToUpdate.EffectiveDate = model.EffectiveDate;
                requestToUpdate.Reason = model.Reason;
                if (requestToUpdate.Status == RequestStatus.Approved || requestToUpdate.Status == RequestStatus.Rejected)
                {
                    var (newStatus, newLevel) = GetNextApprovalStep(requestToUpdate.Employee.Department, requestToUpdate.Employee.Role, "ShiftChange");
                    requestToUpdate.Status = newStatus;
                    requestToUpdate.CurrentApprovalLevel = newLevel;
                    requestToUpdate.DeptMgrApprovedByID = null;
                    requestToUpdate.DeptMgrApprovalDate = null;
                }
                requestToUpdate.IsRevised = true;
                _context.Update(requestToUpdate);
                await _context.SaveChangesAsync();
                Employee? finalApprover = await _approvalService.GetFinalApproverAsync(requestToUpdate.CurrentApprovalLevel, requestToUpdate.Employee.Department);
                if (finalApprover != null)
                {
                    await SendApprovalNotificationAsync(finalApprover.Role, requestToUpdate.Employee, "Shift Change", isRevised: true, selectedApproverId: finalApprover.EmployeeID);
                }
                TempData["SuccessMessage"] = "Shift change request has been updated and resubmitted for re-approval.";
                string returnAction = requestToUpdate.EmployeeID == currentUserId ? "MyRequests" : "TeamRequests";
                return RedirectToAction(returnAction);
            }
            PopulateShiftChangeDropdowns(model);
            var employee = await _context.Employees.FindAsync(model.EmployeeID);
            model.EmployeeInfo = $"{employee?.FullName} ({employee?.EmployeeID})";
            ViewData["ReturnUrl"] = model.EmployeeID == currentUserId ? Url.Action("MyRequests") : Url.Action("TeamRequests");
            return View("RequestChangeShift", model);
        }
        [HttpGet]
        public async Task<IActionResult> EditAnnualLeaveRequest(int id)
        {
            var request = await _context.AnnualLeaveRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == id);
            if (request == null) return NotFound();
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (request.RequestorID != currentUserId) return Forbid();
            if (request.Status == RequestStatus.Canceled)
            {
                TempData["ErrorMessage"] = "Cancelled requests cannot be edited.";
                return RedirectToAction(request.EmployeeID == currentUserId ? "MyRequests" : "TeamRequests");
            }
            var model = new AnnualLeaveRequestViewModel
            {
                RequestID = request.RequestID,
                EmployeeID = request.EmployeeID,
                FullName = request.Employee.FullName,
                Position = request.Employee.Position,
                Department = request.Employee.Department,
                JoinDate = request.Employee.JoinDate,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                TotalDays = request.TotalDays,
                LeaveType = request.LeaveType,
                LeaveSession = request.LeaveSession,
                OtherReason = request.LeaveType == LeaveType.Other ? request.Reason : null
            };
            ViewData["ReturnUrl"] = request.EmployeeID == currentUserId ? Url.Action("MyRequests") : Url.Action("TeamRequests");
            return View("RequestAnnualLeave", model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditAnnualLeaveRequest(int id, AnnualLeaveRequestViewModel model)
        {
            if (id != model.RequestID) return BadRequest();
            var requestToUpdate = await _context.AnnualLeaveRequests.FindAsync(id);
            if (requestToUpdate == null) return NotFound();
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (requestToUpdate.RequestorID != currentUserId) return Forbid();
            if (requestToUpdate.Status == RequestStatus.Canceled)
            {
                TempData["ErrorMessage"] = "Cannot update a cancelled request.";
                return RedirectToAction(requestToUpdate.EmployeeID == currentUserId ? "MyRequests" : "TeamRequests");
            }
            if (ModelState.IsValid)
            {
                requestToUpdate.StartDate = model.StartDate;
                requestToUpdate.EndDate = model.EndDate;
                requestToUpdate.TotalDays = model.TotalDays;
                requestToUpdate.LeaveType = model.LeaveType;
                requestToUpdate.LeaveSession = model.LeaveSession;
                requestToUpdate.Reason = model.LeaveType == LeaveType.Other ? model.OtherReason : model.LeaveType.ToString();
                if (requestToUpdate.Status == RequestStatus.Approved || requestToUpdate.Status == RequestStatus.Rejected)
                {
                    requestToUpdate.Status = RequestStatus.Pending;
                    requestToUpdate.Approval1ById = null;
                    requestToUpdate.Approval1Date = null;
                    var managerId = await GetDepartmentManagerIdAsync(requestToUpdate.Employee.Department);
                    requestToUpdate.CurrentApproverId = managerId;
                }
                _context.Update(requestToUpdate);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Annual leave request has been updated and resubmitted for re-approval.";
                string returnAction = requestToUpdate.EmployeeID == currentUserId ? "MyRequests" : "TeamRequests";
                return RedirectToAction(returnAction);
            }
            return View("RequestAnnualLeave", model);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelRequest(int requestId, string requestType)
        {
            var initiatorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            string successMessage = "Request has been successfully cancelled.";
            string returnAction = "TeamRequests"; 
            switch (requestType)
            {
                case "Overtime":
                    var otRequest = await _context.OvertimeRequests.FindAsync(requestId);
                    if (otRequest == null || otRequest.RequestorID != initiatorId) return Forbid();
                    if (otRequest.EmployeeID == initiatorId) returnAction = "MyRequests";
                    if (otRequest.Status == RequestStatus.Pending || otRequest.Status == RequestStatus.Approved)
                    {
                        otRequest.Status = RequestStatus.Canceled;
                    }
                    else
                    {
                        TempData["ErrorMessage"] = $"Cannot cancel a request with '{otRequest.Status}' status.";
                        return RedirectToAction(returnAction);
                    }
                    break;
                case "ShiftChange":
                    var scRequest = await _context.ShiftChangeRequests.FindAsync(requestId);
                    if (scRequest == null || scRequest.RequestorID != initiatorId) return Forbid();
                    if (scRequest.EmployeeID == initiatorId) returnAction = "MyRequests";
                    if (scRequest.Status == RequestStatus.Pending || scRequest.Status == RequestStatus.Approved)
                    {
                        scRequest.Status = RequestStatus.Canceled;
                    }
                    else
                    {
                        TempData["ErrorMessage"] = $"Cannot cancel a request with '{scRequest.Status}' status.";
                        return RedirectToAction(returnAction);
                    }
                    break;
                case "AnnualLeave":
                    var alRequest = await _context.AnnualLeaveRequests.FindAsync(requestId);
                    if (alRequest == null || alRequest.RequestorID != initiatorId) return Forbid();
                    if (alRequest.EmployeeID == initiatorId) returnAction = "MyRequests";
                    if (alRequest.Status == RequestStatus.Pending || alRequest.Status == RequestStatus.Approved)
                    {
                        alRequest.Status = RequestStatus.Canceled;
                    }
                    else
                    {
                        TempData["ErrorMessage"] = $"Cannot cancel a request with '{alRequest.Status}' status.";
                        return RedirectToAction(returnAction);
                    }
                    break;
                default:
                    return BadRequest("Invalid request type.");
            }
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = successMessage;
            return RedirectToAction(returnAction);
        }
        #endregion
        #region Private Helper Methods
        private bool IsAllowedToManageTeam()
        {
            var userDepartment = User.FindFirstValue("Department");
            var userRole = User.FindFirstValue(ClaimTypes.Role);
            if (userDepartment == "Engineering Process" &&
                userRole != null &&
                AppRoles.EngineeringProcessNoTeamManagement.Contains(userRole))
            {
                return false; 
            }
            return true; 
        }
        private async Task<string?> GetDepartmentManagerIdAsync(string? department)
        {
            if (string.IsNullOrEmpty(department)) return null;
            var managerRole = AppRoles.RolesByDepartment
                .Where(kvp => kvp.Key == department)
                .SelectMany(kvp => kvp.Value)
                .FirstOrDefault(role => AppRoles.ManagerGroup.Contains(role));
            if (managerRole == null) return null;
            var manager = await _context.Employees
                .FirstOrDefaultAsync(e => e.Department == department && e.Role == managerRole && e.IsActive);
            return manager?.EmployeeID;
        }
        private async Task PopulateAddMemberDropdown()
        {
            var initiatorDepartment = User.FindFirstValue("Department");
            var initiatorRole = User.FindFirstValue(ClaimTypes.Role);
            var requestableRoles = new List<string>();
            if (initiatorDepartment != null && AppRoles.DepartmentalSubordinateRoles.TryGetValue(initiatorDepartment, out var departmentHierarchy))
            {
                if (initiatorRole != null && departmentHierarchy.TryGetValue(initiatorRole, out var subordinates))
                {
                    requestableRoles = subordinates;
                }
            }
            ViewBag.RequestableRoles = new SelectList(requestableRoles);
        }
        private async Task<bool> IsValidRequestTarget(Employee? targetEmployee)
        {
            var initiatorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var initiatorDepartment = User.FindFirstValue("Department");
            var initiatorRole = User.FindFirstValue(ClaimTypes.Role);
            if (targetEmployee == null || string.IsNullOrEmpty(initiatorDepartment) || string.IsNullOrEmpty(initiatorRole) || targetEmployee.Department != initiatorDepartment)
            {
                return false;
            }
            if (User.IsInRole(AppRoles.ManagerFacility) && targetEmployee.Role == "FacilityMember")
            {
                return true;
            }
            if (AppRoles.DepartmentalSubordinateRoles.TryGetValue(initiatorDepartment, out var departmentHierarchy))
            {
                if (departmentHierarchy.TryGetValue(initiatorRole, out var subordinateRoles))
                {
                    return !string.IsNullOrEmpty(targetEmployee.Role) && subordinateRoles.Contains(targetEmployee.Role);
                }
            }
            return false;
        }
        private async Task<List<Employee>> GetManagedEmployees(string? department)
        {
            if (string.IsNullOrEmpty(department))
            {
                return new List<Employee>();
            }
            var initiatorRole = User.FindFirstValue(ClaimTypes.Role);
            if (string.IsNullOrEmpty(initiatorRole))
            {
                return new List<Employee>();
            }
            var subordinateRoles = new List<string>();
            if (AppRoles.DepartmentalSubordinateRoles.TryGetValue(department, out var departmentHierarchy))
            {
                if (departmentHierarchy.TryGetValue(initiatorRole, out var roles))
                {
                    subordinateRoles = roles;
                }
            }
            if (!subordinateRoles.Any())
            {
                return new List<Employee>(); 
            }
            return await _context.Employees
                .Where(e => e.Department == department && e.Role != null && subordinateRoles.Contains(e.Role))
                .OrderBy(e => e.FullName)
                .ToListAsync();
        }
        private async Task SendApprovalNotificationAsync(string? approvalLevel, Employee requestorEmployee, string requestType, bool isRevised, string? selectedApproverId = null)
        {
            try
            {
                List<Employee> approvers = new List<Employee>();
                var requestorDepartment = requestorEmployee.Department;
                if (!string.IsNullOrEmpty(selectedApproverId))
                {
                    var specificApprover = await _context.Employees
                      .FirstOrDefaultAsync(e => e.EmployeeID == selectedApproverId && e.IsActive && !string.IsNullOrEmpty(e.Email));
                    if (specificApprover != null)
                    {
                        approvers.Add(specificApprover);
                    }
                }
                else if (!string.IsNullOrEmpty(approvalLevel))
                {
                    var approverRoles = new List<string> { approvalLevel };
                    if (requestorDepartment == "Engineering Process" &&
                      (approvalLevel == AppRoles.AsstManager || approvalLevel == AppRoles.EngProcessManager))
                    {
                        if (!approverRoles.Contains(AppRoles.AsstManager)) approverRoles.Add(AppRoles.AsstManager);
                        if (!approverRoles.Contains(AppRoles.EngProcessManager)) approverRoles.Add(AppRoles.EngProcessManager);
                    }
                    var potentialApprovers = await _context.Employees
                      .Where(e => approverRoles.Contains(e.Role) && e.IsActive && !string.IsNullOrEmpty(e.Email))
                      .ToListAsync();
                    if (!string.IsNullOrEmpty(requestorDepartment))
                    {
                        var departmentSpecificApprovers = potentialApprovers
                          .Where(p => p.Department == requestorDepartment)
                          .ToList();
                        if (departmentSpecificApprovers.Any())
                        {
                            approvers = departmentSpecificApprovers;
                        }
                    }
                    if (!approvers.Any())
                    {
                        approvers = potentialApprovers;
                    }
                }
                if (!approvers.Any())
                {
                    _logger.LogWarning("Tidak ada approver yang ditemukan untuk peran: {roles} atau ID: {approverId}", approvalLevel, selectedApproverId);
                    return;
                }
                var bccString = requestorEmployee.Email;
                var subject = $"{(isRevised ? "REVISED" : "New")} {requestType} Request from {requestorEmployee.FullName}";
                var dashboardUrl = _configuration.GetValue<string>("AppBaseUrl") ?? "https://localhost:7076";
                var message = $@" 
                        <p>A {requestType.ToLower()} request has been {(isRevised ? "revised" : "submitted")} by {requestorEmployee.FullName} ({requestorEmployee.EmployeeID}) and requires your approval.</p>
                        <p>Please check the dashboard by clicking the button below:</p>
                        <a href='{dashboardUrl}' style='display: inline-block; padding: 10px 15px; font-size: 14px; font-weight: bold; color: white; background-color: #007bff; text-decoration: none; border-radius: 5px;'>
                            Buka Dashboard Approval
                        </a>";
                foreach (var approver in approvers)
                {
                    await _emailService.SendEmailAsync(approver.Email, subject, message, bccEmail: bccString);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gagal mengirim notifikasi {requestType} untuk EmployeeID: {EmployeeID}", requestType, requestorEmployee.EmployeeID);
            }
        }
        public static (RequestStatus Status, string ApprovalLevel) GetNextApprovalStep(string? department, string? role, string requestType)
        {
            if (department == "HR" || department == "Operational" || department == "Facility")
            {
                return (RequestStatus.Pending, AppRoles.OperationalManager);
            }

            var managerRolesDirectToOM = new HashSet<string> {
                AppRoles.AsstManager, AppRoles.ProdManager, AppRoles.EngProcessManager,
                AppRoles.ManagerFacility, AppRoles.AsstQAManager, AppRoles.QAManager,
                AppRoles.AsstTestingManager, AppRoles.TestingManager, AppRoles.AsstEquipmentManager,
                AppRoles.EquipmentManager, AppRoles.ManagerProgram
            };

            if (requestType == "ShiftChange")
            {
                if (role == AppRoles.AsstManagerProgram)
                {
                    return (RequestStatus.Pending, AppRoles.ManagerProgram);
                }

                if (role != null && managerRolesDirectToOM.Contains(role))
                {
                    return (RequestStatus.Pending, AppRoles.OperationalManager);
                }
            }

            string level = (department, role) switch
            {
                ("HR", _) or ("Operational", _) or ("Facility", _) => AppRoles.OperationalManager,

                ("Engineering Process", var r) when new[] { "SeniorEngineer", "ExecutiveEngineer" }.Contains(r ?? "") => AppRoles.AsstManager,
                ("Engineering Process", _) => AppRoles.EngProcessManager,
                ("Production SMT", _) or ("Production BE", _) or ("Sub-Store", _) => AppRoles.ProdManager,
                ("Quality", _) => AppRoles.QAManager,
                ("Testing", _) => AppRoles.TestingManager,
                ("Equipment", _) => AppRoles.EquipmentManager,
                ("Program/PPIC", _) => AppRoles.ManagerProgram,
                _ => AppRoles.OperationalManager
            };

            return (RequestStatus.Pending, level);
        }
        private void PopulateOvertimeDropdowns(OvertimeRequestViewModel? model = null)
        {
            ViewBag.Shifts = new SelectList(Shifts, model?.Shift);
            ViewBag.OTClassifications = new SelectList(OTClassifications, model?.OTClassification);
        }
        private void PopulateShiftChangeDropdowns(ShiftChangeRequestViewModel? model = null)
        {
            ViewBag.ShiftOptions = new SelectList(Shifts, model?.RequestedShift);
        }
        private async Task PopulateManagedEmployeesDropdown(bool includeShiftData = false)
        {
            var initiatorDepartment = User.FindFirstValue("Department");
            if (!string.IsNullOrEmpty(initiatorDepartment))
            {
                var employees = await GetManagedEmployees(initiatorDepartment);
                ViewBag.ManagedEmployees = new SelectList(employees, "EmployeeID", "EmployeeID");
                if (includeShiftData)
                {
                    var employeeData = employees.Select(e => new {
                        id = e.EmployeeID,
                        name = e.FullName,
                        position = e.Position,
                        shift = e.Shift ?? "N/A"
                    }).ToList();
                    ViewBag.ManagedEmployeesJson = JsonSerializer.Serialize(employeeData);
                }
                else
                {
                    var employeeData = employees.Select(e => new {
                        id = e.EmployeeID,
                        name = e.FullName,
                        position = e.Position
                    }).ToList();
                    ViewBag.ManagedEmployeesJson = JsonSerializer.Serialize(employeeData);
                }
            }
        }
        #endregion
        #region AJAX Endpoints
        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public async Task<IActionResult> GetEmployeeDetails([FromQuery] string employeeId)
        {
            if (string.IsNullOrWhiteSpace(employeeId))
            {
                return BadRequest("Employee ID is required.");
            }

            try
            {
                var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(currentUserId)) return Unauthorized();
                var employee = await _context.Employees
                        .AsNoTracking()
                        .FirstOrDefaultAsync(e => e.EmployeeID == employeeId && e.ReportsToEmployeeID == currentUserId);

                if (employee == null)
                {
                    _logger.LogWarning("Unauthorized detail access attempt by {SupId} for Employee {EmpId}", currentUserId, employeeId);
                    return NotFound("Employee not found or you don't have permission to view this member.");
                }

                var today = DateTime.Today;
                var currentYear = today.Year;
                var overtimeDataForYear = await _context.OvertimeRequests
                    .AsNoTracking()
                    .Where(r => r.EmployeeID == employeeId &&
                                r.OvertimeDate.Year == currentYear &&
                                r.Status == RequestStatus.Approved)
                    .ToListAsync();
                var monthlySummaryData = overtimeDataForYear
                    .GroupBy(o => o.OvertimeDate.Month)
                    .Select(g => new MonthlyOvertimeSummaryViewModel
                    {
                        MonthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(g.Key),
                        TotalHours = g.Sum(o => o.CalculatedOvertimeHours)
                    })
                    .ToList();
                var sortedSummary = monthlySummaryData
                    .OrderBy(r => DateTime.ParseExact(r.MonthName, "MMMM", CultureInfo.CurrentCulture).Month)
                    .ToList();
                var monthlySummaryViewModel = new EmployeeMonthlySummaryViewModel
                {
                    EmployeeID = employee.EmployeeID,
                    EmployeeName = employee.FullName,
                    MonthlySummaries = sortedSummary ?? new List<MonthlyOvertimeSummaryViewModel>(),
                    CurrentYear = currentYear
                };

                return PartialView("_EmployeeMonthlySummary", monthlySummaryViewModel);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching employee details for ID: {EmployeeID}", employeeId);
                return StatusCode(500, "Internal server error occurred while fetching details.");
            }
        }
        #endregion
        #region Assign Subordinates
        [HttpGet]
        public async Task<IActionResult> AssignSubordinates()
        {
            if (!IsAllowedToManageTeam())
            {
                return Forbid();
            }
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var supervisor = await _context.Employees.FindAsync(supervisorId);
            if (supervisor == null || supervisor.Department == null || supervisor.Role == null)
            {
                return Unauthorized("Supervisor data is incomplete.");
            }
            var viewModel = new AssignSubordinatesViewModel();
            viewModel.CurrentSubordinates = await _context.Employees
                .Where(e => e.ReportsToEmployeeID == supervisorId)
                .OrderBy(e => e.FullName)
                .ToListAsync();
            var potentialSubordinateRoles = new List<string>();
            if (AppRoles.DepartmentalSubordinateRoles.TryGetValue(supervisor.Department, out var hierarchy))
            {
                if (hierarchy.TryGetValue(supervisor.Role, out var subordinates))
                {
                    potentialSubordinateRoles = subordinates;
                }
            }
            if (potentialSubordinateRoles.Any())
            {
                viewModel.UnassignedEmployees = await _context.Employees
            .Where(e => e.Department == supervisor.Department &&
                          e.ReportsToEmployeeID == null &&
                          potentialSubordinateRoles.Contains(e.Role))
            .OrderBy(e => e.FullName)
            .ToListAsync();
            }
            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AssignSubordinates(AssignSubordinatesViewModel model)
        {
            if (!IsAllowedToManageTeam())
            {
                return Forbid();
            }
            var supervisorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(supervisorId))
            {
                return Unauthorized();
            }
            if (model.SelectedEmployeeIds != null && model.SelectedEmployeeIds.Any())
            {
                var employeesToUpdate = await _context.Employees
                    .Where(e => model.SelectedEmployeeIds.Contains(e.EmployeeID))
                    .ToListAsync();
                foreach (var employee in employeesToUpdate)
                {
                    employee.ReportsToEmployeeID = supervisorId;
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"{employeesToUpdate.Count} team member(s) have been assigned to you.";
            }
            else
            {
                TempData["InfoMessage"] = "No team members were selected to be assigned.";
            }
            return RedirectToAction(nameof(Dashboard));
        }
        #endregion
    }
}