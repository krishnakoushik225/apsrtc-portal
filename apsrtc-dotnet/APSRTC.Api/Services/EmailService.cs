using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Configuration;

namespace APSRTC.Api.Services;

public interface IEmailService
{
    Task SendOtpEmailAsync(string to, string otp);
    Task SendLeaveMailAsync(string toEmail, DateOnly fromDate, DateOnly toDate);
    Task SendLeaveStatusMailAsync(string toEmail, string body, string subject);
}

public sealed class EmailService : IEmailService
{
    private readonly IConfiguration _config;

    public EmailService(IConfiguration config)
    {
        _config = config;
    }

    private SmtpClient CreateClient()
    {
        var host = _config["Smtp:Host"]!;
        var port = int.Parse(_config["Smtp:Port"] ?? "587");
        var username = _config["Smtp:Username"]!;
        var password = _config["Smtp:Password"]!;

        return new SmtpClient(host, port)
        {
            EnableSsl = true,
            Credentials = new NetworkCredential(username, password)
        };
    }

    private string From => _config["Smtp:FromEmail"] ?? _config["Smtp:Username"]!;

    public async Task SendOtpEmailAsync(string to, string otp)
    {
        using var client = CreateClient();
        using var msg = new MailMessage(From, to)
        {
            Subject = "Forgot Password OTP",
            Body = $"Your OTP for password reset is: {otp}"
        };
        await client.SendMailAsync(msg);
    }

    public async Task SendLeaveMailAsync(string toEmail, DateOnly fromDate, DateOnly toDate)
    {
        using var client = CreateClient();
        using var msg = new MailMessage(From, toEmail)
        {
            Subject = "Leave Request",
            Body =
                $"Your request for leave dated from {fromDate} to {toDate} will be reviewed. " +
                "We will inform you about the leave status.\n\nThanks and Regards..."
        };
        await client.SendMailAsync(msg);
    }

    public async Task SendLeaveStatusMailAsync(string toEmail, string body, string subject)
    {
        using var client = CreateClient();
        using var msg = new MailMessage(From, toEmail)
        {
            Subject = subject,
            Body = body
        };
        await client.SendMailAsync(msg);
    }
}