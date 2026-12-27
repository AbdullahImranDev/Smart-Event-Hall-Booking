using System.Security.Cryptography;

namespace EventHallBooking.Helpers;
public static class PasswordHasher
{
    public static string Hash(string password)
    {
        byte[] salt = RandomNumberGenerator.GetBytes(16);
        const int iterations = 600000;
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, 32);
        return $"PBKDF2$SHA256${iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string encoded)
    {
        try
        {
            var p = encoded.Split('$');
            if (p.Length != 5 || p[0] != "PBKDF2" || p[1] != "SHA256" || !int.TryParse(p[2], out int rounds) || rounds < 100000 || rounds > 1000000)
                return false;
            var salt = Convert.FromBase64String(p[3]);
            var expected = Convert.FromBase64String(p[4]);
            if (salt.Length < 16 || expected.Length != 32)
                return false;
            var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, rounds, HashAlgorithmName.SHA256, expected.Length);
            return CryptographicOperations.FixedTimeEquals(actual, expected);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
