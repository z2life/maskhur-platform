using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Offers.Dtos;

public class OfferRequestDto
{
    public Guid BusinessId { get; set; }
    [Required]
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    [MaxLength(2000, ErrorMessage = "Image link is too long (max 2000 characters). Paste a direct image address (ending in .jpg, .png or .webp), not a Google Images page link.")]
    [System.Text.Json.Serialization.JsonConverter(typeof(Maskhur.Api.Modules.Uploads.Services.UploadUrlConverter))]
    public string? ImageUrl { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public string? Terms { get; set; }
}

public class OfferDto
{
    public Guid Id { get; set; }
    public Guid BusinessId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    [System.Text.Json.Serialization.JsonConverter(typeof(Maskhur.Api.Modules.Uploads.Services.UploadUrlConverter))]
    public string? ImageUrl { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public OfferStatus Status { get; set; }
    public string? Terms { get; set; }
}

public class ReviewOfferDto
{
    public string? Comment { get; set; }
}

public class BannerRequestDto
{
    [Required]
    public string Title { get; set; } = string.Empty;
    [Required, MaxLength(2000, ErrorMessage = "Image link is too long (max 2000 characters). Paste a direct image address (ending in .jpg, .png or .webp), not a Google Images page link.")]
    [System.Text.Json.Serialization.JsonConverter(typeof(Maskhur.Api.Modules.Uploads.Services.UploadUrlConverter))]
    public string ImageUrl { get; set; } = string.Empty;
    [MaxLength(2000)]
    public string? LinkUrl { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
}

public class BannerDto
{
    public Guid Id { get; set; }
    public string Title { get; set; } = string.Empty;
    [System.Text.Json.Serialization.JsonConverter(typeof(Maskhur.Api.Modules.Uploads.Services.UploadUrlConverter))]
    public string ImageUrl { get; set; } = string.Empty;
    public string? LinkUrl { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
}

