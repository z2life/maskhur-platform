using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Offers.Models;

public class Banner : BaseEntity
{
    public string Title { get; set; } = string.Empty;
    [MaxLength(2000)]
    public string ImageUrl { get; set; } = string.Empty;
    [MaxLength(2000)]
    public string? LinkUrl { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
}
