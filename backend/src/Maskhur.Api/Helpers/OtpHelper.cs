using System.Security.Cryptography;
using System.Text;

namespace Maskhur.Api.Helpers;

public static class OtpHelper
{
    public static string GenerateCode(int length)
    {
        var max = (int)Math.Pow(10, length);
        return RandomNumberGenerator.GetInt32(0, max).ToString().PadLeft(length, '0');
    }

    public static string Hash(string code, string phone, string pepper)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(pepper));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes($"{phone}:{code}")));
    }

    public static bool Verify(string code, string phone, string pepper, string expectedHash)
    {
        var actual = Encoding.UTF8.GetBytes(Hash(code, phone, pepper));
        var expected = Encoding.UTF8.GetBytes(expectedHash);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}
