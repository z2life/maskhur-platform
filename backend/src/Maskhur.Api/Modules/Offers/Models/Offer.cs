using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Offers.Models;

public class Offer : BaseEntity
{
    public Guid BusinessId { get; set; }
    public string Title { get; set; } = string.Empty;
    [MaxLength(4000)]
    public string? Description { get; set; }
    [MaxLength(2000)]
    public string? ImageUrl { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public OfferStatus Status { get; set; }
    [MaxLength(4000)]
    public string? Terms { get; set; }
    public Guid? SubmittedBy { get; set; }
    public Guid? ReviewedBy { get; set; }
    [MaxLength(4000)]
    public string? ReviewComment { get; set; }
}
