using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Support.Models;

public class SupportTicket : BaseEntity
{
    public Guid? MemberId { get; set; }
    public Guid? StaffUserId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public TicketStatus Status { get; set; }
    public Guid? AssignedTo { get; set; }
    /// <summary>Set for tickets sent from the public website contact form (no account).</summary>
    [MaxLength(100)] public string? ContactName { get; set; }
    [MaxLength(200)] public string? ContactInfo { get; set; }
}
