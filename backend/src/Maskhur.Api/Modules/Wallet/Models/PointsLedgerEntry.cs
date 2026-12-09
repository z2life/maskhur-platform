using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Wallet.Models;

public class PointsLedgerEntry : BaseEntity
{
    public Guid PointsWalletId { get; set; }
    public Guid MemberId { get; set; }
    public LedgerEntryType EntryType { get; set; }
    public long Points { get; set; }
    public long BalanceAfter { get; set; }
    public Guid? BusinessId { get; set; }
    public Guid? BranchId { get; set; }
    public string? ReferenceType { get; set; }
    public Guid? ReferenceId { get; set; }
    [MaxLength(4000)]
    public string? Description { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
