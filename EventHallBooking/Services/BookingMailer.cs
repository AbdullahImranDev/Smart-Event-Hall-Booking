using System.Net;
using System.Net.Mail;

namespace EventHallBooking.Services;
public sealed class BookingMailer(PortalService portal, IConfiguration config, ILogger<BookingMailer> logger)
{
    public async Task<bool> Notify(int id, string action)
    {
        try
        {
            var b = portal.BookingDetail(id, null)!.Booking;
            string user = config["Smtp:Username"] ?? throw new InvalidOperationException();
            using var client = new SmtpClient(config["Smtp:Host"] ?? throw new InvalidOperationException(), config.GetValue("Smtp:Port", 587))
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(user, config["Smtp:Password"])
            };
            using var message = new MailMessage(config["Smtp:From"] ?? user, portal.BookingEmail(id), $"Venuora | VN-{id:D6} | {action}", $"""
                Hello {b.Customer},

                {action} · VN-{id:D6}
                {b.Hall}, {b.City}
                {b.Date:dd MMM yyyy} · {b.Slot} · {b.Guests} guests
                Status: {b.Status}
                Total: Rs. {b.Total:N2}
                Payments recorded: Rs. {b.Paid:N2}

                Sign in to Venuora and open My bookings for details.
                University demonstration only. This email does not reserve a real venue.
                """);
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            await client.SendMailAsync(message, limit.Token);
            return true;
        }
        catch (Exception ex)
        {
            logger.LogWarning("Booking {Id} notification failed ({Type})", id, ex.GetType().Name);
            return false;
        }
    }
}
