using EmployeeManagementApp.Models;
using Microsoft.AspNetCore.Authorization;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace EmployeeManagementApp.Authorization
{
    public class IsTeamManagerHandler : AuthorizationHandler<IsTeamManagerRequirement>
    {
        private readonly ILogger<IsTeamManagerHandler> _logger;
        public IsTeamManagerHandler(ILogger<IsTeamManagerHandler> logger)
        {
            _logger = logger;
        }
        protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, IsTeamManagerRequirement requirement)
        {
            var userRole = context.User.FindFirstValue(ClaimTypes.Role);
            var userDepartment = context.User.FindFirstValue("Department");
            _logger.LogWarning("Authorization Check --> Role from Claim: '{role}', Department from Claim: '{dept}'", userRole, userDepartment);

            if (string.IsNullOrEmpty(userRole) || string.IsNullOrEmpty(userDepartment))
            {
                return Task.CompletedTask; 
            }
            if (!AppRoles.TeamManagementRoles.Contains(userRole))
            {
                return Task.CompletedTask; 
            }
            if (userDepartment == "Engineering Process" && AppRoles.EngineeringProcessNoTeamManagement.Contains(userRole))
            {
                return Task.CompletedTask; 
            }
            context.Succeed(requirement);
            return Task.CompletedTask;
        }
    }
}