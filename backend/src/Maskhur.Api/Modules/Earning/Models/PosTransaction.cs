using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Earning.Models;

public class PosTransaction : BaseEntity
{
    public Guid MemberId { get; set; }
    public Guid BusinessId { get; set; }
    public Guid BranchId { get; set; }
    /// <summary>Null when the sale came from an Odoo / Shopify integration instead of a staff login.</summary>
    public Guid? StaffUserId { get; set; }
    public decimal GrossAmount { get; set; }
    public decimal EligibleAmount { get; set; }
    public string Currency { get; set; } = string.Empty;
    public long PointsAwarded { get; set; }
    public TransactionStatus Status { get; set; }
    public string ReceiptNumber { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
    public DateTime TransactionTime { get; set; }
    public SaleSource Source { get; set; }
    /// <summary>Order id in Odoo / Shopify. Together with Source it makes a webhook retry harmless.</summary>
    public string? ExternalReference { get; set; }
    public Guid? PosIntegrationId { get; set; }
    /// <summary>Tier multiplier that was applied when the points were calculated.</summary>
    public decimal EarnMultiplier { get; set; } = 1m;
}
