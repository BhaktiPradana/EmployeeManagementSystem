using EmployeeManagementApp.Models;
using System.Threading.Tasks;

namespace EmployeeManagementApp.Services
{
    public interface IApprovalService
    {
        Task<ApprovalDashboardViewModel> GetDashboardViewModelAsync(string approverRole, string approverId);
        Task<RequestBase?> GetRequestForProcessingAsync(int requestId, string requestType, string approverRole, string approverId);
        Task<(bool Success, string Message)> ApproveRequestAsync(int requestId, string type, string approverId, string approverRole);
        Task<(bool Success, string Message)> RejectRequestAsync(int requestId, string type, string approverId, string approverRole);
        Task<(bool Success, string Message)> ApproveAllPendingAsync(string type, string approverId, string approverRole);

        Task ReroutePendingApprovalsAsync(string managerId); 
        Task<Employee?> FindNextAvailableApproverAsync(Employee managerOnLeave);

        Task<Employee?> GetFinalApproverAsync(Employee intendedApprover); 
        Task<Employee?> GetFinalApproverAsync(string intendedRole, string? department); 
    }
}