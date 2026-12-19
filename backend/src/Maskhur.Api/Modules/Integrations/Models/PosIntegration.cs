// using System.ComponentModel.DataAnnotations;
// using Maskhur.Api.Common;

// namespace Maskhur.Api.Modules.Integrations.Models;

// /// <summary>A connection between one business and its Odoo or Shopify billing system. Secrets are stored protected, never returned.</summary>
// public class PosIntegration : BaseEntity
// {
//     public PosProvider Provider { get; set; }
//     public Guid BusinessId { get; set; }
//     public string Name { get; set; } = string.Empty;
//     /// <summary>Odoo: https://company.odoo.com. Shopify: your-shop.myshopify.com.</summary>
//     [MaxLength(2000)]
//     public string BaseUrl { get; set; } = string.Empty;
//     /// <summary>Odoo database name.</summary>
//     public string? Database { get; set; }
//     /// <summary>Odoo login (e-mail of the integration user).</summary>
//     public string? Username { get; set; }
//     /// <summary>Odoo API key / password, or Shopify Admin API access token. Protected with ASP.NET Data Protection.</summary>
//     [MaxLength(2000)]
//     public string? CredentialProtected { get; set; }
//     /// <summary>Shopify: app client secret used to check the webhook HMAC. Odoo: shared secret sent in X-Maskhur-Secret.</summary>
//     [MaxLength(2000)]
//     public string? WebhookSecretProtected { get; set; }
//     /// <summary>SHA-256 of the API key the billing system uses to call /integrations/pos/*.</summary>
//     public string ApiKeyHash { get; set; } = string.Empty;
//     public string ApiKeyPrefix { get; set; } = string.Empty;
//     public Guid? DefaultBranchId { get; set; }
//     public bool IsActive { get; set; } = true;
//     public DateTime? LastSyncAt { get; set; }
//     [MaxLength(1000)]
//     public string? LastSyncMessage { get; set; }
// }
using System.ComponentModel.DataAnnotations;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Integrations.Models;

/// <summary>A connection between one business and its Odoo or Shopify billing system. Secrets are stored protected, never returned.</summary>
public class PosIntegration : BaseEntity
{
    public PosProvider Provider { get; set; }
    public Guid BusinessId { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Odoo: https://company.odoo.com. Shopify: your-shop.myshopify.com.</summary>
    [MaxLength(2000)]
    public string BaseUrl { get; set; } = string.Empty;
    /// <summary>Odoo database name.</summary>
    public string? Database { get; set; }
    /// <summary>Odoo login (e-mail of the integration user).</summary>
    public string? Username { get; set; }
    /// <summary>Odoo API key / password, or Shopify Admin API access token. Protected with ASP.NET Data Protection.</summary>
    [MaxLength(2000)]
    public string? CredentialProtected { get; set; }
    /// <summary>Shopify: app client secret used to check the webhook HMAC. Odoo: shared secret sent in X-Maskhur-Secret.</summary>
    [MaxLength(2000)]
    public string? WebhookSecretProtected { get; set; }
    /// <summary>SHA-256 of the API key the billing system uses to call /integrations/pos/*.</summary>
    public string ApiKeyHash { get; set; } = string.Empty;
    public string ApiKeyPrefix { get; set; } = string.Empty;
    public Guid? DefaultBranchId { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>True = the server does not import the products by itself (the "Import products" button still works).</summary>
    public bool AutoSyncDisabled { get; set; }
    public DateTime? LastSyncAt { get; set; }
    [MaxLength(1000)]
    public string? LastSyncMessage { get; set; }
}