using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Roles.Models;

public class Role : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    [MaxLength(4000)]
    public string? Description { get; set; }
    public bool IsSystem { get; set; }
}
