using System.Security.Cryptography;
using System.Text;

namespace Maskhur.Api.Helpers;

public static class TokenHelper
{
    /// <summary>URL-safe random token (refresh tokens, card tokens).</summary>
    public static string GenerateSecureToken(int bytes = 32) =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(bytes))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    /// <summary>Only the hash is stored in the database, never the raw token.</summary>
    public static string Sha256(string value) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
}
