using EventHallBooking.Models;
using System.Security.Cryptography;
using System.Text;

namespace EventHallBooking.Services;
// A single-server, short-lived OTP store. No schema changes are required.
public sealed class OtpChallengeService(IOtpEmailSender sender)
{
    private readonly object gate = new();
    private readonly byte[] secret = RandomNumberGenerator.GetBytes(32);
    private readonly Dictionary<string, Challenge> challenges = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Queue<DateTimeOffset>> sends = new(StringComparer.OrdinalIgnoreCase);
    private sealed class Challenge
    {
        public required string Email { get; init; }
        public required string Purpose { get; init; }
        public required byte[] Digest { get; init; }
        public required DateTimeOffset Expires { get; init; }
        public PendingRegistration? Registration { get; init; }
        public User? User { get; init; }
        public string? ReturnUrl { get; init; }
        public int Attempts { get; set; }
    }

    public sealed record Verification(bool Success, string Message, string Email, string Purpose, PendingRegistration? Registration = null, User? User = null, string? ReturnUrl = null);
    private byte[] Hash(string token, string code) => HMACSHA256.HashData(secret, Encoding.UTF8.GetBytes(token + ":" + code));
    public async Task<string> StartAsync(string email, string purpose, string ipAddress, PendingRegistration? registration = null, User? user = null, string? returnUrl = null)
    {
        email = email.Trim();
        if (purpose != "signup" && purpose != "login" && purpose != "reset")
            throw new ArgumentException("Invalid verification purpose.");
        if (!System.Net.Mail.MailAddress.TryCreate(email, out var parsed) || parsed.Address != email)
            throw new ArgumentException("Enter a valid email address.");
        var now = DateTimeOffset.UtcNow;
        string token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        string code = RandomNumberGenerator.GetInt32(0, 1000000).ToString("D6");
        lock (gate)
        {
            foreach (var id in challenges.Where(x => x.Value.Expires <= now).Select(x => x.Key).ToArray())
                challenges.Remove(id);
            foreach (var key in sends.Keys.ToArray())
            {
                var queue = sends[key];
                while (queue.Count > 0 && now - queue.Peek() >= TimeSpan.FromMinutes(15))
                    queue.Dequeue();
                if (queue.Count == 0)
                    sends.Remove(key);
            }

            string emailKey = "email:" + email;
            string cooldownKey = "cooldown:" + purpose + ":" + email;
            string ipKey = "ip:" + ipAddress;
            if (!sends.TryGetValue(emailKey, out var emailQueue))
                emailQueue = new();
            if (!sends.TryGetValue(ipKey, out var ipQueue))
                ipQueue = new();
            if (emailQueue.Count >= 5 || ipQueue.Count >= 12 || (sends.TryGetValue(cooldownKey, out var recent) && now - recent.Last() < TimeSpan.FromSeconds(60)))
                throw new ArgumentException("Please wait before requesting another verification code.");
            if (challenges.Count >= 2000 || sends.Count >= 5000)
                throw new ArgumentException("Verification is busy. Please try again later.");
            // A new request invalidates an earlier code for the same email and purpose.
            foreach (var id in challenges.Where(x => string.Equals(x.Value.Email, email, StringComparison.OrdinalIgnoreCase) && x.Value.Purpose == purpose).Select(x => x.Key).ToArray())
                challenges.Remove(id);
            sends[cooldownKey] = new Queue<DateTimeOffset>(new[] { now });
            emailQueue.Enqueue(now);
            ipQueue.Enqueue(now);
            sends[emailKey] = emailQueue;
            sends[ipKey] = ipQueue;
            challenges[token] = new Challenge
            {
                Email = email,
                Purpose = purpose,
                Digest = Hash(token, code),
                Expires = now.AddMinutes(5),
                Registration = registration,
                User = user,
                ReturnUrl = returnUrl
            };
        }

        try
        {
            await sender.SendAsync(email, code, purpose);
        }
        catch
        {
            lock (gate)
                challenges.Remove(token);
            throw;
        }

        return token;
    }

    public Verification Verify(string token, string code, bool reset = false)
    {
        if (token.Length != 64)
            return new(false, "Verification session not found. Start again.", "", "");
        lock (gate)
        {
            if (!challenges.TryGetValue(token, out var c) || (c.Purpose == "reset") != reset)
                return new(false, "Verification session not found. Start again.", "", "");
            if (c.Expires <= DateTimeOffset.UtcNow)
            {
                challenges.Remove(token);
                return new(false, "OTP expired. Start again to request a new code.", c.Email, c.Purpose);
            }

            c.Attempts++;
            bool valid = code.Length == 6 && code.All(char.IsAsciiDigit) && CryptographicOperations.FixedTimeEquals(c.Digest, Hash(token, code));
            if (!valid)
            {
                if (c.Attempts >= 5)
                {
                    challenges.Remove(token);
                    return new(false, "Too many attempts. Start again to request a new code.", c.Email, c.Purpose);
                }

                return new(false, $"Incorrect OTP. {5 - c.Attempts} attempt(s) remaining.", c.Email, c.Purpose);
            }

            // Atomic removal prevents replay or concurrent reuse of the same OTP.
            challenges.Remove(token);
            if (reset)
                foreach (var id in challenges.Where(x => x.Value.Purpose == "login" && string.Equals(x.Value.Email, c.Email, StringComparison.OrdinalIgnoreCase)).Select(x => x.Key).ToArray())
                    challenges.Remove(id);
            return new(true, "Email verified.", c.Email, c.Purpose, c.Registration, c.User, c.ReturnUrl);
        }
    }
}
