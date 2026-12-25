using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using EmployeeManagementApp.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System;
[Authorize(Roles =
    $"{AppRoles.AsstManagerProgram}, {AppRoles.ManagerProgram}, {AppRoles.Staff}, " +
    $"{AppRoles.AsstManager}, {AppRoles.ProdManager}, {AppRoles.EngProcessManager}, " +
    $"{AppRoles.ManagerFacility}, {AppRoles.AsstQAManager}, {AppRoles.QAManager}, " +
    $"{AppRoles.AsstTestingManager}, {AppRoles.TestingManager}, {AppRoles.AsstEquipmentManager}, " +
    $"{AppRoles.EquipmentManager}, {AppRoles.Superintendent}, {AppRoles.ExecutiveEngineer}, " +
    $"{AppRoles.SeniorExecutive}, {AppRoles.HRManager}, {AppRoles.OperationalManager}, " +
    $"{AppRoles.PlanningManager}, {AppRoles.AsstPlanningManager}, {AppRoles.Clerk}, {AppRoles.SnrProgramManager}" 
)]
public class SettingsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IApprovalService _approvalService;
    public SettingsController(ApplicationDbContext context, IApprovalService approvalService)
    {
        _context = context;
        _approvalService = approvalService;
    }
    [HttpGet]
    public async Task<IActionResult> SetSuperior()
    {
        var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employee = await _context.Employees
            .Include(e => e.ReportsTo)
            .FirstOrDefaultAsync(e => e.EmployeeID == employeeId);

        if (employee == null) return NotFound();

        var potentialSuperiorsQuery = _context.Employees
            .Where(e => e.IsActive && e.EmployeeID != employeeId)
            .OrderBy(e => e.FullName);

        IQueryable<Employee> filteredSuperiorsQuery;
        if (employee.Role == AppRoles.Staff && employee.Department == "Program/PPIC")
        {
            var superiorRoles = new[] {
                AppRoles.AsstManagerProgram,
                AppRoles.ManagerProgram,
                AppRoles.AsstPlanningManager,
                AppRoles.PlanningManager
            };
            filteredSuperiorsQuery = potentialSuperiorsQuery.Where(e => superiorRoles.Contains(e.Role));
        }
        else if (employee.Role == AppRoles.AsstManagerProgram || employee.Role == AppRoles.AsstPlanningManager)
        {
            var superiorRoles = new[] {
                AppRoles.ManagerProgram,
                AppRoles.PlanningManager,
                AppRoles.SnrProgramManager,
                AppRoles.OperationalManager
            };
            filteredSuperiorsQuery = potentialSuperiorsQuery.Where(e => superiorRoles.Contains(e.Role));
        }
        else if (employee.Role == AppRoles.ManagerProgram || employee.Role == AppRoles.PlanningManager || employee.Role == AppRoles.Clerk)
        {
            var superiorRoles = new[] {
                AppRoles.SnrProgramManager,
                AppRoles.OperationalManager,
                AppRoles.HRManager
            };
            filteredSuperiorsQuery = potentialSuperiorsQuery.Where(e => superiorRoles.Contains(e.Role));
        }
        else if (AppRoles.ManagerLeaveRequesters.Contains(employee.Role))
        {
            var superiorRoles = new[] { AppRoles.OperationalManager };
            filteredSuperiorsQuery = potentialSuperiorsQuery.Where(e => superiorRoles.Contains(e.Role));
        }
        else
        {
            TempData["ErrorMessage"] = "Fitur ini tidak tersedia untuk role Anda atau atasan Anda diatur secara otomatis.";

            if (AppRoles.ProgramManagerGroup.Contains(employee.Role))
                return RedirectToAction("Dashboard", "ProgramManager");
            if (AppRoles.ManagerGroup.Contains(employee.Role))
                return RedirectToAction("ApprovalDashboard", "Manager");
            return RedirectToAction("Dashboard", "Employee");
        }

        var availableSuperiors = await filteredSuperiorsQuery
            .Select(e => new SelectListItem
            {
                Value = e.EmployeeID,
                Text = $"{e.FullName} ({e.Role})"
            }).ToListAsync();

        var viewModel = new SetSuperiorViewModel
        {
            CurrentSuperiorName = employee.ReportsTo?.FullName ?? "Belum diatur",
            SelectedReportsToEmployeeID = employee.ReportsToEmployeeID,
            AvailableSuperiors = availableSuperiors
        };

        return View(viewModel);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetSuperior(SetSuperiorViewModel model)
    {
        var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employee = await _context.Employees.FindAsync(employeeId);

        if (employee == null) return NotFound();

        if (ModelState.IsValid)
        {
            if (model.SelectedReportsToEmployeeID == employeeId)
            {
                ModelState.AddModelError("SelectedReportsToEmployeeID", "Anda tidak bisa memilih diri sendiri sebagai atasan.");
            }
            else
            {
                employee.ReportsToEmployeeID = model.SelectedReportsToEmployeeID;
                _context.Update(employee);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "Atasan berhasil diatur!";
                return RedirectToAction(nameof(SetSuperior));
            }
        }
        TempData["ErrorMessage"] = "Terjadi kesalahan. Silakan periksa pilihan Anda.";
        var superiorRoles = new List<string>();
        if (employee.Role == AppRoles.Staff && employee.Department == "Program/PPIC")
        {
            superiorRoles.AddRange(new[] {
            AppRoles.AsstManagerProgram, AppRoles.ManagerProgram,
            AppRoles.AsstPlanningManager, AppRoles.PlanningManager
        });
        }
        else if (employee.Role == AppRoles.AsstManagerProgram || employee.Role == AppRoles.AsstPlanningManager)
        {
            superiorRoles.AddRange(new[] {
            AppRoles.ManagerProgram, AppRoles.PlanningManager,
            AppRoles.SnrProgramManager, AppRoles.OperationalManager
        });
        }
        else if (employee.Role == AppRoles.ManagerProgram || employee.Role == AppRoles.PlanningManager || employee.Role == AppRoles.Clerk)
        {
            superiorRoles.AddRange(new[] { AppRoles.SnrProgramManager, AppRoles.OperationalManager });
        }
        else if (employee.Role == AppRoles.SnrProgramManager)
        {
            superiorRoles.AddRange(new[] { AppRoles.OperationalManager, AppRoles.VicePresident });
        }
        else if (AppRoles.ManagerLeaveRequesters.Contains(employee.Role))
        {
            superiorRoles.Add(AppRoles.OperationalManager);
        }
        else
        {
            superiorRoles.Add(AppRoles.OperationalManager);
        }

        model.AvailableSuperiors = await _context.Employees
            .Where(e => e.IsActive && e.EmployeeID != employeeId && superiorRoles.Contains(e.Role))
            .OrderBy(e => e.FullName)
            .Select(e => new SelectListItem
            {
                Value = e.EmployeeID,
                Text = $"{e.FullName} ({e.Role})"
            }).ToListAsync();
        var currentSuperior = await _context.Employees
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.EmployeeID == employee.ReportsToEmployeeID);
        model.CurrentSuperiorName = currentSuperior?.FullName ?? "Belum diatur";

        return View(model);
    }
    [HttpGet]
    public async Task<IActionResult> SetAvailability()
    {
        var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employeeRole = User.FindFirstValue(ClaimTypes.Role);
                if (!AppRoles.AvailabilityManagerRoles.Contains(employeeRole))
        {
            TempData["ErrorMessage"] = "This feature is not available for your role.";
            return RedirectToAction("Index", "Home");         }
        var employee = await _context.Employees.FindAsync(employeeId);
        if (employee == null) return NotFound();
        var viewModel = new SetAvailabilityViewModel
        {
            CurrentStatus = employee.Status,
            StatusOptions = Enum.GetValues(typeof(EmployeeStatus))
                                .Cast<EmployeeStatus>()
                                .Select(e => new SelectListItem
                                {
                                    Value = e.ToString(),
                                    Text = e.ToString() == "AnnualLeave" ? "On Annual Leave" : "Available"
                                })
        };
        return View(viewModel);
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SetAvailability(SetAvailabilityViewModel model)
    {
        var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var employeeRole = User.FindFirstValue(ClaimTypes.Role);
        if (!AppRoles.AvailabilityManagerRoles.Contains(employeeRole))
        {
            return Forbid();
        }
        var employee = await _context.Employees.FindAsync(employeeId);
        if (employee == null) return NotFound();
        if (ModelState.IsValid)
        {
            bool statusChangedToLeave = employee.Status == EmployeeStatus.Available && model.CurrentStatus == EmployeeStatus.AnnualLeave;
            employee.Status = model.CurrentStatus;
            await _context.SaveChangesAsync();
            if (statusChangedToLeave)
            {
                await _approvalService.ReroutePendingApprovalsAsync(employee.EmployeeID);
                TempData["SuccessMessage"] = "Status updated to 'On Annual Leave'. Pending approvals (if any) have been rerouted to your next available subordinate.";
            }
            else
            {
                TempData["SuccessMessage"] = "Your availability status has been updated.";
            }
            return RedirectToAction(nameof(SetAvailability));
        }
                model.StatusOptions = Enum.GetValues(typeof(EmployeeStatus))
                                .Cast<EmployeeStatus>()
                                .Select(e => new SelectListItem
                                {
                                    Value = e.ToString(),
                                    Text = e.ToString() == "AnnualLeave" ? "On Annual Leave" : "Available"
                                });
        return View(model);
    }
}