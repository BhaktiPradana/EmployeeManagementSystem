using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using EmployeeManagementApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
namespace EmployeeManagementApp.Controllers
{
    [Authorize(Roles = "HR Staff,HR Manager,Clerk")]
    public class HRController : Controller          
    {
        private readonly ApplicationDbContext _context;
        private readonly IOvertimePdfService _overtimePdfService;
        private readonly IShiftChangePdfService _shiftChangePdfService;
        private readonly IOvertimeExcelService _overtimeExcelService;
        private readonly IShiftChangeExcelService _shiftChangeExcelService;
        private readonly IAnnualLeavePdfService _annualLeavePdfService;
        public HRController(ApplicationDbContext context,
                            IOvertimePdfService overtimePdfService,
                            IShiftChangePdfService shiftChangePdfService,
                            IOvertimeExcelService overtimeExcelService,
                            IShiftChangeExcelService shiftChangeExcelService,
                            IAnnualLeavePdfService annualLeavePdfService)
        {
            _context = context;
            _overtimePdfService = overtimePdfService;
            _shiftChangePdfService = shiftChangePdfService;
            _overtimeExcelService = overtimeExcelService;
            _shiftChangeExcelService = shiftChangeExcelService;
            _annualLeavePdfService = annualLeavePdfService;
        }
        [HttpGet]
        public async Task<IActionResult> AllRequests(
            string? department = null,
            string? employeeName = null,
            DateTime? startDate = null,
            DateTime? endDate = null)
        {
            var allOvertimesQuery = _context.OvertimeRequests
                .Where(r => r.Status == RequestStatus.Approved)
                .Include(r => r.Employee)
                .AsNoTracking();

            var allShiftChangesQuery = _context.ShiftChangeRequests
                .Where(r => r.Status == RequestStatus.Approved)
                .Include(r => r.Employee)
                .AsNoTracking();

            var allAnnualLeavesQuery = _context.AnnualLeaveRequests
                .Where(r => r.Status == RequestStatus.Approved)
                .Include(r => r.Employee)
                .AsNoTracking();
            if (!string.IsNullOrEmpty(department) && department != "All")
            {
                allOvertimesQuery = allOvertimesQuery.Where(r => r.Employee.Department == department);
                allShiftChangesQuery = allShiftChangesQuery.Where(r => r.Employee.Department == department);
                allAnnualLeavesQuery = allAnnualLeavesQuery.Where(r => r.Employee.Department == department);

                ViewData["Title"] = $"Requests Department {department}";
                ViewData["HistoryTitle"] = $"Riwayat Sudah Dicetak Department {department}";
            }
            else
            {
                ViewData["Title"] = "All Employee Requests";
                ViewData["HistoryTitle"] = "Riwayat Sudah Dicetak (All Departments)";
            }
            if (!string.IsNullOrEmpty(employeeName))
            {
                allOvertimesQuery = allOvertimesQuery.Where(r => r.Employee.FullName.Contains(employeeName));
                allShiftChangesQuery = allShiftChangesQuery.Where(r => r.Employee.FullName.Contains(employeeName));
                allAnnualLeavesQuery = allAnnualLeavesQuery.Where(r => r.Employee.FullName.Contains(employeeName));
            }
            if (startDate.HasValue)
            {
                allOvertimesQuery = allOvertimesQuery.Where(r => r.OvertimeDate >= startDate.Value);
                allShiftChangesQuery = allShiftChangesQuery.Where(r => r.EffectiveDate >= startDate.Value);
                allAnnualLeavesQuery = allAnnualLeavesQuery.Where(r => r.StartDate >= startDate.Value);
            }
            if (endDate.HasValue)
            {
                allOvertimesQuery = allOvertimesQuery.Where(r => r.OvertimeDate <= endDate.Value);
                allShiftChangesQuery = allShiftChangesQuery.Where(r => r.EffectiveDate <= endDate.Value);
                allAnnualLeavesQuery = allAnnualLeavesQuery.Where(r => r.EndDate <= endDate.Value);
            }
            var allOvertimes = await allOvertimesQuery.ToListAsync();
            var allShiftChanges = await allShiftChangesQuery.ToListAsync();
            var allAnnualLeaves = await allAnnualLeavesQuery.ToListAsync();
            var unprintedItems = new List<UnprintedRequestViewModel>();

            unprintedItems.AddRange(allOvertimes
                .Where(r => !r.IsPrinted)
                .Select(r => new UnprintedRequestViewModel
                {
                    RequestId = r.RequestID,
                    RequestType = "Overtime",
                    Date = r.OvertimeDate,
                    Employee = r.Employee,
                    Reason = r.Reason,
                    IsRevised = r.IsRevised
                }));

            unprintedItems.AddRange(allShiftChanges
                .Where(r => !r.IsPrinted)
                .Select(r => new UnprintedRequestViewModel
                {
                    RequestId = r.RequestID,
                    RequestType = "Shift Change",
                    Date = r.EffectiveDate,
                    Employee = r.Employee,
                    Reason = r.Reason,
                    IsRevised = r.IsRevised
                }));

            unprintedItems.AddRange(allAnnualLeaves
                .Where(r => !r.IsPrinted)
                .Select(r => new UnprintedRequestViewModel
                {
                    RequestId = r.RequestID,
                    RequestType = "Annual Leave",
                    Date = r.StartDate,
                    Employee = r.Employee,
                    Reason = r.LeaveType.ToString(),
                    IsRevised = false
                }));

            var sortedUnprintedRequests = unprintedItems.OrderBy(item => item.Date).ToList();
            var printedOvertimes = allOvertimes.Where(r => r.IsPrinted).ToList();
            var printedShiftChanges = allShiftChanges.Where(r => r.IsPrinted).ToList();
            var printedAnnualLeaves = allAnnualLeaves.Where(r => r.IsPrinted).ToList();

            var newPrintedOvertimes = printedOvertimes.Where(r => !r.IsRevised).ToList();
            var revisedPrintedOvertimes = printedOvertimes.Where(r => r.IsRevised).ToList();
            var newPrintedShiftChanges = printedShiftChanges.Where(r => !r.IsRevised).ToList();
            var revisedPrintedShiftChanges = printedShiftChanges.Where(r => r.IsRevised).ToList();

            var groupedNewOvertimes = newPrintedOvertimes
                .GroupBy(r => new { r.Employee.Department, r.OvertimeDate.Date })
                .Select(g => new GroupedOvertimeRequest
                {
                    Department = g.Key.Department,
                    OvertimeDate = g.Key.Date,
                    Requests = g.OrderBy(req => req.Employee.FullName).ToList()
                })
                .OrderByDescending(g => g.OvertimeDate);

            var groupedRevisedOvertimes = revisedPrintedOvertimes
                .GroupBy(r => new { r.Employee.Department, r.OvertimeDate.Date })
                .Select(g => new GroupedOvertimeRequest
                {
                    Department = g.Key.Department,
                    OvertimeDate = g.Key.Date,
                    Requests = g.OrderBy(req => req.Employee.FullName).ToList()
                })
                .OrderByDescending(g => g.OvertimeDate);

            var groupedNewShiftChanges = newPrintedShiftChanges
                .GroupBy(r => new { r.Employee.Department, r.EffectiveDate.Date })
                .Select(g => new GroupedShiftChangeRequest
                {
                    Department = g.Key.Department,
                    EffectiveDate = g.Key.Date,
                    Requests = g.OrderBy(req => req.Employee.FullName).ToList()
                })
                .OrderByDescending(g => g.EffectiveDate);

            var groupedRevisedShiftChanges = revisedPrintedShiftChanges
                .GroupBy(r => new { r.Employee.Department, r.EffectiveDate.Date })
                .Select(g => new GroupedShiftChangeRequest
                {
                    Department = g.Key.Department,
                    EffectiveDate = g.Key.Date,
                    Requests = g.OrderBy(req => req.Employee.FullName).ToList()
                })
                .OrderByDescending(g => g.EffectiveDate);

            var groupedPrintedAnnualLeaves = printedAnnualLeaves
                .GroupBy(r => new { r.Employee.Department, r.StartDate.Date })
                .Select(g => new GroupedAnnualLeaveRequest
                {
                    Department = g.Key.Department,
                    LeaveDate = g.Key.Date,
                    Requests = g.OrderBy(req => req.Employee.FullName).ToList()
                })
                .OrderByDescending(g => g.LeaveDate);
            var viewModel = new AllRequestsViewModel
            {
                UnprintedRequests = sortedUnprintedRequests,
                GroupedNewOvertimeRequests = groupedNewOvertimes.ToLookup(g => g.Department),
                GroupedRevisedOvertimeRequests = groupedRevisedOvertimes.ToLookup(g => g.Department),
                GroupedNewShiftChangeRequests = groupedNewShiftChanges.ToLookup(g => g.Department),
                GroupedRevisedShiftChangeRequests = groupedRevisedShiftChanges.ToLookup(g => g.Department),
                GroupedAnnualLeaveRequests = groupedPrintedAnnualLeaves.ToLookup(g => g.Department),
                AvailableDepartments = AppRoles.AllDepartments,
                SelectedDepartment = department ?? "All"
            };
            ViewData["EmployeeNameFilter"] = employeeName;
            ViewData["StartDateFilter"] = startDate?.ToString("yyyy-MM-dd");
            ViewData["EndDateFilter"] = endDate?.ToString("yyyy-MM-dd");

            return View(viewModel);
        }
        #region Helper Methods to Mark as Printed
        private async Task MarkOvertimeAsPrintedAsync(List<int> requestIds)
        {
            var requestsToUpdate = await _context.OvertimeRequests.Where(r => requestIds.Contains(r.RequestID)).ToListAsync();
            foreach (var request in requestsToUpdate) { request.IsPrinted = true; }
            await _context.SaveChangesAsync();
        }
        private async Task MarkShiftChangeAsPrintedAsync(List<int> requestIds)
        {
            var requestsToUpdate = await _context.ShiftChangeRequests.Where(r => requestIds.Contains(r.RequestID)).ToListAsync();
            foreach (var request in requestsToUpdate) { request.IsPrinted = true; }
            await _context.SaveChangesAsync();
        }
        private async Task MarkAnnualLeaveAsPrintedAsync(List<int> requestIds)
        {
            var requestsToUpdate = await _context.AnnualLeaveRequests.Where(r => requestIds.Contains(r.RequestID)).ToListAsync();
            foreach (var request in requestsToUpdate) { request.IsPrinted = true; }
            await _context.SaveChangesAsync();
        }
        #endregion
        #region User Activation
        [HttpGet]
        [Authorize(Policy = "IsHRGroup")]
        public async Task<IActionResult> UserActivation()
        {
            var inactiveUsers = await _context.Employees.Where(e => !e.IsActive).OrderBy(e => e.FullName).ToListAsync();
            return View(inactiveUsers);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Policy = "IsHRGroup")]
        public async Task<IActionResult> ActivateUser(string employeeId)
        {
            if (string.IsNullOrEmpty(employeeId)) return BadRequest();
            var userToActivate = await _context.Employees.FindAsync(employeeId);
            if (userToActivate != null)
            {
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
        #endregion
        #region Correction Actions
        [HttpGet]
        public async Task<IActionResult> CorrectOvertimeRequest(int id)
        {
            var request = await _context.OvertimeRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == id);
            if (request == null || request.Employee == null)
            {
                return NotFound();
            }
            var viewModel = new OvertimeRequestViewModel
            {
                RequestID = request.RequestID,
                EmployeeID = request.EmployeeID,
                EmployeeInfo = $"{request.Employee.FullName} ({request.Employee.EmployeeID})",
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
            ViewData["ReturnUrl"] = Url.Action(nameof(AllRequests), "HR");
            ViewData["Title"] = "Correct Overtime Request Data";
            return View("~/Views/Employee/RequestOvertime.cshtml", viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CorrectOvertimeRequest(OvertimeRequestViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("~/Views/Employee/RequestOvertime.cshtml", model);
            }
            var requestInDb = await _context.OvertimeRequests.FindAsync(model.RequestID);
            if (requestInDb == null)
            {
                return NotFound();
            }
            var changerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(changerId))
            {
                return Unauthorized();
            }
            CompareAndLogChange(requestInDb.OvertimeDate.ToString("yyyy-MM-dd"), model.StartDate.ToString("yyyy-MM-dd"), "StartDate", model.RequestID, changerId, "Overtime");
            CompareAndLogChange(requestInDb.EndDate?.ToString("yyyy-MM-dd"), model.EndDate.ToString("yyyy-MM-dd"), "EndDate", model.RequestID, changerId, "Overtime");
            CompareAndLogChange(requestInDb.Reason, model.Reason, "Reason", model.RequestID, changerId, "Overtime");
            CompareAndLogChange(requestInDb.Shift, model.Shift, "Shift", model.RequestID, changerId, "Overtime");
            requestInDb.Reason = model.Reason;
            requestInDb.Shift = model.Shift;
            requestInDb.OvertimeDate = model.StartDate;
            requestInDb.EndDate = model.EndDate;
            requestInDb.StartTime = model.StartTime;
            requestInDb.EndTime = model.EndTime;
            requestInDb.IsRevised = true;
            requestInDb.IsPrinted = false;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Request data has been successfully corrected and returned to the printing queue.";
            return RedirectToAction("AllRequests");
        }
        [HttpGet]
        public async Task<IActionResult> CorrectShiftChangeRequest(int id)
        {
            var request = await _context.ShiftChangeRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == id);
            if (request == null || request.Employee == null)
            {
                return NotFound();
            }
            var viewModel = new ShiftChangeRequestViewModel
            {
                RequestID = request.RequestID,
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
            ViewData["ReturnUrl"] = Url.Action(nameof(AllRequests), "HR");
            ViewData["Title"] = "Correct Shift Change Request Data";
            return View("~/Views/Employee/RequestChangeShift.cshtml", viewModel);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CorrectShiftChangeRequest(ShiftChangeRequestViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View("~/Views/Employee/RequestChangeShift.cshtml", model);
            }
            var requestInDb = await _context.ShiftChangeRequests.FindAsync(model.RequestID);
            if (requestInDb == null)
            {
                return NotFound();
            }
            var changerId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(changerId))
            {
                return Unauthorized();
            }
            CompareAndLogChange(requestInDb.EffectiveDate.ToString("yyyy-MM-dd"), model.EffectiveDate.ToString("yyyy-MM-dd"), "EffectiveDate", model.RequestID, changerId, "ShiftChange");
            CompareAndLogChange(requestInDb.Reason, model.Reason, "Reason", model.RequestID, changerId, "ShiftChange");
            requestInDb.ShiftBefore = model.ShiftBefore;
            requestInDb.StartTimeBefore = model.StartTimeBefore;
            requestInDb.EndTimeBefore = model.EndTimeBefore;
            requestInDb.RequestedShift = model.RequestedShift;
            requestInDb.StartTimeAfter = model.StartTimeAfter;
            requestInDb.EndTimeAfter = model.EndTimeAfter;
            requestInDb.EffectiveDate = model.EffectiveDate;
            requestInDb.Reason = model.Reason;
            requestInDb.IsRevised = true;
            requestInDb.IsPrinted = false;
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Shift Change Request data has been successfully corrected and returned to the printing queue.";
            return RedirectToAction("AllRequests");
        }
        private void CompareAndLogChange(string? oldValue, string? newValue, string fieldName, int requestId, string changerId, string requestType)
        {
            if (oldValue != newValue)
            {
                _context.RequestEditHistories.Add(new RequestEditHistory
                {
                    RequestId = requestId,
                    RequestType = requestType,
                    FieldName = fieldName,
                    OldValue = oldValue,
                    NewValue = newValue,
                    ChangedByEmployeeId = changerId,
                    ChangeTimestampUtc = DateTime.UtcNow
                });
            }
        }
        #endregion
        #region Export Actions
        [HttpGet]
        public async Task<IActionResult> ExportOvertimeFormToPdf(int requestId)
        {
            var request = await _context.OvertimeRequests
                .Include(o => o.Employee)
                .Include(o => o.Requestor)
                .Include(o => o.DeptMgrApprovedBy)
                .Include(o => o.OMApprovedBy)
                .FirstOrDefaultAsync(o => o.RequestID == requestId);
            if (request == null || request.Employee == null)
            {
                TempData["ErrorMessage"] = "Overtime request or employee data not found.";
                return RedirectToAction(nameof(AllRequests));
            }
            await MarkOvertimeAsPrintedAsync(new List<int> { requestId });
            var recordsToPrint = new List<OvertimeRecord>
    {
        new OvertimeRecord
        {
            BadgeNo = request.Employee.EmployeeID,
            FullName = request.Employee.FullName,
            Position = request.Employee.Position ?? "N/A",
            FromTime = request.StartTime.ToString(@"hh\:mm"),
            UntilTime = request.EndTime.ToString(@"hh\:mm"),
            Hours = request.DurationInHours.ToString("F1"),
            ProjectNumber = request.ProjectNumber,
            ProjectName = request.ProjectName,
            LotSize = request.LotSize,
            SONumber = request.SONumber,
            TargetUPH = request.TargetUPH,
            Reason = request.Reason,
            TotalOvertime = request.CalculatedOvertimeHours.ToString("F1"),
            ClassificationCode = (AppRoles.OTClassifications.IndexOf(request.OTClassification) + 1)
        }
    };
            byte[] pdfBytes = _overtimePdfService.GenerateOvertimeForm(request, recordsToPrint);
            var fileName = $"OvertimeForm_{request.Employee.EmployeeID}_{request.OvertimeDate:yyyyMMdd}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }
        [HttpGet]
        public async Task<IActionResult> ExportShiftChangeFormToPdf(int requestId)
        {
            var request = await _context.ShiftChangeRequests
                    .Include(r => r.Employee)
                    .Include(r => r.Requestor)
                    .Include(r => r.DeptMgrApprovedBy)
                    .FirstOrDefaultAsync(r => r.RequestID == requestId);
            if (request == null)
            {
                TempData["ErrorMessage"] = "Shift change request not found.";
                return RedirectToAction(nameof(AllRequests));
            }
            await MarkShiftChangeAsPrintedAsync(new List<int> { requestId });
            byte[] pdfBytes = _shiftChangePdfService.GenerateShiftChangeForm(request);
            var fileName = $"ShiftChangeForm_{request.Employee.EmployeeID}_{request.EffectiveDate:yyyyMMdd}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }
        [HttpGet]
        public async Task<IActionResult> ExportAnnualLeaveFormToPdf(int requestId)
        {
            var request = await _context.AnnualLeaveRequests
                .Include(r => r.Employee)
                .Include(r => r.Requestor)
                .Include(r => r.Approval1By)
                .Include(r => r.DeptMgrApprovedBy)
                .Include(r => r.OMApprovedBy)
                .FirstOrDefaultAsync(r => r.RequestID == requestId);
            if (request == null)
            {
                TempData["ErrorMessage"] = "Annual leave request not found.";
                return RedirectToAction(nameof(AllRequests));
            }
            await MarkAnnualLeaveAsPrintedAsync(new List<int> { requestId });
            byte[] pdfBytes = _annualLeavePdfService.GenerateAnnualLeaveFormPdf(request);
            var fileName = $"AnnualLeaveForm_{request.Employee?.EmployeeID}_{request.StartDate:yyyyMMdd}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }
        private (List<int> overtimeIds, List<int> shiftChangeIds, List<int> annualLeaveIds) ParseSelectedRequests(List<string> selectedRequests)
        {
            var overtimeIds = new List<int>();
            var shiftChangeIds = new List<int>();
            var annualLeaveIds = new List<int>();
            if (selectedRequests == null) return (overtimeIds, shiftChangeIds, annualLeaveIds);
            foreach (var requestValue in selectedRequests)
            {
                var parts = requestValue.Split('-');
                if (parts.Length >= 2 && int.TryParse(parts.Last(), out int id))
                {
                    var requestType = string.Join("-", parts.Take(parts.Length - 1));
                    if (requestType == "Overtime")
                        overtimeIds.Add(id);
                    else if (requestType == "Shift Change")
                        shiftChangeIds.Add(id);
                    else if (requestType == "Annual Leave")
                        annualLeaveIds.Add(id);
                }
            }
            return (overtimeIds, shiftChangeIds, annualLeaveIds);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportSelectedUnprinted(List<string> selectedRequests)
        {
            if (selectedRequests == null || !selectedRequests.Any())
            {
                TempData["ErrorMessage"] = "Silakan pilih setidaknya satu request untuk dicetak.";
                return RedirectToAction(nameof(AllRequests));
            }
            var (overtimeIds, shiftChangeIds, annualLeaveIds) = ParseSelectedRequests(selectedRequests);
            if (overtimeIds.Any())
            {
                if (shiftChangeIds.Any() || annualLeaveIds.Any())
                    TempData["InfoMessage"] = "Hanya request Overtime yang diproses. Silakan proses jenis lain secara terpisah.";
                return await ExportSelectedOvertimesToPdf(overtimeIds);
            }
            else if (shiftChangeIds.Any())
            {
                if (annualLeaveIds.Any())
                    TempData["InfoMessage"] = "Hanya request Ganti Shift yang diproses. Silakan proses jenis lain secara terpisah.";
                return await ExportSelectedShiftChangesToPdf(shiftChangeIds);
            }
            else if (annualLeaveIds.Any())
            {
                return await ExportSelectedAnnualLeavesToPdf(annualLeaveIds);
            }
            TempData["ErrorMessage"] = "Tidak ada request valid yang dipilih. Pastikan format request benar.";
            return RedirectToAction(nameof(AllRequests));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportSelectedUnprintedToExcel(List<string> selectedRequests)
        {
            if (selectedRequests == null || !selectedRequests.Any())
            {
                TempData["ErrorMessage"] = "Silakan pilih setidaknya satu request untuk diekspor.";
                return RedirectToAction(nameof(AllRequests));
            }
            var (overtimeIds, shiftChangeIds, annualLeaveIds) = ParseSelectedRequests(selectedRequests);
            if (overtimeIds.Any())
            {
                if (shiftChangeIds.Any() || annualLeaveIds.Any())
                    TempData["InfoMessage"] = "Hanya request Overtime yang diekspor. Silakan proses jenis lain secara terpisah.";
                return await ExportSelectedOvertimesToExcel(overtimeIds);
            }
            else if (shiftChangeIds.Any())
            {
                if (annualLeaveIds.Any())
                    TempData["InfoMessage"] = "Hanya request Ganti Shift yang diekspor. Silakan proses jenis lain secara terpisah.";
                return await ExportSelectedShiftChangesToExcel(shiftChangeIds);
            }
            TempData["ErrorMessage"] = "Tidak ada request valid yang dipilih atau jenis request tidak mendukung ekspor Excel.";
            return RedirectToAction(nameof(AllRequests));
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportSelectedOvertimesToPdf(List<int> requestIds)
        {
            if (requestIds == null || !requestIds.Any())
            {
                TempData["ErrorMessage"] = "Please select at least one overtime request to export.";
                return RedirectToAction(nameof(AllRequests));
            }
            var selectedRequests = await _context.OvertimeRequests
                .Where(r => requestIds.Contains(r.RequestID))
                .Include(r => r.Employee)
                .Include(r => r.Requestor)
                .Include(r => r.DeptMgrApprovedBy)
                .Include(r => r.OMApprovedBy)
                .OrderBy(r => r.Employee.Department).ThenBy(r => r.OvertimeDate)
                .ToListAsync();
            if (!selectedRequests.Any())
            {
                TempData["ErrorMessage"] = "No valid requests found for the selected IDs.";
                return RedirectToAction(nameof(AllRequests));
            }
            var groupedData = selectedRequests
                .GroupBy(r => new { r.Employee.Department, r.OvertimeDate.Date })
                .Select(g => new GroupedOvertimeRequest
                {
                    Department = g.Key.Department,
                    OvertimeDate = g.Key.Date,
                    Requests = g.ToList()
                })
                .ToLookup(g => g.Department);
            await MarkOvertimeAsPrintedAsync(requestIds);
            byte[] pdfBytes = _overtimePdfService.GenerateOvertimeSummaryPdf(groupedData);
            var fileName = $"OvertimeSummary_{DateTime.Now:yyyyMMdd}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportSelectedShiftChangesToPdf(List<int> requestIds)
        {
            if (requestIds == null || !requestIds.Any())
            {
                TempData["ErrorMessage"] = "Please select at least one request to export.";
                return RedirectToAction(nameof(AllRequests));
            }
            var selectedRequests = await _context.ShiftChangeRequests
                .Where(r => requestIds.Contains(r.RequestID))
                .Include(r => r.Employee).Include(r => r.Requestor)
                .Include(r => r.DeptMgrApprovedBy)
                .OrderBy(r => r.EffectiveDate)
                .ToListAsync();
            if (!selectedRequests.Any())
            {
                TempData["ErrorMessage"] = "No valid requests found for the selected IDs.";
                return RedirectToAction(nameof(AllRequests));
            }
            await MarkShiftChangeAsPrintedAsync(requestIds);
            byte[] pdfBytes = _shiftChangePdfService.GenerateShiftChangeSummaryPdf(selectedRequests);
            var fileName = $"ShiftChangeSummary_{DateTime.Now:yyyyMMdd}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportSelectedAnnualLeavesToPdf(List<int> requestIds)
        {
            if (requestIds == null || !requestIds.Any())
            {
                TempData["ErrorMessage"] = "Please select at least one leave request to export.";
                return RedirectToAction(nameof(AllRequests));
            }
            var selectedRequests = await _context.AnnualLeaveRequests
                .Where(r => requestIds.Contains(r.RequestID))
                .Include(r => r.Employee)
                .Include(r => r.Requestor)
                .Include(r => r.Approval1By)
                .Include(r => r.DeptMgrApprovedBy)
                .Include(r => r.OMApprovedBy)
                .OrderBy(r => r.Employee.Department).ThenBy(r => r.StartDate)
                .ToListAsync();
            if (!selectedRequests.Any())
            {
                TempData["ErrorMessage"] = "No valid requests found for the selected IDs.";
                return RedirectToAction(nameof(AllRequests));
            }
            await MarkAnnualLeaveAsPrintedAsync(requestIds);
            byte[] pdfBytes = _annualLeavePdfService.GenerateAnnualLeaveSummaryPdf(selectedRequests);
            var fileName = $"AnnualLeaveSummary_{DateTime.Now:yyyyMMdd}.pdf";
            return File(pdfBytes, "application/pdf", fileName);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportSelectedOvertimesToExcel(List<int> requestIds)
        {
            if (requestIds == null || !requestIds.Any())
            {
                TempData["ErrorMessage"] = "Please select at least one overtime request to export.";
                return RedirectToAction(nameof(AllRequests));
            }
            var selectedRequests = await _context.OvertimeRequests
                .Where(r => requestIds.Contains(r.RequestID))
                .Include(r => r.Employee)
                .Include(r => r.DeptMgrApprovedBy)
                .Include(r => r.OMApprovedBy)
                .OrderBy(r => r.Employee.Department).ThenBy(r => r.OvertimeDate)
                .ToListAsync();
            if (!selectedRequests.Any())
            {
                TempData["ErrorMessage"] = "No valid requests found for the selected IDs.";
                return RedirectToAction(nameof(AllRequests));
            }
            byte[] excelBytes = _overtimeExcelService.GenerateOvertimeSummaryExcel(selectedRequests);
            var fileName = $"OvertimeSummary_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ExportSelectedShiftChangesToExcel(List<int> requestIds)
        {
            if (requestIds == null || !requestIds.Any())
            {
                TempData["ErrorMessage"] = "Please select at least one request to export.";
                return RedirectToAction(nameof(AllRequests));
            }
            var selectedRequests = await _context.ShiftChangeRequests
                .Where(r => requestIds.Contains(r.RequestID))
                .Include(r => r.Employee)
                .Include(r => r.Requestor)
                .Include(r => r.DeptMgrApprovedBy)
                .OrderBy(r => r.Employee.Department).ThenBy(r => r.EffectiveDate)
                .ToListAsync();
            if (!selectedRequests.Any())
            {
                TempData["ErrorMessage"] = "No valid requests found for the selected IDs.";
                return RedirectToAction(nameof(AllRequests));
            }
            byte[] excelBytes = _shiftChangeExcelService.GenerateShiftChangeSummaryExcel(selectedRequests);
            var fileName = $"ShiftChangeSummary_{DateTime.Now:yyyyMMdd_HHmm}.xlsx";
            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }
        [HttpGet]
        public async Task<IActionResult> RequestStatusList(string? department = null, string? employeeName = null)
        {
            var otQuery = _context.OvertimeRequests.Include(r => r.Employee).AsNoTracking();
            var scQuery = _context.ShiftChangeRequests.Include(r => r.Employee).AsNoTracking();

            if (!string.IsNullOrEmpty(department) && department != "All")
            {
                otQuery = otQuery.Where(r => r.Employee.Department == department);
                scQuery = scQuery.Where(r => r.Employee.Department == department);
            }

            if (!string.IsNullOrEmpty(employeeName))
            {
                otQuery = otQuery.Where(r => r.Employee.FullName.Contains(employeeName));
                scQuery = scQuery.Where(r => r.Employee.FullName.Contains(employeeName));
            }

            var otList = await otQuery.ToListAsync();
            var scList = await scQuery.ToListAsync();
            var allItems = new List<UnprintedRequestViewModel>();

            allItems.AddRange(otList.Select(r => new UnprintedRequestViewModel
            {
                RequestId = r.RequestID,
                RequestType = "Overtime",
                Date = r.OvertimeDate,
                Employee = r.Employee,
                Reason = r.Reason,
                Status = r.Status.ToString(),
                RequestDateTime = r.RequestDate, 
                DisplayTime = $"{r.StartTime:hh\\:mm} - {r.EndTime:hh\\:mm}"
            }));

            allItems.AddRange(scList.Select(r => new UnprintedRequestViewModel
            {
                RequestId = r.RequestID,
                RequestType = "Shift Change",
                Date = r.EffectiveDate,
                Employee = r.Employee,
                Reason = r.Reason,
                Status = r.Status.ToString(),
                RequestDateTime = r.RequestDate, 
                DisplayTime = $"{r.RequestedShift} ({r.StartTimeAfter:hh\\:mm} - {r.EndTimeAfter:hh\\:mm})"
            }));

            ViewData["SelectedDepartment"] = department ?? "All";
            var groupedItems = allItems
                .GroupBy(x => {
                    string deptName = x.Employee?.Department ?? "No Department";
                    return deptName.Equals("Admin", StringComparison.OrdinalIgnoreCase)
                           ? "Operational"
                           : deptName;
                })
                .ToDictionary(
                    g => g.Key,
                    g => g.OrderByDescending(x => x.Date).ToList()
                );

            return View(groupedItems);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRequest(int id, string type)
        {
            try
            {
                if (type == "Overtime")
                {
                    var request = await _context.OvertimeRequests.FindAsync(id);
                    if (request != null) _context.OvertimeRequests.Remove(request);
                }
                else if (type == "Shift Change")
                {
                    var request = await _context.ShiftChangeRequests.FindAsync(id);
                    if (request != null) _context.ShiftChangeRequests.Remove(request);
                }
                else if (type == "Annual Leave")
                {
                    var request = await _context.AnnualLeaveRequests.FindAsync(id);
                    if (request != null) _context.AnnualLeaveRequests.Remove(request);
                }

                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"Request {type} successfully deleted from database.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Error deleting request: " + ex.Message;
            }

            return RedirectToAction(nameof(AllRequests));
        }
        #endregion
    }
}