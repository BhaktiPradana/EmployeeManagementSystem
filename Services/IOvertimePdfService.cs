using EmployeeManagementApp.Models;
using System.Collections.Generic;
using System.Linq;

namespace EmployeeManagementApp.Services
{
    public interface IOvertimePdfService
    {
        byte[] GenerateOvertimeForm(OvertimeRequest request, IEnumerable<OvertimeRecord> records);

        byte[] GenerateOvertimeSummaryPdf(ILookup<string, GroupedOvertimeRequest> groupedRequests);
    }
}