    using System.Collections.Generic;
    namespace EmployeeManagementApp.Models
    {
        public class DepartmentApprovalViewModel
        {
            public string DepartmentName { get; set; }
            public IEnumerable<OvertimeRequest> NewOvertimeRequests { get; set; } = new List<OvertimeRequest>();
            public IEnumerable<OvertimeRequest> RevisedOvertimeRequests { get; set; } = new List<OvertimeRequest>();
            public IEnumerable<ShiftChangeRequest> NewShiftChangeRequests { get; set; } = new List<ShiftChangeRequest>();
            public IEnumerable<ShiftChangeRequest> RevisedShiftChangeRequests { get; set; } = new List<ShiftChangeRequest>();
            public IEnumerable<AnnualLeaveRequest> PendingAnnualLeaveRequests { get; set; } = new List<AnnualLeaveRequest>();
            public int TotalPendingOvertime => NewOvertimeRequests.Count() + RevisedOvertimeRequests.Count();
            public int TotalPendingShiftChange => NewShiftChangeRequests.Count() + RevisedShiftChangeRequests.Count();
        }
        public class ApprovalDashboardViewModel
        {
            public IEnumerable<OvertimeRequest> NewOvertimeRequests { get; set; } = new List<OvertimeRequest>();
            public IEnumerable<OvertimeRequest> RevisedOvertimeRequests { get; set; } = new List<OvertimeRequest>();
            public IEnumerable<ShiftChangeRequest> NewShiftChangeRequests { get; set; } = new List<ShiftChangeRequest>();
            public IEnumerable<ShiftChangeRequest> RevisedShiftChangeRequests { get; set; } = new List<ShiftChangeRequest>();
            public IEnumerable<AnnualLeaveRequest> PendingAnnualLeaveRequests { get; set; } = new List<AnnualLeaveRequest>();
                        public Dictionary<string, DepartmentApprovalViewModel> DepartmentApprovals { get; set; } = new Dictionary<string, DepartmentApprovalViewModel>();
            public bool IsOperationalManagerView { get; set; }
            public bool CanApproveAll { get; set; }
            public double TotalOvertimeToday { get; set; }
        }
    }