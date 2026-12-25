using Microsoft.AspNetCore.Mvc.Rendering;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using X.PagedList;
using X.PagedList.Extensions;
namespace EmployeeManagementApp.Models
{
    public class SupervisorDashboardViewModel
    {
        public Employee? CurrentSupervisor { get; set; }
        public IEnumerable<OvertimeRequest> SubmittedOvertimeRequests { get; set; } = new List<OvertimeRequest>();
        public IEnumerable<ShiftChangeRequest> SubmittedShiftChangeRequests { get; set; } = new List<ShiftChangeRequest>();
        public IEnumerable<OvertimeRequest> MyOvertimeHistory { get; set; } = new List<OvertimeRequest>();
        public IEnumerable<ShiftChangeRequest> MyShiftChangeHistory { get; set; } = new List<ShiftChangeRequest>();
        public IPagedList<TeamMemberViewModel> ManagedEmployees { get; set; } = new List<TeamMemberViewModel>().ToPagedList(1, 1);
    }
    public class EditTeamMemberViewModel
    {
        public string EmployeeID { get; set; }
        [Required]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }
        [Required]
        public string Position { get; set; }
        [Required]
        public string Role { get; set; }
    }
    public class OvertimeRequestViewModel
    {
        public int RequestID { get; set; }
        public string EmployeeID { get; set; } = string.Empty;
        public string EmployeeInfo { get; set; } = "";
        public bool IsSupervisorRequest { get; set; }
        [Required]
        [Display(Name = "Shift")]
        public string Shift { get; set; } = "";
        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "Start Date")]
        public DateTime StartDate { get; set; } = DateTime.Today;
        [Required]
        [DataType(DataType.Date)]
        [Display(Name = "End Date")]
        public DateTime EndDate { get; set; } = DateTime.Today;
        [Required]
        [DataType(DataType.Time)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = @"{0:hh\:mm}")]
        public TimeSpan StartTime { get; set; }
        [Required]
        [DataType(DataType.Time)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = @"{0:hh\:mm}")]
        public TimeSpan EndTime { get; set; }
        public string? ProjectNumber { get; set; }
        public string? ProjectName { get; set; }
        public string? LotSize { get; set; }
        public string? SONumber { get; set; }
        public string? TargetUPH { get; set; }
        [Required]
        public string Reason { get; set; } = "";
        [Required]
        [Display(Name = "OT Classification")]
        public string OTClassification { get; set; } = "";
        [Display(Name = "Pilih Atasan (Approver)")]
        public string? SelectedApproverId { get; set; }
        public IEnumerable<SelectListItem> AvailableApprovers { get; set; } = new List<SelectListItem>();
        public bool ShowApproverSelection { get; set; }
    }
    public class ShiftChangeRequestViewModel
    {
        public int RequestID { get; set; }
        public string EmployeeID { get; set; } = string.Empty;
        public string EmployeeInfo { get; set; } = "";
        public bool IsSupervisorRequest { get; set; }
        [Required]
        public string ShiftBefore { get; set; } = string.Empty;
        [Required]
        [DataType(DataType.Time)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = @"{0:hh\:mm}")] 
        public TimeSpan StartTimeBefore { get; set; }
        [Required]
        [DataType(DataType.Time)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = @"{0:hh\:mm}")] 
        public TimeSpan EndTimeBefore { get; set; }
        [Required(ErrorMessage = "New Shift number is required.")]
        public string RequestedShift { get; set; } = string.Empty;
        [Required(ErrorMessage = "New Start Time is required.")]
        [DataType(DataType.Time)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = @"{0:hh\:mm}")] 
        public TimeSpan StartTimeAfter { get; set; }
        [Required(ErrorMessage = "New End Time is required.")]
        [DataType(DataType.Time)]
        [DisplayFormat(ApplyFormatInEditMode = true, DataFormatString = @"{0:hh\:mm}")] 
        public TimeSpan EndTimeAfter { get; set; }
        [Required(ErrorMessage = "Effective Date is required.")]
        [DataType(DataType.Date)]
        public DateTime EffectiveDate { get; set; } = DateTime.Today;
        [Required(ErrorMessage = "A reason (remarks) is required.")]
        public string Reason { get; set; } = string.Empty;
        [Display(Name = "Pilih Atasan (Approver)")]
        public string? SelectedApproverId { get; set; }
        public IEnumerable<SelectListItem> AvailableApprovers { get; set; } = new List<SelectListItem>();
        public bool ShowApproverSelection { get; set; }
    }
    public class UnprintedRequestViewModel
    {
        public int RequestId { get; set; }
        public string RequestType { get; set; } = string.Empty;
        public DateTime Date { get; set; }
        public Employee Employee { get; set; } = new();
        public string Reason { get; set; } = string.Empty;
        public bool IsRevised { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime RequestDateTime { get; set; }
        public string DisplayTime { get; set; } = string.Empty;
    }
    public class MyRequestsViewModel
    {
        public IEnumerable<MyRequestItemViewModel> OvertimeRequests { get; set; } = new List<MyRequestItemViewModel>();
        public IEnumerable<MyRequestItemViewModel> ShiftChangeRequests { get; set; } = new List<MyRequestItemViewModel>();
        public IEnumerable<MyRequestItemViewModel> AnnualLeaveRequests { get; set; } = new List<MyRequestItemViewModel>();
    }
    public class MyRequestItemViewModel
    {
        public int RequestID { get; set; }
        public string RequestType { get; set; }
        public DateTime RequestDate { get; set; }
        public DateTime EffectiveDate { get; set; }
        public DateTime? EndDate { get; set; } 
        public string Details { get; set; }
        public string Reason { get; set; }
        public RequestStatus Status { get; set; }
        public string PendingWith { get; set; } = string.Empty;
        public decimal TotalDays { get; set; }
        public bool CanBeEdited { get; set; }
        public bool CanBeCancelled { get; set; }
        public bool IsPrinted { get; set; }
        public string ShiftBefore { get; set; }
        public TimeSpan StartTimeBefore { get; set; }
        public TimeSpan EndTimeBefore { get; set; }
        public string RequestedShift { get; set; }
        public TimeSpan StartTimeAfter { get; set; }
        public TimeSpan EndTimeAfter { get; set; }
    }
    public class ForgotPasswordViewModel
    {
        [Required]
        [EmailAddress]
        [Display(Name = "Registered Email Address")]
        public string Email { get; set; } = string.Empty;
    }
    public class ResetPasswordViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        [Required]
        public string Token { get; set; } = string.Empty;
        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} and at max {1} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
        [DataType(DataType.Password)]
        [Display(Name = "Confirm password")]
        [Compare("Password", ErrorMessage = "The password and confirmation password do not match.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
    public class AnnualLeaveRequestViewModel
    {
        public int RequestID { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string EmployeeID { get; set; } = string.Empty;
        public string Position { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public bool IsForSelf { get; set; }
        [Display(Name = "Tanggal Masuk")]
        [DataType(DataType.Date)]
        public DateTime? JoinDate { get; set; }
        [Display(Name = "Tgl Pengambilan Cuti Terakhir")]
        [DataType(DataType.Date)]
        public DateTime? LastLeaveDate { get; set; }
                [Required]
        [Display(Name = "Permintaan Cuti Mulai Tanggal")]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; } = DateTime.Today;
        [Required]
        [Display(Name = "Sampai Tanggal")]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; } = DateTime.Today;
        [Required]
        [Display(Name = "Total Hari")]
        [Range(0.5, 90, ErrorMessage = "Total hari harus antara 0.5 dan 90.")]
        public decimal TotalDays { get; set; }
        [Required(ErrorMessage = "Pilih salah satu keperluan cuti.")]
        [Display(Name = "Untuk Keperluan")]
        public LeaveType LeaveType { get; set; }
        [Required]
        [Display(Name = "Sesi Pengambilan Cuti")]
        public LeaveSession LeaveSession { get; set; }
        [Display(Name = "Sebutkan Keperluan Lain")]
        public string? OtherReason { get; set; }
        [Display(Name = "Pilih Atasan (Approval 1)")]
        public string? SelectedApprover1Id { get; set; }
        public IEnumerable<SelectListItem>? AvailableApprovers { get; set; }
        public bool ShowApproverDropdown { get; set; }
        public List<string> PublicHolidayDates { get; set; } = new List<string>();
    }
    public class AddTeamMemberViewModel
    {
        [Required]
        [Display(Name = "Full Name")]
        public string FullName { get; set; }
        [Required]
        [Display(Name = "Employee ID")]
        public string EmployeeID { get; set; }
        [Required]
        public string Position { get; set; }
        [Required]
        public string Role { get; set; }     }
    public class EmployeeDetailsViewModel
    {
        public string EmployeeID { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public double TotalOvertimeHoursThisMonth { get; set; }
        public IEnumerable<OvertimeRequest> OvertimeRequests { get; set; } = new List<OvertimeRequest>();
        public IEnumerable<ShiftChangeRequest> ShiftChangeRequests { get; set; } = new List<ShiftChangeRequest>();
    }
    public class TeamMemberViewModel
    {
        public string EmployeeID { get; set; }
        public string FullName { get; set; }
        public string Position { get; set; }
        public double TotalOvertimeThisMonth { get; set; }
    }
    public class MonthlyOvertimeSummaryViewModel
    {
        public string MonthName { get; set; }
        public double TotalHours { get; set; }
    }
    public class EmployeeMonthlySummaryViewModel
    {
        public string EmployeeID { get; set; }
        public string EmployeeName { get; set; }
        public int CurrentYear { get; set; }
        public List<MonthlyOvertimeSummaryViewModel> MonthlySummaries { get; set; }
    }
    public class ProgramDashboardViewModel
    {
        public List<TeamMemberViewModel> TeamMembers { get; set; } = new List<TeamMemberViewModel>();
    }
    public class UserProfileViewModel
    {
        public string EmployeeID { get; set; }
        public string FullName { get; set; }
        public string Email { get; set; } 
        public string Department { get; set; }
        public string Role { get; set; }
        public List<SelectListItem> Departments { get; set; }
        public Dictionary<string, List<string>> RolesByDepartment { get; set; }
    }
    public class SetAvailabilityViewModel
    {
        [Required]
        [Display(Name = "My Current Status")]
        public EmployeeStatus CurrentStatus { get; set; }
        public IEnumerable<SelectListItem> StatusOptions { get; set; } = new List<SelectListItem>();
    }
}