using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Staff.Dtos;

public class CreateBusinessStaffDto
{
    [Required]
    public string FullName { get; set; } = string.Empty;
    [Required]
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    [Required]
    public string Role { get; set; } = string.Empty;
    public List<Guid> BranchIds { get; set; } = new();
}

public class UpdateBusinessStaffDto
{
    [Required]
    public string FullName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
}

public class BusinessStaffDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public List<Guid> BranchIds { get; set; } = new();
    public string? RoleName { get; set; }
    /// <summary>Shown once, only in the response to creating the user.</summary>
    public string? TemporaryPassword { get; set; }
}

public class AssignBranchesDto
{
    public List<Guid> BranchIds { get; set; } = new();
}

