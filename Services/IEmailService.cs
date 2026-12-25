using System.Threading.Tasks;


namespace EmployeeManagementApp.Services
{
    public interface IEmailService
    {
        Task SendEmailAsync(string toEmail, string subject, string htmlContent, string? cc = null, string? bccEmail = null);
    }
}