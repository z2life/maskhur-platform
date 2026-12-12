using System.Security.Cryptography;
using System.Text;

namespace Maskhur.Api.Modules.Integrations.Services;

/// <summary>
/// Encrypts integration secrets (Shopify token, Odoo key, webhook secrets) before they reach the database.
/// The encryption key comes from configuration (Secrets:Key, or Jwt:Key when that is not set), so it survives
/// restarts and redeploys. Keep that setting unchanged: if it changes, saved secrets can no longer be read.
/// </summary>
public class SecretProtector
{
    private const string Prefix = "v2:";
    private readonly byte[] _key;

    public SecretProtector(IConfiguration config)
    {
        var source = config["Secrets:Key"];
        if (string.IsNullOrWhiteSpace(source)) source = config["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(source)) throw new InvalidOperationException("Set Secrets__Key (or Jwt__Key) so saved integration secrets can be encrypted.");
        _key = SHA256.HashData(Encoding.UTF8.GetBytes("Maskhur.PosIntegration.v2|" + source));
    }

    public string Protect(string plain)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var data = Encoding.UTF8.GetBytes(plain);
        var cipher = new byte[data.Length];
        var tag = new byte[16];
        using (var aes = new AesGcm(_key, 16)) aes.Encrypt(nonce, data, cipher, tag);
        return Prefix + Convert.ToBase64String(nonce.Concat(tag).Concat(cipher).ToArray());
    }

    public string? Unprotect(string? protectedValue)
    {
        if (string.IsNullOrEmpty(protectedValue) || !protectedValue.StartsWith(Prefix)) return null;   // old-format values must be entered again once
        try
        {
            var all = Convert.FromBase64String(protectedValue[Prefix.Length..]);
            var nonce = all[..12]; var tag = all[12..28]; var cipher = all[28..];
            var plain = new byte[cipher.Length];
            using (var aes = new AesGcm(_key, 16)) aes.Decrypt(nonce, cipher, tag, plain);
            return Encoding.UTF8.GetString(plain);
        }
        catch (Exception e) when (e is CryptographicException or FormatException or ArgumentException) { return null; }
    }
}