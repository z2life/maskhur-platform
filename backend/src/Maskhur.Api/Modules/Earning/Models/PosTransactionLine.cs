using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Earning.Models;

public class PosTransactionLine : BaseEntity
{
    public Guid PosTransactionId { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductName { get; set; }
    public Guid? LoyaltyCategoryId { get; set; }
    public decimal Quantity { get; set; }
    public decimal LineAmount { get; set; }
    /// <summary>Points per KWD that applied to this line. 0 when no rule matched.</summary>
    public decimal RateApplied { get; set; }
    public long PointsAwarded { get; set; }
    /// <summary>Set when this product was refunded (its points were taken back).</summary>
    public DateTime? RefundedAt { get; set; }
}
