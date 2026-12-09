using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Loyalty.Models;

/// <summary>
/// One of the four card levels (Blue, Silver, Gold, Platinum). The four rows are seeded; Super Admin edits the
/// conditions to reach a level and the benefits it gives.
/// </summary>
public class MembershipTier : BaseEntity
{
    public string Code { get; set; } = string.Empty;          // Blue | Silver | Gold | Platinum
    public int Rank { get; set; }                               // 1..4, a member only moves up one rank at a time
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#1E5BD8";

    // ---- Condition to reach this level (every non-zero condition must be met) ----
    public decimal MinQualifyingSpend { get; set; }             // KWD, net of refunds
    public int MinTransactions { get; set; }
    /// <summary>Spend and transactions are counted over this many months. 0 = since joining.</summary>
    public int QualificationMonths { get; set; }

    // ---- Benefits ----
    /// <summary>Multiplies the points earned on every purchase (1 = no bonus).</summary>
    public decimal EarnMultiplier { get; set; } = 1m;
    /// <summary>Added to the "max % of bill" of the redeem rule.</summary>
    public decimal RedeemBonusPercent { get; set; }
    /// <summary>One-time points credited when a member reaches this level.</summary>
    public long UpgradeBonusPoints { get; set; }
    [MaxLength(4000)]
    public string? BenefitsEn { get; set; }
    [MaxLength(4000)]
    public string? BenefitsAr { get; set; }
    public bool IsActive { get; set; } = true;
}
