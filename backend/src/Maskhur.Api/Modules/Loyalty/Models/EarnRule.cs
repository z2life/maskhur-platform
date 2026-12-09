using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Loyalty.Models;

public class EarnRule : BaseEntity
{
    public Guid? BusinessId { get; set; }
    /// <summary>Category this rule applies to. Null = fallback rule for products with no category.</summary>
    public Guid? LoyaltyCategoryId { get; set; }
    /// <summary>Category name kept for display and for older clients.</summary>
    public string? Category { get; set; }
    public decimal PointsPerCurrencyUnit { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
}
