namespace EventHallBooking.Models;
// Pending registration stores only a password hash, never a plain password.
public sealed record PendingRegistration(string Name, string Email, string Phone, string PasswordHash, bool Owner = false);
public sealed record OtpVerificationPage(string Token, string Email, string Purpose, string? Error = null);
