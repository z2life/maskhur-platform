using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Rewards.Models;

public enum RewardType
{
    /// <summary>A fixed amount off the bill (KWD).</summary>
    Amount,
    /// <summary>A percentage off the bill.</summary>
    Percent
}

public enum CouponStatus
{
    Active,
    Used,
    Expired,
    Cancelled
}

/// <summary>
/// Something a member can buy with points, set up by the admin: for example "10 points = 1 KWD off" or "50 points = 10% off".
/// Pressing Apply in a shop turns one reward into one coupon code.
/// </summary>
public class Reward : BaseEntity
{
    public Guid BusinessId { get; set; }
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;
    [MaxLength(1000)]
    public string? Description { get; set; }
    /// <summary>How many points one coupon costs.</summary>
    public long PointsCost { get; set; }
    public RewardType Type { get; set; }
    /// <summary>KWD for Amount, a number from 1 to 100 for Percent.</summary>
    public decimal Value { get; set; }
    /// <summary>The coupon only works on a bill at least this big (empty = any bill).</summary>
    public decimal? MinPurchase { get; set; }
    /// <summary>How many days the code can be used. Points of a code nobody used come back when it expires.</summary>
    public int ValidDays { get; set; } = 7;
    public bool IsActive { get; set; } = true;
}

/// <summary>One code generated for one member from one reward. The points are taken when it is made.</summary>
public class Coupon : BaseEntity
{
    public Guid BusinessId { get; set; }
    public Guid? BranchId { get; set; }
    public Guid MemberId { get; set; }
    public Guid RewardId { get; set; }
    public Guid? PosIntegrationId { get; set; }
    [MaxLength(32)]
    public string Code { get; set; } = string.Empty;
    [MaxLength(200)]
    public string RewardName { get; set; } = string.Empty;
    public long PointsSpent { get; set; }
    public RewardType Type { get; set; }
    public decimal Value { get; set; }
    public decimal? MinPurchase { get; set; }
    public DateTime ExpiresAt { get; set; }
    public CouponStatus Status { get; set; }
    public DateTime? UsedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    /// <summary>The order that used the code (Shopify order id, or the Odoo order the till reported).</summary>
    [MaxLength(200)]
    public string? ExternalOrderId { get; set; }
    /// <summary>Makes a retry of the same Apply press give the same code instead of a second one.</summary>
    [MaxLength(100)]
    public string IdempotencyKey { get; set; } = string.Empty;
}