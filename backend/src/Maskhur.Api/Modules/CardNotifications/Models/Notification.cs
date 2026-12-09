using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.CardNotifications.Models;

public class Notification : BaseEntity
{
    public Guid MemberId { get; set; }
    public string Title { get; set; } = string.Empty;
    [MaxLength(4000)]
    public string Body { get; set; } = string.Empty;
    public NotificationChannel Channel { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
}
