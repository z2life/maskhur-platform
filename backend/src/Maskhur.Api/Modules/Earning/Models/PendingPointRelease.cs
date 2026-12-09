using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Earning.Models;

public class PendingPointRelease : BaseEntity
{
    public Guid MemberId { get; set; }
    public Guid PointsLedgerEntryId { get; set; }
    public long Points { get; set; }
    public DateTime ReleaseAt { get; set; }
    public DateTime? ReleasedAt { get; set; }
}
