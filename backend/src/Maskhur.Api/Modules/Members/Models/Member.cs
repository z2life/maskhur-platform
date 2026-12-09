using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Members.Models;

public class Member : BaseEntity
{
    public string MembershipNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public MemberStatus Status { get; set; }
    /// <summary>Current card level. Null is treated as the lowest tier (Blue) until the first evaluation.</summary>
    public Guid? MembershipTierId { get; set; }
    public DateTime? TierUpgradedAt { get; set; }
}
