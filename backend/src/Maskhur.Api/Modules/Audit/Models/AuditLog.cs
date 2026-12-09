using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Audit.Models;

public class AuditLog : BaseEntity
{
    public Guid? StaffUserId { get; set; }
    public Guid? MemberId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    [MaxLength]
    public string? OldValues { get; set; }
    [MaxLength]
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
}
