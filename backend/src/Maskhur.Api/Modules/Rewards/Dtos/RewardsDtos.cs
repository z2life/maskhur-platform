using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Modules.Rewards.Models;

namespace Maskhur.Api.Modules.Rewards.Dtos;

// ------------------------------------------------------------------ admin

public class RewardDto
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long PointsCost { get; set; }
    public RewardType Type { get; set; }
    public decimal Value { get; set; }
    public decimal? MinPurchase { get; set; }
    public int ValidDays { get; set; }
    public bool IsActive { get; set; }
    /// <summary>Plain-words summary, for example "1.000 KWD off" or "10% off".</summary>
    public string Summary { get; set; } = string.Empty;
}

public class RewardRequestDto
{
    [Required] public Guid BusinessId { get; set; }
    [Required, MaxLength(200)] public string Name { get; set; } = string.Empty;
    [MaxLength(1000)] public string? Description { get; set; }
    [Range(1, 100000000)] public long PointsCost { get; set; }
    public RewardType Type { get; set; }
    [Range(0.001, 1000000)] public decimal Value { get; set; }
    [Range(0, 1000000)] public decimal? MinPurchase { get; set; }
    [Range(1, 365)] public int ValidDays { get; set; } = 7;
    public bool IsActive { get; set; } = true;
}

public class CouponDto
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public Guid BusinessId { get; set; }
    public Guid MemberId { get; set; }
    public string? MemberName { get; set; }
    public string? MembershipNumber { get; set; }
    public string RewardName { get; set; } = string.Empty;
    public long PointsSpent { get; set; }
    public RewardType Type { get; set; }
    public decimal Value { get; set; }
    public decimal? MinPurchase { get; set; }
    public DateTime ExpiresAt { get; set; }
    public CouponStatus Status { get; set; }
    public DateTime? UsedAt { get; set; }
    public string? ExternalOrderId { get; set; }
    public DateTime CreatedAt { get; set; }
}

// ------------------------------------------------------------------ what Shopify / Odoo call (header X-Api-Key)

/// <summary>Who is asking. Send the card number or the phone number. For a connection that serves several shops also send shopId or branchId.</summary>
public class ShopMemberDto
{
    public string? Barcode { get; set; }
    public string? PhoneNumber { get; set; }
    public Guid? BranchId { get; set; }
    public string? ShopId { get; set; }
}

public class ShopBalanceDto
{
    public Guid MemberId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string MembershipNumber { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public long AvailablePoints { get; set; }
    public long PendingPoints { get; set; }
    public List<ShopRewardDto> Rewards { get; set; } = new();
}

public class ShopRewardDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long PointsCost { get; set; }
    public RewardType Type { get; set; }
    public decimal Value { get; set; }
    public decimal? MinPurchase { get; set; }
    public int ValidDays { get; set; }
    /// <summary>True when the member has enough points for it right now.</summary>
    public bool CanAfford { get; set; }
    public string Summary { get; set; } = string.Empty;
}

public class ShopCouponRequestDto : ShopMemberDto
{
    [Required] public Guid RewardId { get; set; }
}

public class ShopCouponDto
{
    public string Code { get; set; } = string.Empty;
    public string RewardName { get; set; } = string.Empty;
    public RewardType Type { get; set; }
    public decimal Value { get; set; }
    public decimal? MinPurchase { get; set; }
    public DateTime ExpiresAt { get; set; }
    public CouponStatus Status { get; set; }
    public long PointsSpent { get; set; }
    public long? BalanceAfter { get; set; }
    public string Summary { get; set; } = string.Empty;
    public DateTime? UsedAt { get; set; }
}

public class ShopValidateRequestDto
{
    [Required] public string Code { get; set; } = string.Empty;
    /// <summary>The bill the till is about to charge. With it the answer also says how much the code takes off, and refuses a bill below the minimum.</summary>
    public decimal? BillAmount { get; set; }
    public Guid? BranchId { get; set; }
    public string? ShopId { get; set; }
}

public class ShopValidateResultDto
{
    public bool Valid { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Code { get; set; }
    public RewardType? Type { get; set; }
    public decimal? Value { get; set; }
    public decimal? MinPurchase { get; set; }
    /// <summary>Only when BillAmount was sent: the KWD this code takes off that bill.</summary>
    public decimal? DiscountAmount { get; set; }
    public DateTime? ExpiresAt { get; set; }
}

public class ShopUseRequestDto
{
    /// <summary>The order (Odoo order id or receipt) that used the code. Sending the same order again is harmless.</summary>
    [Required] public string ExternalOrderId { get; set; } = string.Empty;
}