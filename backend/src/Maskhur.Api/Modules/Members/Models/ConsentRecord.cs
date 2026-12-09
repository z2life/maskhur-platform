using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Members.Models;

public class ConsentRecord : BaseEntity
{
    public Guid MemberId { get; set; }
    public string ConsentType { get; set; } = string.Empty;
    public bool IsGranted { get; set; }
    public string Version { get; set; } = string.Empty;
    public DateTime GrantedAt { get; set; }
    public string? IpAddress { get; set; }
}
