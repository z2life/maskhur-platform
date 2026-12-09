using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Businesses.Dtos;

public class CreateBusinessDto
{
    [Required]
    public string NameEn { get; set; } = string.Empty;
    [Required]
    public string NameAr { get; set; } = string.Empty;
    [Required]
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    [System.Text.Json.Serialization.JsonConverter(typeof(Maskhur.Api.Modules.Uploads.Services.UploadUrlConverter))]
    public string? LogoUrl { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
}

public class UpdateBusinessDto
{
    [Required]
    public string NameEn { get; set; } = string.Empty;
    [Required]
    public string NameAr { get; set; } = string.Empty;
    [Required]
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    [System.Text.Json.Serialization.JsonConverter(typeof(Maskhur.Api.Modules.Uploads.Services.UploadUrlConverter))]
    public string? LogoUrl { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
}

public class BusinessDto
{
    public Guid Id { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    [System.Text.Json.Serialization.JsonConverter(typeof(Maskhur.Api.Modules.Uploads.Services.UploadUrlConverter))]
    public string? LogoUrl { get; set; }
    public string? ContactPhone { get; set; }
    public string? ContactEmail { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class PublicBusinessDto
{
    public Guid Id { get; set; }
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string? Description { get; set; }
    [System.Text.Json.Serialization.JsonConverter(typeof(Maskhur.Api.Modules.Uploads.Services.UploadUrlConverter))]
    public string? LogoUrl { get; set; }
}

