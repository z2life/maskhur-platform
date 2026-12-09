using Microsoft.AspNetCore.DataProtection;

namespace Maskhur.Api.Modules.Integrations.Services;

/// <summary>Encrypts integration secrets before they reach the database. Uses ASP.NET Data Protection (keep its key ring persistent in production).</summary>
public class SecretProtector
{
    private readonly IDataProtector _protector;

    public SecretProtector(IDataProtectionProvider provider) => _protector = provider.CreateProtector("Maskhur.PosIntegration.v1");

    public string Protect(string plain) => _protector.Protect(plain);

    public string? Unprotect(string? protectedValue)
    {
        if (string.IsNullOrEmpty(protectedValue)) return null;
        try { return _protector.Unprotect(protectedValue); }
        catch (System.Security.Cryptography.CryptographicException) { return null; }
    }
}
