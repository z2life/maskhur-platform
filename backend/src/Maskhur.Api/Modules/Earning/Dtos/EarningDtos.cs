// using System.ComponentModel.DataAnnotations;
// using Maskhur.Api.Common;

// namespace Maskhur.Api.Modules.Earning.Dtos;

// /// <summary>
// /// Identify a member by whatever the counter has: the scanned card barcode (the customer number), the QR token from the app,
// /// the phone number, or the membership number typed in. Send BillAmount to also get how many points can be used on this bill.
// /// </summary>
// public class MemberLookupDto
// {
//     public string? PhoneNumber { get; set; }
//     public string? MembershipNumber { get; set; }
//     public string? CardToken { get; set; }
//     /// <summary>Value read from the card barcode.</summary>
//     public string? Barcode { get; set; }
//     public decimal? BillAmount { get; set; }
// }

// public class MemberLookupResultDto
// {
//     public Guid MemberId { get; set; }
//     public string FullName { get; set; } = string.Empty;
//     public string MembershipNumber { get; set; } = string.Empty;
//     public string Barcode { get; set; } = string.Empty;
//     public long AvailablePoints { get; set; }
//     public long PendingPoints { get; set; }

//     // Card level
//     public string TierCode { get; set; } = string.Empty;
//     public string TierName { get; set; } = string.Empty;
//     public string TierColor { get; set; } = string.Empty;
//     public decimal EarnMultiplier { get; set; } = 1m;

//     // Redeem option shown at the counter
//     public decimal PointValue { get; set; }
//     /// <summary>All available points in KWD.</summary>
//     public decimal RedeemableValue { get; set; }
//     public int MinRedeemPoints { get; set; }
//     public decimal MaxRedeemPercent { get; set; }
//     /// <summary>Most points that can be used on this bill (needs BillAmount). Without a bill it is the available points.</summary>
//     public long MaxRedeemablePoints { get; set; }
//     public decimal MaxDiscountAmount { get; set; }
//     /// <summary>True when a redeem rule exists and the member has at least the minimum points.</summary>
//     public bool CanRedeem { get; set; }
//     public string? RedeemMessage { get; set; }
// }

// public class SaleLineDto
// {
//     /// <summary>The code your billing system already has for the product (Odoo internal reference / barcode, Shopify SKU).</summary>
//     public string? ProductCode { get; set; }
//     public string? Name { get; set; }
//     public decimal Quantity { get; set; } = 1;
//     /// <summary>Amount paid for the line in KWD, after any line discount.</summary>
//     [Range(0, 100000000)]
//     public decimal LineAmount { get; set; }
//     /// <summary>Only used when the product code is not in the product list.</summary>
//     public string? Category { get; set; }
// }

// public class SubmitSaleDto
// {
//     public Guid BranchId { get; set; }
//     public Guid MemberId { get; set; }
//     public decimal GrossAmount { get; set; }
//     /// <summary>Ignored when Lines are sent: the server works it out from the lines that earn points.</summary>
//     public decimal EligibleAmount { get; set; }
//     public string Currency { get; set; } = string.Empty;
//     [Required]
//     public string ReceiptNumber { get; set; } = string.Empty;
//     /// <summary>Single category for the whole bill. Used only when no Lines are sent.</summary>
//     public string? Category { get; set; }
//     /// <summary>The bill's products. Each line earns by its category.</summary>
//     public List<SaleLineDto>? Lines { get; set; }
//     public DateTime TransactionTime { get; set; }
// }

// public class PosTransactionLineDto
// {
//     public Guid Id { get; set; }
//     public bool Refunded { get; set; }
//     public string? ProductCode { get; set; }
//     public string? ProductName { get; set; }
//     public string? Category { get; set; }
//     public decimal Quantity { get; set; }
//     public decimal LineAmount { get; set; }
//     public decimal RateApplied { get; set; }
//     public long PointsAwarded { get; set; }
// }

// public class PosTransactionDto
// {
//     public Guid Id { get; set; }
//     public Guid MemberId { get; set; }
//     public Guid BusinessId { get; set; }
//     public Guid BranchId { get; set; }
//     public decimal GrossAmount { get; set; }
//     public decimal EligibleAmount { get; set; }
//     public long PointsAwarded { get; set; }
//     /// <summary>What one point is worth in KWD, and what the points earned on this bill are worth.</summary>
//     public decimal PointValue { get; set; }
//     public decimal PointsValue { get; set; }
//     public TransactionStatus Status { get; set; }
//     public string ReceiptNumber { get; set; } = string.Empty;
//     public DateTime CreatedAt { get; set; }
//     public string Source { get; set; } = string.Empty;
//     public decimal EarnMultiplier { get; set; } = 1m;
//     public List<PosTransactionLineDto> Lines { get; set; } = new();
//     /// <summary>Points waiting for the pending period (they become usable after PendingDays).</summary>
//     public bool PointsArePending { get; set; }
//     public long AvailablePointsAfter { get; set; }
//     public string? TierCode { get; set; }
//     /// <summary>Set when this sale moved the member up a level, for example "Silver".</summary>
//     public string? TierUpgradedTo { get; set; }
// }

// public class ReleasePendingResultDto
// {
//     public long PointsReleased { get; set; }
// }


using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Earning.Dtos;

/// <summary>
/// Identify a member by whatever the counter has: the scanned card barcode (the customer number), the QR token from the app,
/// the phone number, or the membership number typed in. Send BillAmount to also get how many points can be used on this bill.
/// </summary>
public class MemberLookupDto
{
    public string? PhoneNumber { get; set; }
    public string? MembershipNumber { get; set; }
    public string? CardToken { get; set; }
    /// <summary>Value read from the card barcode.</summary>
    public string? Barcode { get; set; }
    public decimal? BillAmount { get; set; }
    /// <summary>Integrations only, for a connection that serves several shops: which branch (or Odoo shop id) is asking.</summary>
    public Guid? BranchId { get; set; }
    public string? ShopId { get; set; }
}

public class MemberLookupResultDto
{
    public Guid MemberId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string MembershipNumber { get; set; } = string.Empty;
    public string Barcode { get; set; } = string.Empty;
    public long AvailablePoints { get; set; }
    public long PendingPoints { get; set; }

    // Card level
    public string TierCode { get; set; } = string.Empty;
    public string TierName { get; set; } = string.Empty;
    public string TierColor { get; set; } = string.Empty;
    public decimal EarnMultiplier { get; set; } = 1m;

    // Redeem option shown at the counter
    public decimal PointValue { get; set; }
    /// <summary>All available points in KWD.</summary>
    public decimal RedeemableValue { get; set; }
    public int MinRedeemPoints { get; set; }
    public decimal MaxRedeemPercent { get; set; }
    /// <summary>Most points that can be used on this bill (needs BillAmount). Without a bill it is the available points.</summary>
    public long MaxRedeemablePoints { get; set; }
    public decimal MaxDiscountAmount { get; set; }
    /// <summary>True when a redeem rule exists and the member has at least the minimum points.</summary>
    public bool CanRedeem { get; set; }
    public string? RedeemMessage { get; set; }
}

public class SaleLineDto
{
    /// <summary>The code your billing system already has for the product (Odoo internal reference / barcode, Shopify SKU).</summary>
    public string? ProductCode { get; set; }
    public string? Name { get; set; }
    public decimal Quantity { get; set; } = 1;
    /// <summary>Amount paid for the line in KWD, after any line discount.</summary>
    [Range(0, 100000000)]
    public decimal LineAmount { get; set; }
    /// <summary>Only used when the product code is not in the product list.</summary>
    public string? Category { get; set; }
}

public class SubmitSaleDto
{
    public Guid BranchId { get; set; }
    public Guid MemberId { get; set; }
    public decimal GrossAmount { get; set; }
    /// <summary>Ignored when Lines are sent: the server works it out from the lines that earn points.</summary>
    public decimal EligibleAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    [Required]
    public string ReceiptNumber { get; set; } = string.Empty;
    /// <summary>Single category for the whole bill. Used only when no Lines are sent.</summary>
    public string? Category { get; set; }
    /// <summary>The bill's products. Each line earns by its category.</summary>
    public List<SaleLineDto>? Lines { get; set; }
    public DateTime TransactionTime { get; set; }
}

public class PosTransactionLineDto
{
    public Guid Id { get; set; }
    public bool Refunded { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductName { get; set; }
    public string? Category { get; set; }
    public decimal Quantity { get; set; }
    public decimal LineAmount { get; set; }
    public decimal RateApplied { get; set; }
    public long PointsAwarded { get; set; }
}

public class PosTransactionDto
{
    public Guid Id { get; set; }
    public Guid MemberId { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal EligibleAmount { get; set; }
    public long PointsAwarded { get; set; }
    /// <summary>What one point is worth in KWD, and what the points earned on this bill are worth.</summary>
    public decimal PointValue { get; set; }
    public decimal PointsValue { get; set; }
    public TransactionStatus Status { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public string Source { get; set; } = string.Empty;
    public decimal EarnMultiplier { get; set; } = 1m;
    public List<PosTransactionLineDto> Lines { get; set; } = new();
    /// <summary>Points waiting for the pending period (they become usable after PendingDays).</summary>
    public bool PointsArePending { get; set; }
    public long AvailablePointsAfter { get; set; }
    public string? TierCode { get; set; }
    /// <summary>Set when this sale moved the member up a level, for example "Silver".</summary>
    public string? TierUpgradedTo { get; set; }
}

public class ReleasePendingResultDto
{
    public long PointsReleased { get; set; }
}