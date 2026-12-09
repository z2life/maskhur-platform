using System.Security.Cryptography;

namespace Maskhur.Api.Helpers;

public static class MembershipNumberHelper
{
    /// <summary>Generates e.g. MSK-48201937. Caller must retry on unique-index collision.</summary>
    public static string Generate() => $"MSK-{RandomNumberGenerator.GetInt32(10_000_000, 100_000_000)}";

    /// <summary>
    /// The number printed as the barcode on the member's card: the membership number without the dash (MSK-48201937 -> MSK48201937).
    /// It is the customer number, so the same value works in Odoo (partner barcode) and at any scanner.
    /// </summary>
    public static string ToBarcode(string membershipNumber) => membershipNumber.Replace("-", "").Trim().ToUpperInvariant();

    /// <summary>
    /// Accepts what a scanner or a cashier types (MSK48201937, msk-48201937) and returns the stored form, or null.
    /// The MSK prefix is required so that a bare 8-digit number is never confused with a phone number.
    /// </summary>
    public static string? FromBarcode(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var s = new string(input.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();
        if (!s.StartsWith("MSK")) return null;
        s = s[3..];
        return s.Length > 0 && s.All(char.IsDigit) ? $"MSK-{s}" : null;
    }
}
