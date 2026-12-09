using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Loyalty.Models;

public class RedeemRule : BaseEntity
{
    public Guid? BusinessId { get; set; }
    public int MinPoints { get; set; }
    public decimal MaxPercentOfBill { get; set; }
    public DateTime EffectiveFrom { get; set; }
    public DateTime? EffectiveTo { get; set; }
    public bool IsActive { get; set; }
}
