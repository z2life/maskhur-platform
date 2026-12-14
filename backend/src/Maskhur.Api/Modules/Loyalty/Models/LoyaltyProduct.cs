// using Maskhur.Api.Common;

// namespace Maskhur.Api.Modules.Loyalty.Models;

// /// <summary>
// /// Maps a product code from the billing system (Odoo default_code / barcode, Shopify SKU) to a loyalty category.
// /// When a sale arrives, each line is looked up here and the category's earn rule decides the points.
// /// </summary>
// public class LoyaltyProduct : BaseEntity
// {
//     public string ProductCode { get; set; } = string.Empty;
//     public string Name { get; set; } = string.Empty;
//     public Guid? LoyaltyCategoryId { get; set; }
//     /// <summary>Null = the code is the same in every business.</summary>
//     public Guid? BusinessId { get; set; }
//     /// <summary>Category name used in the source system, kept so the product can be re-mapped later.</summary>
//     public string? ExternalCategory { get; set; }
//     public PosProvider? Source { get; set; }
//     /// <summary>Selling price in KWD (from the billing system or the uploaded sheet). The POS shows it when the code is typed.</summary>
//     public decimal? SalePrice { get; set; }
//     public bool IsActive { get; set; } = true;
// }


using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Loyalty.Models;

/// <summary>
/// Maps a product code from the billing system (Odoo default_code / barcode, Shopify SKU) to a loyalty category.
/// When a sale arrives, each line is looked up here and the category's earn rule decides the points.
/// </summary>
public class LoyaltyProduct : BaseEntity
{
    public string ProductCode { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid? LoyaltyCategoryId { get; set; }
    /// <summary>Null = the code is the same in every business.</summary>
    public Guid? BusinessId { get; set; }
    /// <summary>Category name used in the source system, kept so the product can be re-mapped later.</summary>
    public string? ExternalCategory { get; set; }
    public PosProvider? Source { get; set; }
    /// <summary>Selling price in KWD (from the billing system or the uploaded sheet). The POS shows it when the code is typed.</summary>
    public decimal? SalePrice { get; set; }
    /// <summary>Pieces in stock, copied from Shopify / Odoo when the products are imported and lowered when an order arrives. Null = not known.</summary>
    public int? StockQuantity { get; set; }
    public bool IsActive { get; set; } = true;
}