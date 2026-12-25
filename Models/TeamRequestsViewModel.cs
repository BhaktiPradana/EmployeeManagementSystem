using System;
using System.Collections.Generic;
using System.Linq;
using X.PagedList;

namespace EmployeeManagementApp.Models
{
    public class TeamRequestItemViewModel
    {
        public object Request { get; set; } 
        public string PendingWithDetails { get; set; }
    }

    public class TeamRequestsViewModel
    {
        public ILookup<DateTime, OvertimeRequest> GroupedOvertimeRequests { get; set; } = Enumerable.Empty<OvertimeRequest>().ToLookup(r => r.OvertimeDate.Date);
        public IEnumerable<ShiftChangeRequest> ShiftChangeRequests { get; set; } = new List<ShiftChangeRequest>();
        public IEnumerable<AnnualLeaveRequest> AnnualLeaveRequests { get; set; } = new List<AnnualLeaveRequest>();
        public DateTime? FilterDate { get; set; }
    }
}