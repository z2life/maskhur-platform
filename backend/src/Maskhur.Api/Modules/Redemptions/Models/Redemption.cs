using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Redemptions.Models;

public class Redemption : BaseEntity
{
    public Guid MemberId { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    public Guid? StaffUserId { get; set; }
    public Guid? PosIntegrationId { get; set; }
    public decimal BillAmount { get; set; }
    /// <summary>Shopify only: one-time discount code created when the redemption is confirmed.</summary>
    public string? DiscountCode { get; set; }
    public long Points { get; set; }
    public decimal DiscountAmount { get; set; }
    public RedemptionStatus Status { get; set; }
    public DateTime HoldExpiresAt { get; set; }
    public DateTime? MemberConfirmedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
    public string IdempotencyKey { get; set; } = string.Empty;
}
