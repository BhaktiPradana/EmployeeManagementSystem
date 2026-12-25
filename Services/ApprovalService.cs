using EmployeeManagementApp.Controllers;
using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
namespace EmployeeManagementApp.Services
{
    public class ApprovalService : IApprovalService
    {
        private readonly ApplicationDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IUrlHelper _urlHelper;
        private readonly IConfiguration _configuration;
        private readonly ILogger<ApprovalService> _logger;
        private readonly IActionContextAccessor _actionContextAccessor;
        public ApprovalService(
            ApplicationDbContext context,
            IEmailService emailService,
            IUrlHelperFactory urlHelperFactory,
            IActionContextAccessor actionContextAccessor,
            IConfiguration configuration,
            ILogger<ApprovalService> logger)
        {
            _context = context;
            _emailService = emailService;
            _urlHelper = urlHelperFactory.GetUrlHelper(actionContextAccessor.ActionContext!);
            _configuration = configuration;
            _logger = logger;
            _actionContextAccessor = actionContextAccessor;
        }
        private static readonly Dictionary<string, int> RoleRank = new()
        {
            [AppRoles.SnrProgramManager] = 10,
            [AppRoles.ManagerProgram] = 9,
            [AppRoles.PlanningManager] = 9,
            [AppRoles.AsstManagerProgram] = 8,
            [AppRoles.AsstPlanningManager] = 8,
            [AppRoles.ProdManager] = 10,
            [AppRoles.Superintendent] = 9,
            [AppRoles.Supervisor] = 8,
            [AppRoles.EngProcessManager] = 10,
            [AppRoles.AsstManager] = 9,
            [AppRoles.SeniorExecutive] = 8,
            [AppRoles.ExecutiveEngineer] = 7,
            [AppRoles.SeniorEngineer] = 6,
            [AppRoles.Engineer] = 5,
            [AppRoles.QAManager] = 10,
            [AppRoles.AsstQAManager] = 9,
            [AppRoles.SeniorExecutive] = 8,
            [AppRoles.ExecutiveEngineer] = 7,
            [AppRoles.SeniorEngineer] =6,
            [AppRoles.TestingManager] = 10,
            [AppRoles.AsstTestingManager] = 9,
            [AppRoles.SeniorExecutive] = 8,
            [AppRoles.ExecutiveEngineer] = 7,
            [AppRoles.SeniorEngineer] = 6,
            [AppRoles.EquipmentManager] = 10,
            [AppRoles.AsstEquipmentManager] = 9,
            [AppRoles.SeniorExecutive] = 8,
            [AppRoles.ExecutiveEngineer] = 7,
            [AppRoles.SeniorEngineer] = 6,
        };
        public async Task<ApprovalDashboardViewModel> GetDashboardViewModelAsync(string approverRole, string approverId)
        {
            var approver = await _context.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.EmployeeID == approverId);
            var approverDepartment = approver?.Department;
            var pendingOvertimes = await GetPendingRequestsQuery<OvertimeRequest>(approverRole, approverId, approverDepartment).ToListAsync();
            var pendingShiftChanges = await GetPendingRequestsQuery<ShiftChangeRequest>(approverRole, approverId, approverDepartment).ToListAsync();
            var today = DateTime.Today;
            int personCountToday = 0;

            if (approverRole == AppRoles.OperationalManager || approverRole == AppRoles.EngProcessManager)
            {
                personCountToday = await _context.OvertimeRequests
                    .AsNoTracking()
                    .Where(r => r.OvertimeDate.Date == today &&
                                (r.Status == RequestStatus.Approved || r.Status == RequestStatus.Pending))
                    .Select(r => r.EmployeeID)
                    .Distinct()
                    .CountAsync();
            }
            else
            {
                personCountToday = pendingOvertimes
                    .Where(r => r.OvertimeDate.Date == today)
                    .Select(r => r.EmployeeID)
                    .Distinct()
                    .Count();
            }

            var viewModel = new ApprovalDashboardViewModel
            {
                CanApproveAll = AppRoles.ManagerGroup.Contains(approverRole),
                TotalOvertimeToday = personCountToday,
                IsOperationalManagerView = (approverRole == AppRoles.OperationalManager)
            };

            if (viewModel.IsOperationalManagerView)
            {
                var allPendingRequests = pendingOvertimes.Cast<RequestBase>()
                    .Concat(pendingShiftChanges.Cast<RequestBase>())
                    .Where(r => r.Employee != null && !string.IsNullOrEmpty(r.Employee.Department));

                var groupedByDept = allPendingRequests.GroupBy(r => r.Employee!.Department!);

                foreach (var group in groupedByDept)
                {
                    var deptName = group.Key;
                    var deptRequests = group.ToList();

                    var deptViewModel = new DepartmentApprovalViewModel
                    {
                        DepartmentName = deptName,
                        NewOvertimeRequests = deptRequests.OfType<OvertimeRequest>().Where(r => !r.IsRevised).ToList(),
                        RevisedOvertimeRequests = deptRequests.OfType<OvertimeRequest>().Where(r => r.IsRevised).ToList(),
                        NewShiftChangeRequests = deptRequests.OfType<ShiftChangeRequest>().Where(r => !r.IsRevised).ToList(),
                        RevisedShiftChangeRequests = deptRequests.OfType<ShiftChangeRequest>().Where(r => r.IsRevised).ToList()
                    };

                    viewModel.DepartmentApprovals[deptName] = deptViewModel;
                }
            }
            else
            {
                viewModel.NewOvertimeRequests = pendingOvertimes.Where(r => !r.IsRevised).ToList();
                viewModel.RevisedOvertimeRequests = pendingOvertimes.Where(r => r.IsRevised).ToList();
                viewModel.NewShiftChangeRequests = pendingShiftChanges.Where(r => !r.IsRevised).ToList();
                viewModel.RevisedShiftChangeRequests = pendingShiftChanges.Where(r => r.IsRevised).ToList();
            }

            return viewModel;
        }
        private async Task<List<string>> GetSubordinateEmployeeIdsAsync(Employee approver)
        {
            if (approver.Role == AppRoles.AsstManagerProgram)
            {
                return await _context.Employees
                    .Where(e => e.ReportsToEmployeeID == approver.EmployeeID)
                    .Select(e => e.EmployeeID)
                    .ToListAsync();
            }
            var accessibleDepts = AppRoles.DepartmentAccessByRole.GetValueOrDefault(approver.Role, new List<string>());
            var subordinateRoles = AppRoles.DepartmentalSubordinateRoles
                .Where(dept => accessibleDepts.Contains(dept.Key))
                .SelectMany(dept => dept.Value)
                .Where(hierarchy => hierarchy.Key == approver.Role)
                .SelectMany(hierarchy => hierarchy.Value)
                .Distinct()
                .ToList();
            if (!subordinateRoles.Any())
            {
                return new List<string>();
            }
            return await _context.Employees
                .Where(e => accessibleDepts.Contains(e.Department) && subordinateRoles.Contains(e.Role))
                .Select(e => e.EmployeeID)
                .ToListAsync();
        }
        public async Task<(bool Success, string Message)> ApproveRequestAsync(int requestId, string requestType, string approverId, string approverRole)
        {
            if (requestType.Equals("AnnualLeave", StringComparison.OrdinalIgnoreCase))
            {
                var request = await _context.AnnualLeaveRequests.Include(r => r.Employee).FirstOrDefaultAsync(r => r.RequestID == requestId);
                if (request == null) return (false, "Annual leave request not found.");
                return (false, "An unexpected error occurred during leave approval process.");
            }
            RequestBase? requestBase = await GetRequestForProcessingAsync(requestId, requestType, approverRole, approverId);
            if (requestBase == null) return (false, $"{requestType} request not found or you are not authorized.");
            var (isFinal, nextApproverRole) = ApplyApprovalLogic(requestBase, approverId, approverRole);
            if (isFinal)
            {
                await NotifyRequestorOfFinalStatusAsync(requestBase);
            }
            else if (!string.IsNullOrEmpty(nextApproverRole))
            {
                await NotifyNextApprovers(requestBase, nextApproverRole);
            }
            await _context.SaveChangesAsync();
            return (true, $"{requestType} request approved successfully!");
        }
        public async Task<(bool Success, string Message)> ApproveAllPendingAsync(string requestType, string approverId, string approverRole)
        {
            if (!AppRoles.ManagerGroup.Contains(approverRole))
            {
                return (false, "You are not authorized to use the 'Approve All' feature.");
            }
            if (requestType.Equals("AnnualLeave", StringComparison.OrdinalIgnoreCase))
            {
                return (false, "'Approve All' is not yet supported for Annual Leave requests.");
            }
            var approver = await _context.Employees.FirstOrDefaultAsync(e => e.EmployeeID == approverId);
            var approverDepartment = approver?.Department;
            IEnumerable<RequestBase> requests;
            if (requestType.Equals("Overtime", StringComparison.OrdinalIgnoreCase))
            {
                requests = await GetPendingRequestsQuery<OvertimeRequest>(approverRole, approverId, approverDepartment).ToListAsync();
            }
            else
            {
                requests = await GetPendingRequestsQuery<ShiftChangeRequest>(approverRole, approverId, approverDepartment).ToListAsync();
            }
            if (!requests.Any())
            {
                return (true, $"No pending {requestType} requests to approve.");
            }
            var notificationsToSend = new Dictionary<string, List<RequestBase>>();
            var finalStatusNotifications = new List<RequestBase>();
            foreach (var req in requests)
            {
                var (isFinal, nextApproverRole) = ApplyApprovalLogic(req, approverId, approverRole);
                if (isFinal)
                {
                    finalStatusNotifications.Add(req);
                }
                else if (!string.IsNullOrEmpty(nextApproverRole))
                {
                    if (!notificationsToSend.ContainsKey(nextApproverRole))
                    {
                        notificationsToSend[nextApproverRole] = new List<RequestBase>();
                    }
                    notificationsToSend[nextApproverRole].Add(req);
                }
            }
            await _context.SaveChangesAsync();
            foreach (var entry in notificationsToSend)
            {
                await NotifyNextApproversBatchAsync(entry.Key, entry.Value);
            }
            foreach (var req in finalStatusNotifications)
            {
                await NotifyRequestorOfFinalStatusAsync(req);
            }
            return (true, $"All relevant {requestType} requests approved successfully!");
        }
        public async Task<(bool Success, string Message)> RejectRequestAsync(int requestId, string requestType, string approverId, string approverRole)
        {
            if (requestType.Equals("AnnualLeave", StringComparison.OrdinalIgnoreCase))
            {
                var request = await _context.AnnualLeaveRequests
                    .Include(r => r.Employee)
                    .FirstOrDefaultAsync(r => r.RequestID == requestId);
                if (request == null) return (false, "Annual leave request not found.");
                bool isAuthorized = (request.CurrentApprovalLevel == approverRole) || (request.Approval1ById == approverId);
                if (!isAuthorized) return (false, "You are not authorized to reject this request.");
                request.Status = RequestStatus.Rejected;
                request.CurrentApprovalLevel = null;
                await NotifyRequestorOfFinalStatusAsync(request);
                await _context.SaveChangesAsync();
                return (true, "Annual leave request has been rejected.");
            }
            RequestBase? requestBase = await GetRequestForProcessingAsync(requestId, requestType, approverRole, approverId);
            if (requestBase == null)
            {
                return (false, $"{requestType} request not found or you are not authorized.");
            }
            requestBase.Status = RequestStatus.Rejected;
            requestBase.CurrentApprovalLevel = null;
            requestBase.ApprovedBy = approverId;
            requestBase.ApprovalDate = DateTime.Now;
            requestBase.LastNotifiedUtc = null;
            await NotifyRequestorOfFinalStatusAsync(requestBase);
            await _context.SaveChangesAsync();
            return (true, $"{requestType} request has been rejected.");
        }
        #region Private Helper Methods
        private (bool IsFinal, string? NextLevel) ApplyApprovalLogic(RequestBase request, string approverId, string approverRole)
        {
            SetApprovalFields(request, approverId, approverRole);
            string? nextLevel = GetNextApprovalStep(request, approverRole);
            if (string.IsNullOrEmpty(nextLevel))
            {
                request.Status = RequestStatus.Approved;
                request.CurrentApprovalLevel = null;
                request.ApprovedBy = approverId;
                request.LastNotifiedUtc = null;
                return (true, null);
            }
            else
            {
                request.Status = RequestStatus.Pending;
                request.CurrentApprovalLevel = nextLevel;
                request.LastNotifiedUtc = DateTime.UtcNow;
                return (false, nextLevel);
            }
        }
        private async Task NotifyNextApprovers(RequestBase request, string nextApproverRole)
        {
            var requestorDepartment = request.Employee?.Department;
            List<Employee> finalApprovers = new List<Employee>();
            bool isDirectApprovalSet = false;
            if (nextApproverRole == AppRoles.OperationalManager)
            {
                finalApprovers = await _context.Employees
                    .Where(e => e.Role == AppRoles.OperationalManager && e.IsActive && !string.IsNullOrEmpty(e.Email))
                    .ToListAsync();

                var availableOM = finalApprovers.Where(e => e.Status == EmployeeStatus.Available).ToList();

                if (availableOM.Any())
                {
                    finalApprovers = availableOM;
                }
                else if (finalApprovers.Any())
                {
                    _logger.LogWarning("All Operational Managers are on leave. Rerouting for Request ID: {Id}", request.RequestID);
                    var omReplacement = await FindNextAvailableApproverAsync(finalApprovers.First());
                    if (omReplacement != null)
                    {
                        request.CurrentApprovalLevel = omReplacement.Role;
                        request.SelectedApproverId = omReplacement.EmployeeID;
                        finalApprovers = new List<Employee> { omReplacement };
                    }
                }
            }
            else if (requestorDepartment == "Program/PPIC" && !string.IsNullOrEmpty(request.SelectedApproverId))
            {
                isDirectApprovalSet = true;
                var manualSuperior = await _context.Employees
                    .FirstOrDefaultAsync(e => e.EmployeeID == request.SelectedApproverId && e.IsActive);

                if (manualSuperior != null)
                {
                    request.CurrentApprovalLevel = manualSuperior.Role;

                    if (manualSuperior.Status == EmployeeStatus.Available)
                    {
                        finalApprovers.Add(manualSuperior);
                    }
                    else
                    {
                        _logger.LogWarning("Manual Superior {Name} (Program/PPIC) is on Annual Leave. Attempting reroute.", manualSuperior.FullName);
                        var replacement = await FindNextAvailableApproverAsync(manualSuperior);
                        if (replacement != null)
                        {
                            request.SelectedApproverId = replacement.EmployeeID;
                            request.CurrentApprovalLevel = replacement.Role;
                            request.LastNotifiedUtc = DateTime.UtcNow;
                            finalApprovers.Add(replacement);
                        }
                        else
                        {
                            _logger.LogError("REROUTE FAILED for Manual Superior {Name}. No fallback found.", manualSuperior.FullName);
                            await NotifyAdminOfRerouteFailure(manualSuperior, request);
                        }
                    }
                }
            }
            if (nextApproverRole != AppRoles.OperationalManager && !isDirectApprovalSet && !finalApprovers.Any())
            {
                var potentialApprovers = await _context.Employees
                    .AsNoTracking()
                    .Where(e => e.Role == nextApproverRole && e.IsActive && !string.IsNullOrEmpty(e.Email))
                    .ToListAsync();

                List<Employee> departmentFilteredApprovers = potentialApprovers;

                if (!string.IsNullOrEmpty(requestorDepartment))
                {
                    if (AppRoles.DepartmentAccessByRole.TryGetValue(nextApproverRole, out var accessibleDepts))
                    {
                        if (!accessibleDepts.Contains(requestorDepartment))
                        {
                            departmentFilteredApprovers = new List<Employee>();
                        }
                    }
                    else
                    {
                        departmentFilteredApprovers = potentialApprovers.Where(p => p.Department == requestorDepartment).ToList();
                    }

                    if (!departmentFilteredApprovers.Any() && potentialApprovers.Any())
                    {
                        departmentFilteredApprovers = potentialApprovers;
                    }
                }

                var availableApprovers = departmentFilteredApprovers.Where(e => e.Status == EmployeeStatus.Available).ToList();

                if (availableApprovers.Any())
                {
                    finalApprovers = availableApprovers;
                }
                else if (departmentFilteredApprovers.Any())
                {
                    _logger.LogWarning("Approvers for role {Role} found, but all are on Annual Leave. Rerouting down the chain.", nextApproverRole);
                    var nextManagerInChain = departmentFilteredApprovers.First();
                    var nextAvailableApprover = await FindNextAvailableApproverAsync(nextManagerInChain);

                    if (nextAvailableApprover != null)
                    {
                        request.CurrentApprovalLevel = nextAvailableApprover.Role;
                        request.SelectedApproverId = nextAvailableApprover.EmployeeID;
                        if (request is AnnualLeaveRequest alr) alr.Approval1ById = nextAvailableApprover.EmployeeID;
                        request.LastNotifiedUtc = DateTime.UtcNow;
                        finalApprovers.Add(nextAvailableApprover);
                    }
                    else
                    {
                        _logger.LogError("REROUTE FAILED for Role {Role} Request ID {RequestId}.", nextApproverRole, request.RequestID);
                        await NotifyAdminOfRerouteFailure(nextManagerInChain, request);
                    }
                }
            }
            if (finalApprovers.Any())
            {
                var distinctApprovers = finalApprovers.GroupBy(e => e.EmployeeID).Select(g => g.First()).ToList();
                await SendEmailToApprovers(distinctApprovers, request);
            }
            else
            {
                _logger.LogWarning("Tidak ada approver aktif ditemukan untuk Request ID: {Id}. Role: {Role}, Dept: {Dept}",
                    request.RequestID, nextApproverRole, requestorDepartment);
            }
        }
        private async Task SendEmailToApprovers(List<Employee> approvers, RequestBase request)
        {
            string requestType = request is OvertimeRequest ? "Overtime Request" : (request is ShiftChangeRequest ? "Shift Change Request" : "Annual Leave Request");
            string subject = $"[ACTION REQUIRED] HR Form Approval - {requestType} (ID: {request.RequestID})";
            var preparedBy = request.Employee?.FullName ?? "Unknown User";
            var appBaseUrl = _configuration["AppBaseUrl"] ?? "https://localhost:7076";
            var loginUrl = $"{appBaseUrl}/Account/Login";
            var bccAddress = _configuration["SmtpSettings:BccAddress"];
            var ccEmail = request.Requestor?.Email;

            foreach (var approver in approvers)
            {
                string? finalCc = (approver.Email == ccEmail) ? null : ccEmail;
                string body = $@"
                <div style='background-color: #f4f7f9; padding: 20px; font-family: ""Segoe UI"", Tahoma, Geneva, Verdana, sans-serif; color: #333;'>
                    <table align='center' border='0' cellpadding='0' cellspacing='0' width='100%' style='max-width: 600px; background-color: #ffffff; border-radius: 12px; overflow: hidden; box-shadow: 0 10px 30px rgba(0,0,0,0.1); border: 1px solid #e0e0e0;'>
                        <tr>
                            <td style='background: linear-gradient(135deg, #007bff 0%, #0056b3 100%); padding: 30px; text-align: center;'>
                                <h2 style='color: #ffffff; margin: 0; font-weight: 600; text-transform: uppercase; letter-spacing: 1px;'>{requestType}</h2>
                                <p style='color: #d1ecff; margin: 10px 0 0 0; font-size: 14px;'>Request ID: #{request.RequestID}</p>
                            </td>
                        </tr>
                        <tr>
                            <td style='padding: 30px;'>
                                <p style='font-size: 16px; margin: 0 0 20px 0;'>Dear <strong>{approver.FullName}</strong>,</p>
                                <p style='line-height: 1.6; color: #555;'>A new request has been submitted and requires your evaluation. Below is the summary of the submission:</p>

                                <div style='background-color: #ffffff; border-left: 5px solid #007bff; padding: 20px; margin: 25px 0; border-radius: 4px; border-top: 1px solid #eee; border-right: 1px solid #eee; border-bottom: 3px solid #ddd;'>
                                    <table width='100%' style='border-collapse: collapse;'>
                                        <tr>
                                            <td style='padding: 5px 0; font-size: 14px; color: #888;'>Requested By</td>
                                            <td style='padding: 5px 0; font-size: 14px; font-weight: bold; text-align: right;'>{preparedBy}</td>
                                        </tr>
                                        <tr>
                                            <td style='padding: 5px 0; font-size: 14px; color: #888;'>Submission Date</td>
                                            <td style='padding: 5px 0; font-size: 14px; font-weight: bold; text-align: right;'>{DateTime.Now:dd MMM yyyy HH:mm}</td>
                                        </tr>
                                    </table>
                                </div>

                                <table align='center' border='0' cellpadding='0' cellspacing='0' style='margin-top: 30px;'>
                                    <tr>
                                        <td align='center' bgcolor='#007bff' style='border-radius: 8px; box-shadow: 0 4px 0 0 #0056b3;'>
                                            <a href='{loginUrl}' target='_blank' style='padding: 15px 35px; font-size: 16px; font-family: Helvetica, Arial, sans-serif; color: #ffffff; text-decoration: none; font-weight: bold; display: inline-block;'>
                                                REVIEW & APPROVE
                                            </a>
                                        </td>
                                    </tr>
                                </table>

                                <p style='font-size: 13px; color: #999; margin-top: 40px; text-align: center; font-style: italic;'>
                                    You can also review all pending requests on your EMS dashboard.
                                </p>
                            </td>
                        </tr>
                        <tr>
                            <td style='background-color: #f8f9fa; padding: 20px; text-align: center; border-top: 1px solid #eeeeee;'>
                                <p style='margin: 0; font-size: 12px; color: #aaa; text-transform: uppercase; font-weight: bold;'>EMS Automail System</p>
                                <p style='margin: 5px 0 0 0; font-size: 11px; color: #ccc;'>Please do not reply to this automated email.</p>
                            </td>
                        </tr>
                    </table>
                </div>";

                await _emailService.SendEmailAsync(approver.Email, subject, body, cc: finalCc, bccEmail: bccAddress);
            }
        }
        private async Task NotifyNextApproversBatchAsync(string nextApproverRole, List<RequestBase> requests)
        {
            var approvers = await _context.Employees
                .AsNoTracking()
                .Where(e => e.Role == nextApproverRole && e.IsActive && !string.IsNullOrEmpty(e.Email))
                .ToListAsync();

            if (!approvers.Any() || !requests.Any()) return;

            string requestTypeDisplay = requests.First() is OvertimeRequest ? "Overtime (OT)" : "Shift Change";
            string subject = $"[ACTION REQUIRED] EMS Dashboard - {requests.Count} Pending {requestTypeDisplay} Requests";
            var appBaseUrl = _configuration["AppBaseUrl"] ?? "https://localhost:7076";
            var loginUrl = $"{appBaseUrl}/Account/Login";
            var bccAddress = _configuration["SmtpSettings:BccAddress"];

            var requestRows = new StringBuilder();
            int rowCount = 0;
            foreach (var req in requests)
            {

                string bgColor = (rowCount % 2 == 0) ? "#ffffff" : "#f8fafc";
                requestRows.Append($@"
        <tr style='background-color: {bgColor};'>
            <td style='padding: 14px 12px; border-bottom: 1px solid #e2e8f0; font-size: 14px; color: #1a202c;'><strong>#{req.RequestID}</strong></td>
            <td style='padding: 14px 12px; border-bottom: 1px solid #e2e8f0; font-size: 14px; color: #2d3748; font-weight: 500;'>{req.Employee?.FullName ?? "N/A"}</td>
            <td style='padding: 14px 12px; border-bottom: 1px solid #e2e8f0; font-size: 14px; color: #4a5568;'>{req.RequestDate:dd-MMM-yyyy}</td>
        </tr>");
                rowCount++;
            }

            foreach (var approver in approvers)
            {
                string body = $@"
        <div style='background-color: #f1f5f9; padding: 30px 10px; font-family: ""Segoe UI"", Roboto, Helvetica, Arial, sans-serif;'>
            <table align='center' border='0' cellpadding='0' cellspacing='0' width='100%' style='max-width: 600px; background-color: #ffffff; border-radius: 16px; box-shadow: 0 10px 25px rgba(0,0,0,0.1); border: 1px solid #e2e8f0; overflow: hidden;'>
                <tr>
                    <td style='background: linear-gradient(135deg, #1e3a8a 0%, #3b82f6 100%); padding: 35px 30px; text-align: center;'>
                        <h2 style='color: #ffffff; margin: 0; font-weight: 700; font-size: 24px; letter-spacing: -0.5px;'>Pending Batch Approval</h2>
                        <p style='color: #bfdbfe; margin: 10px 0 0 0; font-size: 15px; font-weight: 500;'>You have {requests.Count} requests awaiting your evaluation</p>
                    </td>
                </tr>
                <tr>
                    <td style='padding: 40px 30px;'>
                        <p style='font-size: 17px; color: #1e293b; margin: 0;'>Hello <strong>{approver.FullName}</strong>,</p>
                        <p style='color: #475569; margin: 12px 0 30px 0; line-height: 1.6;'>The following employees have submitted <strong>{requestTypeDisplay}</strong> requests that require your immediate action:</p>

                        <div style='border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; margin-bottom: 35px; box-shadow: inset 0 2px 4px rgba(0,0,0,0.02);'>
                            <table width='100%' style='border-collapse: collapse;'>
                                <thead>
                                    <tr style='background-color: #f8fafc;'>
                                        <th style='padding: 12px; text-align: left; font-size: 12px; color: #64748b; text-transform: uppercase; letter-spacing: 0.05em; border-bottom: 2px solid #e2e8f0;'>ID</th>
                                        <th style='padding: 12px; text-align: left; font-size: 12px; color: #64748b; text-transform: uppercase; letter-spacing: 0.05em; border-bottom: 2px solid #e2e8f0;'>Staff Name</th>
                                        <th style='padding: 12px; text-align: left; font-size: 12px; color: #64748b; text-transform: uppercase; letter-spacing: 0.05em; border-bottom: 2px solid #e2e8f0;'>Date</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {requestRows.ToString()}
                                </tbody>
                            </table>
                        </div>

                        <table align='center' border='0' cellpadding='0' cellspacing='0'>
                            <tr>
                                <td align='center'>
                                    <a href='{loginUrl}' target='_blank' style='background-color: #2563eb; color: #ffffff; padding: 16px 40px; font-size: 16px; text-decoration: none; font-weight: 700; display: inline-block; border-radius: 10px; border-bottom: 4px solid #1e40af; box-shadow: 0 4px 12px rgba(37, 99, 235, 0.2);'>
                                        OPEN DASHBOARD
                                    </a>
                                </td>
                            </tr>
                        </table>
                    </td>
                </tr>
                <tr>
                    <td style='padding: 20px; text-align: center; background-color: #f8fafc; border-top: 1px solid #f1f5f9;'>
                        <p style='margin: 0; font-size: 12px; color: #94a3b8; font-weight: 600;'>EMS Automail &bull; Batam Plant System</p>
                    </td>
                </tr>
            </table>
        </div>";

                await _emailService.SendEmailAsync(approver.Email, subject, body, bccEmail: bccAddress);
            }
        }
        private async Task NotifyRequestorOfFinalStatusAsync(RequestBase request)
        {
            var recipient = request.Requestor ?? request.Employee;
            if (recipient == null || string.IsNullOrEmpty(recipient.Email))
            {
                _logger.LogWarning(
                    "Cannot send final status notification for Request ID {RequestID}. " +
                    "Requestor and Employee data (or their email) not found. RequestorID: {RequestorID}, EmployeeID: {EmployeeID}",
                    request.RequestID, request.RequestorID, request.EmployeeID);
                return;
            }

            string requestType;
            string effectiveDateInfo;
            if (request is OvertimeRequest ot)
            {
                requestType = "Overtime";
                effectiveDateInfo = ot.OvertimeDate.ToString("dd MMM yyyy");
            }
            else if (request is ShiftChangeRequest sc)
            {
                requestType = "Shift Change";
                effectiveDateInfo = sc.EffectiveDate.ToString("dd MMM yyyy");
            }
            else if (request is AnnualLeaveRequest al)
            {
                requestType = "Annual Leave";
                effectiveDateInfo = $"{al.StartDate:dd MMM} - {al.EndDate:dd MMM yyyy}";
            }
            else
            {
                requestType = "Request";
                effectiveDateInfo = request.RequestDate.ToString("dd MMM yyyy");
            }

            string revisionStatus = request.IsRevised ? "REVISED" : "NEW";
            bool isApproved = request.Status == RequestStatus.Approved;
            string statusText = isApproved ? "Approved" : "Rejected";
            string statusTextColor = isApproved ? "#155724" : "#721c24"; 
            string statusBadgeBg = isApproved ? "#d4edda" : "#f8d7da";  
            string statusBorderColor = isApproved ? "#c3e6cb" : "#f5c6cb";

            string gradientHeader = isApproved ? "linear-gradient(135deg, #28a745 0%, #1e7e34 100%)" : "linear-gradient(135deg, #dc3545 0%, #a71d2a 100%)";

            string subject = $"Result: [{statusText.ToUpper()}] Your {requestType} Request";
            string additionalInfo = "";
            if (!isApproved)
            {
                var rejector = await _context.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.EmployeeID == request.ApprovedBy);
                string rejectorName = rejector != null ? rejector.FullName : "Superior";
                additionalInfo = $@"
            <div style='margin-top: 20px; padding: 15px; background-color: #fff5f5; border-radius: 8px; border: 1px solid #feb2b2;'>
                <p style='margin: 0; font-size: 14px; color: #721c24;'>
                    <strong style='color: #c53030;'>Note:</strong> This request was declined by <strong>{rejectorName}</strong>. 
                    Please contact your superior or check the dashboard for remarks.
                </p>
            </div>";
            }

            var body = $@"
            <div style='background-color: #f7fafc; padding: 40px 10px; font-family: ""Segoe UI"", Tahoma, sans-serif;'>
                <table align='center' border='0' cellpadding='0' cellspacing='0' width='100%' style='max-width: 600px; background-color: #ffffff; border-radius: 16px; border: 1px solid #e2e8f0; box-shadow: 0 10px 15px -3px rgba(0, 0, 0, 0.1); overflow: hidden;'>
                    <tr>
                        <td style='padding: 32px; background: {gradientHeader};'>
                            <span style='background: rgba(255,255,255,0.2); color: white; padding: 4px 12px; border-radius: 20px; font-size: 11px; font-weight: bold; letter-spacing: 1px; text-transform: uppercase;'>Request Status</span>
                            <h2 style='color: #ffffff; margin: 15px 0 0 0; font-size: 28px; font-weight: 600;'>{statusText}</h2>
                        </td>
                    </tr>
                    <tr>
                        <td style='padding: 32px;'>
                            <p style='font-size: 16px; color: #2d3748; margin: 0;'>Hello <strong>{recipient.FullName}</strong>,</p>
                            <p style='font-size: 15px; color: #4a5568; line-height: 1.6; margin: 15px 0 0 0;'>
                                Your <strong>{revisionStatus.ToLower()} {requestType} request</strong> has been processed with the following details:
                            </p>

                            <div style='margin-top: 25px; background: #ffffff; border: 1px solid #e2e8f0; border-radius: 12px; box-shadow: inset 0 2px 4px 0 rgba(0, 0, 0, 0.05); overflow: hidden;'>
                                <table width='100%' cellspacing='0' cellpadding='15'>
                                    <tr style='border-bottom: 1px solid #edf2f7;'>
                                        <td style='color: #718096; font-size: 14px;'>Effective Date</td>
                                        <td style='text-align: right; color: #2d3748; font-weight: bold; font-size: 14px;'>{effectiveDateInfo}</td>
                                    </tr>
                                    <tr>
                                        <td style='color: #718096; font-size: 14px;'>Final Status</td>
                                        <td style='text-align: right;'>
                                            <span style='display: inline-block; padding: 6px 16px; background-color: {statusBadgeBg}; color: {statusTextColor}; border: 1px solid {statusBorderColor}; border-radius: 50px; font-weight: bold; font-size: 13px;'>
                                                {statusText.ToUpper()}
                                            </span>
                                        </td>
                                    </tr>
                                </table>
                            </div>

                            {additionalInfo}

                            <p style='font-size: 13px; color: #a0aec0; margin-top: 30px; line-height: 1.5; font-style: italic;'>
                                * This is an automated notification. A copy has been sent to HR for record-keeping.
                            </p>
                        </td>
                    </tr>
                    <tr>
                        <td style='padding: 20px; text-align: center; background-color: #f8fafc; border-radius: 0 0 16px 16px; border-top: 1px solid #edf2f7;'>
                            <p style='margin: 0; font-size: 12px; color: #a0aec0;'>EMS Automail &bull; OSIE Automotive - Batam Plant - Improvement Team</p>
                        </td>
                    </tr>
                </table>
            </div>";

            try
            {
                var hrEmails = await _context.Employees
                    .Where(e => AppRoles.HRGroup.Contains(e.Role) && e.IsActive && !string.IsNullOrEmpty(e.Email))
                    .Select(e => e.Email!)
                    .ToListAsync();
                var bccString = string.Join(";", hrEmails);

                await _emailService.SendEmailAsync(recipient.Email, subject, body, bccEmail: bccString);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send final status notification email ({Status}) for Request ID {RequestID} to {RecipientEmail}", statusText, request.RequestID, recipient.Email);
            }
        }
        private async Task NotifyNextLeaveApprover(AnnualLeaveRequest request, string nextApproverRole)
        {
            var approvers = await _context.Employees
                .AsNoTracking()
                .Where(e => e.Role == nextApproverRole && e.IsActive && !string.IsNullOrEmpty(e.Email))
                .ToListAsync();
            if (!approvers.Any())
            {
                _logger.LogWarning("No active approvers found for role {Role} for the next stage of leave approval.", nextApproverRole);
                return;
            }
            var subject = $"Annual Leave Request for Approval from {request.Employee?.FullName}";
            var appBaseUrl = _configuration["AppBaseUrl"] ?? "https://localhost:7076";
            var approvalUrl = $"{appBaseUrl}/Account/Login";
            foreach (var approver in approvers)
            {
                string body = $@"
                    <p>Dear {approver.FullName},</p>
                    <p>An annual leave request from <strong>{request.Employee?.FullName}</strong> has been approved by their Engineer and now requires your final approval.</p>
                    <p><strong>Leave Dates:</strong> {request.StartDate:dd MMM yyyy} to {request.EndDate:dd MMM yyyy}</p>
                    <p>Please log in to the dashboard to review and process this request.</p>
                    <p><a href='{approvalUrl}'>Click here to Login</a></p>
                    <p>Thank you.</p>";
                await _emailService.SendEmailAsync(approver.Email, subject, body);
            }
        }
        public async Task<RequestBase?> GetRequestForProcessingAsync(int requestId, string requestType, string approverRole, string approverId)
        {
            IQueryable<RequestBase> query = requestType.Equals("Overtime", StringComparison.OrdinalIgnoreCase)
                ? _context.OvertimeRequests
                : _context.ShiftChangeRequests;
            var request = await query
                .Include(r => r.Employee)
                .Include(r => r.Requestor)
                .FirstOrDefaultAsync(r => r.RequestID == requestId);
            if (request == null)
            {
                return null;
            }
            var approver = await _context.Employees.AsNoTracking().FirstOrDefaultAsync(e => e.EmployeeID == approverId);
            var approverDepartment = approver?.Department;
            var engManagerRoles = new[] {
                AppRoles.AsstManager, AppRoles.EngProcessManager, AppRoles.ExecutiveEngineer, AppRoles.SeniorExecutive
            };
            var engSupervisorRoles = AppRoles.EngineeringSupervisorRoles;
            var isApproverInEngManagerGroup = engManagerRoles.Contains(approverRole);
            var isRequestForEngManagerGroup = request.CurrentApprovalLevel != null &&
                             engManagerRoles.Contains(request.CurrentApprovalLevel);
            var isRequestForEngSupervisorGroup = request.CurrentApprovalLevel != null &&
                        engSupervisorRoles.Contains(request.CurrentApprovalLevel);
            if (isApproverInEngManagerGroup && (isRequestForEngManagerGroup || isRequestForEngSupervisorGroup))
            {
                var accessibleDepts = AppRoles.DepartmentAccessByRole.GetValueOrDefault(approverRole, new List<string>());
                if (request.Employee != null && accessibleDepts.Contains(request.Employee.Department!))
                {
                    return request; 
                }
            }
            var isApproverInEngSupervisorGroup = engSupervisorRoles.Contains(approverRole);
            if (isApproverInEngSupervisorGroup && isRequestForEngSupervisorGroup)
            {
                if (request.Employee != null && request.Employee.Department == approverDepartment)
                {
                    return request; 
                }
            }
            var isProgramApprover = AppRoles.ProgramManagerGroup.Contains(approverRole);
            if (isProgramApprover)
            {
                if (request.CurrentApprovalLevel == approverRole &&
                   (request.SelectedApproverId == approverId || string.IsNullOrEmpty(request.SelectedApproverId)))
                {
                    return request; 
                }
            }
            if (request.CurrentApprovalLevel == approverRole)
            {
                var accessibleDepts = AppRoles.DepartmentAccessByRole.GetValueOrDefault(approverRole, new List<string>());
                if (request.Employee != null && accessibleDepts.Contains(request.Employee.Department!))
                {
                    return request; 
                }
            }
            _logger.LogWarning("Authorization failed for approver {approverId} (Role: {approverRole}) on request {requestId}. Pending level: {pendingLevel}, Selected Approver: {selectedApprover}",
                approverId, approverRole, requestId, request.CurrentApprovalLevel, request.SelectedApproverId);
            return null; 
        }
        private IQueryable<T> GetPendingRequestsQuery<T>(string approverRole, string approverId, string? approverDepartment) where T : RequestBase
        {
            var query = _context.Set<T>()
                .Include(r => r.Employee)
                .Include(r => r.Requestor)
                .Where(r => r.Status == RequestStatus.Pending)
                .AsQueryable();
            if (AppRoles.ProgramManagerGroup.Contains(approverRole))
            {
                return query.Where(r => r.CurrentApprovalLevel == approverRole &&
                                        (r.SelectedApproverId == approverId || string.IsNullOrEmpty(r.SelectedApproverId)))
                             .OrderByDescending(r => r.RequestDate);
            }
            else if (approverRole == AppRoles.OperationalManager)
            {
                return query.Where(r => r.CurrentApprovalLevel == approverRole)
                             .OrderByDescending(r => r.RequestDate);
            }
            else
            {
                List<string> accessibleDepts;
                if (AppRoles.EngineeringSupervisorRoles.Contains(approverRole) && !string.IsNullOrEmpty(approverDepartment))
                {
                    accessibleDepts = new List<string> { approverDepartment };
                }
                else
                {
                    accessibleDepts = AppRoles.DepartmentAccessByRole.GetValueOrDefault(approverRole, new List<string>());
                }
                var approvalPoolRoles = new List<string>();
                var engManagerRoles = new[] {
                          AppRoles.AsstManager, AppRoles.EngProcessManager, AppRoles.ExecutiveEngineer, AppRoles.SeniorExecutive
                        };
                var engSupervisorRoles = AppRoles.EngineeringSupervisorRoles;
                if (engManagerRoles.Contains(approverRole))
                {
                    approvalPoolRoles.AddRange(engManagerRoles);
                    approvalPoolRoles.AddRange(engSupervisorRoles);
                    approvalPoolRoles = approvalPoolRoles.Distinct().ToList();
                }
                else if (engSupervisorRoles.Contains(approverRole))
                {
                    approvalPoolRoles.AddRange(engSupervisorRoles);
                }
                else if (AppRoles.ManagerGroup.Contains(approverRole))
                {
                    var allRolesInAccessibleDepts = AppRoles.RolesByDepartment
                    .Where(dept => accessibleDepts.Contains(dept.Key))
                    .SelectMany(dept => dept.Value)
                    .Distinct();
                    approvalPoolRoles.AddRange(allRolesInAccessibleDepts);
                }
                else
                {
                    approvalPoolRoles.Add(approverRole);
                }
                var subordinateRoles = AppRoles.DepartmentalSubordinateRoles
                    .Where(dept => accessibleDepts.Contains(dept.Key)) 
                    .SelectMany(dept => dept.Value) 
                    .Where(hierarchy => approvalPoolRoles.Contains(hierarchy.Key)) 
                    .SelectMany(hierarchy => hierarchy.Value) 
                    .Distinct()
                    .ToList();
                var rolesToView = approvalPoolRoles.Union(subordinateRoles).ToList();
                var baseQuery = query.Where(r =>
                r.CurrentApprovalLevel != null && rolesToView.Contains(r.CurrentApprovalLevel) &&
                r.Employee != null &&
                r.Employee.Department != null &&
                accessibleDepts.Contains(r.Employee.Department));
                if (!engManagerRoles.Contains(approverRole))
                {
                    baseQuery = baseQuery.Where(r => string.IsNullOrEmpty(r.SelectedApproverId) || r.SelectedApproverId == approverId);
                }
                return baseQuery.OrderByDescending(r => r.RequestDate);
            }
        }
        private void SetApprovalFields(RequestBase request, string approverId, string approverRole)
        {
            var now = DateTime.Now;
            var departmentManagerRoles = new HashSet<string>
            {
                AppRoles.ExecutiveEngineer,
                AppRoles.SeniorExecutive,
                AppRoles.AsstEquipmentManager,
                AppRoles.AsstQAManager,
                AppRoles.AsstTestingManager,
                AppRoles.AsstManager,
                AppRoles.ProdManager,
                AppRoles.EngProcessManager,
                AppRoles.ManagerFacility,
                AppRoles.QAManager,
                AppRoles.TestingManager,
                AppRoles.EquipmentManager,
                AppRoles.AsstManagerProgram,
                AppRoles.AsstPlanningManager,
                AppRoles.ManagerProgram,
                AppRoles.SnrProgramManager,
                AppRoles.PlanningManager, 
                AppRoles.HRManager,
                AppRoles.Superintendent
            };

            if (departmentManagerRoles.Contains(approverRole))
            {
                request.DeptMgrApprovedByID = approverId;
                request.DeptMgrApprovalDate = now;
                request.ApprovedBy = approverId;
                request.ApprovalDate = now;
            }
            else if (approverRole == AppRoles.OperationalManager)
            {
                request.OMApprovedByID = approverId;
                request.OMApprovalDate = now;
                request.ApprovedBy = approverId;
                request.ApprovalDate = now;
            }
        }
        public async Task<List<Employee>> GetPotentialApproversAsync(string currentUserRole)
        {
            var approverRoles = new List<string>();
            if (currentUserRole == AppRoles.AsstManagerProgram)
            {
                approverRoles.AddRange(new[] {
            AppRoles.OperationalManager,
            AppRoles.ManagerProgram,
            AppRoles.SnrProgramManager
                 });
            }
            else if (AppRoles.ManagerLeaveRequesters.Contains(currentUserRole))
            {
                approverRoles.Add(AppRoles.OperationalManager);
            }
            if (!approverRoles.Any())
            {
                return new List<Employee>();
            }
            var potentialApprovers = await _context.Employees
                .Where(e => e.IsActive && approverRoles.Contains(e.Role))
                .OrderBy(e => e.FullName) 
                .ToListAsync();
            return potentialApprovers;
        }
        private string? GetNextApprovalStep(RequestBase request, string currentApproverRole)
        {
            var requestorDepartment = request.Employee?.Department ?? string.Empty;
            var isProgramDept = requestorDepartment == "Program/PPIC";
            return request switch
            {
                OvertimeRequest => HandleOvertimeApproval(isProgramDept, currentApproverRole),
                ShiftChangeRequest => null,
                _ => null
            };
        }

        private string? HandleOvertimeApproval(bool isProgramDept, string currentApproverRole)
        {
            if (currentApproverRole == AppRoles.OperationalManager)
            {
                return null;
            }

            if (isProgramDept)
            {
                if (currentApproverRole == AppRoles.AsstPlanningManager ||
                    currentApproverRole == AppRoles.PlanningManager)
                {
                    return AppRoles.OperationalManager;
                }
                if (currentApproverRole == AppRoles.AsstManagerProgram ||
                    currentApproverRole == AppRoles.ManagerProgram)
                {
                    return AppRoles.OperationalManager;
                }

                if (currentApproverRole == AppRoles.SnrProgramManager)
                {
                    return null;
                }
            }

            if (AppRoles.ManagerGroup.Contains(currentApproverRole))
            {
                return AppRoles.OperationalManager;
            }

            return null;
        }
        public async Task ReroutePendingApprovalsAsync(string managerId)
        {
            var managerOnLeave = await _context.Employees
              .AsNoTracking()
              .FirstOrDefaultAsync(e => e.EmployeeID == managerId);
            if (managerOnLeave == null || managerOnLeave.Status != EmployeeStatus.AnnualLeave)
            {
                _logger.LogWarning("ReroutePendingApprovalsAsync called, but manager condition is invalid. ManagerID: {ManagerID}, Status: {Status}", managerId, managerOnLeave?.Status);
                return;
            }
            var nextApprover = await FindNextAvailableApproverAsync(managerOnLeave);
            if (nextApprover == null)
            {
                _logger.LogError("REROUTE FAILED: Manager {Name} (ID: {Id}) is on leave, but NO available subordinate approver was found.", managerOnLeave.FullName, managerOnLeave.EmployeeID);
                await NotifyAdminOfRerouteFailure(managerOnLeave, null);
                return;
            }
            _logger.LogInformation("Manager {ManagerName} (ID: {ManagerId}) on leave. Rerouting pending approvals to {ApproverName} (ID: {ApproverId}, Role: {ApproverRole})",
              managerOnLeave.FullName, managerOnLeave.EmployeeID, nextApprover.FullName, nextApprover.EmployeeID, nextApprover.Role);
            string managerRole = managerOnLeave.Role;
            var pendingOT = await _context.OvertimeRequests
              .Where(r => r.Status == RequestStatus.Pending && (r.CurrentApprovalLevel == managerRole || r.SelectedApproverId == managerId))
              .ToListAsync();
            var pendingSC = await _context.ShiftChangeRequests
              .Where(r => r.Status == RequestStatus.Pending && (r.CurrentApprovalLevel == managerRole || r.SelectedApproverId == managerId))
              .ToListAsync();
            var pendingAL = await _context.AnnualLeaveRequests
              .Where(r => r.Status == RequestStatus.Pending && (r.CurrentApprovalLevel == managerRole || r.Approval1ById == managerId))
              .ToListAsync();
            var allRequests = new List<RequestBase>();
            allRequests.AddRange(pendingOT);
            allRequests.AddRange(pendingSC);
            allRequests.AddRange(pendingAL);
            if (!allRequests.Any())
            {
                _logger.LogInformation("Manager {Name} on leave, but has no pending approvals to reroute.", managerOnLeave.FullName);
                return;
            }
            foreach (var request in allRequests)
            {
                _logger.LogInformation("Rerouting RequestID {Id} ({Type}) to {Role}", request.RequestID, request.GetType().Name, nextApprover.Role);
                request.CurrentApprovalLevel = nextApprover.Role;
                request.LastNotifiedUtc = DateTime.UtcNow;
                if (request.SelectedApproverId == managerId)
                {
                    request.SelectedApproverId = nextApprover.EmployeeID;
                }
                if (request is AnnualLeaveRequest alr && alr.Approval1ById == managerId)
                {
                    alr.Approval1ById = nextApprover.EmployeeID;
                }
            }
            await _context.SaveChangesAsync();
            await NotifyNewApproverOfReroute(nextApprover, managerOnLeave, allRequests);
        }
        public async Task<Employee?> FindNextAvailableApproverAsync(Employee managerOnLeave)
        {
            if (string.IsNullOrEmpty(managerOnLeave.Department) || string.IsNullOrEmpty(managerOnLeave.Role))
                return null;
            var queue = new Queue<string>();
            var visitedRoles = new HashSet<string> { managerOnLeave.Role };
            var seedRoles = GetDirectSubordinateRoles(managerOnLeave.Role, managerOnLeave.Department);
            var rankedSeedRoles = RankSubordinateRoles(seedRoles);
            foreach (var role in rankedSeedRoles)
            {
                if (visitedRoles.Add(role))
                {
                    queue.Enqueue(role);
                }
            }
            while (queue.Any())
            {
                var currentRoleToTest = queue.Dequeue();
                var approversInRole = await _context.Employees
          .Where(e => e.Department == managerOnLeave.Department &&
               e.Role == currentRoleToTest &&
               e.IsActive)
          .ToListAsync();
                if (!approversInRole.Any())
                {
                    _logger.LogInformation("Reroute check: Role {Role} has no active employees, skipping.", currentRoleToTest);
                    continue; 
                }
                var availableApprover = approversInRole.FirstOrDefault(e => e.Status == EmployeeStatus.Available);
                if (availableApprover != null)
                {
                    _logger.LogInformation("Reroute check: Found available approver {Name} (ID: {Id}) in role {Role}.",
                      availableApprover.FullName, availableApprover.EmployeeID, currentRoleToTest);
                    return availableApprover; 
                }
                _logger.LogInformation("Reroute check: All employees in role {Role} are on leave. Checking subordinates.", currentRoleToTest);
                var subordinateRoles = GetDirectSubordinateRoles(currentRoleToTest, managerOnLeave.Department);
                var rankedSubRoles = RankSubordinateRoles(subordinateRoles);
                foreach (var subRole in rankedSubRoles)
                {
                    if (visitedRoles.Add(subRole)) 
                    {
                        queue.Enqueue(subRole);
                    }
                }
            }
            return null;
        }
        public async Task<Employee?> GetFinalApproverAsync(Employee intendedApprover)
        {
            if (intendedApprover.Status == EmployeeStatus.Available)
            {
                return intendedApprover;
            }
            _logger.LogWarning("Intended approver {Name} is on leave. Finding replacement.", intendedApprover.FullName);
            return await FindNextAvailableApproverAsync(intendedApprover);
        }
        public async Task<Employee?> GetFinalApproverAsync(string intendedRole, string? department)
        {
            if (string.IsNullOrEmpty(department)) return null;
            var managerRolesInDept = new List<string>();
            if (department == "Engineering Process")
            {
                    managerRolesInDept.AddRange(new[] {
              AppRoles.EngProcessManager,
              AppRoles.AsstManager,
              AppRoles.SeniorExecutive,
              AppRoles.ExecutiveEngineer
            });
            }
            else
            {
                managerRolesInDept.Add(intendedRole);
            }
            var prioritizedManagerRoles = managerRolesInDept
        .Distinct()
        .OrderByDescending(r => RoleRank.GetValueOrDefault(r, 0))
        .ToList();
            if (!prioritizedManagerRoles.Any())
            {
                _logger.LogError("No manager roles are defined for intended role {intendedRole} in dept {Dept}. Cannot assign approver.", intendedRole, department);
                return null;
            }
            foreach (var roleToTest in prioritizedManagerRoles)
            {
                var approversInRole = await _context.Employees
                  .Where(e => e.Role == roleToTest && e.Department == department && e.IsActive)
                  .ToListAsync();
                var availableApprover = approversInRole.FirstOrDefault(e => e.Status == EmployeeStatus.Available);
                if (availableApprover != null)
                {
                    _logger.LogInformation("Found available approver {Name} with role {Role} for dept {Dept}.",
            availableApprover.FullName, roleToTest, department);
                    return availableApprover; 
                }
            }
            var highestRankedManagerRole = prioritizedManagerRoles.First(); 
            var managerOnLeave = await _context.Employees
        .FirstOrDefaultAsync(e => e.Role == highestRankedManagerRole && e.Department == department && e.IsActive);
            if (managerOnLeave != null)
            {
                _logger.LogWarning("All approvers in roles ({Roles}) for dept {Dept} are on leave. Attempting to delegate from {Name}.",
                  string.Join(",", prioritizedManagerRoles), department, managerOnLeave.FullName);
                return await FindNextAvailableApproverAsync(managerOnLeave); 
            }
            _logger.LogError("No active employees found for ANY manager roles ({Roles}) in dept {Dept}. Cannot assign approver.",
        string.Join(",", prioritizedManagerRoles), department);
            return null;
        }
        private List<string> GetDirectSubordinateRoles(string managerRole, string department)
        {
            if (AppRoles.DepartmentalSubordinateRoles.TryGetValue(department, out var hierarchy))
            {
                if (hierarchy.TryGetValue(managerRole, out var subordinates))
                {
                    return subordinates;
                }
            }
            return new List<string>();
        }
        private List<string> RankSubordinateRoles(List<string> roles)
        {
            var approverRoles = AppRoles.ManagerGroup
              .Concat(AppRoles.SupervisorGroup)
              .Concat(AppRoles.EngineeringSupervisorRoles)
              .Concat(AppRoles.ProgramManagerGroup)
              .ToHashSet();
            return roles
              .Where(r => approverRoles.Contains(r)) 
                      .OrderByDescending(r => RoleRank.GetValueOrDefault(r, 0)) 
                      .ToList();
        }
        private async Task NotifyNewApproverOfReroute(Employee newApprover, Employee managerOnLeave, List<RequestBase> requests)
        {
            if (newApprover == null || string.IsNullOrEmpty(newApprover.Email))
            {
                _logger.LogError("NotifyNewApproverOfReroute: Cannot send notification. The new approver (ID: {ApproverID}) is null or has no email.", newApprover?.EmployeeID);
                return;
            }
            var subject = $"[ACTION REQUIRED] {requests.Count} request(s) rerouted to you";
            var appBaseUrl = _configuration["AppBaseUrl"] ?? "https://localhost:7076";
            var approvalUrl = $"{appBaseUrl}/Account/Login";
            var body = new StringBuilder();
            body.Append($"<p>Dear {newApprover.FullName},</p>");
            body.Append($"<p>Your superior, <strong>{managerOnLeave.FullName}</strong>, is currently on Annual Leave.");
            body.Append($" The following <strong>{requests.Count} pending request(s)</strong> have been automatically rerouted to you for approval:</p>");
            body.Append("<table border='1' cellpadding='5' style='border-collapse: collapse; width: 100%;'>");
            body.Append("<tr style='background-color: #f2f2f2;'><th>Req ID</th><th>Type</th><th>Employee</th><th>Request Date</th></tr>");
            foreach (var req in requests)
            {
                var reqType = req is OvertimeRequest ? "Overtime" : (req is ShiftChangeRequest ? "ShiftChange" : "AnnualLeave");
                var reqForEmployee = await _context.Employees.FindAsync(req.EmployeeID);
                body.Append($"<tr><td>{req.RequestID}</td><td>{reqType}</td><td>{reqForEmployee?.FullName ?? req.EmployeeID}</td><td>{req.RequestDate:dd-MMM-yyyy}</td></tr>");
            }
            body.Append("</table>");
            body.Append($"<p>Please log in to your dashboard to review and approve:</p>");
            body.Append($"<a href='{approvalUrl}' style='display: inline-block; padding: 10px 15px; font-size: 14px; font-weight: bold; color: white; background-color: #007bff; text-decoration: none; border-radius: 5px;'>Login to Dashboard</a>");
            try
            {
                _logger.LogInformation("Sending reroute notification email to {Email} for {RequestCount} requests from {ManagerOnLeave}", newApprover.Email, requests.Count, managerOnLeave.FullName);
                await _emailService.SendEmailAsync(newApprover.Email, subject, body.ToString());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send reroute notification email to {Email} (Approver ID: {ApproverID})", newApprover.Email, newApprover.EmployeeID);
            }
        }
        private async Task NotifyAdminOfRerouteFailure(Employee managerOnLeave, RequestBase? request)
        {
            var adminEmails = await _context.Employees
              .Where(e => (e.Role == AppRoles.HRManager || e.Role == AppRoles.OperationalManager) && e.IsActive && !string.IsNullOrEmpty(e.Email))
              .Select(e => e.Email)
              .ToListAsync();
            if (!adminEmails.Any()) return;
            var subject = "[ERROR] Approval Reroute Failed";
            var body = new StringBuilder();
            body.Append($"<p><strong>This is an automated alert.</strong></p>");
            body.Append($"<p>Approval rerouting failed. <strong>{managerOnLeave.FullName} (ID: {managerOnLeave.EmployeeID}, Role: {managerOnLeave.Role})</strong> is on Annual Leave, but the system could not find any available subordinate approver.</p>");
            if (request != null)
            {
                body.Append($"<p>This failure occurred while trying to reroute <strong>Request ID {request.RequestID}</strong>.</p>");
            }
            else
            {
                body.Append($"<p>This failure occurred when the manager set their status to 'On Annual Leave'. <strong>All pending requests for this manager are now stuck.</strong></p>");
            }
            body.Append($"<p><strong>Manual intervention is required.</strong> Please check the system configuration or employee statuses.</p>");
            foreach (var adminEmail in adminEmails)
            {
                await _emailService.SendEmailAsync(adminEmail, subject, body.ToString());
            }
        }
        #endregion
    }
}