using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Refunds.Dtos;

public class RefundRequestDto
{
    public RefundType Type { get; set; }
    public decimal? Amount { get; set; }
    /// <summary>Refund only these products of the sale (ids from the sale's Lines). Their points are taken back; Amount is ignored.</summary>
    public List<Guid>? LineIds { get; set; }
    [Required]
    public string Reason { get; set; } = string.Empty;
}

public class RefundDto
{
    public Guid Id { get; set; }
    public Guid PosTransactionId { get; set; }
    public RefundType Type { get; set; }
    public decimal Amount { get; set; }
    public long PointsReversed { get; set; }
    /// <summary>Points that should have come back but were already spent by the member.</summary>
    public long PointsNotRecovered { get; set; }
    public int ProductsRefunded { get; set; }
    public string Reason { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class PointAdjustmentRequestDto
{
    public Guid MemberId { get; set; }
    public long Points { get; set; }
    [Required]
    public string Reason { get; set; } = string.Empty;
}

public class PointAdjustmentDto
{
    public Guid Id { get; set; }
    public Guid MemberId { get; set; }
    public long Points { get; set; }
    public string Reason { get; set; } = string.Empty;
    public AdjustmentStatus Status { get; set; }
    public Guid RequestedBy { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ReviewAdjustmentDto
{
    public string? Comment { get; set; }
}

