using System.ComponentModel.DataAnnotations;

namespace Maskhur.Api.Modules.Authentication.Dtos;

public class SetupOtpRequestDto
{
    [Required]
    public string PhoneNumber { get; set; } = string.Empty;
}

public class CreateSuperAdminDto
{
    [Required] public string PhoneNumber { get; set; } = string.Empty;
    [Required] public string Code { get; set; } = string.Empty;
    [Required] public string FullName { get; set; } = string.Empty;
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public class SetupStatusDto
{
    public bool SuperAdminExists { get; set; }
}

public class SuperAdminCreatedDto
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}
