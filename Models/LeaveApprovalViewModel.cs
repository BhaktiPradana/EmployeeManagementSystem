namespace EmployeeManagementApp.Models
{
    public class LeaveApprovalViewModel
    {
        public int RequestID { get; set; }
        public DateTime RequestDate { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string EmployeeID { get; set; } = string.Empty;
        public LeaveType LeaveType { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public decimal WorkingDays { get; set; } 
    }
}
