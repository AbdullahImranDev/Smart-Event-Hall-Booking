using System.Net;
using System.Net.Mail;

namespace EventHallBooking.Services;
public interface IOtpEmailSender
{
    Task SendAsync(string email, string code, string purpose);
}

public sealed class OtpEmailSender(IConfiguration configuration, IWebHostEnvironment environment) : IOtpEmailSender
{
    public async Task SendAsync(string email, string code, string purpose)
    {
        // Local testing is explicitly opt-in and disabled outside Development.
        if (environment.IsDevelopment() && configuration.GetValue<bool>("Otp:DemoMode"))
        {
            Console.WriteLine($"[LOCAL OTP DEMO] {purpose} | {email} | code: {code} (expires in 5 minutes)");
            return;
        }

        string? host = configuration["Smtp:Host"];
        string? username = configuration["Smtp:Username"];
        string? password = configuration["Smtp:Password"];
        string? from = configuration["Smtp:From"] ?? username;
        int port = configuration.GetValue("Smtp:Port", 587);
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(from))
            throw new InvalidOperationException("Email service is not configured. Ask the project administrator to configure SMTP.");
        using var sender = new SmtpClient(host, port)
        {
            EnableSsl = true,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(username, password),
            Timeout = 15000
        };
        using var message = new MailMessage
        {
            From = new MailAddress(from, "Venuora"),
            Subject = purpose == "reset" ? "Reset your Venuora password" : purpose == "signup" ? "Verify your Venuora account" : "Venuora sign-in verification",
            Body = $"Your one-time verification code is: {code}\n\nIt expires in 5 minutes. Never share this code. If you did not request it, ignore this email.",
            IsBodyHtml = false
        };
        message.To.Add(new MailAddress(email));
        await sender.SendMailAsync(message);
    }
}
