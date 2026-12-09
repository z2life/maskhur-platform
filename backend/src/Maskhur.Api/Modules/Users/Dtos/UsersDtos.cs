using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Users.Dtos;

public class CreateStaffUserDto
{
    [Required]
    public string FullName { get; set; } = string.Empty;
    [Required]
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public Guid? BusinessId { get; set; }
    /// <summary>Role to give this user (Admin / Finance / Cashier ...). Get ids from GET /admin/roles.</summary>
    [Required]
    public Guid RoleId { get; set; }
    /// <summary>For Branch Manager / Cashier: restrict the user to this branch.</summary>
    public Guid? BranchId { get; set; }
    /// <summary>Optional. If empty, a temporary password is generated and returned once.</summary>
    public string? Password { get; set; }
}

public class UpdateStaffUserDto
{
    [Required]
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
}

public class StaffUserDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public bool MfaEnabled { get; set; }
    public Guid? BusinessId { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>Only filled in the create response, and only when the server generated the password.</summary>
    public string? TemporaryPassword { get; set; }
}

public class ResetPasswordDto
{
    public bool ForceChangeOnLogin { get; set; }
}

public class ResetPasswordResultDto
{
    public string TemporaryPassword { get; set; } = string.Empty;
}

public class UserRoleDto
{
    public Guid RoleId { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public Guid? BusinessId { get; set; }
    public Guid? BranchId { get; set; }
}

