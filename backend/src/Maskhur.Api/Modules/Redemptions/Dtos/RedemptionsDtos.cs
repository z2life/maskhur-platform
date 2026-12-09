using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Redemptions.Dtos;

public class CreateRedemptionDto
{
    public Guid BranchId { get; set; }
    public Guid MemberId { get; set; }
    public long Points { get; set; }
    public decimal BillAmount { get; set; }
}

public class RedemptionDto
{
    public Guid Id { get; set; }
    public Guid MemberId { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public long Points { get; set; }
    public decimal DiscountAmount { get; set; }
    public RedemptionStatus Status { get; set; }
    public DateTime HoldExpiresAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal BillAmount { get; set; }
    /// <summary>True once the member approved it in the app. The cashier can only complete a redemption after this when member confirmation is switched on.</summary>
    public bool MemberConfirmed { get; set; }
    /// <summary>Shopify only: one-time discount code to apply to the order.</summary>
    public string? DiscountCode { get; set; }
}

