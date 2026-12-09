using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Authentication.Dtos;

public class OtpRequestDto
{
    [Required]
    public string PhoneNumber { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
}

public class OtpSentDto
{
    public int ExpiresInSeconds { get; set; }
    public int ResendAfterSeconds { get; set; }
}

public class VerifyOtpDto
{
    [Required]
    public string PhoneNumber { get; set; } = string.Empty;
    [Required]
    public string Code { get; set; } = string.Empty;
    public string? DeviceId { get; set; }
}

public class AuthTokenDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public int ExpiresInSeconds { get; set; }
    public string TokenType { get; set; } = string.Empty;
    public bool IsNewMember { get; set; }
    public string? RegistrationToken { get; set; }
}

public class RefreshTokenDto
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

public class LogoutDto
{
    [Required]
    public string RefreshToken { get; set; } = string.Empty;
}

public class StaffLoginDto
{
    [Required]
    public string Email { get; set; } = string.Empty;
    [Required]
    public string Password { get; set; } = string.Empty;
}

public class StaffLoginResultDto
{
    public bool MfaRequired { get; set; }
    public string? MfaToken { get; set; }
    public AuthTokenDto? Tokens { get; set; }
}

public class StaffMfaVerifyDto
{
    [Required]
    public string MfaToken { get; set; } = string.Empty;
    [Required]
    public string Code { get; set; } = string.Empty;
}

