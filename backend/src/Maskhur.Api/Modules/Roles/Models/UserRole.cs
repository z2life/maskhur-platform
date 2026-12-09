using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Roles.Models;

public class UserRole : BaseEntity
{
    public Guid StaffUserId { get; set; }
    public Guid RoleId { get; set; }
    public Guid? BusinessId { get; set; }
    public Guid? BranchId { get; set; }
}
