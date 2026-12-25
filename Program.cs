using EmployeeManagementApp.Authorization;
using EmployeeManagementApp.Data;
using EmployeeManagementApp.Models;
using EmployeeManagementApp.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using System;
using System.IO;
using System.Text;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Console()
    .CreateBootstrapLogger();

try
{
    Log.Information("Starting application...");

    var builder = WebApplication.CreateBuilder(args);
    builder.Host.UseSerilog((context, services, configuration) => configuration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());
    builder.Services.AddControllersWithViews();
    builder.Services.AddDbContext<ApplicationDbContext>(options =>
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
    Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    builder.Services.AddScoped<IApprovalService, ApprovalService>();
    builder.Services.AddScoped<IOvertimePdfService, OvertimePdfService>();
    builder.Services.AddScoped<IShiftChangePdfService, ShiftChangePdfService>();
    builder.Services.AddTransient<IEmailService, SmtpEmailService>();
    builder.Services.AddSingleton<IActionContextAccessor, ActionContextAccessor>();
    builder.Services.AddHostedService<ApprovalReminderService>();
    builder.Services.AddScoped<IOvertimeExcelService, OvertimeExcelService>();
    builder.Services.AddScoped<IShiftChangeExcelService, ShiftChangeExcelService>();
    builder.Services.AddScoped<IAnnualLeavePdfService, AnnualLeavePdfService>();
    builder.Services.AddScoped<ILeaveCalculationService, LeaveCalculationService>();

    var dataProtectionKeyDir = builder.Configuration["DataProtection:KeyDirectory"];
    if (!string.IsNullOrWhiteSpace(dataProtectionKeyDir))
    {
        builder.Services.AddDataProtection()
            .PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeyDir));
    }
    else
    {
        builder.Services.AddDataProtection();
    }

    builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
        .AddCookie(options =>
        {
            options.LoginPath = "/Account/Login";
            options.ExpireTimeSpan = TimeSpan.FromMinutes(30);
            options.SlidingExpiration = true;
            options.AccessDeniedPath = "/Home/AccessDenied";
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Cookie.SameSite = SameSiteMode.Lax;
        });
    builder.Services.AddAuthorization(options =>
    {
        options.AddPolicy("IsManager", policy => policy.RequireRole(AppRoles.ManagerGroup));
        options.AddPolicy("IsSupervisorGroup", policy => policy.RequireRole(AppRoles.SupervisorGroup));

        options.AddPolicy("IsHRGroup", policy => policy.RequireRole(AppRoles.HRGroup));

        options.AddPolicy("IsEmployee", policy =>
            policy.RequireRole(
                "Operator", "Technician", "Inspector", "DCC", "AsstOfficer", "Trainer",
                "Leader", "EngineeringAssistant", "AsstEngineer", "Engineer",
                "SeniorEngineer", "ExecutiveEngineer", "SeniorExecutive", "Staff",
                "Clerk", "AssistantTechnician", "SeniorTechnician", "TestEngineer",
                "EquipmentEngineer", "QualityEngineer", "FacilityMember",
                "DataEntry"
            ));
        options.AddPolicy("IsTeamManager", policy => policy.AddRequirements(new IsTeamManagerRequirement()));
    });

    builder.Services.AddSingleton<IAuthorizationHandler, IsTeamManagerHandler>();

    var app = builder.Build();
    app.UseSerilogRequestLogging();

    app.Use(async (context, next) =>
    {
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers["X-Frame-Options"] = "SAMEORIGIN";
        context.Response.Headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        context.Response.Headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
        await next();
    });

    if (!app.Environment.IsDevelopment())
    {
        app.UseExceptionHandler("/Home/Error");
        app.UseHsts();
    }

    app.UseHttpsRedirection();
    app.UseStaticFiles();
    app.UseRouting();

    app.UseAuthentication();
    app.UseAuthorization();

    app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}");

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application failed to start (Host terminated unexpectedly).");
}
finally
{
    Log.CloseAndFlush();
}