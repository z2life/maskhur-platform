using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Refunds.Models;

public class Refund : BaseEntity
{
    public Guid PosTransactionId { get; set; }
    public Guid StaffUserId { get; set; }
    public RefundType Type { get; set; }
    public decimal Amount { get; set; }
    public long PointsReversed { get; set; }
    [MaxLength(4000)]
    public string Reason { get; set; } = string.Empty;
    public string IdempotencyKey { get; set; } = string.Empty;
}
