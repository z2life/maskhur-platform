using Maskhur.Api.Common;

namespace Maskhur.Api.Helpers;

public static class PasswordPolicy
{
    /// <summary>Min 12 chars with upper, lower, digit and symbol.</summary>
    public static void Enforce(string password)
    {
        if (password.Length < 12 ||
            !password.Any(char.IsUpper) || !password.Any(char.IsLower) ||
            !password.Any(char.IsDigit) || password.All(char.IsLetterOrDigit))
            throw new BadRequestException("Password must be at least 12 characters and include upper-case, lower-case, a digit and a symbol.");
    }
}
