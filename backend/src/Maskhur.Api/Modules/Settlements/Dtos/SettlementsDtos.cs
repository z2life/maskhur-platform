using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Settlements.Dtos;

public class GenerateSettlementDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public Guid? BusinessId { get; set; }
}

public class SettlementDto
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }
    public decimal TotalSales { get; set; }
    public long PointsEarned { get; set; }
    public long PointsRedeemed { get; set; }
    public decimal RedemptionValue { get; set; }
    public decimal NetPayable { get; set; }
    public decimal PaidAmount { get; set; }
    public string? BusinessName { get; set; }
    public string? ReviewComment { get; set; }
    public SettlementStatus Status { get; set; }
}

public class ReviewSettlementDto
{
    public string? Comment { get; set; }
}

public class RecordPaymentDto
{
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; }
    [Required]
    public string Reference { get; set; } = string.Empty;
}

