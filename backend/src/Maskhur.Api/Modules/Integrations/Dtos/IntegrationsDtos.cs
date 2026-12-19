// // // // using System.ComponentModel.DataAnnotations;
// // // // using Maskhur.Api.Common;
// // // // using Maskhur.Api.Modules.Earning.Dtos;

// // // // namespace Maskhur.Api.Modules.Integrations.Dtos;

// // // // public class IntegrationRequestDto
// // // // {
// // // //     public PosProvider Provider { get; set; }
// // // //     public Guid BusinessId { get; set; }
// // // //     [Required, MaxLength(100)]
// // // //     public string Name { get; set; } = string.Empty;
// // // //     /// <summary>Odoo: https://company.odoo.com. Shopify: your-shop.myshopify.com.</summary>
// // // //     [Required, MaxLength(200)]
// // // //     public string BaseUrl { get; set; } = string.Empty;
// // // //     public string? Database { get; set; }
// // // //     public string? Username { get; set; }
// // // //     /// <summary>Odoo API key, or Shopify Admin API access token. Leave empty when editing to keep the saved one.</summary>
// // // //     public string? Credential { get; set; }
// // // //     /// <summary>Shopify: app client secret (checks webhook signatures). Odoo: a shared secret you choose. Leave empty to keep.</summary>
// // // //     public string? WebhookSecret { get; set; }
// // // //     public Guid? DefaultBranchId { get; set; }
// // // //     public bool IsActive { get; set; } = true;
// // // // }

// // // // public class IntegrationDto
// // // // {
// // // //     public Guid Id { get; set; }
// // // //     public string Provider { get; set; } = string.Empty;
// // // //     public Guid BusinessId { get; set; }
// // // //     public string Name { get; set; } = string.Empty;
// // // //     public string BaseUrl { get; set; } = string.Empty;
// // // //     public string? Database { get; set; }
// // // //     public string? Username { get; set; }
// // // //     public bool HasCredential { get; set; }
// // // //     public bool HasWebhookSecret { get; set; }
// // // //     public string ApiKeyPrefix { get; set; } = string.Empty;
// // // //     public Guid? DefaultBranchId { get; set; }
// // // //     public bool IsActive { get; set; }
// // // //     public DateTime? LastSyncAt { get; set; }
// // // //     public string? LastSyncMessage { get; set; }
// // // //     /// <summary>Paste this into the Odoo automation or the Shopify webhook settings.</summary>
// // // //     public string WebhookUrl { get; set; } = string.Empty;
// // // //     public DateTime CreatedAt { get; set; }
// // // //     /// <summary>Only set right after creating the integration or rotating the key. It is never shown again.</summary>
// // // //     public string? ApiKey { get; set; }
// // // // }

// // // // public class IntegrationTestDto
// // // // {
// // // //     public bool Ok { get; set; }
// // // //     public string Message { get; set; } = string.Empty;
// // // // }

// // // // public class ProductSyncResultDto
// // // // {
// // // //     public int Imported { get; set; }
// // // //     public int Updated { get; set; }
// // // //     /// <summary>Products that still have no loyalty category. Assign them in the Products tab.</summary>
// // // //     public int Unmapped { get; set; }
// // // //     public string Message { get; set; } = string.Empty;
// // // // }

// // // // /// <summary>A finished sale from the billing system. Each line is matched to a category by its product code.</summary>
// // // // public class PosSaleRequestDto
// // // // {
// // // //     [Required]
// // // //     public string ExternalOrderId { get; set; } = string.Empty;
// // // //     public string? ReceiptNumber { get; set; }
// // // //     /// <summary>Scanned card barcode (customer number), or use PhoneNumber / CardToken.</summary>
// // // //     public string? MemberBarcode { get; set; }
// // // //     public string? PhoneNumber { get; set; }
// // // //     public string? CardToken { get; set; }
// // // //     public Guid? BranchId { get; set; }
// // // //     public string Currency { get; set; } = "KWD";
// // // //     /// <summary>Bill total. Defaults to the sum of the lines.</summary>
// // // //     public decimal? GrossAmount { get; set; }
// // // //     public DateTime? TransactionTime { get; set; }
// // // //     [Required]
// // // //     public List<SaleLineDto> Lines { get; set; } = new();
// // // // }

// // // // public class PosRedeemRequestDto
// // // // {
// // // //     public string? Barcode { get; set; }
// // // //     public string? PhoneNumber { get; set; }
// // // //     public string? CardToken { get; set; }
// // // //     public long Points { get; set; }
// // // //     public decimal BillAmount { get; set; }
// // // //     public Guid? BranchId { get; set; }
// // // // }

// // // // public class WebhookResultDto
// // // // {
// // // //     public bool Processed { get; set; }
// // // //     public string Message { get; set; } = string.Empty;
// // // //     public PosTransactionDto? Transaction { get; set; }
// // // // }


// // // using System.ComponentModel.DataAnnotations;
// // // using Maskhur.Api.Common;
// // // using Maskhur.Api.Modules.Earning.Dtos;

// // // namespace Maskhur.Api.Modules.Integrations.Dtos;

// // // public class IntegrationRequestDto
// // // {
// // //     public PosProvider Provider { get; set; }
// // //     public Guid BusinessId { get; set; }
// // //     [Required, MaxLength(100)]
// // //     public string Name { get; set; } = string.Empty;
// // //     /// <summary>Odoo: https://company.odoo.com. Shopify: your-shop.myshopify.com.</summary>
// // //     [Required, MaxLength(200)]
// // //     public string BaseUrl { get; set; } = string.Empty;
// // //     public string? Database { get; set; }
// // //     public string? Username { get; set; }
// // //     /// <summary>Odoo API key, or Shopify Admin API access token. Leave empty when editing to keep the saved one.</summary>
// // //     public string? Credential { get; set; }
// // //     /// <summary>Shopify: app client secret (checks webhook signatures). Odoo: a shared secret you choose. Leave empty to keep.</summary>
// // //     public string? WebhookSecret { get; set; }
// // //     public Guid? DefaultBranchId { get; set; }
// // //     public bool IsActive { get; set; } = true;
// // // }

// // // public class IntegrationDto
// // // {
// // //     public Guid Id { get; set; }
// // //     public string Provider { get; set; } = string.Empty;
// // //     public Guid BusinessId { get; set; }
// // //     public string Name { get; set; } = string.Empty;
// // //     public string BaseUrl { get; set; } = string.Empty;
// // //     public string? Database { get; set; }
// // //     public string? Username { get; set; }
// // //     public bool HasCredential { get; set; }
// // //     public bool HasWebhookSecret { get; set; }
// // //     public string ApiKeyPrefix { get; set; } = string.Empty;
// // //     public Guid? DefaultBranchId { get; set; }
// // //     public bool IsActive { get; set; }
// // //     public DateTime? LastSyncAt { get; set; }
// // //     public string? LastSyncMessage { get; set; }
// // //     /// <summary>Paste this into the Odoo automation or the Shopify webhook settings.</summary>
// // //     public string WebhookUrl { get; set; } = string.Empty;
// // //     public DateTime CreatedAt { get; set; }
// // //     /// <summary>Only set right after creating the integration or rotating the key. It is never shown again.</summary>
// // //     public string? ApiKey { get; set; }
// // // }

// // // public class IntegrationTestDto
// // // {
// // //     public bool Ok { get; set; }
// // //     public string Message { get; set; } = string.Empty;
// // // }

// // // public class ProductSyncResultDto
// // // {
// // //     public int Imported { get; set; }
// // //     public int Updated { get; set; }
// // //     /// <summary>Products that still have no loyalty category. Assign them in the Products tab.</summary>
// // //     public int Unmapped { get; set; }
// // //     public string Message { get; set; } = string.Empty;
// // // }

// // // /// <summary>A finished sale from the billing system. Each line is matched to a category by its product code.</summary>
// // // public class PosSaleRequestDto
// // // {
// // //     [Required]
// // //     public string ExternalOrderId { get; set; } = string.Empty;
// // //     public string? ReceiptNumber { get; set; }
// // //     /// <summary>Scanned card barcode (customer number), or use PhoneNumber / CardToken.</summary>
// // //     public string? MemberBarcode { get; set; }
// // //     public string? PhoneNumber { get; set; }
// // //     public string? CardToken { get; set; }
// // //     public Guid? BranchId { get; set; }
// // //     public string Currency { get; set; } = "KWD";
// // //     /// <summary>Bill total. Defaults to the sum of the lines.</summary>
// // //     public decimal? GrossAmount { get; set; }
// // //     public DateTime? TransactionTime { get; set; }
// // //     [Required]
// // //     public List<SaleLineDto> Lines { get; set; } = new();
// // // }

// // // public class PosRedeemRequestDto
// // // {
// // //     public string? Barcode { get; set; }
// // //     public string? PhoneNumber { get; set; }
// // //     public string? CardToken { get; set; }
// // //     public long Points { get; set; }
// // //     public decimal BillAmount { get; set; }
// // //     public Guid? BranchId { get; set; }
// // // }

// // // public class WebhookResultDto
// // // {
// // //     public bool Processed { get; set; }
// // //     public string Message { get; set; } = string.Empty;
// // //     public PosTransactionDto? Transaction { get; set; }
// // // }


// // // /// <summary>A customer returned goods. The sale is found by the same order id that was sent when it was recorded.</summary>
// // // public class PosRefundRequestDto
// // // {
// // //     [Required]
// // //     public string ExternalOrderId { get; set; } = string.Empty;
// // //     /// <summary>Full = the whole order was returned. Partial = only some of it (send Amount).</summary>
// // //     public Maskhur.Api.Common.RefundType Type { get; set; } = Maskhur.Api.Common.RefundType.Full;
// // //     /// <summary>Partial only: the value of the goods returned, in KWD.</summary>
// // //     public decimal? Amount { get; set; }
// // //     /// <summary>Only the returned products: their product codes (SKU). Takes back exactly the points those products earned. Amount is not needed then.</summary>
// // //     public List<string>? ProductCodes { get; set; }
// // //     public string? Reason { get; set; }
// // // }

// // using System.ComponentModel.DataAnnotations;
// // using Maskhur.Api.Common;
// // using Maskhur.Api.Modules.Earning.Dtos;

// // namespace Maskhur.Api.Modules.Integrations.Dtos;

// // public class IntegrationRequestDto
// // {
// //     public PosProvider Provider { get; set; }
// //     public Guid BusinessId { get; set; }
// //     [Required, MaxLength(100)]
// //     public string Name { get; set; } = string.Empty;
// //     /// <summary>Odoo: https://company.odoo.com. Shopify: your-shop.myshopify.com.</summary>
// //     [Required, MaxLength(200)]
// //     public string BaseUrl { get; set; } = string.Empty;
// //     public string? Database { get; set; }
// //     public string? Username { get; set; }
// //     /// <summary>Odoo API key, or Shopify Admin API access token. Leave empty when editing to keep the saved one.</summary>
// //     public string? Credential { get; set; }
// //     /// <summary>Shopify: app client secret (checks webhook signatures). Odoo: a shared secret you choose. Leave empty to keep.</summary>
// //     public string? WebhookSecret { get; set; }
// //     public Guid? DefaultBranchId { get; set; }
// //     public bool IsActive { get; set; } = true;
// // }

// // public class IntegrationDto
// // {
// //     public Guid Id { get; set; }
// //     public string Provider { get; set; } = string.Empty;
// //     public Guid BusinessId { get; set; }
// //     public string Name { get; set; } = string.Empty;
// //     public string BaseUrl { get; set; } = string.Empty;
// //     public string? Database { get; set; }
// //     public string? Username { get; set; }
// //     public bool HasCredential { get; set; }
// //     public bool HasWebhookSecret { get; set; }
// //     public string ApiKeyPrefix { get; set; } = string.Empty;
// //     public Guid? DefaultBranchId { get; set; }
// //     public bool IsActive { get; set; }
// //     public DateTime? LastSyncAt { get; set; }
// //     public string? LastSyncMessage { get; set; }
// //     /// <summary>Paste this into the Odoo automation or the Shopify webhook settings.</summary>
// //     public string WebhookUrl { get; set; } = string.Empty;
// //     public DateTime CreatedAt { get; set; }
// //     /// <summary>Only set right after creating the integration or rotating the key. It is never shown again.</summary>
// //     public string? ApiKey { get; set; }
// // }

// // public class IntegrationTestDto
// // {
// //     public bool Ok { get; set; }
// //     public string Message { get; set; } = string.Empty;
// // }

// // public class ProductSyncResultDto
// // {
// //     public int Imported { get; set; }
// //     public int Updated { get; set; }
// //     /// <summary>Products that still have no loyalty category. Assign them in the Products tab.</summary>
// //     public int Unmapped { get; set; }
// //     public string Message { get; set; } = string.Empty;
// // }

// // /// <summary>A finished sale from the billing system. Each line is matched to a category by its product code.</summary>
// // public class PosSaleRequestDto
// // {
// //     [Required]
// //     public string ExternalOrderId { get; set; } = string.Empty;
// //     public string? ReceiptNumber { get; set; }
// //     /// <summary>Scanned card barcode (customer number), or use PhoneNumber / CardToken.</summary>
// //     public string? MemberBarcode { get; set; }
// //     public string? PhoneNumber { get; set; }
// //     public string? CardToken { get; set; }
// //     public Guid? BranchId { get; set; }
// //     public string Currency { get; set; } = "KWD";
// //     /// <summary>Bill total. Defaults to the sum of the lines.</summary>
// //     public decimal? GrossAmount { get; set; }
// //     public DateTime? TransactionTime { get; set; }
// //     [Required]
// //     public List<SaleLineDto> Lines { get; set; } = new();
// // }

// // public class PosRedeemRequestDto
// // {
// //     public string? Barcode { get; set; }
// //     public string? PhoneNumber { get; set; }
// //     public string? CardToken { get; set; }
// //     public long Points { get; set; }
// //     public decimal BillAmount { get; set; }
// //     public Guid? BranchId { get; set; }
// // }

// // public class WebhookResultDto
// // {
// //     public bool Processed { get; set; }
// //     public string Message { get; set; } = string.Empty;
// //     public PosTransactionDto? Transaction { get; set; }
// // }


// // /// <summary>A customer returned goods. The sale is found by the same order id that was sent when it was recorded.</summary>
// // public class PosRefundRequestDto
// // {
// //     [Required]
// //     public string ExternalOrderId { get; set; } = string.Empty;
// //     /// <summary>Full = the whole order was returned. Partial = only some of it (send Amount).</summary>
// //     public Maskhur.Api.Common.RefundType Type { get; set; } = Maskhur.Api.Common.RefundType.Full;
// //     /// <summary>Partial only: the value of the goods returned, in KWD.</summary>
// //     public decimal? Amount { get; set; }
// //     /// <summary>Only the returned products: their product codes (SKU). Takes back exactly the points those products earned. Amount is not needed then.</summary>
// //     public List<string>? ProductCodes { get; set; }
// //     public string? Reason { get; set; }
// // }
// using System.ComponentModel.DataAnnotations;
// using Maskhur.Api.Common;
// using Maskhur.Api.Modules.Earning.Dtos;

// namespace Maskhur.Api.Modules.Integrations.Dtos;

// public class IntegrationRequestDto
// {
//     public PosProvider Provider { get; set; }
//     public Guid BusinessId { get; set; }
//     [Required, MaxLength(100)]
//     public string Name { get; set; } = string.Empty;
//     /// <summary>Odoo: https://company.odoo.com. Shopify: your-shop.myshopify.com.</summary>
//     [Required, MaxLength(200)]
//     public string BaseUrl { get; set; } = string.Empty;
//     public string? Database { get; set; }
//     public string? Username { get; set; }
//     /// <summary>Odoo API key, or Shopify Admin API access token. Leave empty when editing to keep the saved one.</summary>
//     public string? Credential { get; set; }
//     /// <summary>Shopify: app client secret (checks webhook signatures). Odoo: a shared secret you choose. Leave empty to keep.</summary>
//     public string? WebhookSecret { get; set; }
//     public Guid? DefaultBranchId { get; set; }
//     public bool IsActive { get; set; } = true;
// }

// public class IntegrationDto
// {
//     public Guid Id { get; set; }
//     public string Provider { get; set; } = string.Empty;
//     public Guid BusinessId { get; set; }
//     public string Name { get; set; } = string.Empty;
//     public string BaseUrl { get; set; } = string.Empty;
//     public string? Database { get; set; }
//     public string? Username { get; set; }
//     public bool HasCredential { get; set; }
//     public bool HasWebhookSecret { get; set; }
//     public string ApiKeyPrefix { get; set; } = string.Empty;
//     public Guid? DefaultBranchId { get; set; }
//     public bool IsActive { get; set; }
//     public DateTime? LastSyncAt { get; set; }
//     public string? LastSyncMessage { get; set; }
//     /// <summary>Paste this into the Odoo automation or the Shopify webhook settings.</summary>
//     public string WebhookUrl { get; set; } = string.Empty;
//     public DateTime CreatedAt { get; set; }
//     /// <summary>Only set right after creating the integration or rotating the key. It is never shown again.</summary>
//     public string? ApiKey { get; set; }
// }

// public class IntegrationTestDto
// {
//     public bool Ok { get; set; }
//     public string Message { get; set; } = string.Empty;
// }

// public class ProductSyncResultDto
// {
//     public int Imported { get; set; }
//     public int Updated { get; set; }
//     /// <summary>Products that still have no loyalty category. Assign them in the Products tab.</summary>
//     public int Unmapped { get; set; }
//     public string Message { get; set; } = string.Empty;
// }

// /// <summary>A finished sale from the billing system. Each line is matched to a category by its product code.</summary>
// public class PosSaleRequestDto
// {
//     [Required]
//     public string ExternalOrderId { get; set; } = string.Empty;
//     public string? ReceiptNumber { get; set; }
//     /// <summary>Scanned card barcode (customer number), or use PhoneNumber / CardToken.</summary>
//     public string? MemberBarcode { get; set; }
//     public string? PhoneNumber { get; set; }
//     public string? CardToken { get; set; }
//     public Guid? BranchId { get; set; }
//     /// <summary>Only for a connection that serves several shops: the Odoo shop id (when BranchId is not sent).</summary>
//     public string? ShopId { get; set; }
//     public string Currency { get; set; } = "KWD";
//     /// <summary>Bill total. Defaults to the sum of the lines.</summary>
//     public decimal? GrossAmount { get; set; }
//     public DateTime? TransactionTime { get; set; }
//     [Required]
//     public List<SaleLineDto> Lines { get; set; } = new();
// }

// public class PosRedeemRequestDto
// {
//     public string? Barcode { get; set; }
//     public string? PhoneNumber { get; set; }
//     public string? CardToken { get; set; }
//     public long Points { get; set; }
//     public decimal BillAmount { get; set; }
//     public Guid? BranchId { get; set; }
//     /// <summary>Only for a connection that serves several shops: the Odoo shop id (when BranchId is not sent).</summary>
//     public string? ShopId { get; set; }
// }

// public class WebhookResultDto
// {
//     public bool Processed { get; set; }
//     public string Message { get; set; } = string.Empty;
//     public PosTransactionDto? Transaction { get; set; }
// }


// /// <summary>A customer returned goods. The sale is found by the same order id that was sent when it was recorded.</summary>
// public class PosRefundRequestDto
// {
//     [Required]
//     public string ExternalOrderId { get; set; } = string.Empty;
//     /// <summary>Full = the whole order was returned. Partial = only some of it (send Amount).</summary>
//     public Maskhur.Api.Common.RefundType Type { get; set; } = Maskhur.Api.Common.RefundType.Full;
//     /// <summary>Partial only: the value of the goods returned, in KWD.</summary>
//     public decimal? Amount { get; set; }
//     /// <summary>Only the returned products: their product codes (SKU). Takes back exactly the points those products earned. Amount is not needed then.</summary>
//     public List<string>? ProductCodes { get; set; }
//     public string? Reason { get; set; }
// }


// /// <summary>One Odoo shop and where it belongs in Maskhur.</summary>
// public class ShopMapDto
// {
//     public string ExternalId { get; set; } = string.Empty;
//     public string ExternalName { get; set; } = string.Empty;
//     public int? ExternalCompanyId { get; set; }
//     public string? ExternalCompanyName { get; set; }
//     public Guid? BusinessId { get; set; }
//     public Guid? BranchId { get; set; }
// }

// public class ShopMapSaveDto
// {
//     public List<ShopMapDto> Shops { get; set; } = new();
// }

using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Earning.Dtos;

namespace Maskhur.Api.Modules.Integrations.Dtos;

public class IntegrationRequestDto
{
    public PosProvider Provider { get; set; }
    public Guid BusinessId { get; set; }
    [Required, MaxLength(100)]
    public string Name { get; set; } = string.Empty;
    /// <summary>Odoo: https://company.odoo.com. Shopify: your-shop.myshopify.com.</summary>
    [Required, MaxLength(200)]
    public string BaseUrl { get; set; } = string.Empty;
    public string? Database { get; set; }
    public string? Username { get; set; }
    /// <summary>Odoo API key, or Shopify Admin API access token. Leave empty when editing to keep the saved one.</summary>
    public string? Credential { get; set; }
    /// <summary>Shopify: app client secret (checks webhook signatures). Odoo: a shared secret you choose. Leave empty to keep.</summary>
    public string? WebhookSecret { get; set; }
    public Guid? DefaultBranchId { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Tick to stop the automatic product import for this connection.</summary>
    public bool AutoSyncDisabled { get; set; }
}

public class IntegrationDto
{
    public Guid Id { get; set; }
    public string Provider { get; set; } = string.Empty;
    public Guid BusinessId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string? Database { get; set; }
    public string? Username { get; set; }
    public bool HasCredential { get; set; }
    public bool HasWebhookSecret { get; set; }
    public string ApiKeyPrefix { get; set; } = string.Empty;
    public Guid? DefaultBranchId { get; set; }
    public bool IsActive { get; set; }
    public bool AutoSyncDisabled { get; set; }
    public DateTime? LastSyncAt { get; set; }
    public string? LastSyncMessage { get; set; }
    /// <summary>Paste this into the Odoo automation or the Shopify webhook settings.</summary>
    public string WebhookUrl { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    /// <summary>Only set right after creating the integration or rotating the key. It is never shown again.</summary>
    public string? ApiKey { get; set; }
}

public class IntegrationTestDto
{
    public bool Ok { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class ProductSyncResultDto
{
    public int Imported { get; set; }
    public int Updated { get; set; }
    /// <summary>Products that still have no loyalty category. Assign them in the Products tab.</summary>
    public int Unmapped { get; set; }
    public string Message { get; set; } = string.Empty;
}

/// <summary>A finished sale from the billing system. Each line is matched to a category by its product code.</summary>
public class PosSaleRequestDto
{
    [Required]
    public string ExternalOrderId { get; set; } = string.Empty;
    public string? ReceiptNumber { get; set; }
    /// <summary>Scanned card barcode (customer number), or use PhoneNumber / CardToken.</summary>
    public string? MemberBarcode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? CardToken { get; set; }
    public Guid? BranchId { get; set; }
    /// <summary>Only for a connection that serves several shops: the Odoo shop id (when BranchId is not sent).</summary>
    public string? ShopId { get; set; }
    public string Currency { get; set; } = "KWD";
    /// <summary>Bill total. Defaults to the sum of the lines.</summary>
    public decimal? GrossAmount { get; set; }
    public DateTime? TransactionTime { get; set; }
    [Required]
    public List<SaleLineDto> Lines { get; set; } = new();
}

public class PosRedeemRequestDto
{
    public string? Barcode { get; set; }
    public string? PhoneNumber { get; set; }
    public string? CardToken { get; set; }
    public long Points { get; set; }
    public decimal BillAmount { get; set; }
    public Guid? BranchId { get; set; }
    /// <summary>Only for a connection that serves several shops: the Odoo shop id (when BranchId is not sent).</summary>
    public string? ShopId { get; set; }
}

public class WebhookResultDto
{
    public bool Processed { get; set; }
    public string Message { get; set; } = string.Empty;
    public PosTransactionDto? Transaction { get; set; }
}


/// <summary>A customer returned goods. The sale is found by the same order id that was sent when it was recorded.</summary>
public class PosRefundRequestDto
{
    [Required]
    public string ExternalOrderId { get; set; } = string.Empty;
    /// <summary>Full = the whole order was returned. Partial = only some of it (send Amount).</summary>
    public Maskhur.Api.Common.RefundType Type { get; set; } = Maskhur.Api.Common.RefundType.Full;
    /// <summary>Partial only: the value of the goods returned, in KWD.</summary>
    public decimal? Amount { get; set; }
    /// <summary>Only the returned products: their product codes (SKU). Takes back exactly the points those products earned. Amount is not needed then.</summary>
    public List<string>? ProductCodes { get; set; }
    public string? Reason { get; set; }
}


/// <summary>One Odoo shop and where it belongs in Maskhur.</summary>
public class ShopMapDto
{
    public string ExternalId { get; set; } = string.Empty;
    public string ExternalName { get; set; } = string.Empty;
    public int? ExternalCompanyId { get; set; }
    public string? ExternalCompanyName { get; set; }
    public Guid? BusinessId { get; set; }
    public Guid? BranchId { get; set; }
}

public class ShopMapSaveDto
{
    public List<ShopMapDto> Shops { get; set; } = new();
}