using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Wallet.Dtos;

public class WalletDto
{
    public long AvailablePoints { get; set; }
    public long PendingPoints { get; set; }
    public long ExpiringPoints { get; set; }
    public long TotalEarned { get; set; }
    public long TotalRedeemed { get; set; }
}

public class LedgerEntryDto
{
    public Guid Id { get; set; }
    public LedgerEntryType EntryType { get; set; }
    public long Points { get; set; }
    public long BalanceAfter { get; set; }
    public string? Description { get; set; }
    public Guid? BusinessId { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class ExpiringPointsDto
{
    public long Points { get; set; }
    public DateTime ExpiresAt { get; set; }
}

