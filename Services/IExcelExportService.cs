using EmployeeManagementApp.Models;
using System.Collections.Generic;

namespace EmployeeManagementApp.Services
{
    public interface IOvertimeExcelService
    {
        byte[] GenerateOvertimeSummaryExcel(IEnumerable<OvertimeRequest> requests);
    }

    public interface IShiftChangeExcelService
    {
        byte[] GenerateShiftChangeSummaryExcel(IEnumerable<ShiftChangeRequest> requests);
    }
}