using EmployeeManagementApp.Models;
using System.Collections.Generic;

namespace EmployeeManagementApp.Services
{
    public interface IAnnualLeavePdfService
    {
        byte[] GenerateAnnualLeaveSummaryPdf(List<AnnualLeaveRequest> requests);
        byte[] GenerateAnnualLeaveFormPdf(AnnualLeaveRequest request);
    }
}