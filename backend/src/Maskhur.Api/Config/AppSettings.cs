namespace Maskhur.Api.Config;

public class JwtSettings
{
    public const string Section = "Jwt";
    public string Issuer { get; set; } = "";
    public string Audience { get; set; } = "";
    public string Key { get; set; } = "";
    public int AccessTokenMinutes { get; set; } = 15;
    public int RefreshTokenDays { get; set; } = 30;
    public int StaffRefreshTokenHours { get; set; } = 12;
}

public class OtpSettings
{
    public const string Section = "Otp";
    public int Length { get; set; } = 6;
    public int ExpiryMinutes { get; set; } = 5;
    public int MaxAttempts { get; set; } = 5;
    public int ResendSeconds { get; set; } = 60;
    public string Pepper { get; set; } = "";
    /// <summary>
    /// TESTING ONLY. When set (for example "123456") no SMS is sent and every phone number gets this code.
    /// Leave empty in real use. Anyone who knows the code can sign in as any member, so never use it with real customers.
    /// </summary>
    public string StaticCode { get; set; } = "";
}

public class SecuritySettings
{
    public const string Section = "Security";
    public int MaxFailedLogins { get; set; } = 5;
    public int LockoutMinutes { get; set; } = 15;
    public string DefaultCountryCode { get; set; } = "+965";
}

public class LoyaltyRuntimeSettings
{
    public const string Section = "LoyaltyRuntime";
    public int RedemptionHoldMinutes { get; set; } = 5;
    public int CardTokenSeconds { get; set; } = 60;
    /// <summary>When true a redemption can only be completed after the member approves it in the app (protects the member's points).</summary>
    public bool RequireMemberConfirmation { get; set; } = true;
    /// <summary>How often the background worker releases pending points and expires old holds.</summary>
    public int MaintenanceIntervalMinutes { get; set; } = 5;
}

public class TwilioSettings
{
    public const string Section = "Twilio";
    public string AccountSid { get; set; } = "";
    public string AuthToken { get; set; } = "";
    /// <summary>Your Twilio trial phone number in E.164 (e.g. +1415XXXXXXX). Use this OR MessagingServiceSid.</summary>
    public string FromNumber { get; set; } = "";
    public string MessagingServiceSid { get; set; } = "";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(AccountSid) && !string.IsNullOrWhiteSpace(AuthToken) &&
        (!string.IsNullOrWhiteSpace(FromNumber) || !string.IsNullOrWhiteSpace(MessagingServiceSid));
}

public class SetupSettings
{
    public const string Section = "Setup";
    /// <summary>If set, ONLY this phone number can create the first Super Admin. Strongly recommended.</summary>
    public string AllowedPhoneNumber { get; set; } = "";
}
