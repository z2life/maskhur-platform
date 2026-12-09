using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Loyalty.Models;

public class PointSetting : BaseEntity
{
    public decimal PointValue { get; set; }
    public int PendingDays { get; set; }
    public int ExpiryMonths { get; set; }
    public DateTime EffectiveFrom { get; set; }
}
