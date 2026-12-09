using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Authentication.Dtos;

namespace Maskhur.Api.Modules.Members.Dtos;

public class RegisterMemberDto
{
    [Required]
    public string RegistrationToken { get; set; } = string.Empty;
    [Required]
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public string? Gender { get; set; }
    public bool AcceptTerms { get; set; }
    public bool AcceptMarketing { get; set; }
}

public class MemberDto
{
    public Guid Id { get; set; }
    public string MembershipNumber { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateOnly? DateOfBirth { get; set; }
    public MemberStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    /// <summary>Value on the card barcode (the customer number without the dash).</summary>
    public string Barcode { get; set; } = string.Empty;
    public string? TierCode { get; set; }
    public string? TierName { get; set; }
    public string? TierColor { get; set; }
}

public class UpdateProfileDto
{
    public string? FullName { get; set; }
    public string? Email { get; set; }
    public DateOnly? DateOfBirth { get; set; }
}

public class ConsentDto
{
    public Guid Id { get; set; }
    public string ConsentType { get; set; } = string.Empty;
    public bool IsGranted { get; set; }
    public string Version { get; set; } = string.Empty;
    public DateTime GrantedAt { get; set; }
}

public class RecordConsentDto
{
    [Required]
    public string ConsentType { get; set; } = string.Empty;
    public bool IsGranted { get; set; }
    [Required]
    public string Version { get; set; } = string.Empty;
}

public class AccountDeletionRequestDto
{
    public string? Reason { get; set; }
}

public class AccountDeletionResultDto
{
    public Guid Id { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime RequestedAt { get; set; }
}

public class MemberStatusDto
{
    public MemberStatus Status { get; set; }
    public string? Reason { get; set; }
}


public class RegisterMemberResultDto
{
    public MemberDto Member { get; set; } = new();
    public AuthTokenDto Tokens { get; set; } = new();
}
