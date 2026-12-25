using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using System.Text;
namespace EmployeeManagementApp.Services
{
    public class ApprovalReminderService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<ApprovalReminderService> _logger;
        private readonly TimeZoneInfo _localTimeZone;
        private static readonly Dictionary<string, TimeOnly> DailyReminderTimes = new()
        {
            { AppRoles.SnrProgramManager, new TimeOnly(10, 0) }
        };
        private static readonly Dictionary<string, DateOnly> _lastDailyReminderSent = new();
        private static readonly Dictionary<string, TimeSpan> ReminderIntervals = new()
        {
            { "EngineerGroup", TimeSpan.FromHours(1) },
            { AppRoles.ExecutiveEngineer, TimeSpan.FromHours(1) },
            { AppRoles.SeniorExecutive, TimeSpan.FromHours(1) },
            { AppRoles.EngProcessManager, TimeSpan.FromHours(1) },
            { AppRoles.Superintendent , TimeSpan.FromHours(1) },
            { AppRoles.ProdManager, TimeSpan.FromHours(1) },
            { AppRoles.QAManager, TimeSpan.FromHours(1) },
            { AppRoles.TestingManager, TimeSpan.FromHours(1) },
            { AppRoles.EquipmentManager, TimeSpan.FromHours(1) },
            { AppRoles.AsstManagerProgram, TimeSpan.FromHours(1) },
            { AppRoles.AsstPlanningManager, TimeSpan.FromHours(1) },
            { AppRoles.ManagerProgram, TimeSpan.FromHours(1) },
            { AppRoles.ManagerFacility, TimeSpan.FromHours(1) },
            { AppRoles.OperationalManager, TimeSpan.FromHours(2) }
        };
        private static readonly TimeSpan DefaultReminderInterval = TimeSpan.FromHours(2);
        public ApprovalReminderService(IServiceProvider serviceProvider, ILogger<ApprovalReminderService> logger)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            try
            {
                _localTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                _logger.LogWarning("Time zone 'SE Asia Standard Time' not found. Falling back to UTC+7.");
                _localTimeZone = TimeZoneInfo.CreateCustomTimeZone("WIB", TimeSpan.FromHours(7), "WIB", "WIB");
            }
        }
        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Approval Reminder Service is starting.");
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await CheckAndSendRoleBasedReminders(stoppingToken);
                    await CheckAndSendIndividualLeaveReminders(stoppingToken);
                    await CheckAndSendDailyReminders(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "An error occurred in Approval Reminder Service execution.");
                }
                var checkInterval = TimeSpan.FromMinutes(15);
                _logger.LogInformation("Approval Reminder Service will run again in {minutes} minute(s).", checkInterval.TotalMinutes);
                await Task.Delay(checkInterval, stoppingToken);
            }
            _logger.LogInformation("Approval Reminder Service is stopping.");
        }
        private async Task CheckAndSendDailyReminders(CancellationToken stoppingToken)
        {
            var localNow = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _localTimeZone);
            var currentDate = DateOnly.FromDateTime(localNow);
            foreach (var reminderConfig in DailyReminderTimes)
            {
                var roleName = reminderConfig.Key;
                var reminderTime = reminderConfig.Value;
                bool hasSentToday = _lastDailyReminderSent.TryGetValue(roleName, out var lastSentDate) && lastSentDate == currentDate;
                if (localNow.TimeOfDay >= reminderTime.ToTimeSpan() && !hasSentToday)
                {
                    _logger.LogInformation("Executing daily reminder check for role: {RoleName} at {Time}", roleName, localNow);
                    using var scope = _serviceProvider.CreateScope();
                    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
                    var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
                    var appBaseUrl = config.GetValue<string>("AppBaseUrl") ?? "https://localhost:7076";

                    var pendingOvertimes = await dbContext.OvertimeRequests
                        .Where(r => r.Status == RequestStatus.Pending && r.CurrentApprovalLevel == roleName)
                        .Include(r => r.Employee)
                        .ToListAsync(stoppingToken);
                    var pendingShiftChanges = await dbContext.ShiftChangeRequests
                        .Where(r => r.Status == RequestStatus.Pending && r.CurrentApprovalLevel == roleName)
                        .Include(r => r.Employee)
                        .ToListAsync(stoppingToken);
                    var pendingLeaves = await dbContext.AnnualLeaveRequests
                        .Where(r => r.Status == RequestStatus.Pending && r.CurrentApprovalLevel == roleName)
                        .Include(r => r.Employee)
                        .ToListAsync(stoppingToken);

                    var pendingRequests = new List<RequestBase>();
                    pendingRequests.AddRange(pendingOvertimes);
                    pendingRequests.AddRange(pendingShiftChanges);
                    pendingRequests.AddRange(pendingLeaves);

                    if (!pendingRequests.Any())
                    {
                        _logger.LogInformation("No pending approvals found for daily reminder for role: {RoleName}.", roleName);
                        _lastDailyReminderSent[roleName] = currentDate;
                        continue;
                    }

                    var approvers = await dbContext.Employees
                        .Where(e => e.Role == roleName && e.IsActive && e.Status == EmployeeStatus.Available && !string.IsNullOrEmpty(e.Email))
                        .ToListAsync(stoppingToken);

                    if (!approvers.Any()) continue;

                    var tableRows = new StringBuilder();
                    int rowCount = 0;
                    foreach (var request in pendingRequests)
                    {
                        string requestType = request switch
                        {
                            OvertimeRequest => "Overtime",
                            ShiftChangeRequest => "Shift Change",
                            AnnualLeaveRequest => "Annual Leave",
                            _ => "Unknown"
                        };
                        string rowBgColor = (rowCount % 2 == 0) ? "#ffffff" : "#f8fafc";

                        tableRows.Append($@"
            <tr style='background-color: {rowBgColor};'>
                <td style='padding: 14px 12px; border-bottom: 1px solid #e2e8f0; font-size: 14px; color: #1e293b;'>{requestType}</td>
                <td style='padding: 14px 12px; border-bottom: 1px solid #e2e8f0; font-size: 14px; color: #0f172a; font-weight: 600;'>{request.Employee?.FullName ?? "N/A"}</td>
                <td style='padding: 14px 12px; border-bottom: 1px solid #e2e8f0; font-size: 14px; color: #64748b;'>{request.RequestDate:dd-MMM-yyyy}</td>
            </tr>");
                        rowCount++;
                    }

                    var subject = $"[DAILY REMINDER] You have {pendingRequests.Count} request(s) awaiting approval";

                    foreach (var approver in approvers)
                    {
                        var finalBody = $@"
        <div style='background-color: #f1f5f9; padding: 30px 10px; font-family: ""Segoe UI"", Roboto, Helvetica, Arial, sans-serif;'>
            <table align='center' border='0' cellpadding='0' cellspacing='0' width='100%' style='max-width: 600px; background-color: #ffffff; border-radius: 16px; border: 1px solid #e2e8f0; box-shadow: 0 10px 25px rgba(0, 0, 0, 0.08); overflow: hidden;'>
                <tr>
                    <td style='padding: 35px 30px; background: linear-gradient(135deg, #1e3a8a 0%, #3b82f6 100%);'>
                        <span style='background: rgba(255,255,255,0.2); color: white; padding: 5px 12px; border-radius: 20px; font-size: 11px; font-weight: bold; letter-spacing: 1px; text-transform: uppercase;'>Daily Summary</span>
                        <h2 style='color: #ffffff; margin: 15px 0 0 0; font-size: 24px; font-weight: 700;'>Hello, {approver.FullName}</h2>
                    </td>
                </tr>
                <tr>
                    <td style='padding: 40px 30px;'>
                        <p style='font-size: 16px; color: #334155; line-height: 1.6; margin: 0;'>This is a reminder that you have <strong>{pendingRequests.Count} pending request(s)</strong> waiting for your evaluation in the system.</p>
                        
                        <div style='margin-top: 30px; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05);'>
                            <table width='100%' cellspacing='0' cellpadding='0' style='border-collapse: collapse;'>
                                <thead style='background-color: #f8fafc;'>
                                    <tr>
                                        <th style='padding: 12px; text-align: left; font-size: 12px; color: #64748b; text-transform: uppercase; letter-spacing: 0.05em; border-bottom: 2px solid #e2e8f0;'>Type</th>
                                        <th style='padding: 12px; text-align: left; font-size: 12px; color: #64748b; text-transform: uppercase; letter-spacing: 0.05em; border-bottom: 2px solid #e2e8f0;'>Staff</th>
                                        <th style='padding: 12px; text-align: left; font-size: 12px; color: #64748b; text-transform: uppercase; letter-spacing: 0.05em; border-bottom: 2px solid #e2e8f0;'>Date</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {tableRows.ToString()}
                                </tbody>
                            </table>
                        </div>

                        <table width='100%' border='0' cellspacing='0' cellpadding='0' style='margin-top: 40px;'>
                            <tr>
                                <td align='center'>
                                    <a href='{appBaseUrl}/Account/Login' style='display: inline-block; padding: 16px 40px; background-color: #2563eb; color: #ffffff; text-decoration: none; border-radius: 10px; font-weight: bold; font-size: 16px; border-bottom: 4px solid #1e40af; box-shadow: 0 4px 12px rgba(37, 99, 235, 0.2);'>
                                        Go to Dashboard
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

                        await emailService.SendEmailAsync(approver.Email, subject, finalBody);
                    }
                    _lastDailyReminderSent[roleName] = currentDate;
                    _logger.LogInformation("Sent daily reminders for role {RoleName} to {ApproverCount} approver(s).", roleName, approvers.Count);
                }
            }
        }
        private async Task CheckAndSendRoleBasedReminders(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Checking for role-based and superior-based pending approvals at {time}", DateTimeOffset.Now);
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var appBaseUrl = config.GetValue<string>("AppBaseUrl") ?? "https://localhost:7076";

            var pendingOvertime = await dbContext.OvertimeRequests
                .Where(r => r.Status == RequestStatus.Pending && r.CurrentApprovalLevel != null)
                .Include(r => r.Employee).ToListAsync(stoppingToken);

            var pendingShiftChanges = await dbContext.ShiftChangeRequests
                .Where(r => r.Status == RequestStatus.Pending && r.CurrentApprovalLevel != null)
                .Include(r => r.Employee).ToListAsync(stoppingToken);

            var pendingRoleLeaves = await dbContext.AnnualLeaveRequests
                .Where(r => r.Status == RequestStatus.Pending && r.CurrentApprovalLevel != null)
                .Include(r => r.Employee).ToListAsync(stoppingToken);

            var allPendingRequests = new List<RequestBase>();
            allPendingRequests.AddRange(pendingOvertime);
            allPendingRequests.AddRange(pendingShiftChanges);
            allPendingRequests.AddRange(pendingRoleLeaves);
            var requestsToRemind = allPendingRequests
                .Where(req =>
                {
                    var roleKey = req.CurrentApprovalLevel ?? "Default";
                    var cooldown = ReminderIntervals.GetValueOrDefault(roleKey, DefaultReminderInterval);
                    var threshold = DateTime.UtcNow.Subtract(cooldown);

                    return req.LastNotifiedUtc == null || req.LastNotifiedUtc < threshold;
                }).ToList();

            if (!requestsToRemind.Any())
            {
                _logger.LogInformation("No requests found that need a reminder.");
                return;
            }
            var specificApproverReminders = requestsToRemind
                .Where(r => !string.IsNullOrEmpty(r.SelectedApproverId))
                .GroupBy(r => r.SelectedApproverId!);
            var roleBasedReminders = requestsToRemind
                .Where(r => string.IsNullOrEmpty(r.SelectedApproverId))
                .GroupBy(r => r.CurrentApprovalLevel!);
            foreach (var approverGroup in specificApproverReminders)
            {
                if (stoppingToken.IsCancellationRequested) break;

                var approverId = approverGroup.Key;
                var approver = await dbContext.Employees
                    .FirstOrDefaultAsync(e => e.EmployeeID == approverId && e.IsActive, stoppingToken);
                if (approver != null && !string.IsNullOrEmpty(approver.Email) && approver.Status == EmployeeStatus.Available)
                {
                    await SendConsolidatedReminderEmail(emailService, approver, approverGroup.ToList(), appBaseUrl);
                }
            }
            foreach (var roleGroup in roleBasedReminders)
            {
                if (stoppingToken.IsCancellationRequested) break;

                var roleName = roleGroup.Key;
                var requestsForRole = roleGroup.ToList();
                var approvers = await dbContext.Employees
                    .Where(e => e.Role == roleName &&
                                e.IsActive &&
                                e.Status == EmployeeStatus.Available &&
                                !string.IsNullOrEmpty(e.Email))
                    .ToListAsync(stoppingToken);

                foreach (var approver in approvers)
                {
                    var filteredRequestsForThisApprover = requestsForRole.Where(req =>
                    {
                        var requestorDept = req.Employee?.Department;
                        if (string.IsNullOrEmpty(requestorDept)) return true;

                        if (AppRoles.DepartmentAccessByRole.TryGetValue(roleName, out var accessibleDepts))
                        {
                            return accessibleDepts.Contains(requestorDept);
                        }
                        return approver.Department == requestorDept;
                    }).ToList();

                    if (filteredRequestsForThisApprover.Any())
                    {
                        await SendConsolidatedReminderEmail(emailService, approver, filteredRequestsForThisApprover, appBaseUrl);
                    }
                }
            }
            foreach (var request in requestsToRemind)
            {
                request.LastNotifiedUtc = DateTime.UtcNow;
            }

            await dbContext.SaveChangesAsync(stoppingToken);
            _logger.LogInformation("Sent consolidated reminders for {count} requests.", requestsToRemind.Count);
        }
        private async Task SendConsolidatedReminderEmail(IEmailService emailService, Employee approver, List<RequestBase> requests, string appBaseUrl)
        {
            try
            {
                var subject = $"[REMINDER] You have {requests.Count} request(s) awaiting approval";
                var loginUrl = $"{appBaseUrl}/Account/Login";

                var tableRows = new StringBuilder();
                int rowCount = 0;
                foreach (var request in requests)
                {
                    string requestType = request switch
                    {
                        OvertimeRequest => "Overtime",
                        ShiftChangeRequest => "Shift Change",
                        AnnualLeaveRequest => "Annual Leave",
                        _ => "Unknown"
                    };
                    string rowBgColor = (rowCount % 2 == 0) ? "#ffffff" : "#f8fafc";

                    tableRows.Append($@"
                <tr style='background-color: {rowBgColor};'>
                    <td style='padding: 14px 12px; border-bottom: 1px solid #e2e8f0; font-size: 14px; color: #1e293b;'>{requestType}</td>
                    <td style='padding: 14px 12px; border-bottom: 1px solid #e2e8f0; font-size: 14px; color: #0f172a; font-weight: 600;'>{request.Employee?.FullName ?? "N/A"}</td>
                    <td style='padding: 14px 12px; border-bottom: 1px solid #e2e8f0; font-size: 14px; color: #64748b;'>{request.RequestDate:dd-MMM-yyyy}</td>
                </tr>");
                    rowCount++;
                }

                var finalBody = $@"
                <div style='background-color: #f1f5f9; padding: 40px 10px; font-family: ""Segoe UI"", Roboto, Helvetica, Arial, sans-serif;'>
                    <table align='center' border='0' cellpadding='0' cellspacing='0' width='100%' style='max-width: 600px; background-color: #ffffff; border-radius: 16px; border: 1px solid #e2e8f0; box-shadow: 0 10px 25px rgba(0, 0, 0, 0.08); overflow: hidden;'>
                        <tr>
                            <td style='padding: 35px 30px; background: linear-gradient(135deg, #1e3a8a 0%, #3b82f6 100%);'>
                                <span style='background: rgba(255,255,255,0.2); color: white; padding: 5px 12px; border-radius: 20px; font-size: 11px; font-weight: bold; letter-spacing: 1px; text-transform: uppercase;'>Approval Reminder</span>
                                <h2 style='color: #ffffff; margin: 15px 0 0 0; font-size: 24px; font-weight: 700;'>Hello, {approver.FullName}</h2>
                            </td>
                        </tr>
                        <tr>
                            <td style='padding: 40px 30px;'>
                                <p style='font-size: 16px; color: #334155; line-height: 1.6; margin: 0;'>
                                    This is a notification that you have <strong>{requests.Count} pending request(s)</strong> awaiting your evaluation in the system.
                                </p>
                
                                <div style='margin-top: 30px; border: 1px solid #e2e8f0; border-radius: 12px; overflow: hidden; box-shadow: 0 4px 6px -1px rgba(0, 0, 0, 0.05);'>
                                    <table width='100%' cellspacing='0' cellpadding='0' style='border-collapse: collapse;'>
                                        <thead>
                                            <tr style='background-color: #f8fafc;'>
                                                <th style='padding: 12px; text-align: left; font-size: 12px; color: #64748b; text-transform: uppercase; letter-spacing: 0.05em; border-bottom: 2px solid #e2e8f0;'>Type</th>
                                                <th style='padding: 12px; text-align: left; font-size: 12px; color: #64748b; text-transform: uppercase; letter-spacing: 0.05em; border-bottom: 2px solid #e2e8f0;'>Employee</th>
                                                <th style='padding: 12px; text-align: left; font-size: 12px; color: #64748b; text-transform: uppercase; letter-spacing: 0.05em; border-bottom: 2px solid #e2e8f0;'>Date</th>
                                            </tr>
                                        </thead>
                                        <tbody>
                                            {tableRows.ToString()}
                                        </tbody>
                                    </table>
                                </div>

                                <table width='100%' border='0' cellspacing='0' cellpadding='0' style='margin-top: 40px;'>
                                    <tr>
                                        <td align='center'>
                                            <a href='{loginUrl}' style='display: inline-block; padding: 16px 40px; background-color: #2563eb; color: #ffffff; text-decoration: none; border-radius: 10px; font-weight: bold; font-size: 16px; border-bottom: 4px solid #1e40af; box-shadow: 0 4px 12px rgba(37, 99, 235, 0.2);'>
                                                Open Dashboard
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

                await emailService.SendEmailAsync(approver.Email, subject, finalBody);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send consolidated reminder email to {Email}", approver.Email);
            }
        }
        private async Task CheckAndSendIndividualLeaveReminders(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Checking for individual pending annual leaves at {time}", DateTimeOffset.Now);
            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var emailService = scope.ServiceProvider.GetRequiredService<IEmailService>();
            var config = scope.ServiceProvider.GetRequiredService<IConfiguration>();
            var appBaseUrl = config.GetValue<string>("AppBaseUrl") ?? "https://localhost:7076";
            var cooldown = ReminderIntervals.GetValueOrDefault("EngineerGroup", DefaultReminderInterval);
            var threshold = DateTime.UtcNow.Subtract(cooldown);
            var pendingLeaves = await dbContext.AnnualLeaveRequests
                .Where(r => r.Status == RequestStatus.Pending
                             && r.Approval1ById != null
                             && r.CurrentApprovalLevel == null
                             && (r.LastNotifiedUtc == null || r.LastNotifiedUtc < threshold))
                .Include(r => r.Employee)
                .Include(r => r.Approval1By)
                .ToListAsync(stoppingToken);
            if (!pendingLeaves.Any())
            {
                _logger.LogInformation("No individual annual leaves found that need a reminder.");
                return;
            }
            var groupedByApprover = pendingLeaves.GroupBy(r => r.Approval1By);
            foreach (var approverGroup in groupedByApprover)
            {
                if (stoppingToken.IsCancellationRequested) break;
                var approver = approverGroup.Key;
                if (approver == null || string.IsNullOrEmpty(approver.Email) || approver.Status == EmployeeStatus.AnnualLeave) continue;
                var requestsForApprover = approverGroup.ToList();
                try
                {
                    var subject = $"[REMINDER] You have {requestsForApprover.Count} Annual Leave request(s) awaiting approval";
                    var loginUrl = $"{appBaseUrl}/Account/Login";
                    var bodyBuilder = new StringBuilder();
                    bodyBuilder.AppendLine($"<h3>Hello {approver.FullName},</h3>");
                    bodyBuilder.AppendLine($"<p>This is a reminder that you have <strong>{requestsForApprover.Count} annual leave request(s)</strong> waiting for your approval. Please review them at your earliest convenience.</p>");
                    bodyBuilder.AppendLine("<h4>Pending Requests:</h4>");
                    bodyBuilder.AppendLine("<table border='1' cellpadding='5' style='border-collapse: collapse; width: 100%; font-family: sans-serif;'>");
                    bodyBuilder.AppendLine("<tr style='background-color: #f2f2f2; text-align: left;'><th>From Employee</th><th>Request Date</th><th>Leave Dates</th></tr>");
                    foreach (var request in requestsForApprover)
                    {
                        bodyBuilder.AppendLine($"<tr><td>{request.Employee?.FullName ?? "N/A"}</td><td>{request.RequestDate:dd-MMM-yyyy}</td><td>{request.StartDate:dd MMM} - {request.EndDate:dd MMM yyyy}</td></tr>");
                    }
                    bodyBuilder.AppendLine("</table>");
                    bodyBuilder.AppendLine($"<p style='margin-top: 20px;'>Please log in to your dashboard to review:</p>");
                    bodyBuilder.AppendLine($"<a href='{loginUrl}' style='display: inline-block; padding: 10px 15px; background-color: #007bff; color: white; text-decoration: none; border-radius: 5px;'>Login to Dashboard</a>");
                    bodyBuilder.AppendLine("<p>Thank you.</p>");
                    await emailService.SendEmailAsync(approver.Email, subject, bodyBuilder.ToString());
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to send individual reminder email to {Email}", approver.Email);
                }
            }
            foreach (var request in pendingLeaves)
            {
                request.LastNotifiedUtc = DateTime.UtcNow;
            }
            await dbContext.SaveChangesAsync(stoppingToken);
            _logger.LogInformation("Sent individual reminders for {count} annual leave requests.", pendingLeaves.Count);
        }
    }
}