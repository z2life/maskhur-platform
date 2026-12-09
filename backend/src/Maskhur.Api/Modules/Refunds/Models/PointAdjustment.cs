using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Refunds.Models;

public class PointAdjustment : BaseEntity
{
    public Guid MemberId { get; set; }
    public long Points { get; set; }
    [MaxLength(4000)]
    public string Reason { get; set; } = string.Empty;
    public AdjustmentStatus Status { get; set; }
    public Guid RequestedBy { get; set; }
    public Guid? ReviewedBy { get; set; }
    [MaxLength(4000)]
    public string? ReviewComment { get; set; }
    public DateTime? ReviewedAt { get; set; }
}
