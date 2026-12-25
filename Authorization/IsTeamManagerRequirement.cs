using Microsoft.AspNetCore.Authorization;

namespace EmployeeManagementApp.Authorization
{
    public class IsTeamManagerRequirement : IAuthorizationRequirement
    {
    }
}