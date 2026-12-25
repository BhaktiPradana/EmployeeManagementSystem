using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using EmployeeManagementApp.Services; 
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using System.Text.Json;

namespace EmployeeManagementApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<AccountController> _logger;
        private readonly IEmailService _emailService;
        public AccountController(ApplicationDbContext context, ILogger<AccountController> logger, IEmailService emailService)
        {
            _context = context;
            _logger = logger;
            _emailService = emailService;
        }
        [HttpGet]
        [AllowAnonymous] 
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }
        [HttpPost]
        [AllowAnonymous] 
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }
                var employee = await _context.Employees
                    .FirstOrDefaultAsync(e => e.EmployeeID == model.EmployeeId);
                if (employee == null || employee.PasswordHash == null || !BCrypt.Net.BCrypt.Verify(model.Password, employee.PasswordHash))
                {
                    TempData["ErrorMessage"] = "Invalid Employee ID or password.";
                    return View(model);
                }
                if (!employee.IsActive)
                {
                    TempData["ErrorMessage"] = "Your account is not yet activated. Please contact an administrator.";
                    return View(model);
                }
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, employee.EmployeeID),
                    new Claim(ClaimTypes.Name, employee.FullName),
                    new Claim(ClaimTypes.Role, employee.Role ?? string.Empty),
                    new Claim("Department", employee.Department ?? string.Empty)
                };
                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var authProperties = new AuthenticationProperties
                {
                    IsPersistent = true,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
                };
                await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
                return RedirectBasedOnRole(employee);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An unexpected error occurred during login for user {EmployeeId}", model.EmployeeId);
                TempData["ErrorMessage"] = "An unexpected error occurred. Please try again.";
                return View(model);
            }
        }
        [HttpGet]
        [AllowAnonymous] 
        public IActionResult Register()
        {
            ViewBag.Departments = new SelectList(AppRoles.AllDepartments);
            ViewBag.RolesByDepartment = AppRoles.RolesByDepartment;
            return View(new RegisterViewModel());
        }
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (await _context.Employees.AnyAsync(e => e.EmployeeID == model.EmployeeID || e.Username == model.Username || e.Email == model.Email))
            {
                if (await _context.Employees.AnyAsync(e => e.EmployeeID == model.EmployeeID))
                {
                    ModelState.AddModelError("EmployeeID", "Employee ID already exists.");
                }
                if (await _context.Employees.AnyAsync(e => e.Username == model.Username))
                {
                    ModelState.AddModelError("Username", "Username is already taken.");
                }
                if (await _context.Employees.AnyAsync(e => e.Email == model.Email))
                {
                    ModelState.AddModelError("Email", "Email address is already registered.");
                }
            }
            if (!AppRoles.RolesByDepartment.TryGetValue(model.Department, out var departmentRoles) || !departmentRoles.Contains(model.Role))
            {
                ModelState.AddModelError("Role", $"The role '{model.Role}' is not valid for the '{model.Department}' department.");
            }
            if (!ModelState.IsValid)
            {
                ViewBag.Departments = new SelectList(AppRoles.AllDepartments);
                ViewBag.RolesByDepartment = AppRoles.RolesByDepartment;
                return View(model);
            }
            var employee = new Employee
            {
                EmployeeID = model.EmployeeID,
                FullName = model.FullName,
                Username = model.Username,
                Email = model.Email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password),
                Department = model.Department,
                Role = model.Role,
                Position = model.Position,
                IsActive = false,
                WorkWeekType = model.WorkWeekType
            };
            _context.Add(employee);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Registration successful! Please wait for HR to activate your account.";
            return RedirectToAction("Login");
        }
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Account");
        }

        #region Forgot and Reset Password
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    return View(model);
                }
                var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Email == model.Email && e.IsActive);
                if (employee != null)
                {
                    var token = Guid.NewGuid().ToString("N");
                    employee.ResetPasswordToken = token;
                    employee.ResetPasswordTokenExpiry = DateTime.UtcNow.AddHours(1);
                    _context.Update(employee);
                    await _context.SaveChangesAsync();
                    var resetLink = Url.Action("ResetPassword", "Account", new { token = token, email = employee.Email }, Request.Scheme);
                    if (string.IsNullOrEmpty(resetLink))
                    {
                        _logger.LogError("Gagal membuat link reset password untuk {Email}", employee.Email);
                        TempData["ErrorMessage"] = "An error occurred. Please try again.";
                        return View(model);
                    }
                    var subject = "Password Reset Request";
                    var message = $@"
                        <p>Hello {employee.FullName},</p>
                        <p>A request has been received to change the password for your account.</p>
                        <p>Please click the link below to reset your password. This link is valid for 1 hour.</p>
                        <p><a href='{HtmlEncoder.Default.Encode(resetLink)}'>Reset Password</a></p>
                        <p>If you did not request a password reset, please ignore this email.</p>
                        <br>
                        <p>Thank you,</p>
                        <p>Employee Management System</p>";
                    await _emailService.SendEmailAsync(employee.Email, subject, message);
                }
                return View("ForgotPasswordConfirmation");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Terjadi error tak terduga saat proses lupa password untuk email: {Email}", model.Email);
                TempData["ErrorMessage"] = "An unexpected error occurred. Please try again or contact support.";
                return View(model);
            }
        }
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string token, string email)
        {
            if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(email))
            {
                TempData["ErrorMessage"] = "Invalid password reset link.";
                return RedirectToAction("Login");
            }
            var model = new ResetPasswordViewModel { Token = token, Email = email };
            return View(model);
        }
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }
            var employee = await _context.Employees.FirstOrDefaultAsync(e => e.Email == model.Email && e.ResetPasswordToken == model.Token);
            if (employee == null || employee.ResetPasswordTokenExpiry <= DateTime.UtcNow)
            {
                TempData["ErrorMessage"] = "Invalid or expired password reset link. Please try again.";
                return RedirectToAction("ForgotPassword");
            }
            employee.PasswordHash = BCrypt.Net.BCrypt.HashPassword(model.Password);
            employee.ResetPasswordToken = null;
            employee.ResetPasswordTokenExpiry = null;
            _context.Update(employee);
            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Your password has been reset successfully. Please log in with your new password.";
            return RedirectToAction("Login");
        }
        #endregion
        #region Private Helper Methods
        private IActionResult RedirectBasedOnRole(Employee employee)
        {
            var safeRole = employee.Role ?? string.Empty;
            var department = employee.Department ?? string.Empty;
            if (AppRoles.ProgramManagerGroup.Contains(safeRole))
            {
                return RedirectToAction("ApprovalDashboard", "ProgramManager");
            }
            var isSpecialEngineer = AppRoles.EngineeringSupervisorRoles.Contains(safeRole)
                                    && (department == "Testing" || department == "Equipment");
            if (isSpecialEngineer)
            {
                return RedirectToAction("Dashboard", "Supervisor");
            }
            if (AppRoles.ManagerGroup.Contains(safeRole))
            {
                return RedirectToAction("ApprovalDashboard", "Manager");
            }
            if (AppRoles.SupervisorGroup.Contains(safeRole))
            {
                return RedirectToAction("Dashboard", "Supervisor");
            }
            if (AppRoles.HRGroup.Contains(safeRole))
            {
                return RedirectToAction("AllRequests", "HR");
            }
            if (AppRoles.Employee.Contains(safeRole))
            {
                return RedirectToAction("Dashboard", "Employee");
            }
            _logger.LogWarning("RedirectBasedOnRole: User with role '{Role}' has no assigned dashboard.", safeRole);
            TempData["ErrorMessage"] = "Your role is not authorized or assigned a dashboard.";
            HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }
        #endregion
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetCurrentUserProfile()
        {
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId))
            {
                return Unauthorized();
            }
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null)
            {
                return NotFound();
            }
            var viewModel = new UserProfileViewModel
            {
                EmployeeID = employee.EmployeeID,
                FullName = employee.FullName,
                Email = employee.Email, 
                Department = employee.Department,
                Role = employee.Role,
                Departments = AppRoles.AllDepartments.Select(d => new SelectListItem { Value = d, Text = d }).ToList(),
                RolesByDepartment = AppRoles.RolesByDepartment
            };
            return Json(viewModel);
        }
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> UpdateUserProfile([FromBody] UpdateProfileModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            var employeeId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(employeeId) || employeeId != model.EmployeeID)
            {
                return Unauthorized("You can only update your own profile.");
            }
            var employee = await _context.Employees.FindAsync(employeeId);
            if (employee == null)
            {
                return NotFound();
            }
            if (!AppRoles.RolesByDepartment.TryGetValue(model.Department, out var validRoles) || !validRoles.Contains(model.Role))
            {
                return BadRequest(new { success = false, message = $"The role '{model.Role}' is not valid for the '{model.Department}' department." });
            }
            employee.Department = model.Department;
            employee.Role = model.Role;
            _context.Update(employee);
            await _context.SaveChangesAsync();
            await RefreshUserClaims(employee);
            return Json(new { success = true, message = "Profile updated successfully. The page will now reload." });
        }
        private async Task RefreshUserClaims(Employee employee)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, employee.EmployeeID),
                new Claim(ClaimTypes.Name, employee.FullName),
                new Claim(ClaimTypes.Role, employee.Role ?? string.Empty),
                new Claim("Department", employee.Department ?? string.Empty)
            };
            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var authProperties = new AuthenticationProperties
            {
                IsPersistent = true, 
                ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(30)
            };
            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(claimsIdentity),
                authProperties);
        }
    }
}