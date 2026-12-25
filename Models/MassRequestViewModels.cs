using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
namespace EmployeeManagementApp.Models
{
    public class MassOvertimeViewModel
    {
        public List<OvertimeRequestViewModel> OvertimeRequests { get; set; }
        public MassOvertimeViewModel()
        {
            OvertimeRequests = new List<OvertimeRequestViewModel>();
        }
    }
    public class MassShiftChangeViewModel
    {
        public List<ShiftChangeRequestViewModel> ShiftChangeRequests { get; set; }
        public MassShiftChangeViewModel()
        {
            ShiftChangeRequests = new List<ShiftChangeRequestViewModel>();
        }
    }
    public class MassAnnualLeaveViewModel
    {
        public List<AnnualLeaveRequestViewModel> AnnualLeaveRequests { get; set; }
        public MassAnnualLeaveViewModel()
        {
            AnnualLeaveRequests = new List<AnnualLeaveRequestViewModel>();
        }
    }
}