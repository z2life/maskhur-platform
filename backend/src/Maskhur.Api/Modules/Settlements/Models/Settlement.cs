using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Settlements.Models;

public class Settlement : BaseEntity
{
    public Guid BusinessId { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal TotalSales { get; set; }
    public long PointsEarned { get; set; }
    public long PointsRedeemed { get; set; }
    public decimal RedemptionValue { get; set; }
    public decimal NetPayable { get; set; }
    public SettlementStatus Status { get; set; }
    public Guid? ReviewedBy { get; set; }
    [MaxLength(4000)]
    public string? ReviewComment { get; set; }
}
