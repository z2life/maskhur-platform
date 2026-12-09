using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.CardNotifications.Models;

public class DeviceRegistration : BaseEntity
{
    public Guid MemberId { get; set; }
    public string Platform { get; set; } = string.Empty;
    public string PushToken { get; set; } = string.Empty;
    public bool IsActive { get; set; }
}
