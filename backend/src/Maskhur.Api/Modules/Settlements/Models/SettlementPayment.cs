using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Settlements.Models;

public class SettlementPayment : BaseEntity
{
    public Guid SettlementId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaidAt { get; set; }
    public string Reference { get; set; } = string.Empty;
    public Guid RecordedBy { get; set; }
}
