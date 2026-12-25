using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using EmployeeManagementApp.Services;
using System.Collections.Generic;

namespace EmployeeManagementApp.Controllers
{
    [Authorize(Roles = "Engineer,SeniorEngineer,ExecutiveEngineer")]
    [Route("Engineer")] 
    public class EngineerController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IApprovalService _approvalService;
        private readonly ILeaveCalculationService _leaveCalcService;
        public EngineerController(ApplicationDbContext context, IApprovalService approvalService, ILeaveCalculationService leaveCalcService)
        {
            _context = context;
            _approvalService = approvalService;
            _leaveCalcService = leaveCalcService;
        }
        [HttpGet("LeaveApprovals")]
        public async Task<IActionResult> LeaveApprovals()
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(currentUserId))
            {
                return Unauthorized();
            }
            var pendingDbRequests = await _context.AnnualLeaveRequests
                .Include(r => r.Employee)
                .Where(r => r.Approval1ById == currentUserId && r.Status == RequestStatus.Pending && r.CurrentApprovalLevel == null)
                .OrderBy(r => r.RequestDate)
                .ToListAsync();

            var pendingRequestsViewModel = new List<LeaveApprovalViewModel>();
            foreach (var req in pendingDbRequests)
            {
                pendingRequestsViewModel.Add(new LeaveApprovalViewModel
                {
                    RequestID = req.RequestID,
                    RequestDate = req.RequestDate,
                    EmployeeName = req.Employee?.FullName ?? "N/A",
                    EmployeeID = req.Employee?.EmployeeID ?? "N/A",
                    LeaveType = req.LeaveType,
                    StartDate = req.StartDate,
                    EndDate = req.EndDate,
                    WorkingDays = await _leaveCalcService.CalculateBusinessDaysAsync(req.StartDate, req.EndDate)
                });
            }
            return View(pendingRequestsViewModel);
        }
        [HttpGet("LeaveDetails/{id}")]
        public async Task<IActionResult> LeaveDetails(int id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var request = await _context.AnnualLeaveRequests
                .Include(r => r.Employee)
                .FirstOrDefaultAsync(r => r.RequestID == id && r.Approval1ById == currentUserId);

            if (request == null)
            {
                return NotFound();
            }
            ViewData["CorrectTotalDays"] = await _leaveCalcService.CalculateBusinessDaysAsync(request.StartDate, request.EndDate);
            return PartialView("_LeaveRequestDetailsPartial", request);
        }
        [HttpPost("ApproveLeave/{id}")] 
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveLeave(int id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var currentUserRole = User.FindFirstValue(ClaimTypes.Role);
            var (success, message) = await _approvalService.ApproveRequestAsync(id, "AnnualLeave", currentUserId, currentUserRole);
            if (!success)
            {
                return Json(new { success = false, message = message });
            }
            return Json(new { success = true, message = message });
        }
        [HttpPost("RejectLeave/{id}")] 
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectLeave(int id)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var currentUserRole = User.FindFirstValue(ClaimTypes.Role);
            var (success, message) = await _approvalService.RejectRequestAsync(id, "AnnualLeave", currentUserId, currentUserRole);
            if (!success)
            {
                return Json(new { success = false, message = message });
            }
            return Json(new { success = true, message = "Annual leave request has been rejected." });
        }
    }
}