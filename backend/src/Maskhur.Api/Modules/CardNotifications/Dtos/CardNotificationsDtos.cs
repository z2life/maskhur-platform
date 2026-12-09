using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.CardNotifications.Dtos;

public class CardTokenDto
{
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
}

public class CardDto
{
    public string MembershipNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string BarcodeValue { get; set; } = string.Empty;
    public string? QrCodeBase64 { get; set; }
    /// <summary>Card level, so the card can be drawn in the level's colour.</summary>
    public string TierCode { get; set; } = string.Empty;
    public string TierName { get; set; } = string.Empty;
    public string TierNameAr { get; set; } = string.Empty;
    public string TierColor { get; set; } = string.Empty;
    public decimal EarnMultiplier { get; set; } = 1m;
}

public class RegisterDeviceDto
{
    [Required]
    public string Platform { get; set; } = string.Empty;
    [Required]
    public string PushToken { get; set; } = string.Empty;
}

public class DeviceDto
{
    public Guid Id { get; set; }
    public string Platform { get; set; } = string.Empty;
    public DateTime RegisteredAt { get; set; }
}

public class NotificationDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public NotificationChannel Channel { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; }
}

