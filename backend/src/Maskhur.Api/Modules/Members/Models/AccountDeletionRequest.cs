using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Members.Models;

public class AccountDeletionRequest : BaseEntity
{
    public Guid MemberId { get; set; }
    [MaxLength(4000)]
    public string? Reason { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
}
