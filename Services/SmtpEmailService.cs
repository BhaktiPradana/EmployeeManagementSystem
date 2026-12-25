using Microsoft.Extensions.Configuration;
using System.Diagnostics;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using System;
namespace EmployeeManagementApp.Services
{
    public class SmtpEmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<SmtpEmailService> _logger;
        public SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger)
        {
            _configuration = configuration;
            _logger = logger; 
        }
        public async Task SendEmailAsync(string toEmail, string subject, string htmlContent, string? ccEmail = null, string? bccEmail = null)
        {
            try
            {
                var settings = _configuration.GetSection("SmtpSettings");
                var fromAddress = settings["FromAddress"];
                var server = settings["Server"];
                int.TryParse(settings["Port"], out var port);
                if (string.IsNullOrEmpty(server) || port == 0 || string.IsNullOrEmpty(fromAddress))
                {
                    Debug.WriteLine("SMTP settings are incomplete.");
                    return;
                }
                var mailMessage = new MailMessage
                {
                    From = new MailAddress(fromAddress, settings["FromName"]),
                    Subject = subject,
                    Body = htmlContent,
                    IsBodyHtml = true,
                };
                mailMessage.To.Add(toEmail);
                if (!string.IsNullOrEmpty(ccEmail))
                {
                    var ccAddresses = ccEmail.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var address in ccAddresses)
                    {
                        if (!string.IsNullOrWhiteSpace(address))
                        {
                            mailMessage.CC.Add(address.Trim());
                        }
                    }
                }
                var configBcc = settings["BccAddress"];
                if (!string.IsNullOrEmpty(configBcc))
                {
                    mailMessage.Bcc.Add(configBcc);
                }
                if (!string.IsNullOrEmpty(bccEmail))
                {
                    var bccAddresses = bccEmail.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                    foreach (var address in bccAddresses)
                    {
                        if (!string.IsNullOrWhiteSpace(address))
                        {
                            mailMessage.Bcc.Add(address.Trim());
                        }
                    }
                }
                using (var smtpClient = new SmtpClient(server, port))
                {
                    smtpClient.EnableSsl = bool.Parse(settings["EnableSsl"] ?? "false");
                    var username = settings["Username"];
                    var password = settings["Password"];
                    if (!string.IsNullOrEmpty(username) && !string.IsNullOrEmpty(password))
                    {
                        smtpClient.Credentials = new NetworkCredential(username, password);
                    }
                    _logger.LogInformation("Konfigurasi valid. Akan memanggil SmtpClient.SendMailAsync ke server {Server}:{Port}", server, port);
                    await smtpClient.SendMailAsync(mailMessage);
                    _logger.LogInformation("Pengiriman email ke {ToEmail} berhasil diselesaikan tanpa exception.", toEmail);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Gagal mengirim email ke {ToEmail} karena ada exception.", toEmail);
            }
        }
    }
}