using System;
using System.Collections.Generic;
using System.Linq;
namespace EmployeeManagementApp.Models
{
    public class GroupedOvertimeRequest
    {
        public string Department { get; set; }
        public DateTime OvertimeDate { get; set; }
        public List<OvertimeRequest> Requests { get; set; } = new List<OvertimeRequest>();
    }
    public class GroupedShiftChangeRequest
    {
        public string Department { get; set; }
        public DateTime EffectiveDate { get; set; }
        public List<ShiftChangeRequest> Requests { get; set; } = new List<ShiftChangeRequest>();
    }
    public class AllRequestsViewModel
    {
        public ILookup<string, GroupedOvertimeRequest> GroupedNewOvertimeRequests { get; set; }
        public ILookup<string, GroupedOvertimeRequest> GroupedRevisedOvertimeRequests { get; set; }
        public ILookup<string, GroupedShiftChangeRequest> GroupedNewShiftChangeRequests { get; set; }
        public ILookup<string, GroupedShiftChangeRequest> GroupedRevisedShiftChangeRequests { get; set; }
        public ILookup<string, GroupedAnnualLeaveRequest> GroupedAnnualLeaveRequests { get; set; }
        public List<UnprintedRequestViewModel> UnprintedRequests { get; set; }
        public List<string> AvailableDepartments { get; set; } = new List<string>();
        public string SelectedDepartment { get; set; } = "All";
        public AllRequestsViewModel()
        {
            GroupedNewOvertimeRequests = Enumerable.Empty<GroupedOvertimeRequest>().ToLookup(g => g.Department);
            GroupedRevisedOvertimeRequests = Enumerable.Empty<GroupedOvertimeRequest>().ToLookup(g => g.Department);
            GroupedNewShiftChangeRequests = Enumerable.Empty<GroupedShiftChangeRequest>().ToLookup(g => g.Department);
            GroupedRevisedShiftChangeRequests = Enumerable.Empty<GroupedShiftChangeRequest>().ToLookup(g => g.Department);
            GroupedAnnualLeaveRequests = Enumerable.Empty<GroupedAnnualLeaveRequest>().ToLookup(g => g.Department);
            UnprintedRequests = new List<UnprintedRequestViewModel>();
        }
    }
}