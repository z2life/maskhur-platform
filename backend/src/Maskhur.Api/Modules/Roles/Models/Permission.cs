using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Roles.Models;

public class Permission : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    [MaxLength(4000)]
    public string? Description { get; set; }
}
