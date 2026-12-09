using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Loyalty.Models;

/// <summary>Append-only record of every level change.</summary>
public class MemberTierHistory : BaseEntity
{
    public Guid MemberId { get; set; }
    public Guid? PreviousTierId { get; set; }
    /// <summary>The level the member moved to.</summary>
    public Guid MembershipTierId { get; set; }
    public decimal QualifyingSpend { get; set; }
    public int QualifyingTransactions { get; set; }
    [MaxLength(1000)]
    public string? Reason { get; set; }
}
