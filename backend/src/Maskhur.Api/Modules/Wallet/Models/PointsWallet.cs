using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Wallet.Models;

public class PointsWallet : BaseEntity
{
    public Guid MemberId { get; set; }
    public long AvailablePoints { get; set; }
    public long PendingPoints { get; set; }
    public long HeldPoints { get; set; }
    public long TotalEarned { get; set; }
    public long TotalRedeemed { get; set; }
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
