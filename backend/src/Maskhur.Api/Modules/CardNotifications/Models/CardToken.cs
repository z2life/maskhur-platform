using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.CardNotifications.Models;

public class CardToken : BaseEntity
{
    public Guid MemberId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
