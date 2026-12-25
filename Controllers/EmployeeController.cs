using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using EmployeeManagementApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace EmployeeManagementApp.Controllers
{
    [Authorize]
    public class EmployeeController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly ILogger<EmployeeController> _logger;
        private readonly IConfiguration _configuration;
        private readonly IApprovalService _approvalService;
        public EmployeeController(ApplicationDbContext context, IEmailService emailService, ILogger<EmployeeController> logger, IConfiguration configuration, IApprovalService approvalService)
        {
            _context = context;
            _emailService = emailService;
            _logger = logger;
            _configuration = configuration;
            _approvalService = approvalService;
        }
        [HttpGet]
        [Authorize(Policy = "IsEmployee")]
        public async Task<IActionResult> Dashboard()
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId)) return Unauthorized();
            var currentYear = DateTime.Now.Year;
            var allApprovedRequestsForYear = await _context.OvertimeRequests
                .Include(o => o.Employee)
                .Where(o => o.EmployeeID == employeeId &&
                              o.Status == RequestStatus.Approved &&
                              o.OvertimeDate.Year == currentYear)
                .ToListAsync();
            var approvedOvertimeThisMonth = allApprovedRequestsForYear
                .Where(o => o.OvertimeDate.Month == DateTime.Now.Month);
            ViewBag.TotalApprovedOvertimeHours = approvedOvertimeThisMonth.Sum(o => o.CalculatedOvertimeHours);
            var monthlySummaryData = allApprovedRequestsForYear
                .GroupBy(o => o.OvertimeDate.Month)
                .Select(g => new
                {
                    Month = g.Key,
                    TotalHours = g.Sum(o => o.CalculatedOvertimeHours)
                })
                .OrderBy(r => r.Month)
                .ToList();
            ViewBag.MonthlyOvertimeSummary = monthlySummaryData.Select(item => new {
                MonthName = CultureInfo.CurrentCulture.DateTimeFormat.GetMonthName(item.Month),
                TotalHours = item.TotalHours
            }).ToList();
            return View();
        }
        [HttpGet]
        public async Task<IActionResult> RequestOvertime()
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId)) return Unauthorized();

            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return NotFound();
            if (!CanEmployeeRequestSelfService(employee))
            {
                TempData["ErrorMessage"] = "Operator dan Leader di departemen Production tidak diizinkan mengajukan lembur secara mandiri.";
                return RedirectToAction("Dashboard", "Employee");
            }

            var viewModel = new OvertimeRequestViewModel
            {
                EmployeeInfo = $"{employee.FullName} ({employee.EmployeeID})",
            };

            await PopulateApproverDropdownIfRequired(viewModel, employee);
            ViewData["ReturnUrl"] = Url.Action(nameof(Dashboard), "Employee");
            PopulateOvertimeDropdowns();
            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestOvertime(OvertimeRequestViewModel model)
        {
            if (User.IsInRole(AppRoles.AsstManagerProgram))
            {
                return Forbid();
            }
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId)) return Unauthorized();
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return Unauthorized();
            var startDateTime = model.StartDate.Add(model.StartTime);
            var endDateTime = model.EndDate.Add(model.EndTime);
            if (endDateTime <= startDateTime)
            {
                ModelState.AddModelError("EndTime", "End date/time must be after start date/time.");
            }
            if (!IsCutoffDateValid(model.StartDate))
            {
                ModelState.AddModelError(nameof(model.StartDate), "Batas waktu pengajuan untuk tanggal ini telah lewat.");
            }
            if (employee.Department == "Program/PPIC" && employee.Role == "Staff" && string.IsNullOrEmpty(model.SelectedApproverId))
            {
                ModelState.AddModelError(nameof(model.SelectedApproverId), "Anda harus memilih atasan.");
            }
            if (ModelState.IsValid)
            {
                var request = new OvertimeRequest
                {
                    EmployeeID = employeeId,
                    RequestorID = employeeId,
                    RequestDate = DateTime.Now,
                    LastNotifiedUtc = DateTime.UtcNow,
                    Status = RequestStatus.Pending,
                    Shift = model.Shift,
                    OvertimeDate = model.StartDate,
                    EndDate = model.EndDate,
                    StartTime = model.StartTime,
                    EndTime = model.EndTime,
                    ProjectNumber = model.ProjectNumber,
                    ProjectName = model.ProjectName,
                    LotSize = model.LotSize,
                    SONumber = model.SONumber,
                    TargetUPH = model.TargetUPH,
                    Reason = model.Reason,
                    OTClassification = model.OTClassification,
                    IsRevised = false
                };
                Employee? finalApprover = null;
                string? notificationApprovalLevel;
                if (!string.IsNullOrEmpty(model.SelectedApproverId))
                {
                    var selectedApprover = await _context.Employees
                    .AsNoTracking()
                    .FirstOrDefaultAsync(e => e.EmployeeID == model.SelectedApproverId);

                    if (selectedApprover == null)
                    {
                        ModelState.AddModelError(nameof(model.SelectedApproverId), "Approver yang dipilih tidak valid.");
                    }
                    else
                    {
                        finalApprover = await _approvalService.GetFinalApproverAsync(selectedApprover);
                    }
                }
                else
                {
                    var nextStep = GetNextApprovalStep(employee.Department, employee.Role, "Overtime");
                    finalApprover = await _approvalService.GetFinalApproverAsync(nextStep.ApprovalLevel, employee.Department);
                }
                if (finalApprover == null)
                {
                    ModelState.AddModelError(string.Empty, "Tidak dapat menemukan approver yang tersedia. Semua atasan yang relevan mungkin sedang cuti atau tidak terdaftar.");
                }
                if (!ModelState.IsValid)
                {
                    model.EmployeeInfo = $"{employee.FullName} ({employee.EmployeeID})";
                    await PopulateApproverDropdownIfRequired(model, employee);
                    PopulateOvertimeDropdowns(model);
                    return View(model);
                }
                request.SelectedApproverId = finalApprover.EmployeeID;
                request.CurrentApprovalLevel = finalApprover.Role;
                _context.Add(request);
                await _context.SaveChangesAsync();
                await SendApprovalNotificationAsync(request.CurrentApprovalLevel, employee, "Overtime", isRevised: false, selectedApproverId: request.SelectedApproverId);
                TempData["SuccessMessage"] = "Overtime request submitted successfully!";
                return RedirectToAction(nameof(Dashboard));
            }
            model.EmployeeInfo = $"{employee.FullName} ({employee.EmployeeID})";
            await PopulateApproverDropdownIfRequired(model, employee);
            PopulateOvertimeDropdowns(model);
            return View(model);
        }
        [HttpGet]
        public async Task<IActionResult> RequestChangeShift()
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId)) return Unauthorized();

            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return NotFound();
            if (!CanEmployeeRequestSelfService(employee))
            {
                TempData["ErrorMessage"] = "Operator dan Leader di departemen Production tidak diizinkan mengajukan perubahan shift secara mandiri.";
                return RedirectToAction(nameof(Dashboard), "Employee");
            }

            var viewModel = new ShiftChangeRequestViewModel
            {
                EmployeeInfo = $"{employee.FullName} ({employee.EmployeeID})",
            };

            await PopulateApproverDropdownIfRequired(viewModel, employee);
            ViewData["ReturnUrl"] = Url.Action(nameof(Dashboard), "Employee");
            PopulateShiftChangeDropdowns();
            return View("RequestChangeShift", viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RequestChangeShift(ShiftChangeRequestViewModel model)
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId)) return Unauthorized();

            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return Unauthorized();
            var existingRequest = await _context.ShiftChangeRequests
                .Where(r => r.EmployeeID == employeeId && r.EffectiveDate.Date == model.EffectiveDate.Date)
                .AsNoTracking()
                .FirstOrDefaultAsync();

            if (existingRequest != null)
            {
                ModelState.AddModelError(nameof(model.EffectiveDate), "Anda sudah memiliki permintaan Perubahan Shift yang sudah ada untuk tanggal ini. Harap Edit permintaan yang sudah ada (Request ID: " + existingRequest.RequestID + ") daripada mengajukan yang baru.");
            }
            if (!IsCutoffDateValid(model.EffectiveDate))
            {
                ModelState.AddModelError(nameof(model.EffectiveDate), "Batas waktu pengajuan untuk tanggal ini telah lewat.");
            }
            bool isManagerRequesting = AppRoles.ManagerGroup.Contains(employee.Role);
            bool isProgramStaff = employee.Department == "Program/PPIC" && employee.Role == "Staff";
            if (isManagerRequesting && string.IsNullOrEmpty(model.SelectedApproverId))
            {
                if (string.IsNullOrEmpty(employee.ReportsToEmployeeID))
                {
                    ModelState.AddModelError(string.Empty, "Atasan Anda (Reports To) belum diatur di sistem.");
                }
                else
                {
                    model.SelectedApproverId = employee.ReportsToEmployeeID;
                }
            }
            else if (isProgramStaff && string.IsNullOrEmpty(model.SelectedApproverId))
            {
                ModelState.AddModelError(nameof(model.SelectedApproverId), "Anda harus memilih atasan.");
            }
            if (ModelState.IsValid)
            {
                var request = new ShiftChangeRequest
                {
                    EmployeeID = employeeId,
                    RequestorID = employeeId,
                    RequestDate = DateTime.Now,
                    LastNotifiedUtc = DateTime.UtcNow,
                    Status = RequestStatus.Pending,
                    ShiftBefore = model.ShiftBefore,
                    StartTimeBefore = model.StartTimeBefore,
                    EndTimeBefore = model.EndTimeBefore,
                    RequestedShift = model.RequestedShift,
                    StartTimeAfter = model.StartTimeAfter,
                    EndTimeAfter = model.EndTimeAfter,
                    EffectiveDate = model.EffectiveDate,
                    Reason = model.Reason,
                    IsRevised = false
                };
                Employee? finalApprover = null;
                bool usesSpecificApprover = isManagerRequesting || isProgramStaff;
                if (usesSpecificApprover)
                {
                    var selectedApprover = await _context.Employees.AsNoTracking()
                    .FirstOrDefaultAsync(e => e.EmployeeID == model.SelectedApproverId);
                    if (selectedApprover == null)
                    {
                        ModelState.AddModelError(nameof(model.SelectedApproverId), "Approver yang dipilih tidak valid.");
                    }
                    else
                    {
                        finalApprover = await _approvalService.GetFinalApproverAsync(selectedApprover);
                    }
                }
                else
                {
                    var (_, approvalLevel) = GetNextApprovalStep(employee.Department, employee.Role, "ShiftChange");
                    finalApprover = await _approvalService.GetFinalApproverAsync(approvalLevel, employee.Department);
                }
                if (finalApprover == null)
                {
                    ModelState.AddModelError(string.Empty, "Tidak dapat menemukan approver yang tersedia. Semua atasan yang relevan mungkin sedang cuti atau tidak terdaftar.");
                }
                if (!ModelState.IsValid)
                {
                    model.EmployeeInfo = $"{employee.FullName} ({employee.EmployeeID})";
                    await PopulateApproverDropdownIfRequired(model, employee);
                    PopulateShiftChangeDropdowns(model);
                    return View("RequestChangeShift", model);
                }
                request.SelectedApproverId = finalApprover.EmployeeID;
                request.CurrentApprovalLevel = finalApprover.Role;
                _context.Add(request);
                await _context.SaveChangesAsync();
                await SendApprovalNotificationAsync(request.CurrentApprovalLevel, employee, "Shift Change", isRevised: false, selectedApproverId: request.SelectedApproverId);
                TempData["SuccessMessage"] = "Shift change request submitted successfully!";
                return RedirectToAction(nameof(Dashboard));
            }
            model.EmployeeInfo = $"{employee.FullName} ({employee.EmployeeID})";
            await PopulateApproverDropdownIfRequired(model, employee);
            PopulateShiftChangeDropdowns(model);
            return View("RequestChangeShift", model);
        }
        private bool CanEmployeeRequestSelfService(Employee employee)
        {
            if (string.IsNullOrEmpty(employee.Department) || string.IsNullOrEmpty(employee.Role))
                return false;
            var allowedEngineers = new[] { AppRoles.TestEngineer, AppRoles.EquipmentEngineer, AppRoles.QualityEngineer };

            if (allowedEngineers.Contains(employee.Role)) return true;

            bool isProductionDept = AppRoles.ProductionDepartments.Contains(employee.Department);
            bool isRestrictedRole = employee.Role == "Operator" || employee.Role == "Leader";

            if (isProductionDept && isRestrictedRole)
            {
                return false;
            }
            return true;
        }
        [HttpGet]
        public async Task<IActionResult> MyRequests()
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId)) return Unauthorized();
            var overtimeRequests = await _context.OvertimeRequests
                .Where(o => o.EmployeeID == employeeId)
                .OrderByDescending(o => o.RequestDate)
                .ToListAsync();

            var shiftChangeRequests = await _context.ShiftChangeRequests
                .Where(s => s.EmployeeID == employeeId)
                .OrderByDescending(s => s.RequestDate)
                .ToListAsync();

            var annualLeaveRequests = await _context.AnnualLeaveRequests
                .Include(r => r.Approval1By)
                .Where(a => a.EmployeeID == employeeId)
                .OrderByDescending(a => a.RequestDate)
                .ToListAsync();
            var specificApproverIds = overtimeRequests
                .Where(r => r.Status == RequestStatus.Pending && !string.IsNullOrEmpty(r.SelectedApproverId))
                .Select(r => r.SelectedApproverId!)
                .Concat(shiftChangeRequests
                    .Where(r => r.Status == RequestStatus.Pending && !string.IsNullOrEmpty(r.SelectedApproverId))
                    .Select(r => r.SelectedApproverId!))
                .Concat(annualLeaveRequests
                    .Where(r => r.Status == RequestStatus.Pending && !string.IsNullOrEmpty(r.Approval1ById))
                    .Select(r => r.Approval1ById!))
                .Distinct()
                .ToList();

            var specificApproversById = new Dictionary<string, string>();
            if (specificApproverIds.Any())
            {
                specificApproversById = await _context.Employees
                    .Where(e => specificApproverIds.Contains(e.EmployeeID))
                    .ToDictionaryAsync(e => e.EmployeeID, e => e.FullName);
            }
            var pendingApprovalLevels = overtimeRequests
                .Where(r => r.Status == RequestStatus.Pending && string.IsNullOrEmpty(r.SelectedApproverId) && !string.IsNullOrEmpty(r.CurrentApprovalLevel))
                .Select(r => r.CurrentApprovalLevel!)
                .Concat(shiftChangeRequests
                    .Where(r => r.Status == RequestStatus.Pending && string.IsNullOrEmpty(r.SelectedApproverId) && !string.IsNullOrEmpty(r.CurrentApprovalLevel))
                    .Select(r => r.CurrentApprovalLevel!))
                .Concat(annualLeaveRequests
                    .Where(r => r.Status == RequestStatus.Pending && string.IsNullOrEmpty(r.Approval1ById) && !string.IsNullOrEmpty(r.CurrentApprovalLevel))
                    .Select(r => r.CurrentApprovalLevel!))
                .Distinct()
                .ToList();

            var approversByRole = new Dictionary<string, string>();
            if (pendingApprovalLevels.Any())
            {
                var approvers = await _context.Employees
                    .Where(e => e.IsActive && pendingApprovalLevels.Contains(e.Role!))
                    .ToListAsync();

                approversByRole = approvers
                    .GroupBy(e => e.Role!)
                    .ToDictionary(
                        g => g.Key,
                        g => string.Join(", ", g.Select(e => e.FullName))
                    );
            }
            string GetPendingRecipient(string? selectedId, string? currentLevel, string? fallbackName = null)
            {
                if (!string.IsNullOrEmpty(selectedId) && specificApproversById.TryGetValue(selectedId, out var name))
                    return name;

                if (!string.IsNullOrEmpty(fallbackName))
                    return fallbackName;

                if (!string.IsNullOrEmpty(currentLevel) && approversByRole.TryGetValue(currentLevel, out var roleNames))
                    return roleNames;

                return currentLevel ?? "Pending Approval";
            }

            var viewModel = new MyRequestsViewModel
            {
                OvertimeRequests = overtimeRequests.Select(r => new MyRequestItemViewModel
                {
                    RequestID = r.RequestID,
                    RequestType = "Overtime",
                    RequestDate = r.RequestDate,
                    EffectiveDate = r.OvertimeDate,
                    EndDate = r.EndDate,
                    Details = $"{r.StartTime:hh\\:mm} - {r.EndTime:hh\\:mm}",
                    Reason = r.Reason ?? "-",
                    Status = r.Status,
                    PendingWith = r.Status == RequestStatus.Pending
                        ? GetPendingRecipient(r.SelectedApproverId, r.CurrentApprovalLevel)
                        : string.Empty,
                    CanBeEdited = r.Status == RequestStatus.Pending || r.Status == RequestStatus.Rejected || r.Status == RequestStatus.Approved,
                    CanBeCancelled = r.Status == RequestStatus.Pending || r.Status == RequestStatus.Approved,
                    IsPrinted = r.IsPrinted
                }).ToList(),

                ShiftChangeRequests = shiftChangeRequests.Select(s => new MyRequestItemViewModel
                {
                    RequestID = s.RequestID,
                    RequestType = "ShiftChange",
                    RequestDate = s.RequestDate,
                    EffectiveDate = s.EffectiveDate,
                    Details = $"From Shift {s.ShiftBefore} ({s.StartTimeBefore:hh\\:mm}-{s.EndTimeBefore:hh\\:mm}) to {s.RequestedShift} ({s.StartTimeAfter:hh\\:mm}-{s.EndTimeAfter:hh\\:mm})",
                    Reason = s.Reason ?? "-",
                    Status = s.Status,
                    PendingWith = s.Status == RequestStatus.Pending
                        ? GetPendingRecipient(s.SelectedApproverId, s.CurrentApprovalLevel)
                        : string.Empty,
                    CanBeEdited = s.Status == RequestStatus.Pending || s.Status == RequestStatus.Rejected || s.Status == RequestStatus.Approved,
                    CanBeCancelled = s.Status == RequestStatus.Pending || s.Status == RequestStatus.Approved,
                    IsPrinted = s.IsPrinted
                }).ToList(),

                AnnualLeaveRequests = annualLeaveRequests.Select(a => new MyRequestItemViewModel
                {
                    RequestID = a.RequestID,
                    RequestType = "AnnualLeave",
                    RequestDate = a.RequestDate,
                    EffectiveDate = a.StartDate,
                    EndDate = a.EndDate,
                    TotalDays = a.TotalDays,
                    Details = $"{a.StartDate:dd MMM} - {a.EndDate:dd MMM yyyy}",
                    Reason = a.LeaveType == LeaveType.Other ? a.OtherReason ?? "Other" : a.LeaveType.ToString(),
                    Status = a.Status,
                    PendingWith = a.Status == RequestStatus.Pending
                        ? GetPendingRecipient(a.Approval1ById, a.CurrentApprovalLevel, a.Approval1By?.FullName)
                        : string.Empty,
                    CanBeEdited = a.Status == RequestStatus.Pending || a.Status == RequestStatus.Rejected,
                    CanBeCancelled = a.Status == RequestStatus.Pending || a.Status == RequestStatus.Approved,
                    IsPrinted = a.IsPrinted
                }).ToList()
            };

            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelRequest(int requestId, string requestType)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Unauthorized();
            }
            RequestBase requestToCancel = null;
            if (requestType.Equals("Overtime", StringComparison.OrdinalIgnoreCase))
            {
                requestToCancel = await _context.OvertimeRequests.FindAsync(requestId);
            }
            else if (requestType.Equals("ShiftChange", StringComparison.OrdinalIgnoreCase))
            {
                requestToCancel = await _context.ShiftChangeRequests.FindAsync(requestId);
            }
            else if (requestType.Equals("AnnualLeave", StringComparison.OrdinalIgnoreCase))
            {
                requestToCancel = await _context.AnnualLeaveRequests.FindAsync(requestId);
            }
            else
            {
                return BadRequest("Invalid request type.");
            }
            if (requestToCancel == null || requestToCancel.EmployeeID != currentUserId)
            {
                return NotFound();
            }
            if (requestToCancel.Status == RequestStatus.Pending || requestToCancel.Status == RequestStatus.Approved)
            {
                requestToCancel.Status = RequestStatus.Canceled;
                requestToCancel.CurrentApprovalLevel = null;
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Request has been successfully cancelled.";
            }
            else
            {
                TempData["ErrorMessage"] = $"Request cannot be cancelled because its status is already '{requestToCancel.Status}'.";
            }

            return RedirectToAction(nameof(MyRequests));
        }
        [HttpGet]
        public async Task<IActionResult> EditOvertimeRequest(int id)
        {
            var request = await _context.OvertimeRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == id);
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (request == null || request.EmployeeID != currentUserId)
            {
                return NotFound();
            }
            var viewModel = new OvertimeRequestViewModel
            {
                RequestID = request.RequestID,
                EmployeeID = request.EmployeeID,
                EmployeeInfo = $"{request.Employee!.FullName} ({request.Employee.EmployeeID})",
                StartDate = request.OvertimeDate,
                EndDate = request.EndDate ?? request.OvertimeDate,
                StartTime = request.StartTime,
                EndTime = request.EndTime,
                Shift = request.Shift,
                Reason = request.Reason,
                OTClassification = request.OTClassification,
                ProjectNumber = request.ProjectNumber,
                ProjectName = request.ProjectName,
                LotSize = request.LotSize,
                SONumber = request.SONumber,
                TargetUPH = request.TargetUPH
            };
            ViewData["ReturnUrl"] = Url.Action(nameof(MyRequests), "Employee");
            PopulateOvertimeDropdowns(viewModel);
            return View("RequestOvertime", viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditOvertimeRequest(OvertimeRequestViewModel model)
        {
            var startDateTime = model.StartDate.Add(model.StartTime);
            var endDateTime = model.EndDate.Add(model.EndTime);

            if (endDateTime <= startDateTime)
            {
                ModelState.AddModelError("EndTime", "End date/time must be after start date/time.");
            }
            if (!IsCutoffDateValid(model.StartDate))
            {
                ModelState.AddModelError(nameof(model.StartDate), "Batas waktu pengajuan untuk tanggal ini telah lewat.");
            }

            if (!ModelState.IsValid)
            {
                var employeeForInfo = await _context.Employees.FindAsync(model.EmployeeID);
                if (employeeForInfo != null)
                {
                    model.EmployeeInfo = $"{employeeForInfo.FullName} ({employeeForInfo.EmployeeID})";
                }
                await PopulateApproverDropdownIfRequired(model, employeeForInfo!);
                PopulateOvertimeDropdowns(model);
                return View("RequestOvertime", model);
            }

            var requestToUpdate = await _context.OvertimeRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == model.RequestID);

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (requestToUpdate == null || requestToUpdate.EmployeeID != currentUserId || string.IsNullOrEmpty(currentUserId))
            {
                return NotFound();
            }

            if (requestToUpdate.Employee == null)
            {
                return StatusCode(500, "Employee data associated with the request could not be found.");
            }
            CompareAndLogChange(requestToUpdate.OvertimeDate.ToString("yyyy-MM-dd"), model.StartDate.ToString("yyyy-MM-dd"), "StartDate", requestToUpdate.RequestID, currentUserId, "Overtime");
            CompareAndLogChange(requestToUpdate.EndDate?.ToString("yyyy-MM-dd"), model.EndDate.ToString("yyyy-MM-dd"), "EndDate", requestToUpdate.RequestID, currentUserId, "Overtime");
            CompareAndLogChange(requestToUpdate.StartTime.ToString(@"hh\:mm"), model.StartTime.ToString(@"hh\:mm"), "StartTime", requestToUpdate.RequestID, currentUserId, "Overtime");
            CompareAndLogChange(requestToUpdate.EndTime.ToString(@"hh\:mm"), model.EndTime.ToString(@"hh\:mm"), "EndTime", requestToUpdate.RequestID, currentUserId, "Overtime");
            CompareAndLogChange(requestToUpdate.Reason, model.Reason, "Reason", requestToUpdate.RequestID, currentUserId, "Overtime");
            CompareAndLogChange(requestToUpdate.ProjectNumber, model.ProjectNumber, "ProjectNumber", requestToUpdate.RequestID, currentUserId, "Overtime");

            requestToUpdate.OvertimeDate = model.StartDate;
            requestToUpdate.EndDate = model.EndDate;
            requestToUpdate.StartTime = model.StartTime;
            requestToUpdate.EndTime = model.EndTime;
            requestToUpdate.Shift = model.Shift;
            requestToUpdate.Reason = model.Reason;
            requestToUpdate.OTClassification = model.OTClassification;
            requestToUpdate.ProjectNumber = model.ProjectNumber;
            requestToUpdate.ProjectName = model.ProjectName;
            requestToUpdate.LotSize = model.LotSize;
            requestToUpdate.SONumber = model.SONumber;
            requestToUpdate.TargetUPH = model.TargetUPH;
            requestToUpdate.IsRevised = true;
            requestToUpdate.IsPrinted = false;
            if (!string.IsNullOrEmpty(model.SelectedApproverId))
            {
                var selectedApprover = await _context.Employees.FindAsync(model.SelectedApproverId);
                if (selectedApprover != null)
                {
                    var finalApprover = await _approvalService.GetFinalApproverAsync(selectedApprover);

                    requestToUpdate.SelectedApproverId = finalApprover?.EmployeeID ?? selectedApprover.EmployeeID;
                    requestToUpdate.CurrentApprovalLevel = finalApprover?.Role ?? selectedApprover.Role;
                    requestToUpdate.Status = RequestStatus.Pending;
                }
            }
            else
            {
                var (status, approvalLevel) = GetNextApprovalStep(requestToUpdate.Employee.Department, requestToUpdate.Employee.Role, "Overtime");
                requestToUpdate.Status = status;
                requestToUpdate.CurrentApprovalLevel = approvalLevel;
            }
            requestToUpdate.DeptMgrApprovedByID = null;
            requestToUpdate.DeptMgrApprovalDate = null;
            requestToUpdate.OMApprovedByID = null;
            requestToUpdate.OMApprovalDate = null;
            requestToUpdate.ApprovedBy = null;
            requestToUpdate.ApprovalDate = null;
            requestToUpdate.LastNotifiedUtc = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            await SendApprovalNotificationAsync(requestToUpdate.CurrentApprovalLevel, requestToUpdate.Employee, "Overtime", isRevised: true, selectedApproverId: requestToUpdate.SelectedApproverId);

            TempData["SuccessMessage"] = "Overtime request has been revised and resubmitted successfully.";
            return RedirectToAction("MyRequests");
        }
        [HttpGet]
        public async Task<IActionResult> EditShiftChangeRequest(int id)
        {
            var request = await _context.ShiftChangeRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == id);
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (request == null || request.EmployeeID != currentUserId)
            {
                return NotFound();
            }
            var viewModel = new ShiftChangeRequestViewModel
            {
                RequestID = request.RequestID,
                EmployeeInfo = $"{request.Employee!.FullName} ({request.Employee.EmployeeID})",
                ShiftBefore = request.ShiftBefore,
                StartTimeBefore = request.StartTimeBefore,
                EndTimeBefore = request.EndTimeBefore,
                RequestedShift = request.RequestedShift,
                StartTimeAfter = request.StartTimeAfter,
                EndTimeAfter = request.EndTimeAfter,
                EffectiveDate = request.EffectiveDate,
                Reason = request.Reason
            };
            ViewData["ReturnUrl"] = Url.Action(nameof(MyRequests), "Employee");
            PopulateShiftChangeDropdowns(viewModel);
            return View("RequestChangeShift", viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditShiftChangeRequest(ShiftChangeRequestViewModel model)
        {
            if (!IsCutoffDateValid(model.EffectiveDate))
            {
                ModelState.AddModelError(nameof(model.EffectiveDate), "Batas waktu pengajuan untuk tanggal ini telah lewat. Request tidak bisa dipindahkan ke tanggal ini.");
            }
            if (!ModelState.IsValid || model.EndTimeAfter <= model.StartTimeAfter)
            {

                PopulateShiftChangeDropdowns(model);
                return View("RequestChangeShift", model);
            }
            var requestToUpdate = await _context.ShiftChangeRequests
                .Include(r => r.Employee) 
                .FirstOrDefaultAsync(r => r.RequestID == model.RequestID);
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (requestToUpdate == null || requestToUpdate.EmployeeID != currentUserId || string.IsNullOrEmpty(currentUserId))
            {
                return NotFound();
            }
            CompareAndLogChange(requestToUpdate.EffectiveDate.ToString("yyyy-MM-dd"), model.EffectiveDate.ToString("yyyy-MM-dd"), "EffectiveDate", requestToUpdate.RequestID, currentUserId, "ShiftChange");
            CompareAndLogChange(requestToUpdate.Reason, model.Reason, "Reason", requestToUpdate.RequestID, currentUserId, "ShiftChange");
            requestToUpdate.ShiftBefore = model.ShiftBefore;
            requestToUpdate.StartTimeBefore = model.StartTimeBefore;
            requestToUpdate.EndTimeBefore = model.EndTimeBefore;
            requestToUpdate.RequestedShift = model.RequestedShift;
            requestToUpdate.StartTimeAfter = model.StartTimeAfter;
            requestToUpdate.EndTimeAfter = model.EndTimeAfter;
            requestToUpdate.EffectiveDate = model.EffectiveDate;
            requestToUpdate.Reason = model.Reason;
            requestToUpdate.IsRevised = true;
            requestToUpdate.IsPrinted = false;
            var (status, approvalLevel) = GetNextApprovalStep(requestToUpdate.Employee.Department, requestToUpdate.Employee.Role, "ShiftChange");
            requestToUpdate.Status = status;
            requestToUpdate.CurrentApprovalLevel = approvalLevel;
            requestToUpdate.DeptMgrApprovedByID = null; 
            requestToUpdate.DeptMgrApprovalDate = null;
            requestToUpdate.OMApprovedByID = null;
            requestToUpdate.OMApprovalDate = null;
            requestToUpdate.ApprovedBy = null;
            requestToUpdate.ApprovalDate = null;
            requestToUpdate.LastNotifiedUtc = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            await SendApprovalNotificationAsync(approvalLevel, requestToUpdate.Employee, "Shift Change", isRevised: true);
            TempData["SuccessMessage"] = "Shift Change request has been revised and resubmitted successfully.";
            return RedirectToAction("MyRequests");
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
        private void CompareAndLogChange(string? oldValue, string? newValue, string fieldName, int requestId, string changerId, string requestType)
        {
            if (oldValue != newValue)
            {
                var history = new RequestEditHistory
                {
                    RequestId = requestId,
                    RequestType = requestType, 
                    FieldName = fieldName,
                    OldValue = oldValue,
                    NewValue = newValue,
                    ChangedByEmployeeId = changerId,
                    ChangeTimestampUtc = DateTime.UtcNow
                };
                _context.RequestEditHistories.Add(history);
            }
        }

        #region Private Helper Methods
        private async Task PopulateApproverDropdownIfRequired(dynamic viewModel, Employee employee)
        {
            bool isProgramStaff = employee.Department == "Program/PPIC" && employee.Role == "Staff";
            bool isAdminClerk = employee.Department == "Operational" && employee.Role == "Clerk";

            if (isProgramStaff || isAdminClerk)
            {
                viewModel.ShowApproverSelection = true;
                var approverRoles = new[] {
                    AppRoles.AsstManagerProgram,
                    AppRoles.ManagerProgram,
                    AppRoles.AsstPlanningManager,
                    AppRoles.PlanningManager,
                    AppRoles.OperationalManager
                };

                var approvers = await _context.Employees
                    .Where(e => approverRoles.Contains(e.Role) && e.IsActive)
                    .OrderBy(e => e.FullName)
                    .Select(a => new SelectListItem
                    {
                        Value = a.EmployeeID,
                        Text = $"{a.FullName} ({a.Role})"
                    }).ToListAsync();

                viewModel.AvailableApprovers = approvers;

                if (!string.IsNullOrEmpty(employee.ReportsToEmployeeID))
                {
                    viewModel.SelectedApproverId = employee.ReportsToEmployeeID;
                }
            }
            else
            {
                viewModel.ShowApproverSelection = false;
            }
        }
        private (TimeSpan Start, TimeSpan End) GetShiftTimes(string? shift)
        {
            return shift switch
            {
                "1" => (new TimeSpan(7, 0, 0), new TimeSpan(16, 0, 0)),
                "2" => (new TimeSpan(16, 0, 0), new TimeSpan(23, 59, 0)),
                "3" => (new TimeSpan(0, 0, 0), new TimeSpan(7, 0, 0)),
                _ => (new TimeSpan(0, 0, 0), new TimeSpan(0, 0, 0))
            };
        }
        private void PopulateOvertimeDropdowns(OvertimeRequestViewModel? model = null)
        {
            ViewBag.Shifts = new SelectList(AppRoles.Shifts, model?.Shift);
            ViewBag.OTClassifications = new SelectList(AppRoles.OTClassifications, model?.OTClassification);
        }
        private void PopulateShiftChangeDropdowns(ShiftChangeRequestViewModel? model = null)
        {
            ViewBag.ShiftOptions = new SelectList(AppRoles.Shifts, model?.RequestedShift);
        }
        private bool IsCutoffDateValid(DateTime requestDate)
        {
            var today = DateTime.Now; 
            DateTime cutoffDate;
            if (requestDate.Day >= 1 && requestDate.Day <= 10)
            {
                cutoffDate = new DateTime(requestDate.Year, requestDate.Month, 12);
            }
            else if (requestDate.Day >= 11 && requestDate.Day <= 20)
            {
                cutoffDate = new DateTime(requestDate.Year, requestDate.Month, 22);
            }
            else 
            {
                var firstOfRequestMonth = new DateTime(requestDate.Year, requestDate.Month, 1);
                cutoffDate = firstOfRequestMonth.AddMonths(1);
            }
            return today.Date <= cutoffDate.Date;
        }

        public static (RequestStatus Status, string ApprovalLevel) GetNextApprovalStep(string? department, string? role, string requestType)
        {
            if (department == "HR" || department == "Operational" || department == "Facility")
            {
                return (RequestStatus.Pending, AppRoles.OperationalManager);
            }

            var managerRolesDirectToOM = new HashSet<string> {
                AppRoles.AsstManager,
                AppRoles.ProdManager,
                AppRoles.EngProcessManager,
                AppRoles.ManagerFacility,
                AppRoles.AsstQAManager,
                AppRoles.QAManager,
                AppRoles.AsstTestingManager,
                AppRoles.TestingManager,
                AppRoles.AsstEquipmentManager,
                AppRoles.EquipmentManager,
                AppRoles.ManagerProgram,
                AppRoles.SnrProgramManager
            };
            if (requestType == "Overtime")
            {
                if (role != null && managerRolesDirectToOM.Contains(role))
                {
                    return (RequestStatus.Pending, AppRoles.OperationalManager);
                }
            }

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
                ("Engineering Process", var r) when new[] { "SeniorEngineer", "ExecutiveEngineer" }.Contains(r ?? "") => AppRoles.AsstManager,
                ("Engineering Process", _) => AppRoles.EngProcessManager,
                ("Production SMT", _) or ("Production BE", _) or ("Sub-Store", _) => AppRoles.ProdManager,
                ("Quality", _) => AppRoles.QAManager,
                ("Testing", _) => AppRoles.TestingManager,
                ("Equipment", _) => AppRoles.EquipmentManager,
                ("Program/PPIC", _) => AppRoles.ManagerProgram,
                ("Facility", _) => AppRoles.ManagerFacility,
                _ => AppRoles.OperationalManager
            };

            return (RequestStatus.Pending, level);
        }
        #endregion

        #region Annual Leave Request
        [HttpGet]
        [Authorize(Policy = "IsEmployee")]
        public async Task<IActionResult> RequestAnnualLeave()
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId)) return Unauthorized();
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return NotFound();
            var lastLeave = await _context.AnnualLeaveRequests
                .Where(r => r.EmployeeID == employeeId && r.Status == RequestStatus.Approved)
                .OrderByDescending(r => r.EndDate)
                .FirstOrDefaultAsync();
            var viewModel = new AnnualLeaveRequestViewModel
            {
                EmployeeID = employee.EmployeeID,
                FullName = employee.FullName,
                Position = employee.Position ?? "N/A",
                Department = employee.Department ?? "N/A",
                JoinDate = employee.JoinDate,
                LastLeaveDate = lastLeave?.EndDate,
                ShowApproverDropdown = false
            };
            var requesterRole = User.FindFirstValue(ClaimTypes.Role);
            var rolesThatNeedChooser = new[] { "Technician", "AsstEngineer" };
            if (rolesThatNeedChooser.Contains(requesterRole))
            {
                viewModel.ShowApproverDropdown = true;
                var approverRoles = new[] { "Engineer", "SeniorEngineer", "ExecutiveEngineer" };
                var approvers = await _context.Employees
                    .Where(e => approverRoles.Contains(e.Role) && e.IsActive)
                    .OrderBy(e => e.FullName)
                    .ToListAsync();
                viewModel.AvailableApprovers = approvers.Select(a => new SelectListItem
                {
                    Value = a.EmployeeID,
                    Text = a.FullName
                });
            }
            ViewData["ReturnUrl"] = Url.Action(nameof(MyRequests), "Employee");
            return View(viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "IsEmployee")]
        public async Task<IActionResult> RequestAnnualLeave(AnnualLeaveRequestViewModel model)
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId)) return Unauthorized();
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return Unauthorized();
            var requesterRole = User.FindFirstValue(ClaimTypes.Role);
            var rolesThatNeedChooser = new[] { "Technician", "AsstEngineer" };
            if (rolesThatNeedChooser.Contains(requesterRole) && string.IsNullOrEmpty(model.SelectedApprover1Id))
            {
                ModelState.AddModelError(nameof(model.SelectedApprover1Id), "Anda harus memilih atasan (Approval 1).");
            }
            if (model.EndDate < model.StartDate)
            {
                ModelState.AddModelError("EndDate", "Tanggal akhir tidak boleh sebelum tanggal mulai.");
            }
            if (model.LeaveType == LeaveType.Other && string.IsNullOrWhiteSpace(model.OtherReason))
            {
                ModelState.AddModelError("OtherReason", "Harap sebutkan alasan untuk pilihan 'Dan lain-lain'.");
            }
            if (ModelState.IsValid)
            {
                var request = new AnnualLeaveRequest
                {
                    EmployeeID = employeeId,
                    RequestorID = employeeId,
                    RequestDate = DateTime.Now,
                    StartDate = model.StartDate,
                    EndDate = model.EndDate,
                    TotalDays = model.TotalDays,
                    LeaveType = model.LeaveType,
                    LeaveSession = model.LeaveSession,
                    OtherReason = model.LeaveType == LeaveType.Other ? model.OtherReason : null,
                    Approval1ById = rolesThatNeedChooser.Contains(requesterRole) ? model.SelectedApprover1Id : null
                };
                if (rolesThatNeedChooser.Contains(requesterRole ?? string.Empty))
                {
                    request.Status = RequestStatus.Pending;
                    request.CurrentApprovalLevel = null;
                    var approver1 = await _context.Employees.FindAsync(request.Approval1ById);
                    if (approver1 != null && !string.IsNullOrEmpty(approver1.Email))
                    {
                        var subject = $"New Annual Leave Request from {employee.FullName}";
                        var dashboardUrl = _configuration.GetValue<string>("AppBaseUrl") ?? "https://localhost:7076";
                        var message = $@"
                                    <p>A new annual leave request from {employee.FullName} ({employee.EmployeeID}) requires your approval.</p>
                                    <p>Please check the approval dashboard by clicking the button below:</p>
                                    <a href='{dashboardUrl}' style='display: inline-block; padding: 10px 15px; font-size: 14px; font-weight: bold; color: white; background-color: #007bff; text-decoration: none; border-radius: 5px;'>
                                        Buka Dashboard Approval
                                    </a>";
                        await _emailService.SendEmailAsync(approver1.Email, subject, message, bccEmail: employee.Email);
                    }
                }
                else
                {
                    string nextApprovalLevel;
                    var managerRolesForOMApproval = new List<string>
                {
                    AppRoles.AsstManager, AppRoles.ProdManager, AppRoles.EngProcessManager,
                    AppRoles.ManagerFacility, AppRoles.QAManager, AppRoles.TestingManager,
                    AppRoles.EquipmentManager, AppRoles.AsstManagerProgram, AppRoles.ManagerProgram
                };
                    if (managerRolesForOMApproval.Contains(requesterRole ?? string.Empty))
                    {
                        nextApprovalLevel = AppRoles.OperationalManager;
                    }
                    else
                    {
                        (_, nextApprovalLevel) = GetNextApprovalStep(employee.Department, employee.Role, "AnnualLeave");
                    }
                    request.Status = RequestStatus.Pending;
                    request.CurrentApprovalLevel = nextApprovalLevel;
                    await SendApprovalNotificationAsync(nextApprovalLevel, employee, "Annual Leave", isRevised: false);
                }
                _context.Add(request);
                await _context.SaveChangesAsync();
                var approverName = await GetApproverNameAsync(request);
                TempData["SweetAlert"] = "Success";
                TempData["SweetTitle"] = "Pengajuan Terkirim! ✈️";
                TempData["SweetMessage"] = $"Permintaan cuti Anda dari <b>{model.StartDate:dd MMM}</b> s/d <b>{model.EndDate:dd MMM yyyy}</b> telah dikirim ke <b>{approverName}</b> untuk persetujuan.";
                return RedirectToAction(nameof(MyRequests));
            }
            if (rolesThatNeedChooser.Contains(requesterRole))
            {
                model.ShowApproverDropdown = true;
                var approverRoles = new[] { "Engineer", "SeniorEngineer", "ExecutiveEngineer" };
                var approvers = await _context.Employees
                    .Where(e => approverRoles.Contains(e.Role) && e.IsActive)
                    .OrderBy(e => e.FullName)
                    .ToListAsync();
                model.AvailableApprovers = approvers.Select(a => new SelectListItem { Value = a.EmployeeID, Text = a.FullName });
            }
            model.EmployeeID = employee.EmployeeID;
            model.FullName = employee.FullName;
            model.Position = employee.Position ?? "N/A";
            model.Department = employee.Department ?? "N/A";
            model.JoinDate = employee.JoinDate;
            return View(model);
        }
        private async Task<string> GetApproverNameAsync(AnnualLeaveRequest request)
        {
            if (!string.IsNullOrEmpty(request.Approval1ById))
            {
                var approver = await _context.Employees.FindAsync(request.Approval1ById);
                return approver?.FullName ?? "Atasan yang Dipilih";
            }
            if (!string.IsNullOrEmpty(request.CurrentApprovalLevel))
            {
                return request.CurrentApprovalLevel.Replace("Manager", " Manager");
            }
            return "Atasan Langsung"; 
        }
        [HttpGet]
        [Authorize(Policy = "IsEmployee")]
        public async Task<IActionResult> EditAnnualLeaveRequest(int id)
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var request = await _context.AnnualLeaveRequests
                .FirstOrDefaultAsync(r => r.RequestID == id && r.EmployeeID == employeeId);
            if (request == null)
            {
                return NotFound();
            }
            if (request.Status != RequestStatus.Pending && request.Status != RequestStatus.Rejected)
            {
                TempData["ErrorMessage"] = "This request cannot be edited as it has already been processed.";
                return RedirectToAction(nameof(MyRequests));
            }
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return NotFound();
            var viewModel = new AnnualLeaveRequestViewModel
            {
                RequestID = request.RequestID,
                EmployeeID = employee.EmployeeID,
                FullName = employee.FullName,
                Position = employee.Position ?? "N/A",
                Department = employee.Department ?? "N/A",
                JoinDate = employee.JoinDate,
                StartDate = request.StartDate,
                EndDate = request.EndDate,
                TotalDays = request.TotalDays,
                LeaveSession = request.LeaveSession,
                LeaveType = request.LeaveType,
                OtherReason = request.OtherReason,
                SelectedApprover1Id = request.Approval1ById,
                ShowApproverDropdown = false
            };
            var requesterRole = User.FindFirstValue(ClaimTypes.Role);
            var rolesThatNeedChooser = new[] { "Technician", "AsstEngineer" };
            if (rolesThatNeedChooser.Contains(requesterRole))
            {
                viewModel.ShowApproverDropdown = true;
                var approverRoles = new[] { "Engineer", "SeniorEngineer", "ExecutiveEngineer" };
                var approvers = await _context.Employees
                    .Where(e => approverRoles.Contains(e.Role) && e.IsActive)
                    .OrderBy(e => e.FullName)
                    .ToListAsync();
                viewModel.AvailableApprovers = approvers.Select(a => new SelectListItem { Value = a.EmployeeID, Text = a.FullName });
            }
            return View("RequestAnnualLeave", viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "IsEmployee")]
        public async Task<IActionResult> EditAnnualLeaveRequest(AnnualLeaveRequestViewModel model)
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var requestToUpdate = await _context.AnnualLeaveRequests
                .FirstOrDefaultAsync(r => r.RequestID == model.RequestID && r.EmployeeID == employeeId);
            if (requestToUpdate == null)
            {
                return NotFound();
            }
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null) return Unauthorized();

            var requesterRole = User.FindFirstValue(ClaimTypes.Role);
            var rolesThatNeedChooser = new[] { "Technician", "AsstEngineer" };
            if (rolesThatNeedChooser.Contains(requesterRole) && string.IsNullOrEmpty(model.SelectedApprover1Id))
            {
                ModelState.AddModelError(nameof(model.SelectedApprover1Id), "Anda harus memilih atasan (Approval 1).");
            }
            if (ModelState.IsValid)
            {
                requestToUpdate.StartDate = model.StartDate;
                requestToUpdate.EndDate = model.EndDate;
                requestToUpdate.TotalDays = model.TotalDays;
                requestToUpdate.LeaveSession = model.LeaveSession;
                requestToUpdate.LeaveType = model.LeaveType;
                requestToUpdate.OtherReason = model.LeaveType == LeaveType.Other ? model.OtherReason : null;
                requestToUpdate.Approval1ById = rolesThatNeedChooser.Contains(requesterRole) ? model.SelectedApprover1Id : null;
                requestToUpdate.IsRevised = true; 
                if (rolesThatNeedChooser.Contains(requesterRole))
                {
                    requestToUpdate.Status = RequestStatus.Pending;
                    requestToUpdate.CurrentApprovalLevel = null;
                    var approver1 = await _context.Employees.FindAsync(requestToUpdate.Approval1ById);
                    if (approver1 != null && !string.IsNullOrEmpty(approver1.Email))
                    {
                        var subject = $"REVISED Annual Leave Request from {employee.FullName}";
                        var dashboardUrl = _configuration.GetValue<string>("AppBaseUrl") ?? "https://localhost:7076";
                        var message = $@"
                                    <p>A revised annual leave request from {employee.FullName} requires your approval.</p>
                                    <p>Please check the approval dashboard by clicking the button below:</p>
                                    <a href='{dashboardUrl}' style='display: inline-block; padding: 10px 15px; font-size: 14px; font-weight: bold; color: white; background-color: #007bff; text-decoration: none; border-radius: 5px;'>
                                        Buka Dashboard Approval
                                    </a>";
                        await _emailService.SendEmailAsync(approver1.Email, subject, message);
                    }
                }
                else
                {
                    var (status, approvalLevel) = GetNextApprovalStep(employee.Department, employee.Role, "AnnualLeave");
                    requestToUpdate.Status = status;
                    requestToUpdate.CurrentApprovalLevel = approvalLevel;
                    await SendApprovalNotificationAsync(approvalLevel, employee, "Annual Leave", isRevised: true);
                }
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Permintaan cuti berhasil diperbarui dan diajukan ulang.";
                return RedirectToAction(nameof(MyRequests));
            }
            if (rolesThatNeedChooser.Contains(requesterRole))
            {
                model.ShowApproverDropdown = true;
            }
            return View("RequestAnnualLeave", model);
        }
    }
}
#endregion