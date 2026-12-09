using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Support.Models;

public class SupportTicketMessage : BaseEntity
{
    public Guid SupportTicketId { get; set; }
    public string SenderType { get; set; } = string.Empty;
    public Guid SenderId { get; set; }
    [MaxLength(4000)]
    public string Body { get; set; } = string.Empty;
}
