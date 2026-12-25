# Employee Management System (EMS)

[![.NET 8](https://img.shields.io/badge/.NET-8.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![ASP.NET Core MVC](https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?logo=dotnet&logoColor=white)](https://learn.microsoft.com/aspnet/core/)
[![Entity Framework Core](https://img.shields.io/badge/EF%20Core-9.0-512BD4)](https://learn.microsoft.com/ef/core/)
[![SQL Server](https://img.shields.io/badge/SQL%20Server-Database-CC2927?logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![Bootstrap 5](https://img.shields.io/badge/Bootstrap-5-7952B3?logo=bootstrap&logoColor=white)](https://getbootstrap.com/)
[![License: MIT](https://img.shields.io/badge/License-MIT-green.svg)](LICENSE)

An enterprise-grade **Employee Management & HR Operations Platform** built with **ASP.NET Core 8 MVC**, **Entity Framework Core**, and **SQL Server**. Designed to streamline workforce administration across departments with multi-tier approval workflows, automated background notifications, role-based access control (RBAC), and publication-ready PDF & Excel reporting.

---

## Key Features

- **Multi-Role Dashboards & RBAC**
  - Dedicated portals and policy-based authorization for **Employees**, **Engineers**, **Supervisors**, **Managers**, **Program Managers**, and **HR Administrators**.
  - Fine-grained hierarchical approval routing with team-manager verification (`IsTeamManagerHandler`).
- **Overtime Management**
  - Individual and mass overtime submission for teams.
  - Approval workflow with edit audit history (`RequestEditHistory`) and monthly summary tracking.
- **Shift Change Management**
  - Individual and bulk shift-change requests with supervisor/manager review and approval tracking.
- **Annual Leave & Public Holiday Engine**
  - Full-day and half-day leave requests (`LeaveSession`, `LeaveType`) with automated working-day calculation (`LeaveCalculationService`) factoring in `WorkWeekType` and `PublicHoliday` schedules.
  - Multi-stage approval pipeline with approver availability & delegation support.
- **Document & Analytics Export**
  - Automated PDF generation for Overtime, Shift Change, and Annual Leave forms using **QuestPDF** / **iText**.
  - Structured Excel reporting via **ClosedXML**.
- **Automated Notification & Reminder Engine**
  - Hosted background service (`ApprovalReminderService`) that tracks pending approvals and dispatches SMTP email reminders (`SmtpEmailService`).
- **Structured Logging**
  - Request and lifecycle observability powered by **Serilog** with daily rolling log files.

---

## System Architecture

```mermaid
flowchart LR
    Client["Web Browser\n(Razor Views + Bootstrap 5)"] --> MVC["ASP.NET Core 8 MVC\nControllers & Security Middleware"]
    MVC --> Auth["Cookie Auth & RBAC Policies\n(BCrypt + Claims)"]
    MVC --> Services["Domain Services\nApproval | LeaveCalc | PDF | Excel | SMTP"]
    Worker["Hosted Background Worker\n(ApprovalReminderService)"] --> Services
    Services --> EF["Entity Framework Core\n(ApplicationDbContext)"]
    EF --> DB[("Microsoft SQL Server")]
    Services --> Mail["SMTP Server"]
    Services --> Docs["PDF & Excel Engine\n(QuestPDF / ClosedXML)"]
```

---

## Tech Stack

| Layer | Technologies |
| :--- | :--- |
| **Backend Framework** | ASP.NET Core 8.0 MVC, C# 12 |
| **Data Access & ORM** | Entity Framework Core 9, SQL Server |
| **Authentication & Security** | Cookie Authentication, Policy-Based RBAC, `BCrypt.Net-Next`, Anti-Forgery Tokens, Security Headers |
| **Document & Data Export** | QuestPDF, iText, ClosedXML, CsvHelper |
| **Background Processing** | `IHostedService` (`ApprovalReminderService`) |
| **Logging & Monitoring** | Serilog (`Serilog.AspNetCore`, `Serilog.Sinks.File`) |
| **Frontend** | Razor Views (`.cshtml`), Bootstrap 5, jQuery, SweetAlert2, X.PagedList |

---

## Security Architecture

Security is enforced across the application lifecycle:

- **Password Security**: Passwords are salted and hashed with **BCrypt** (`BCrypt.Net-Next`)—plaintext credentials are never stored.
- **Session & Cookie Hardening**: Authentication cookies enforce `HttpOnly`, `SameSite=Lax`, `SecurePolicy`, and sliding expiration.
- **Defense Against Common Web Threats**:
  - **SQL Injection**: All database operations use parameterized Entity Framework Core LINQ queries.
  - **XSS**: Razor automatic HTML encoding and JSON-safe serialization for dynamic client messages.
  - **CSRF**: `[ValidateAntiForgeryToken]` applied to state-changing POST endpoints.
  - **Clickjacking & MIME Sniffing**: Security headers middleware sets `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy`, and `Permissions-Policy`.
  - **Transport Security**: HSTS and HTTPS redirection enabled with strict TLS certificate validation.
- **Secret Hygiene**: Production credentials, connection strings, and SMTP secrets are excluded from source control via `.gitignore` and managed via environment variables or .NET User Secrets.

See [SECURITY.md](SECURITY.md) for vulnerability reporting and security guidelines.

---

## Project Structure

```text
EmployeeManagementApp/
├── Authorization/          # Custom authorization requirements & handlers
├── Controllers/            # Role-segmented MVC controllers (Account, HR, Manager, Supervisor, Employee, etc.)
├── Data/                   # EF Core ApplicationDbContext
├── Migrations/             # EF Core database schema migrations
├── Models/                 # Domain entities, enums, and ViewModels
├── Services/               # Business logic, approval workflow, PDF/Excel generators, SMTP & background worker
│   └── PdfComponents/      # Reusable QuestPDF document components
├── Views/                  # Razor views & shared layout/partial components
├── wwwroot/                # Static assets (CSS, JS, fonts, images, client libraries)
├── Program.cs              # Application composition root, DI, auth, and security middleware
├── appsettings.json        # Local development configuration (no production secrets)
├── appsettings.Example.json# Production configuration template
└── SECURITY.md             # Security policy and reporting instructions
```

---

## Getting Started

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (or newer)
- [SQL Server](https://www.microsoft.com/sql-server) or SQL Server LocalDB
- [EF Core CLI](https://learn.microsoft.com/ef/core/cli/dotnet) (`dotnet tool install --global dotnet-ef`)

### Installation & Setup

1. **Clone the repository**
   ```bash
   git clone https://github.com/BhaktiPradana/EmployeeManagementSystem.git
   cd EmployeeManagementSystem
   ```

2. **Configure environment & secrets**

   Copy `appsettings.Example.json` for reference, or configure secrets securely using .NET User Secrets:
   ```bash
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=YOUR_SERVER;Database=EmployeeManagement;User ID=YOUR_USER;Password=YOUR_PASSWORD;Encrypt=True;TrustServerCertificate=False;"
   dotnet user-secrets set "SmtpSettings:Username" "your-smtp-user"
   dotnet user-secrets set "SmtpSettings:Password" "your-smtp-password"
   ```

3. **Apply database migrations**
   ```bash
   dotnet ef database update
   ```

4. **Build and run**
   ```bash
   dotnet restore
   dotnet run
   ```

   Open `https://localhost:7076` in your browser.

---

## License

This project is licensed under the **MIT License** — see the [LICENSE](LICENSE) file for details.
