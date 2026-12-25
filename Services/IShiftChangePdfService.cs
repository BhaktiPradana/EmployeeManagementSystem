using EmployeeManagementApp.Models;
using System.Collections.Generic;

namespace EmployeeManagementApp.Services
{
    public interface IShiftChangePdfService
    {
        byte[] GenerateShiftChangeForm(ShiftChangeRequest request);
        byte[] GenerateShiftChangeSummaryPdf(List<ShiftChangeRequest> requests);
    }
}