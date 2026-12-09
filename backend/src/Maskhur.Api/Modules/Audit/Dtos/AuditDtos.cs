using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Audit.Dtos;

public class AuditQuery : PagedQuery
{
    public string? Action { get; set; }
    public string? EntityType { get; set; }
    public Guid? StaffUserId { get; set; }
    public DateTime? From { get; set; }
    public DateTime? To { get; set; }
}

public class AuditLogDto
{
    public Guid Id { get; set; }
    public Guid? StaffUserId { get; set; }
    public Guid? MemberId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public Guid? EntityId { get; set; }
    public string? OldValues { get; set; }
    public string? NewValues { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}

