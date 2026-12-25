using System;
using System.Collections.Generic;

namespace EmployeeManagementApp.Models
{
    public class GroupedAnnualLeaveRequest
    {
        public string Department { get; set; }
        public DateTime LeaveDate { get; set; } 
        public List<AnnualLeaveRequest> Requests { get; set; } = new List<AnnualLeaveRequest>();
    }
}