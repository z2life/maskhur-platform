using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Loyalty.Models;

/// <summary>Product group that earn rules are written against (Accessories, Devices, Services, Gadgets...).</summary>
public class LoyaltyCategory : BaseEntity
{
    public string Code { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    /// <summary>Product codes that start with one of these belong to this category (comma or line separated, e.g. "ACC-").</summary>
    [MaxLength(4000)]
    public string? CodePrefixes { get; set; }
    /// <summary>Words in the product name that point to this category (comma or line separated, English or Arabic).</summary>
    [MaxLength(4000)]
    public string? NameKeywords { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
