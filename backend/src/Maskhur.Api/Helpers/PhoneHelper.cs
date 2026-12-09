using Maskhur.Api.Common;

namespace Maskhur.Api.Helpers;

public static class PhoneHelper
{
    /// <summary>Normalises to E.164. Local numbers get the default country code (Kuwait +965).</summary>
    public static string Normalize(string input, string defaultCountryCode = "+965")
    {
        var s = new string(input.Where(c => char.IsDigit(c) || c == '+').ToArray());
        if (s.StartsWith("00")) s = "+" + s[2..];
        if (!s.StartsWith("+")) s = defaultCountryCode + s.TrimStart('0');
        if (s.Length < 9 || s.Length > 16) throw new BadRequestException("Invalid phone number.");
        return s;
    }
}
