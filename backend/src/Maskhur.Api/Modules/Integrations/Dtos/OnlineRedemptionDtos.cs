using System.ComponentModel.DataAnnotations;

namespace Maskhur.Api.Modules.Redemptions.Dtos;

/// <summary>An online shop (Shopify) where the member can turn points into a discount code.</summary>
public class OnlineShopDto
{
    public Guid IntegrationId { get; set; }
    public Guid BusinessId { get; set; }
    public string BusinessNameEn { get; set; } = string.Empty;
    public string BusinessNameAr { get; set; } = string.Empty;
    public string? LogoUrl { get; set; }
    /// <summary>Address of the online shop, for example https://my-shop.myshopify.com</summary>
    public string ShopUrl { get; set; } = string.Empty;
}

public class OnlineRedeemRequestDto
{
    [Required] public Guid IntegrationId { get; set; }
    public long Points { get; set; }
    /// <summary>The order total before the discount (cart total), in KWD.</summary>
    public decimal BillAmount { get; set; }
}