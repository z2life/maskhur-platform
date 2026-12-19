// // // // // using System.Net;
// // // // // using Maskhur.Api.Common;
// // // // // using Maskhur.Api.Data;
// // // // // using Maskhur.Api.Helpers;
// // // // // using Maskhur.Api.Modules.Audit.Services;
// // // // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // // // using Maskhur.Api.Modules.Integrations.Models;
// // // // // using Maskhur.Api.Modules.Loyalty.Models;
// // // // // using Maskhur.Api.Modules.Loyalty.Services;
// // // // // using Microsoft.EntityFrameworkCore;

// // // // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // // // /// <summary>Super Admin: connect a business to its Odoo or Shopify, create the API key, test the link and import the product list.</summary>
// // // // // public class IntegrationsService
// // // // // {
// // // // //     private readonly AppDbContext _db;
// // // // //     private readonly AuditService _audit;
// // // // //     private readonly SecretProtector _secrets;
// // // // //     private readonly OdooClient _odoo;
// // // // //     private readonly ShopifyClient _shopify;
// // // // //     private readonly IHttpContextAccessor _http;
// // // // //     private readonly IHostEnvironment _env;

// // // // //     public IntegrationsService(AppDbContext db, AuditService audit, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify,
// // // // //         IHttpContextAccessor http, IHostEnvironment env)
// // // // //     {
// // // // //         _db = db; _audit = audit; _secrets = secrets; _odoo = odoo; _shopify = shopify; _http = http; _env = env;
// // // // //     }

// // // // //     public async Task<List<IntegrationDto>> List(CancellationToken ct) =>
// // // // //         (await _db.PosIntegrations.AsNoTracking().OrderBy(i => i.Name).ToListAsync(ct)).Select(i => ToDto(i, null)).ToList();

// // // // //     public async Task<IntegrationDto> Create(IntegrationRequestDto r, CancellationToken ct)
// // // // //     {
// // // // //         var i = new PosIntegration { Provider = r.Provider };
// // // // //         await Apply(i, r, true, ct);
// // // // //         var key = NewKey();
// // // // //         i.ApiKeyHash = TokenHelper.Sha256(key);
// // // // //         i.ApiKeyPrefix = key[..8];
// // // // //         _db.PosIntegrations.Add(i);
// // // // //         await _db.SaveChangesAsync(ct);
// // // // //         await _audit.LogAsync("integration.created", nameof(PosIntegration), i.Id, null, new { r.Provider, r.BusinessId, r.Name, r.BaseUrl }, ct);
// // // // //         return ToDto(i, key);
// // // // //     }

// // // // //     public async Task<IntegrationDto> Update(Guid id, IntegrationRequestDto r, CancellationToken ct)
// // // // //     {
// // // // //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // // // //         if (i.Provider != r.Provider) throw new BadRequestException("The system (Odoo / Shopify) cannot be changed. Create a new connection instead.");
// // // // //         await Apply(i, r, false, ct);
// // // // //         await _db.SaveChangesAsync(ct);
// // // // //         await _audit.LogAsync("integration.updated", nameof(PosIntegration), i.Id, null, new { r.Name, r.BaseUrl, r.IsActive }, ct);
// // // // //         return ToDto(i, null);
// // // // //     }

// // // // //     public async Task<IntegrationDto> RotateKey(Guid id, CancellationToken ct)
// // // // //     {
// // // // //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // // // //         var key = NewKey();
// // // // //         i.ApiKeyHash = TokenHelper.Sha256(key);
// // // // //         i.ApiKeyPrefix = key[..8];
// // // // //         await _db.SaveChangesAsync(ct);
// // // // //         await _audit.LogAsync("integration.key_rotated", nameof(PosIntegration), i.Id, null, null, ct);
// // // // //         return ToDto(i, key);
// // // // //     }

// // // // //     public async Task<IntegrationTestDto> Test(Guid id, CancellationToken ct)
// // // // //     {
// // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // // // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");
// // // // //         try
// // // // //         {
// // // // //             if (i.Provider == PosProvider.Odoo)
// // // // //             {
// // // // //                 var uid = await _odoo.Authenticate(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct);
// // // // //                 return new IntegrationTestDto { Ok = true, Message = $"Connected to Odoo as user #{uid}." };
// // // // //             }
// // // // //             var name = await _shopify.ShopName(i.BaseUrl, credential, ct);
// // // // //             return new IntegrationTestDto { Ok = true, Message = $"Connected to Shopify store \"{name}\"." };
// // // // //         }
// // // // //         catch (BadRequestException e)
// // // // //         {
// // // // //             return new IntegrationTestDto { Ok = false, Message = e.Message };
// // // // //         }
// // // // //     }

// // // // //     /// <summary>Pulls the product codes from the billing system. A product whose category name matches a loyalty category is mapped automatically.</summary>
// // // // //     public async Task<ProductSyncResultDto> SyncProducts(Guid id, CancellationToken ct)
// // // // //     {
// // // // //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // // // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");

// // // // //         List<(string Code, string Name, string? Category)> source;
// // // // //         if (i.Provider == PosProvider.Odoo)
// // // // //             source = (await _odoo.ListProducts(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct)).Select(p => (p.Code, p.Name, p.Category)).ToList();
// // // // //         else
// // // // //             source = (await _shopify.ListProducts(i.BaseUrl, credential, ct)).Select(p => (p.Code, p.Name, p.Category)).ToList();

// // // // //         var categories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
// // // // //         var existing = await _db.LoyaltyProducts.Where(p => p.BusinessId == i.BusinessId).ToListAsync(ct);
// // // // //         var byCode = existing.GroupBy(p => p.ProductCode, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

// // // // //         var result = new ProductSyncResultDto();
// // // // //         foreach (var (code, name, external) in source)
// // // // //         {
// // // // //             var match = MatchCategory(external, categories) ?? CategoryMatcher.Match(code, name, categories)?.Id;
// // // // //             if (byCode.TryGetValue(code, out var p))
// // // // //             {
// // // // //                 p.Name = name; p.ExternalCategory = external; p.Source = i.Provider;
// // // // //                 if (p.LoyaltyCategoryId is null && match is not null) p.LoyaltyCategoryId = match;   // never overwrite a choice made in the portal
// // // // //                 result.Updated++;
// // // // //             }
// // // // //             else
// // // // //             {
// // // // //                 p = new LoyaltyProduct { ProductCode = code, Name = name, BusinessId = i.BusinessId, ExternalCategory = external, Source = i.Provider, LoyaltyCategoryId = match, IsActive = true };
// // // // //                 _db.LoyaltyProducts.Add(p);
// // // // //                 byCode[code] = p;
// // // // //                 result.Imported++;
// // // // //             }
// // // // //         }
// // // // //         result.Unmapped = byCode.Values.Count(p => p.LoyaltyCategoryId is null);
// // // // //         result.Message = $"{result.Imported} new, {result.Updated} updated, {result.Unmapped} still without a category.";
// // // // //         i.LastSyncAt = DateTime.UtcNow;
// // // // //         i.LastSyncMessage = result.Message;
// // // // //         await _db.SaveChangesAsync(ct);
// // // // //         await _audit.LogAsync("integration.products_synced", nameof(PosIntegration), i.Id, null, result, ct);
// // // // //         return result;
// // // // //     }

// // // // //     // ------------------------------------------------------------------ helpers

// // // // //     private static Guid? MatchCategory(string? external, List<LoyaltyCategory> categories)
// // // // //     {
// // // // //         if (string.IsNullOrWhiteSpace(external)) return null;
// // // // //         // Odoo category names look like "All / Saleable / Accessories": any part may be the match.
// // // // //         foreach (var part in external.Split('/').Select(x => x.Trim()).Where(x => x.Length > 0).Reverse())
// // // // //         {
// // // // //             var c = categories.FirstOrDefault(c =>
// // // // //                 string.Equals(c.Code, part, StringComparison.OrdinalIgnoreCase) || string.Equals(c.NameEn, part, StringComparison.OrdinalIgnoreCase) ||
// // // // //                 string.Equals(c.NameAr, part, StringComparison.OrdinalIgnoreCase));
// // // // //             if (c is not null) return c.Id;
// // // // //         }
// // // // //         return null;
// // // // //     }

// // // // //     private static string NewKey() => "mk_" + TokenHelper.GenerateSecureToken(24);

// // // // //     private async Task Apply(PosIntegration i, IntegrationRequestDto r, bool creating, CancellationToken ct)
// // // // //     {
// // // // //         if (!await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
// // // // //         if (r.DefaultBranchId.HasValue && !await _db.Branches.AnyAsync(b => b.Id == r.DefaultBranchId && b.BusinessId == r.BusinessId, ct))
// // // // //             throw new BadRequestException("That branch does not belong to this business.");

// // // // //         i.BusinessId = r.BusinessId;
// // // // //         i.Name = r.Name.Trim();
// // // // //         i.DefaultBranchId = r.DefaultBranchId;
// // // // //         i.IsActive = r.IsActive;

// // // // //         if (r.Provider == PosProvider.Odoo)
// // // // //         {
// // // // //             i.BaseUrl = NormalizeOdooUrl(r.BaseUrl);
// // // // //             if (string.IsNullOrWhiteSpace(r.Database) || string.IsNullOrWhiteSpace(r.Username)) throw new BadRequestException("Odoo needs the database name and the integration user's login.");
// // // // //             i.Database = r.Database.Trim();
// // // // //             i.Username = r.Username.Trim();
// // // // //         }
// // // // //         else
// // // // //         {
// // // // //             i.BaseUrl = NormalizeShopDomain(r.BaseUrl);
// // // // //         }

// // // // //         if (!string.IsNullOrWhiteSpace(r.Credential)) i.CredentialProtected = _secrets.Protect(r.Credential.Trim());
// // // // //         if (!string.IsNullOrWhiteSpace(r.WebhookSecret)) i.WebhookSecretProtected = _secrets.Protect(r.WebhookSecret.Trim());
// // // // //         if (creating && string.IsNullOrEmpty(i.CredentialProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Enter the Odoo API key." : "Enter the Shopify Admin API access token.");
// // // // //         if (creating && string.IsNullOrEmpty(i.WebhookSecretProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Choose a shared secret for the Odoo webhook." : "Enter the Shopify app's client secret (it signs the webhooks).");
// // // // //     }

// // // // //     private string NormalizeOdooUrl(string input)
// // // // //     {
// // // // //         var s = input.Trim().TrimEnd('/');
// // // // //         if (!s.Contains("://")) s = "https://" + s;
// // // // //         if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || (u.Scheme != "https" && !(_env.IsDevelopment() && u.Scheme == "http")))
// // // // //             throw new BadRequestException("The Odoo address must start with https://.");
// // // // //         GuardHost(u.Host);
// // // // //         return $"{u.Scheme}://{u.Authority}";
// // // // //     }

// // // // //     private static string NormalizeShopDomain(string input)
// // // // //     {
// // // // //         var s = input.Trim().ToLowerInvariant().Replace("https://", "").Replace("http://", "").TrimEnd('/');
// // // // //         if (s.Contains('/') || !s.EndsWith(".myshopify.com")) throw new BadRequestException("Enter the shop address as your-shop.myshopify.com.");
// // // // //         return s;
// // // // //     }

// // // // //     /// <summary>The server will call this address, so refuse local and private ones outside development.</summary>
// // // // //     private void GuardHost(string host)
// // // // //     {
// // // // //         if (_env.IsDevelopment()) return;
// // // // //         if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
// // // // //             throw new BadRequestException("That address is not reachable from the internet.");
// // // // //         if (IPAddress.TryParse(host, out var ip))
// // // // //         {
// // // // //             var b = ip.GetAddressBytes();
// // // // //             var isPrivate = IPAddress.IsLoopback(ip) || (b.Length == 4 && (b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254) || b[0] == 0));
// // // // //             if (isPrivate || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal) throw new BadRequestException("That address is not reachable from the internet.");
// // // // //         }
// // // // //     }

// // // // //     private IntegrationDto ToDto(PosIntegration i, string? apiKey)
// // // // //     {
// // // // //         var req = _http.HttpContext?.Request;
// // // // //         var root = req is null ? "" : $"{req.Scheme}://{req.Host}/api/v1";
// // // // //         return new IntegrationDto
// // // // //         {
// // // // //             Id = i.Id, Provider = i.Provider.ToString(), BusinessId = i.BusinessId, Name = i.Name, BaseUrl = i.BaseUrl, Database = i.Database, Username = i.Username,
// // // // //             HasCredential = !string.IsNullOrEmpty(i.CredentialProtected), HasWebhookSecret = !string.IsNullOrEmpty(i.WebhookSecretProtected),
// // // // //             ApiKeyPrefix = i.ApiKeyPrefix, DefaultBranchId = i.DefaultBranchId, IsActive = i.IsActive, LastSyncAt = i.LastSyncAt, LastSyncMessage = i.LastSyncMessage,
// // // // //             WebhookUrl = i.Provider == PosProvider.Shopify ? $"{root}/integrations/shopify/webhooks/orders-paid" : $"{root}/integrations/odoo/{i.Id}/webhook",
// // // // //             CreatedAt = i.CreatedAt, ApiKey = apiKey
// // // // //         };
// // // // //     }
// // // // // }

// // // // using System.Net;
// // // // using Maskhur.Api.Common;
// // // // using Maskhur.Api.Data;
// // // // using Maskhur.Api.Helpers;
// // // // using Maskhur.Api.Modules.Audit.Services;
// // // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // // using Maskhur.Api.Modules.Integrations.Models;
// // // // using Maskhur.Api.Modules.Loyalty.Models;
// // // // using Maskhur.Api.Modules.Loyalty.Services;
// // // // using Microsoft.EntityFrameworkCore;

// // // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // // /// <summary>Super Admin: connect a business to its Odoo or Shopify, create the API key, test the link and import the product list.</summary>
// // // // public class IntegrationsService
// // // // {
// // // //     private readonly AppDbContext _db;
// // // //     private readonly AuditService _audit;
// // // //     private readonly SecretProtector _secrets;
// // // //     private readonly OdooClient _odoo;
// // // //     private readonly ShopifyClient _shopify;
// // // //     private readonly IHttpContextAccessor _http;
// // // //     private readonly IHostEnvironment _env;

// // // //     public IntegrationsService(AppDbContext db, AuditService audit, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify,
// // // //         IHttpContextAccessor http, IHostEnvironment env)
// // // //     {
// // // //         _db = db; _audit = audit; _secrets = secrets; _odoo = odoo; _shopify = shopify; _http = http; _env = env;
// // // //     }

// // // //     public async Task<List<IntegrationDto>> List(CancellationToken ct) =>
// // // //         (await _db.PosIntegrations.AsNoTracking().OrderBy(i => i.Name).ToListAsync(ct)).Select(i => ToDto(i, null)).ToList();

// // // //     public async Task<IntegrationDto> Create(IntegrationRequestDto r, CancellationToken ct)
// // // //     {
// // // //         var i = new PosIntegration { Provider = r.Provider };
// // // //         await Apply(i, r, true, ct);
// // // //         var key = NewKey();
// // // //         i.ApiKeyHash = TokenHelper.Sha256(key);
// // // //         i.ApiKeyPrefix = key[..8];
// // // //         _db.PosIntegrations.Add(i);
// // // //         await _db.SaveChangesAsync(ct);
// // // //         await _audit.LogAsync("integration.created", nameof(PosIntegration), i.Id, null, new { r.Provider, r.BusinessId, r.Name, r.BaseUrl }, ct);
// // // //         return ToDto(i, key);
// // // //     }

// // // //     public async Task<IntegrationDto> Update(Guid id, IntegrationRequestDto r, CancellationToken ct)
// // // //     {
// // // //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // // //         if (i.Provider != r.Provider) throw new BadRequestException("The system (Odoo / Shopify) cannot be changed. Create a new connection instead.");
// // // //         await Apply(i, r, false, ct);
// // // //         await _db.SaveChangesAsync(ct);
// // // //         await _audit.LogAsync("integration.updated", nameof(PosIntegration), i.Id, null, new { r.Name, r.BaseUrl, r.IsActive }, ct);
// // // //         return ToDto(i, null);
// // // //     }

// // // //     public async Task<IntegrationDto> RotateKey(Guid id, CancellationToken ct)
// // // //     {
// // // //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // // //         var key = NewKey();
// // // //         i.ApiKeyHash = TokenHelper.Sha256(key);
// // // //         i.ApiKeyPrefix = key[..8];
// // // //         await _db.SaveChangesAsync(ct);
// // // //         await _audit.LogAsync("integration.key_rotated", nameof(PosIntegration), i.Id, null, null, ct);
// // // //         return ToDto(i, key);
// // // //     }

// // // //     public async Task<IntegrationTestDto> Test(Guid id, CancellationToken ct)
// // // //     {
// // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");
// // // //         try
// // // //         {
// // // //             if (i.Provider == PosProvider.Odoo)
// // // //             {
// // // //                 var uid = await _odoo.Authenticate(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct);
// // // //                 return new IntegrationTestDto { Ok = true, Message = $"Connected to Odoo as user #{uid}." };
// // // //             }
// // // //             var name = await _shopify.ShopName(i.BaseUrl, credential, ct);
// // // //             return new IntegrationTestDto { Ok = true, Message = $"Connected to Shopify store \"{name}\"." };
// // // //         }
// // // //         catch (BadRequestException e)
// // // //         {
// // // //             return new IntegrationTestDto { Ok = false, Message = e.Message };
// // // //         }
// // // //     }

// // // //     /// <summary>Pulls the product codes from the billing system. A product whose category name matches a loyalty category is mapped automatically.</summary>
// // // //     public async Task<ProductSyncResultDto> SyncProducts(Guid id, CancellationToken ct)
// // // //     {
// // // //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");

// // // //         List<(string Code, string Name, string? Category, decimal? Price)> source;
// // // //         if (i.Provider == PosProvider.Odoo)
// // // //             source = (await _odoo.ListProducts(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct)).Select(p => (p.Code, p.Name, p.Category, (decimal?)null)).ToList();
// // // //         else
// // // //             source = (await _shopify.ListProducts(i.BaseUrl, credential, ct)).Select(p => (p.Code, p.Name, p.Category, p.Price)).ToList();

// // // //         var categories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
// // // //         var existing = await _db.LoyaltyProducts.Where(p => p.BusinessId == i.BusinessId).ToListAsync(ct);
// // // //         var byCode = existing.GroupBy(p => p.ProductCode, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

// // // //         var result = new ProductSyncResultDto();
// // // //         foreach (var (code, name, external, price) in source)
// // // //         {
// // // //             var match = MatchCategory(external, categories) ?? CategoryMatcher.Match(code, name, categories)?.Id;
// // // //             if (byCode.TryGetValue(code, out var p))
// // // //             {
// // // //                 p.Name = name; p.ExternalCategory = external; p.Source = i.Provider;
// // // //                 if (price.HasValue) p.SalePrice = price;
// // // //                 if (p.LoyaltyCategoryId is null && match is not null) p.LoyaltyCategoryId = match;   // never overwrite a choice made in the portal
// // // //                 result.Updated++;
// // // //             }
// // // //             else
// // // //             {
// // // //                 p = new LoyaltyProduct { ProductCode = code, Name = name, BusinessId = i.BusinessId, ExternalCategory = external, Source = i.Provider, LoyaltyCategoryId = match, SalePrice = price, IsActive = true };
// // // //                 _db.LoyaltyProducts.Add(p);
// // // //                 byCode[code] = p;
// // // //                 result.Imported++;
// // // //             }
// // // //         }
// // // //         result.Unmapped = byCode.Values.Count(p => p.LoyaltyCategoryId is null);
// // // //         result.Message = $"{result.Imported} new, {result.Updated} updated, {result.Unmapped} still without a category.";
// // // //         i.LastSyncAt = DateTime.UtcNow;
// // // //         i.LastSyncMessage = result.Message;
// // // //         await _db.SaveChangesAsync(ct);
// // // //         await _audit.LogAsync("integration.products_synced", nameof(PosIntegration), i.Id, null, result, ct);
// // // //         return result;
// // // //     }

// // // //     // ------------------------------------------------------------------ helpers

// // // //     private static Guid? MatchCategory(string? external, List<LoyaltyCategory> categories)
// // // //     {
// // // //         if (string.IsNullOrWhiteSpace(external)) return null;
// // // //         // Odoo category names look like "All / Saleable / Accessories": any part may be the match.
// // // //         foreach (var part in external.Split('/').Select(x => x.Trim()).Where(x => x.Length > 0).Reverse())
// // // //         {
// // // //             var c = categories.FirstOrDefault(c =>
// // // //                 string.Equals(c.Code, part, StringComparison.OrdinalIgnoreCase) || string.Equals(c.NameEn, part, StringComparison.OrdinalIgnoreCase) ||
// // // //                 string.Equals(c.NameAr, part, StringComparison.OrdinalIgnoreCase));
// // // //             if (c is not null) return c.Id;
// // // //         }
// // // //         return null;
// // // //     }

// // // //     private static string NewKey() => "mk_" + TokenHelper.GenerateSecureToken(24);

// // // //     private async Task Apply(PosIntegration i, IntegrationRequestDto r, bool creating, CancellationToken ct)
// // // //     {
// // // //         if (!await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
// // // //         if (r.DefaultBranchId.HasValue && !await _db.Branches.AnyAsync(b => b.Id == r.DefaultBranchId && b.BusinessId == r.BusinessId, ct))
// // // //             throw new BadRequestException("That branch does not belong to this business.");

// // // //         i.BusinessId = r.BusinessId;
// // // //         i.Name = r.Name.Trim();
// // // //         i.DefaultBranchId = r.DefaultBranchId;
// // // //         i.IsActive = r.IsActive;

// // // //         if (r.Provider == PosProvider.Odoo)
// // // //         {
// // // //             i.BaseUrl = NormalizeOdooUrl(r.BaseUrl);
// // // //             if (string.IsNullOrWhiteSpace(r.Database) || string.IsNullOrWhiteSpace(r.Username)) throw new BadRequestException("Odoo needs the database name and the integration user's login.");
// // // //             i.Database = r.Database.Trim();
// // // //             i.Username = r.Username.Trim();
// // // //         }
// // // //         else
// // // //         {
// // // //             i.BaseUrl = NormalizeShopDomain(r.BaseUrl);
// // // //         }

// // // //         if (!string.IsNullOrWhiteSpace(r.Credential)) i.CredentialProtected = _secrets.Protect(r.Credential.Trim());
// // // //         if (!string.IsNullOrWhiteSpace(r.WebhookSecret)) i.WebhookSecretProtected = _secrets.Protect(r.WebhookSecret.Trim());
// // // //         if (creating && string.IsNullOrEmpty(i.CredentialProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Enter the Odoo API key." : "Enter the Shopify Admin API access token.");
// // // //         if (creating && string.IsNullOrEmpty(i.WebhookSecretProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Choose a shared secret for the Odoo webhook." : "Enter the Shopify app's client secret (it signs the webhooks).");
// // // //     }

// // // //     private string NormalizeOdooUrl(string input)
// // // //     {
// // // //         var s = input.Trim().TrimEnd('/');
// // // //         if (!s.Contains("://")) s = "https://" + s;
// // // //         if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || (u.Scheme != "https" && !(_env.IsDevelopment() && u.Scheme == "http")))
// // // //             throw new BadRequestException("The Odoo address must start with https://.");
// // // //         GuardHost(u.Host);
// // // //         return $"{u.Scheme}://{u.Authority}";
// // // //     }

// // // //     private static string NormalizeShopDomain(string input)
// // // //     {
// // // //         var s = input.Trim().ToLowerInvariant().Replace("https://", "").Replace("http://", "").TrimEnd('/');
// // // //         if (s.Contains('/') || !s.EndsWith(".myshopify.com")) throw new BadRequestException("Enter the shop address as your-shop.myshopify.com.");
// // // //         return s;
// // // //     }

// // // //     /// <summary>The server will call this address, so refuse local and private ones outside development.</summary>
// // // //     private void GuardHost(string host)
// // // //     {
// // // //         if (_env.IsDevelopment()) return;
// // // //         if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
// // // //             throw new BadRequestException("That address is not reachable from the internet.");
// // // //         if (IPAddress.TryParse(host, out var ip))
// // // //         {
// // // //             var b = ip.GetAddressBytes();
// // // //             var isPrivate = IPAddress.IsLoopback(ip) || (b.Length == 4 && (b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254) || b[0] == 0));
// // // //             if (isPrivate || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal) throw new BadRequestException("That address is not reachable from the internet.");
// // // //         }
// // // //     }

// // // //     private IntegrationDto ToDto(PosIntegration i, string? apiKey)
// // // //     {
// // // //         var req = _http.HttpContext?.Request;
// // // //         var root = req is null ? "" : $"{req.Scheme}://{req.Host}/api/v1";
// // // //         return new IntegrationDto
// // // //         {
// // // //             Id = i.Id, Provider = i.Provider.ToString(), BusinessId = i.BusinessId, Name = i.Name, BaseUrl = i.BaseUrl, Database = i.Database, Username = i.Username,
// // // //             HasCredential = !string.IsNullOrEmpty(i.CredentialProtected), HasWebhookSecret = !string.IsNullOrEmpty(i.WebhookSecretProtected),
// // // //             ApiKeyPrefix = i.ApiKeyPrefix, DefaultBranchId = i.DefaultBranchId, IsActive = i.IsActive, LastSyncAt = i.LastSyncAt, LastSyncMessage = i.LastSyncMessage,
// // // //             WebhookUrl = i.Provider == PosProvider.Shopify ? $"{root}/integrations/shopify/webhooks/orders-paid" : $"{root}/integrations/odoo/{i.Id}/webhook",
// // // //             CreatedAt = i.CreatedAt, ApiKey = apiKey
// // // //         };
// // // //     }
// // // // }

// // // using System.Net;
// // // using Maskhur.Api.Common;
// // // using Maskhur.Api.Data;
// // // using Maskhur.Api.Helpers;
// // // using Maskhur.Api.Modules.Audit.Services;
// // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // using Maskhur.Api.Modules.Integrations.Models;
// // // using Maskhur.Api.Modules.Loyalty.Models;
// // // using Maskhur.Api.Modules.Loyalty.Services;
// // // using Microsoft.EntityFrameworkCore;

// // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // /// <summary>Super Admin: connect a business to its Odoo or Shopify, create the API key, test the link and import the product list.</summary>
// // // public class IntegrationsService
// // // {
// // //     private readonly AppDbContext _db;
// // //     private readonly AuditService _audit;
// // //     private readonly SecretProtector _secrets;
// // //     private readonly OdooClient _odoo;
// // //     private readonly ShopifyClient _shopify;
// // //     private readonly IHttpContextAccessor _http;
// // //     private readonly IHostEnvironment _env;

// // //     public IntegrationsService(AppDbContext db, AuditService audit, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify,
// // //         IHttpContextAccessor http, IHostEnvironment env)
// // //     {
// // //         _db = db; _audit = audit; _secrets = secrets; _odoo = odoo; _shopify = shopify; _http = http; _env = env;
// // //     }

// // //     public async Task<List<IntegrationDto>> List(CancellationToken ct) =>
// // //         (await _db.PosIntegrations.AsNoTracking().OrderBy(i => i.Name).ToListAsync(ct)).Select(i => ToDto(i, null)).ToList();

// // //     public async Task<IntegrationDto> Create(IntegrationRequestDto r, CancellationToken ct)
// // //     {
// // //         var i = new PosIntegration { Provider = r.Provider };
// // //         await Apply(i, r, true, ct);
// // //         var key = NewKey();
// // //         i.ApiKeyHash = TokenHelper.Sha256(key);
// // //         i.ApiKeyPrefix = key[..8];
// // //         _db.PosIntegrations.Add(i);
// // //         await _db.SaveChangesAsync(ct);
// // //         await _audit.LogAsync("integration.created", nameof(PosIntegration), i.Id, null, new { r.Provider, r.BusinessId, r.Name, r.BaseUrl }, ct);
// // //         return ToDto(i, key);
// // //     }

// // //     public async Task<IntegrationDto> Update(Guid id, IntegrationRequestDto r, CancellationToken ct)
// // //     {
// // //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // //         if (i.Provider != r.Provider) throw new BadRequestException("The system (Odoo / Shopify) cannot be changed. Create a new connection instead.");
// // //         await Apply(i, r, false, ct);
// // //         await _db.SaveChangesAsync(ct);
// // //         await _audit.LogAsync("integration.updated", nameof(PosIntegration), i.Id, null, new { r.Name, r.BaseUrl, r.IsActive }, ct);
// // //         return ToDto(i, null);
// // //     }

// // //     public async Task<IntegrationDto> RotateKey(Guid id, CancellationToken ct)
// // //     {
// // //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // //         var key = NewKey();
// // //         i.ApiKeyHash = TokenHelper.Sha256(key);
// // //         i.ApiKeyPrefix = key[..8];
// // //         await _db.SaveChangesAsync(ct);
// // //         await _audit.LogAsync("integration.key_rotated", nameof(PosIntegration), i.Id, null, null, ct);
// // //         return ToDto(i, key);
// // //     }

// // //     public async Task<IntegrationTestDto> Test(Guid id, CancellationToken ct)
// // //     {
// // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");
// // //         try
// // //         {
// // //             if (i.Provider == PosProvider.Odoo)
// // //             {
// // //                 var uid = await _odoo.Authenticate(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct);
// // //                 return new IntegrationTestDto { Ok = true, Message = $"Connected to Odoo as user #{uid}." };
// // //             }
// // //             var name = await _shopify.ShopName(i.BaseUrl, credential, ct);
// // //             return new IntegrationTestDto { Ok = true, Message = $"Connected to Shopify store \"{name}\"." };
// // //         }
// // //         catch (BadRequestException e)
// // //         {
// // //             return new IntegrationTestDto { Ok = false, Message = e.Message };
// // //         }
// // //     }

// // //     /// <summary>Pulls the product codes from the billing system. A product whose category name matches a loyalty category is mapped automatically.</summary>
// // //     public async Task<ProductSyncResultDto> SyncProducts(Guid id, CancellationToken ct)
// // //     {
// // //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");

// // //         List<(string Code, string Name, string? Category, decimal? Price)> source;
// // //         if (i.Provider == PosProvider.Odoo)
// // //             source = (await _odoo.ListProducts(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct)).Select(p => (p.Code, p.Name, p.Category, p.Price)).ToList();
// // //         else
// // //             source = (await _shopify.ListProducts(i.BaseUrl, credential, ct)).Select(p => (p.Code, p.Name, p.Category, p.Price)).ToList();

// // //         var categories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
// // //         var existing = await _db.LoyaltyProducts.Where(p => p.BusinessId == i.BusinessId).ToListAsync(ct);
// // //         var byCode = existing.GroupBy(p => p.ProductCode, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

// // //         var result = new ProductSyncResultDto();
// // //         foreach (var (code, name, external, price) in source)
// // //         {
// // //             var match = MatchCategory(external, categories) ?? CategoryMatcher.Match(code, name, categories)?.Id;
// // //             if (byCode.TryGetValue(code, out var p))
// // //             {
// // //                 p.Name = name; p.ExternalCategory = external; p.Source = i.Provider;
// // //                 if (price.HasValue) p.SalePrice = price;
// // //                 if (p.LoyaltyCategoryId is null && match is not null) p.LoyaltyCategoryId = match;   // never overwrite a choice made in the portal
// // //                 result.Updated++;
// // //             }
// // //             else
// // //             {
// // //                 p = new LoyaltyProduct { ProductCode = code, Name = name, BusinessId = i.BusinessId, ExternalCategory = external, Source = i.Provider, LoyaltyCategoryId = match, SalePrice = price, IsActive = true };
// // //                 _db.LoyaltyProducts.Add(p);
// // //                 byCode[code] = p;
// // //                 result.Imported++;
// // //             }
// // //         }
// // //         result.Unmapped = byCode.Values.Count(p => p.LoyaltyCategoryId is null);
// // //         result.Message = $"{result.Imported} new, {result.Updated} updated, {result.Unmapped} still without a category.";
// // //         i.LastSyncAt = DateTime.UtcNow;
// // //         i.LastSyncMessage = result.Message;
// // //         await _db.SaveChangesAsync(ct);
// // //         await _audit.LogAsync("integration.products_synced", nameof(PosIntegration), i.Id, null, result, ct);
// // //         return result;
// // //     }

// // //     // ------------------------------------------------------------------ helpers

// // //     private static Guid? MatchCategory(string? external, List<LoyaltyCategory> categories)
// // //     {
// // //         if (string.IsNullOrWhiteSpace(external)) return null;
// // //         // Odoo category names look like "All / Saleable / Accessories": any part may be the match.
// // //         foreach (var part in external.Split('/').Select(x => x.Trim()).Where(x => x.Length > 0).Reverse())
// // //         {
// // //             var c = categories.FirstOrDefault(c =>
// // //                 string.Equals(c.Code, part, StringComparison.OrdinalIgnoreCase) || string.Equals(c.NameEn, part, StringComparison.OrdinalIgnoreCase) ||
// // //                 string.Equals(c.NameAr, part, StringComparison.OrdinalIgnoreCase));
// // //             if (c is not null) return c.Id;
// // //         }
// // //         return null;
// // //     }

// // //     private static string NewKey() => "mk_" + TokenHelper.GenerateSecureToken(24);

// // //     private async Task Apply(PosIntegration i, IntegrationRequestDto r, bool creating, CancellationToken ct)
// // //     {
// // //         if (!await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
// // //         if (r.DefaultBranchId.HasValue && !await _db.Branches.AnyAsync(b => b.Id == r.DefaultBranchId && b.BusinessId == r.BusinessId, ct))
// // //             throw new BadRequestException("That branch does not belong to this business.");

// // //         i.BusinessId = r.BusinessId;
// // //         i.Name = r.Name.Trim();
// // //         i.DefaultBranchId = r.DefaultBranchId;
// // //         i.IsActive = r.IsActive;

// // //         if (r.Provider == PosProvider.Odoo)
// // //         {
// // //             i.BaseUrl = NormalizeOdooUrl(r.BaseUrl);
// // //             if (string.IsNullOrWhiteSpace(r.Database) || string.IsNullOrWhiteSpace(r.Username)) throw new BadRequestException("Odoo needs the database name and the integration user's login.");
// // //             i.Database = r.Database.Trim();
// // //             i.Username = r.Username.Trim();
// // //         }
// // //         else
// // //         {
// // //             i.BaseUrl = NormalizeShopDomain(r.BaseUrl);
// // //         }

// // //         if (!string.IsNullOrWhiteSpace(r.Credential)) i.CredentialProtected = _secrets.Protect(r.Credential.Trim());
// // //         if (!string.IsNullOrWhiteSpace(r.WebhookSecret)) i.WebhookSecretProtected = _secrets.Protect(r.WebhookSecret.Trim());
// // //         if (creating && string.IsNullOrEmpty(i.CredentialProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Enter the Odoo API key." : "Enter the Shopify Admin API access token.");
// // //         if (creating && string.IsNullOrEmpty(i.WebhookSecretProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Choose a shared secret for the Odoo webhook." : "Enter the Shopify app's client secret (it signs the webhooks).");
// // //     }

// // //     private string NormalizeOdooUrl(string input)
// // //     {
// // //         var s = input.Trim().TrimEnd('/');
// // //         if (!s.Contains("://")) s = "https://" + s;
// // //         if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || (u.Scheme != "https" && !(_env.IsDevelopment() && u.Scheme == "http")))
// // //             throw new BadRequestException("The Odoo address must start with https://.");
// // //         GuardHost(u.Host);
// // //         return $"{u.Scheme}://{u.Authority}";
// // //     }

// // //     private static string NormalizeShopDomain(string input)
// // //     {
// // //         var s = input.Trim().ToLowerInvariant().Replace("https://", "").Replace("http://", "").TrimEnd('/');
// // //         if (s.Contains('/') || !s.EndsWith(".myshopify.com")) throw new BadRequestException("Enter the shop address as your-shop.myshopify.com.");
// // //         return s;
// // //     }

// // //     /// <summary>The server will call this address, so refuse local and private ones outside development.</summary>
// // //     private void GuardHost(string host)
// // //     {
// // //         if (_env.IsDevelopment()) return;
// // //         if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
// // //             throw new BadRequestException("That address is not reachable from the internet.");
// // //         if (IPAddress.TryParse(host, out var ip))
// // //         {
// // //             var b = ip.GetAddressBytes();
// // //             var isPrivate = IPAddress.IsLoopback(ip) || (b.Length == 4 && (b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254) || b[0] == 0));
// // //             if (isPrivate || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal) throw new BadRequestException("That address is not reachable from the internet.");
// // //         }
// // //     }

// // //     private IntegrationDto ToDto(PosIntegration i, string? apiKey)
// // //     {
// // //         var req = _http.HttpContext?.Request;
// // //         var root = req is null ? "" : $"{req.Scheme}://{req.Host}/api/v1";
// // //         return new IntegrationDto
// // //         {
// // //             Id = i.Id, Provider = i.Provider.ToString(), BusinessId = i.BusinessId, Name = i.Name, BaseUrl = i.BaseUrl, Database = i.Database, Username = i.Username,
// // //             HasCredential = !string.IsNullOrEmpty(i.CredentialProtected), HasWebhookSecret = !string.IsNullOrEmpty(i.WebhookSecretProtected),
// // //             ApiKeyPrefix = i.ApiKeyPrefix, DefaultBranchId = i.DefaultBranchId, IsActive = i.IsActive, LastSyncAt = i.LastSyncAt, LastSyncMessage = i.LastSyncMessage,
// // //             WebhookUrl = i.Provider == PosProvider.Shopify ? $"{root}/integrations/shopify/webhooks/orders-paid" : $"{root}/integrations/odoo/{i.Id}/webhook",
// // //             CreatedAt = i.CreatedAt, ApiKey = apiKey
// // //         };
// // //     }
// // // }

// // using System.Net;
// // using Maskhur.Api.Common;
// // using Maskhur.Api.Data;
// // using Maskhur.Api.Helpers;
// // using Maskhur.Api.Modules.Audit.Services;
// // using Maskhur.Api.Modules.Integrations.Dtos;
// // using Maskhur.Api.Modules.Integrations.Models;
// // using Maskhur.Api.Modules.Loyalty.Models;
// // using Maskhur.Api.Modules.Loyalty.Services;
// // using Microsoft.EntityFrameworkCore;

// // namespace Maskhur.Api.Modules.Integrations.Services;

// // /// <summary>Super Admin: connect a business to its Odoo or Shopify, create the API key, test the link and import the product list.</summary>
// // public class IntegrationsService
// // {
// //     private readonly AppDbContext _db;
// //     private readonly AuditService _audit;
// //     private readonly SecretProtector _secrets;
// //     private readonly OdooClient _odoo;
// //     private readonly ShopifyClient _shopify;
// //     private readonly IHttpContextAccessor _http;
// //     private readonly IHostEnvironment _env;

// //     public IntegrationsService(AppDbContext db, AuditService audit, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify,
// //         IHttpContextAccessor http, IHostEnvironment env)
// //     {
// //         _db = db; _audit = audit; _secrets = secrets; _odoo = odoo; _shopify = shopify; _http = http; _env = env;
// //     }

// //     public async Task<List<IntegrationDto>> List(CancellationToken ct) =>
// //         (await _db.PosIntegrations.AsNoTracking().OrderBy(i => i.Name).ToListAsync(ct)).Select(i => ToDto(i, null)).ToList();

// //     public async Task<IntegrationDto> Create(IntegrationRequestDto r, CancellationToken ct)
// //     {
// //         var i = new PosIntegration { Provider = r.Provider };
// //         await Apply(i, r, true, ct);
// //         var key = NewKey();
// //         i.ApiKeyHash = TokenHelper.Sha256(key);
// //         i.ApiKeyPrefix = key[..8];
// //         _db.PosIntegrations.Add(i);
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("integration.created", nameof(PosIntegration), i.Id, null, new { r.Provider, r.BusinessId, r.Name, r.BaseUrl }, ct);
// //         return ToDto(i, key);
// //     }

// //     public async Task<IntegrationDto> Update(Guid id, IntegrationRequestDto r, CancellationToken ct)
// //     {
// //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// //         if (i.Provider != r.Provider) throw new BadRequestException("The system (Odoo / Shopify) cannot be changed. Create a new connection instead.");
// //         await Apply(i, r, false, ct);
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("integration.updated", nameof(PosIntegration), i.Id, null, new { r.Name, r.BaseUrl, r.IsActive }, ct);
// //         return ToDto(i, null);
// //     }

// //     public async Task<IntegrationDto> RotateKey(Guid id, CancellationToken ct)
// //     {
// //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// //         var key = NewKey();
// //         i.ApiKeyHash = TokenHelper.Sha256(key);
// //         i.ApiKeyPrefix = key[..8];
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("integration.key_rotated", nameof(PosIntegration), i.Id, null, null, ct);
// //         return ToDto(i, key);
// //     }

// //     public async Task<IntegrationTestDto> Test(Guid id, CancellationToken ct)
// //     {
// //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");
// //         try
// //         {
// //             if (i.Provider == PosProvider.Odoo)
// //             {
// //                 var uid = await _odoo.Authenticate(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct);
// //                 return new IntegrationTestDto { Ok = true, Message = $"Connected to Odoo as user #{uid}." };
// //             }
// //             var name = await _shopify.ShopName(i.BaseUrl, credential, ct);
// //             return new IntegrationTestDto { Ok = true, Message = $"Connected to Shopify store \"{name}\"." };
// //         }
// //         catch (BadRequestException e)
// //         {
// //             return new IntegrationTestDto { Ok = false, Message = e.Message };
// //         }
// //     }

// //     /// <summary>Pulls the product codes from the billing system. A product whose category name matches a loyalty category is mapped automatically.</summary>
// //     public async Task<ProductSyncResultDto> SyncProducts(Guid id, CancellationToken ct)
// //     {
// //         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
// //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");

// //         List<(string Code, string Name, string? Category, decimal? Price, int? Stock)> source;
// //         if (i.Provider == PosProvider.Odoo)
// //             source = (await _odoo.ListProducts(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct)).Select(p => (p.Code, p.Name, p.Category, p.Price, p.Stock)).ToList();
// //         else
// //             source = (await _shopify.ListProducts(i.BaseUrl, credential, ct)).Select(p => (p.Code, p.Name, p.Category, p.Price, p.Stock)).ToList();

// //         var categories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
// //         var existing = await _db.LoyaltyProducts.Where(p => p.BusinessId == i.BusinessId).ToListAsync(ct);
// //         var byCode = existing.GroupBy(p => p.ProductCode, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

// //         // Stock: when several variants carry the same code, their pieces are added together. Every import REPLACES the saved count with the one in the shop,
// //         // so importing again after you add stock in Shopify updates the number (it never adds the same pieces twice).
// //         var stockByCode = source.Where(s => s.Stock.HasValue).GroupBy(s => s.Code, StringComparer.OrdinalIgnoreCase)
// //             .ToDictionary(g => g.Key, g => Math.Max(0, g.Sum(x => x.Stock!.Value)), StringComparer.OrdinalIgnoreCase);

// //         var result = new ProductSyncResultDto();
// //         foreach (var (code, name, external, price, _) in source)
// //         {
// //             var match = MatchCategory(external, categories) ?? CategoryMatcher.Match(code, name, categories)?.Id;
// //             if (byCode.TryGetValue(code, out var p))
// //             {
// //                 p.Name = name; p.ExternalCategory = external; p.Source = i.Provider;
// //                 if (price.HasValue) p.SalePrice = price;
// //                 if (stockByCode.TryGetValue(code, out var st)) p.StockQuantity = st;
// //                 if (p.LoyaltyCategoryId is null && match is not null) p.LoyaltyCategoryId = match;   // never overwrite a choice made in the portal
// //                 result.Updated++;
// //             }
// //             else
// //             {
// //                 p = new LoyaltyProduct { ProductCode = code, Name = name, BusinessId = i.BusinessId, ExternalCategory = external, Source = i.Provider, LoyaltyCategoryId = match, SalePrice = price, StockQuantity = stockByCode.TryGetValue(code, out var st0) ? st0 : null, IsActive = true };
// //                 _db.LoyaltyProducts.Add(p);
// //                 byCode[code] = p;
// //                 result.Imported++;
// //             }
// //         }
// //         result.Unmapped = byCode.Values.Count(p => p.LoyaltyCategoryId is null);
// //         result.Message = $"{result.Imported} new, {result.Updated} updated, {result.Unmapped} still without a category.";
// //         i.LastSyncAt = DateTime.UtcNow;
// //         i.LastSyncMessage = result.Message;
// //         await _db.SaveChangesAsync(ct);
// //         await _audit.LogAsync("integration.products_synced", nameof(PosIntegration), i.Id, null, result, ct);
// //         return result;
// //     }

// //     // ------------------------------------------------------------------ helpers

// //     private static Guid? MatchCategory(string? external, List<LoyaltyCategory> categories)
// //     {
// //         if (string.IsNullOrWhiteSpace(external)) return null;
// //         // Odoo category names look like "All / Saleable / Accessories": any part may be the match.
// //         foreach (var part in external.Split('/').Select(x => x.Trim()).Where(x => x.Length > 0).Reverse())
// //         {
// //             var c = categories.FirstOrDefault(c =>
// //                 string.Equals(c.Code, part, StringComparison.OrdinalIgnoreCase) || string.Equals(c.NameEn, part, StringComparison.OrdinalIgnoreCase) ||
// //                 string.Equals(c.NameAr, part, StringComparison.OrdinalIgnoreCase));
// //             if (c is not null) return c.Id;
// //         }
// //         return null;
// //     }

// //     private static string NewKey() => "mk_" + TokenHelper.GenerateSecureToken(24);

// //     private async Task Apply(PosIntegration i, IntegrationRequestDto r, bool creating, CancellationToken ct)
// //     {
// //         if (!await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
// //         if (r.DefaultBranchId.HasValue && !await _db.Branches.AnyAsync(b => b.Id == r.DefaultBranchId && b.BusinessId == r.BusinessId, ct))
// //             throw new BadRequestException("That branch does not belong to this business.");

// //         i.BusinessId = r.BusinessId;
// //         i.Name = r.Name.Trim();
// //         i.DefaultBranchId = r.DefaultBranchId;
// //         i.IsActive = r.IsActive;

// //         if (r.Provider == PosProvider.Odoo)
// //         {
// //             i.BaseUrl = NormalizeOdooUrl(r.BaseUrl);
// //             if (string.IsNullOrWhiteSpace(r.Database) || string.IsNullOrWhiteSpace(r.Username)) throw new BadRequestException("Odoo needs the database name and the integration user's login.");
// //             i.Database = r.Database.Trim();
// //             i.Username = r.Username.Trim();
// //         }
// //         else
// //         {
// //             i.BaseUrl = NormalizeShopDomain(r.BaseUrl);
// //         }

// //         if (!string.IsNullOrWhiteSpace(r.Credential)) i.CredentialProtected = _secrets.Protect(r.Credential.Trim());
// //         if (!string.IsNullOrWhiteSpace(r.WebhookSecret)) i.WebhookSecretProtected = _secrets.Protect(r.WebhookSecret.Trim());
// //         if (creating && string.IsNullOrEmpty(i.CredentialProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Enter the Odoo API key." : "Enter the Shopify Admin API access token.");
// //         if (creating && string.IsNullOrEmpty(i.WebhookSecretProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Choose a shared secret for the Odoo webhook." : "Enter the Shopify app's client secret (it signs the webhooks).");
// //     }

// //     private string NormalizeOdooUrl(string input)
// //     {
// //         var s = input.Trim().TrimEnd('/');
// //         if (!s.Contains("://")) s = "https://" + s;
// //         if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || (u.Scheme != "https" && !(_env.IsDevelopment() && u.Scheme == "http")))
// //             throw new BadRequestException("The Odoo address must start with https://.");
// //         GuardHost(u.Host);
// //         return $"{u.Scheme}://{u.Authority}";
// //     }

// //     private static string NormalizeShopDomain(string input)
// //     {
// //         var s = input.Trim().ToLowerInvariant().Replace("https://", "").Replace("http://", "").TrimEnd('/');
// //         if (s.Contains('/') || !s.EndsWith(".myshopify.com")) throw new BadRequestException("Enter the shop address as your-shop.myshopify.com.");
// //         return s;
// //     }

// //     /// <summary>The server will call this address, so refuse local and private ones outside development.</summary>
// //     private void GuardHost(string host)
// //     {
// //         if (_env.IsDevelopment()) return;
// //         if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
// //             throw new BadRequestException("That address is not reachable from the internet.");
// //         if (IPAddress.TryParse(host, out var ip))
// //         {
// //             var b = ip.GetAddressBytes();
// //             var isPrivate = IPAddress.IsLoopback(ip) || (b.Length == 4 && (b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254) || b[0] == 0));
// //             if (isPrivate || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal) throw new BadRequestException("That address is not reachable from the internet.");
// //         }
// //     }

// //     private IntegrationDto ToDto(PosIntegration i, string? apiKey)
// //     {
// //         var req = _http.HttpContext?.Request;
// //         var root = req is null ? "" : $"{req.Scheme}://{req.Host}/api/v1";
// //         return new IntegrationDto
// //         {
// //             Id = i.Id, Provider = i.Provider.ToString(), BusinessId = i.BusinessId, Name = i.Name, BaseUrl = i.BaseUrl, Database = i.Database, Username = i.Username,
// //             HasCredential = !string.IsNullOrEmpty(i.CredentialProtected), HasWebhookSecret = !string.IsNullOrEmpty(i.WebhookSecretProtected),
// //             ApiKeyPrefix = i.ApiKeyPrefix, DefaultBranchId = i.DefaultBranchId, IsActive = i.IsActive, LastSyncAt = i.LastSyncAt, LastSyncMessage = i.LastSyncMessage,
// //             WebhookUrl = i.Provider == PosProvider.Shopify ? $"{root}/integrations/shopify/webhooks/orders-paid" : $"{root}/integrations/odoo/{i.Id}/webhook",
// //             CreatedAt = i.CreatedAt, ApiKey = apiKey
// //         };
// //     }
// // }
// using System.Net;
// using Maskhur.Api.Common;
// using Maskhur.Api.Data;
// using Maskhur.Api.Helpers;
// using Maskhur.Api.Modules.Audit.Services;
// using Maskhur.Api.Modules.Integrations.Dtos;
// using Maskhur.Api.Modules.Integrations.Models;
// using Maskhur.Api.Modules.Loyalty.Models;
// using Maskhur.Api.Modules.Loyalty.Services;
// using Microsoft.EntityFrameworkCore;

// namespace Maskhur.Api.Modules.Integrations.Services;

// /// <summary>Super Admin: connect a business to its Odoo or Shopify, create the API key, test the link and import the product list.</summary>
// public class IntegrationsService
// {
//     private readonly AppDbContext _db;
//     private readonly AuditService _audit;
//     private readonly SecretProtector _secrets;
//     private readonly OdooClient _odoo;
//     private readonly ShopifyClient _shopify;
//     private readonly IHttpContextAccessor _http;
//     private readonly IHostEnvironment _env;

//     public IntegrationsService(AppDbContext db, AuditService audit, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify,
//         IHttpContextAccessor http, IHostEnvironment env)
//     {
//         _db = db; _audit = audit; _secrets = secrets; _odoo = odoo; _shopify = shopify; _http = http; _env = env;
//     }

//     public async Task<List<IntegrationDto>> List(CancellationToken ct) =>
//         (await _db.PosIntegrations.AsNoTracking().OrderBy(i => i.Name).ToListAsync(ct)).Select(i => ToDto(i, null)).ToList();

//     public async Task<IntegrationDto> Create(IntegrationRequestDto r, CancellationToken ct)
//     {
//         var i = new PosIntegration { Provider = r.Provider };
//         await Apply(i, r, true, ct);
//         var key = NewKey();
//         i.ApiKeyHash = TokenHelper.Sha256(key);
//         i.ApiKeyPrefix = key[..8];
//         _db.PosIntegrations.Add(i);
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("integration.created", nameof(PosIntegration), i.Id, null, new { r.Provider, r.BusinessId, r.Name, r.BaseUrl }, ct);
//         return ToDto(i, key);
//     }

//     public async Task<IntegrationDto> Update(Guid id, IntegrationRequestDto r, CancellationToken ct)
//     {
//         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
//         if (i.Provider != r.Provider) throw new BadRequestException("The system (Odoo / Shopify) cannot be changed. Create a new connection instead.");
//         await Apply(i, r, false, ct);
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("integration.updated", nameof(PosIntegration), i.Id, null, new { r.Name, r.BaseUrl, r.IsActive }, ct);
//         return ToDto(i, null);
//     }

//     public async Task<IntegrationDto> RotateKey(Guid id, CancellationToken ct)
//     {
//         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
//         var key = NewKey();
//         i.ApiKeyHash = TokenHelper.Sha256(key);
//         i.ApiKeyPrefix = key[..8];
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("integration.key_rotated", nameof(PosIntegration), i.Id, null, null, ct);
//         return ToDto(i, key);
//     }

//     public async Task<IntegrationTestDto> Test(Guid id, CancellationToken ct)
//     {
//         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
//         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");
//         try
//         {
//             if (i.Provider == PosProvider.Odoo)
//             {
//                 var uid = await _odoo.Authenticate(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct);
//                 return new IntegrationTestDto { Ok = true, Message = $"Connected to Odoo as user #{uid}." };
//             }
//             var name = await _shopify.ShopName(i.BaseUrl, credential, ct);
//             return new IntegrationTestDto { Ok = true, Message = $"Connected to Shopify store \"{name}\"." };
//         }
//         catch (BadRequestException e)
//         {
//             return new IntegrationTestDto { Ok = false, Message = e.Message };
//         }
//     }

//     /// <summary>
//     /// Pulls the product codes from the billing system. A product whose category name matches a loyalty category is mapped automatically.
//     /// A connection with a Shops table (one Odoo for several businesses) fills each business with the products of its own Odoo company,
//     /// and products that belong to no company are added to every mapped business.
//     /// </summary>
//     public async Task<ProductSyncResultDto> SyncProducts(Guid id, CancellationToken ct)
//     {
//         var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
//         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");

//         List<(string Code, string Name, string? Category, decimal? Price, int? Stock, int? Company)> source;
//         if (i.Provider == PosProvider.Odoo)
//             source = (await _odoo.ListProducts(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct)).Select(p => (p.Code, p.Name, p.Category, p.Price, p.Stock, p.CompanyId)).ToList();
//         else
//             source = (await _shopify.ListProducts(i.BaseUrl, credential, ct)).Select(p => (p.Code, p.Name, p.Category, p.Price, p.Stock, (int?)null)).ToList();

//         var categories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
//         var shops = await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == i.Id).ToListAsync(ct);

//         // Which products go into which business.
//         var targets = new List<(Guid BusinessId, List<(string Code, string Name, string? Category, decimal? Price, int? Stock, int? Company)> Items)>();
//         if (shops.Count == 0)
//             targets.Add((i.BusinessId, source));
//         else
//             foreach (var g in shops.GroupBy(s => s.BusinessId))
//             {
//                 var companies = g.Where(s => s.ExternalCompanyId.HasValue).Select(s => s.ExternalCompanyId!.Value).ToHashSet();
//                 targets.Add((g.Key, source.Where(p => p.Company is null || companies.Contains(p.Company.Value)).ToList()));
//             }

//         var result = new ProductSyncResultDto();
//         foreach (var (businessId, items) in targets)
//             await ImportInto(i, businessId, items, categories, result, ct);

//         result.Message = $"{result.Imported} new, {result.Updated} updated, {result.Unmapped} still without a category." + (shops.Count > 0 ? $" ({targets.Count} business(es))" : "");
//         i.LastSyncAt = DateTime.UtcNow;
//         i.LastSyncMessage = result.Message;
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("integration.products_synced", nameof(PosIntegration), i.Id, null, result, ct);
//         return result;
//     }

//     private async Task ImportInto(PosIntegration i, Guid businessId, List<(string Code, string Name, string? Category, decimal? Price, int? Stock, int? Company)> source,
//         List<LoyaltyCategory> categories, ProductSyncResultDto result, CancellationToken ct)
//     {
//         var existing = await _db.LoyaltyProducts.Where(p => p.BusinessId == businessId).ToListAsync(ct);
//         var byCode = existing.GroupBy(p => p.ProductCode, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

//         // Stock: when several variants carry the same code, their pieces are added together. Every import REPLACES the saved count with the one in the shop,
//         // so importing again after you add stock updates the number (it never adds the same pieces twice).
//         var stockByCode = source.Where(s => s.Stock.HasValue).GroupBy(s => s.Code, StringComparer.OrdinalIgnoreCase)
//             .ToDictionary(g => g.Key, g => Math.Max(0, g.Sum(x => x.Stock!.Value)), StringComparer.OrdinalIgnoreCase);

//         foreach (var (code, name, external, price, _, _) in source)
//         {
//             var match = MatchCategory(external, categories) ?? CategoryMatcher.Match(code, name, categories)?.Id;
//             if (byCode.TryGetValue(code, out var p))
//             {
//                 p.Name = name; p.ExternalCategory = external; p.Source = i.Provider;
//                 if (price.HasValue) p.SalePrice = price;
//                 if (stockByCode.TryGetValue(code, out var st)) p.StockQuantity = st;
//                 if (p.LoyaltyCategoryId is null && match is not null) p.LoyaltyCategoryId = match;   // never overwrite a choice made in the portal
//                 result.Updated++;
//             }
//             else
//             {
//                 p = new LoyaltyProduct { ProductCode = code, Name = name, BusinessId = businessId, ExternalCategory = external, Source = i.Provider, LoyaltyCategoryId = match, SalePrice = price,
//                     StockQuantity = stockByCode.TryGetValue(code, out var st2) ? st2 : null };
//                 _db.LoyaltyProducts.Add(p);
//                 byCode[code] = p;
//                 result.Imported++;
//             }
//         }
//         result.Unmapped += byCode.Values.Count(p => p.LoyaltyCategoryId is null);
//     }

//     // ------------------------------------------------------------------ Shops (one Odoo for several businesses and branches)

//     /// <summary>The shops saved on this connection.</summary>
//     public async Task<List<ShopMapDto>> ListShops(Guid id, CancellationToken ct)
//     {
//         if (!await _db.PosIntegrations.AnyAsync(x => x.Id == id, ct)) throw new NotFoundException("Integration not found.");
//         return (await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == id).OrderBy(s => s.ExternalName).ToListAsync(ct)).Select(ToShopDto).ToList();
//     }

//     /// <summary>Reads the POS shops from Odoo and joins them with what is already mapped, so the screen can show every shop once.</summary>
//     public async Task<List<ShopMapDto>> FetchShops(Guid id, CancellationToken ct)
//     {
//         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
//         if (i.Provider != PosProvider.Odoo) throw new BadRequestException("Shops are only for Odoo connections.");
//         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");
//         var live = await _odoo.ListShops(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct);
//         var saved = await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == id).ToListAsync(ct);

//         var list = new List<ShopMapDto>();
//         foreach (var o in live)
//         {
//             var key = o.Id.ToString();
//             var m = saved.FirstOrDefault(s => s.ExternalId == key);
//             list.Add(new ShopMapDto
//             {
//                 ExternalId = key, ExternalName = o.Name, ExternalCompanyId = o.CompanyId, ExternalCompanyName = o.CompanyName,
//                 BusinessId = m?.BusinessId, BranchId = m?.BranchId
//             });
//         }
//         return list.OrderBy(x => x.ExternalName).ToList();
//     }

//     /// <summary>Replaces the shop list. A shop without a business and branch is simply not saved (its sales are then skipped with a clear message).</summary>
//     public async Task<List<ShopMapDto>> SaveShops(Guid id, ShopMapSaveDto request, CancellationToken ct)
//     {
//         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
//         if (i.Provider != PosProvider.Odoo) throw new BadRequestException("Shops are only for Odoo connections.");

//         var rows = request.Shops.Where(s => s.BusinessId.HasValue && s.BranchId.HasValue && !string.IsNullOrWhiteSpace(s.ExternalId)).ToList();
//         if (rows.Select(r => r.ExternalId.Trim()).Distinct().Count() != rows.Count) throw new BadRequestException("A shop is listed twice.");
//         foreach (var r in rows)
//         {
//             if (!await _db.Branches.AnyAsync(b => b.Id == r.BranchId && b.BusinessId == r.BusinessId, ct))
//                 throw new BadRequestException($"The branch chosen for '{r.ExternalName}' does not belong to the chosen business.");
//         }

//         var old = await _db.PosShops.Where(s => s.PosIntegrationId == id).ToListAsync(ct);
//         _db.PosShops.RemoveRange(old);
//         foreach (var r in rows)
//             _db.PosShops.Add(new PosShop
//             {
//                 PosIntegrationId = id, ExternalId = r.ExternalId.Trim(), ExternalName = (r.ExternalName ?? "").Trim(),
//                 ExternalCompanyId = r.ExternalCompanyId, ExternalCompanyName = r.ExternalCompanyName,
//                 BusinessId = r.BusinessId!.Value, BranchId = r.BranchId!.Value
//             });
//         await _db.SaveChangesAsync(ct);
//         await _audit.LogAsync("integration.shops_saved", nameof(PosIntegration), id, null, new { Count = rows.Count }, ct);
//         return await ListShops(id, ct);
//     }

//     private static ShopMapDto ToShopDto(PosShop s) => new()
//     {
//         ExternalId = s.ExternalId, ExternalName = s.ExternalName, ExternalCompanyId = s.ExternalCompanyId, ExternalCompanyName = s.ExternalCompanyName,
//         BusinessId = s.BusinessId, BranchId = s.BranchId
//     };

//     // ------------------------------------------------------------------ helpers

//     private static Guid? MatchCategory(string? external, List<LoyaltyCategory> categories)
//     {
//         if (string.IsNullOrWhiteSpace(external)) return null;
//         // Odoo category names look like "All / Saleable / Accessories": any part may be the match.
//         foreach (var part in external.Split('/').Select(x => x.Trim()).Where(x => x.Length > 0).Reverse())
//         {
//             var c = categories.FirstOrDefault(c =>
//                 string.Equals(c.Code, part, StringComparison.OrdinalIgnoreCase) || string.Equals(c.NameEn, part, StringComparison.OrdinalIgnoreCase) ||
//                 string.Equals(c.NameAr, part, StringComparison.OrdinalIgnoreCase));
//             if (c is not null) return c.Id;
//         }
//         return null;
//     }

//     private static string NewKey() => "mk_" + TokenHelper.GenerateSecureToken(24);

//     private async Task Apply(PosIntegration i, IntegrationRequestDto r, bool creating, CancellationToken ct)
//     {
//         if (!await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
//         if (r.DefaultBranchId.HasValue && !await _db.Branches.AnyAsync(b => b.Id == r.DefaultBranchId && b.BusinessId == r.BusinessId, ct))
//             throw new BadRequestException("That branch does not belong to this business.");

//         i.BusinessId = r.BusinessId;
//         i.Name = r.Name.Trim();
//         i.DefaultBranchId = r.DefaultBranchId;
//         i.IsActive = r.IsActive;

//         if (r.Provider == PosProvider.Odoo)
//         {
//             i.BaseUrl = NormalizeOdooUrl(r.BaseUrl);
//             if (string.IsNullOrWhiteSpace(r.Database) || string.IsNullOrWhiteSpace(r.Username)) throw new BadRequestException("Odoo needs the database name and the integration user's login.");
//             i.Database = r.Database.Trim();
//             i.Username = r.Username.Trim();
//         }
//         else
//         {
//             i.BaseUrl = NormalizeShopDomain(r.BaseUrl);
//         }

//         if (!string.IsNullOrWhiteSpace(r.Credential)) i.CredentialProtected = _secrets.Protect(r.Credential.Trim());
//         if (!string.IsNullOrWhiteSpace(r.WebhookSecret)) i.WebhookSecretProtected = _secrets.Protect(r.WebhookSecret.Trim());
//         if (creating && string.IsNullOrEmpty(i.CredentialProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Enter the Odoo API key." : "Enter the Shopify Admin API access token.");
//         if (creating && string.IsNullOrEmpty(i.WebhookSecretProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Choose a shared secret for the Odoo webhook." : "Enter the Shopify app's client secret (it signs the webhooks).");
//     }

//     private string NormalizeOdooUrl(string input)
//     {
//         var s = input.Trim().TrimEnd('/');
//         if (!s.Contains("://")) s = "https://" + s;
//         if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || (u.Scheme != "https" && !(_env.IsDevelopment() && u.Scheme == "http")))
//             throw new BadRequestException("The Odoo address must start with https://.");
//         GuardHost(u.Host);
//         return $"{u.Scheme}://{u.Authority}";
//     }

//     private static string NormalizeShopDomain(string input)
//     {
//         var s = input.Trim().ToLowerInvariant().Replace("https://", "").Replace("http://", "").TrimEnd('/');
//         if (s.Contains('/') || !s.EndsWith(".myshopify.com")) throw new BadRequestException("Enter the shop address as your-shop.myshopify.com.");
//         return s;
//     }

//     /// <summary>The server will call this address, so refuse local and private ones outside development.</summary>
//     private void GuardHost(string host)
//     {
//         if (_env.IsDevelopment()) return;
//         if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
//             throw new BadRequestException("That address is not reachable from the internet.");
//         if (IPAddress.TryParse(host, out var ip))
//         {
//             var b = ip.GetAddressBytes();
//             var isPrivate = IPAddress.IsLoopback(ip) || (b.Length == 4 && (b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254) || b[0] == 0));
//             if (isPrivate || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal) throw new BadRequestException("That address is not reachable from the internet.");
//         }
//     }

//     private IntegrationDto ToDto(PosIntegration i, string? apiKey)
//     {
//         var req = _http.HttpContext?.Request;
//         var root = req is null ? "" : $"{req.Scheme}://{req.Host}/api/v1";
//         return new IntegrationDto
//         {
//             Id = i.Id, Provider = i.Provider.ToString(), BusinessId = i.BusinessId, Name = i.Name, BaseUrl = i.BaseUrl, Database = i.Database, Username = i.Username,
//             HasCredential = !string.IsNullOrEmpty(i.CredentialProtected), HasWebhookSecret = !string.IsNullOrEmpty(i.WebhookSecretProtected),
//             ApiKeyPrefix = i.ApiKeyPrefix, DefaultBranchId = i.DefaultBranchId, IsActive = i.IsActive, LastSyncAt = i.LastSyncAt, LastSyncMessage = i.LastSyncMessage,
//             WebhookUrl = i.Provider == PosProvider.Shopify ? $"{root}/integrations/shopify/webhooks/orders-paid" : $"{root}/integrations/odoo/{i.Id}/webhook",
//             CreatedAt = i.CreatedAt, ApiKey = apiKey
//         };
//     }
// }

using System.Net;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Audit.Services;
using Maskhur.Api.Modules.Integrations.Dtos;
using Maskhur.Api.Modules.Integrations.Models;
using Maskhur.Api.Modules.Loyalty.Models;
using Maskhur.Api.Modules.Loyalty.Services;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Integrations.Services;

/// <summary>Super Admin: connect a business to its Odoo or Shopify, create the API key, test the link and import the product list.</summary>
public class IntegrationsService
{
    private readonly AppDbContext _db;
    private readonly AuditService _audit;
    private readonly SecretProtector _secrets;
    private readonly OdooClient _odoo;
    private readonly ShopifyClient _shopify;
    private readonly IHttpContextAccessor _http;
    private readonly IHostEnvironment _env;

    public IntegrationsService(AppDbContext db, AuditService audit, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify,
        IHttpContextAccessor http, IHostEnvironment env)
    {
        _db = db; _audit = audit; _secrets = secrets; _odoo = odoo; _shopify = shopify; _http = http; _env = env;
    }

    public async Task<List<IntegrationDto>> List(CancellationToken ct) =>
        (await _db.PosIntegrations.AsNoTracking().OrderBy(i => i.Name).ToListAsync(ct)).Select(i => ToDto(i, null)).ToList();

    public async Task<IntegrationDto> Create(IntegrationRequestDto r, CancellationToken ct)
    {
        var i = new PosIntegration { Provider = r.Provider };
        await Apply(i, r, true, ct);
        var key = NewKey();
        i.ApiKeyHash = TokenHelper.Sha256(key);
        i.ApiKeyPrefix = key[..8];
        _db.PosIntegrations.Add(i);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("integration.created", nameof(PosIntegration), i.Id, null, new { r.Provider, r.BusinessId, r.Name, r.BaseUrl }, ct);
        return ToDto(i, key);
    }

    public async Task<IntegrationDto> Update(Guid id, IntegrationRequestDto r, CancellationToken ct)
    {
        var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
        if (i.Provider != r.Provider) throw new BadRequestException("The system (Odoo / Shopify) cannot be changed. Create a new connection instead.");
        await Apply(i, r, false, ct);
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("integration.updated", nameof(PosIntegration), i.Id, null, new { r.Name, r.BaseUrl, r.IsActive }, ct);
        return ToDto(i, null);
    }

    public async Task<IntegrationDto> RotateKey(Guid id, CancellationToken ct)
    {
        var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
        var key = NewKey();
        i.ApiKeyHash = TokenHelper.Sha256(key);
        i.ApiKeyPrefix = key[..8];
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("integration.key_rotated", nameof(PosIntegration), i.Id, null, null, ct);
        return ToDto(i, key);
    }

    public async Task<IntegrationTestDto> Test(Guid id, CancellationToken ct)
    {
        var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
        var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");
        try
        {
            if (i.Provider == PosProvider.Odoo)
            {
                var uid = await _odoo.Authenticate(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct);
                return new IntegrationTestDto { Ok = true, Message = $"Connected to Odoo as user #{uid}." };
            }
            var name = await _shopify.ShopName(i.BaseUrl, credential, ct);
            return new IntegrationTestDto { Ok = true, Message = $"Connected to Shopify store \"{name}\"." };
        }
        catch (BadRequestException e)
        {
            return new IntegrationTestDto { Ok = false, Message = e.Message };
        }
    }

    /// <summary>
    /// Pulls the product codes from the billing system. A product whose category name matches a loyalty category is mapped automatically.
    /// A connection with a Shops table (one Odoo for several businesses) fills each business with the products of its own Odoo company,
    /// and products that belong to no company are added to every mapped business.
    /// </summary>
    public async Task<ProductSyncResultDto> SyncProducts(Guid id, CancellationToken ct, bool automatic = false)
    {
        var i = await _db.PosIntegrations.FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
        var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");

        List<(string Code, string Name, string? Category, decimal? Price, int? Stock, int? Company)> source;
        if (i.Provider == PosProvider.Odoo)
            source = (await _odoo.ListProducts(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct)).Select(p => (p.Code, p.Name, p.Category, p.Price, p.Stock, p.CompanyId)).ToList();
        else
            source = (await _shopify.ListProducts(i.BaseUrl, credential, ct)).Select(p => (p.Code, p.Name, p.Category, p.Price, p.Stock, (int?)null)).ToList();

        var categories = await _db.LoyaltyCategories.AsNoTracking().Where(c => c.IsActive).ToListAsync(ct);
        var shops = await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == i.Id).ToListAsync(ct);

        // Which products go into which business.
        var targets = new List<(Guid BusinessId, List<(string Code, string Name, string? Category, decimal? Price, int? Stock, int? Company)> Items)>();
        if (shops.Count == 0)
            targets.Add((i.BusinessId, source));
        else
            foreach (var g in shops.GroupBy(s => s.BusinessId))
            {
                var companies = g.Where(s => s.ExternalCompanyId.HasValue).Select(s => s.ExternalCompanyId!.Value).ToHashSet();
                targets.Add((g.Key, source.Where(p => p.Company is null || companies.Contains(p.Company.Value)).ToList()));
            }

        var result = new ProductSyncResultDto();
        foreach (var (businessId, items) in targets)
            await ImportInto(i, businessId, items, categories, result, ct);

        result.Message = (automatic ? "Automatic: " : "") + $"{result.Imported} new, {result.Updated} updated, {result.Unmapped} still without a category." + (shops.Count > 0 ? $" ({targets.Count} business(es))" : "");
        i.LastSyncAt = DateTime.UtcNow;
        i.LastSyncMessage = result.Message;
        await _db.SaveChangesAsync(ct);
        if (!automatic) await _audit.LogAsync("integration.products_synced", nameof(PosIntegration), i.Id, null, result, ct);
        return result;
    }

    private async Task ImportInto(PosIntegration i, Guid businessId, List<(string Code, string Name, string? Category, decimal? Price, int? Stock, int? Company)> source,
        List<LoyaltyCategory> categories, ProductSyncResultDto result, CancellationToken ct)
    {
        var existing = await _db.LoyaltyProducts.Where(p => p.BusinessId == businessId).ToListAsync(ct);
        var byCode = existing.GroupBy(p => p.ProductCode, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        // Stock: when several variants carry the same code, their pieces are added together. Every import REPLACES the saved count with the one in the shop,
        // so importing again after you add stock updates the number (it never adds the same pieces twice).
        var stockByCode = source.Where(s => s.Stock.HasValue).GroupBy(s => s.Code, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => Math.Max(0, g.Sum(x => x.Stock!.Value)), StringComparer.OrdinalIgnoreCase);

        foreach (var (code, name, external, price, _, _) in source)
        {
            var match = MatchCategory(external, categories) ?? CategoryMatcher.Match(code, name, categories)?.Id;
            if (byCode.TryGetValue(code, out var p))
            {
                p.Name = name; p.ExternalCategory = external; p.Source = i.Provider;
                if (price.HasValue) p.SalePrice = price;
                if (stockByCode.TryGetValue(code, out var st)) p.StockQuantity = st;
                if (p.LoyaltyCategoryId is null && match is not null) p.LoyaltyCategoryId = match;   // never overwrite a choice made in the portal
                result.Updated++;
            }
            else
            {
                p = new LoyaltyProduct { ProductCode = code, Name = name, BusinessId = businessId, ExternalCategory = external, Source = i.Provider, LoyaltyCategoryId = match, SalePrice = price,
                    StockQuantity = stockByCode.TryGetValue(code, out var st2) ? st2 : null };
                _db.LoyaltyProducts.Add(p);
                byCode[code] = p;
                result.Imported++;
            }
        }
        // A product of this system that is no longer in it (deleted or archived there) cannot be sold any more: show it as sold out. It is never deleted.
        if (source.Count > 0)
        {
            var present = source.Select(x => x.Code).ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var gone in existing.Where(p => p.Source == i.Provider && !present.Contains(p.ProductCode) && p.StockQuantity != 0))
                gone.StockQuantity = 0;
        }
        result.Unmapped += byCode.Values.Count(p => p.LoyaltyCategoryId is null);
    }

    // ------------------------------------------------------------------ Shops (one Odoo for several businesses and branches)

    /// <summary>The shops saved on this connection.</summary>
    public async Task<List<ShopMapDto>> ListShops(Guid id, CancellationToken ct)
    {
        if (!await _db.PosIntegrations.AnyAsync(x => x.Id == id, ct)) throw new NotFoundException("Integration not found.");
        return (await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == id).OrderBy(s => s.ExternalName).ToListAsync(ct)).Select(ToShopDto).ToList();
    }

    /// <summary>Reads the POS shops from Odoo and joins them with what is already mapped, so the screen can show every shop once.</summary>
    public async Task<List<ShopMapDto>> FetchShops(Guid id, CancellationToken ct)
    {
        var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
        if (i.Provider != PosProvider.Odoo) throw new BadRequestException("Shops are only for Odoo connections.");
        var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("No saved credential. Edit the connection and enter it again.");
        var live = await _odoo.ListShops(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, ct);
        var saved = await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == id).ToListAsync(ct);

        var list = new List<ShopMapDto>();
        foreach (var o in live)
        {
            var key = o.Id.ToString();
            var m = saved.FirstOrDefault(s => s.ExternalId == key);
            list.Add(new ShopMapDto
            {
                ExternalId = key, ExternalName = o.Name, ExternalCompanyId = o.CompanyId, ExternalCompanyName = o.CompanyName,
                BusinessId = m?.BusinessId, BranchId = m?.BranchId
            });
        }
        return list.OrderBy(x => x.ExternalName).ToList();
    }

    /// <summary>Replaces the shop list. A shop without a business and branch is simply not saved (its sales are then skipped with a clear message).</summary>
    public async Task<List<ShopMapDto>> SaveShops(Guid id, ShopMapSaveDto request, CancellationToken ct)
    {
        var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Integration not found.");
        if (i.Provider != PosProvider.Odoo) throw new BadRequestException("Shops are only for Odoo connections.");

        var rows = request.Shops.Where(s => s.BusinessId.HasValue && s.BranchId.HasValue && !string.IsNullOrWhiteSpace(s.ExternalId)).ToList();
        if (rows.Select(r => r.ExternalId.Trim()).Distinct().Count() != rows.Count) throw new BadRequestException("A shop is listed twice.");
        foreach (var r in rows)
        {
            if (!await _db.Branches.AnyAsync(b => b.Id == r.BranchId && b.BusinessId == r.BusinessId, ct))
                throw new BadRequestException($"The branch chosen for '{r.ExternalName}' does not belong to the chosen business.");
        }

        var old = await _db.PosShops.Where(s => s.PosIntegrationId == id).ToListAsync(ct);
        _db.PosShops.RemoveRange(old);
        foreach (var r in rows)
            _db.PosShops.Add(new PosShop
            {
                PosIntegrationId = id, ExternalId = r.ExternalId.Trim(), ExternalName = (r.ExternalName ?? "").Trim(),
                ExternalCompanyId = r.ExternalCompanyId, ExternalCompanyName = r.ExternalCompanyName,
                BusinessId = r.BusinessId!.Value, BranchId = r.BranchId!.Value
            });
        await _db.SaveChangesAsync(ct);
        await _audit.LogAsync("integration.shops_saved", nameof(PosIntegration), id, null, new { Count = rows.Count }, ct);
        return await ListShops(id, ct);
    }

    private static ShopMapDto ToShopDto(PosShop s) => new()
    {
        ExternalId = s.ExternalId, ExternalName = s.ExternalName, ExternalCompanyId = s.ExternalCompanyId, ExternalCompanyName = s.ExternalCompanyName,
        BusinessId = s.BusinessId, BranchId = s.BranchId
    };

    // ------------------------------------------------------------------ helpers

    private static Guid? MatchCategory(string? external, List<LoyaltyCategory> categories)
    {
        if (string.IsNullOrWhiteSpace(external)) return null;
        // Odoo category names look like "All / Saleable / Accessories": any part may be the match.
        foreach (var part in external.Split('/').Select(x => x.Trim()).Where(x => x.Length > 0).Reverse())
        {
            var c = categories.FirstOrDefault(c =>
                string.Equals(c.Code, part, StringComparison.OrdinalIgnoreCase) || string.Equals(c.NameEn, part, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(c.NameAr, part, StringComparison.OrdinalIgnoreCase));
            if (c is not null) return c.Id;
        }
        return null;
    }

    private static string NewKey() => "mk_" + TokenHelper.GenerateSecureToken(24);

    private async Task Apply(PosIntegration i, IntegrationRequestDto r, bool creating, CancellationToken ct)
    {
        if (!await _db.Businesses.AnyAsync(b => b.Id == r.BusinessId, ct)) throw new BadRequestException("Business not found.");
        if (r.DefaultBranchId.HasValue && !await _db.Branches.AnyAsync(b => b.Id == r.DefaultBranchId && b.BusinessId == r.BusinessId, ct))
            throw new BadRequestException("That branch does not belong to this business.");

        i.BusinessId = r.BusinessId;
        i.Name = r.Name.Trim();
        i.DefaultBranchId = r.DefaultBranchId;
        i.IsActive = r.IsActive;
        i.AutoSyncDisabled = r.AutoSyncDisabled;

        if (r.Provider == PosProvider.Odoo)
        {
            i.BaseUrl = NormalizeOdooUrl(r.BaseUrl);
            if (string.IsNullOrWhiteSpace(r.Database) || string.IsNullOrWhiteSpace(r.Username)) throw new BadRequestException("Odoo needs the database name and the integration user's login.");
            i.Database = r.Database.Trim();
            i.Username = r.Username.Trim();
        }
        else
        {
            i.BaseUrl = NormalizeShopDomain(r.BaseUrl);
        }

        if (!string.IsNullOrWhiteSpace(r.Credential)) i.CredentialProtected = _secrets.Protect(r.Credential.Trim());
        if (!string.IsNullOrWhiteSpace(r.WebhookSecret)) i.WebhookSecretProtected = _secrets.Protect(r.WebhookSecret.Trim());
        if (creating && string.IsNullOrEmpty(i.CredentialProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Enter the Odoo API key." : "Enter the Shopify Admin API access token.");
        if (creating && string.IsNullOrEmpty(i.WebhookSecretProtected)) throw new BadRequestException(r.Provider == PosProvider.Odoo ? "Choose a shared secret for the Odoo webhook." : "Enter the Shopify app's client secret (it signs the webhooks).");
    }

    private string NormalizeOdooUrl(string input)
    {
        var s = input.Trim().TrimEnd('/');
        if (!s.Contains("://")) s = "https://" + s;
        if (!Uri.TryCreate(s, UriKind.Absolute, out var u) || (u.Scheme != "https" && !(_env.IsDevelopment() && u.Scheme == "http")))
            throw new BadRequestException("The Odoo address must start with https://.");
        GuardHost(u.Host);
        return $"{u.Scheme}://{u.Authority}";
    }

    private static string NormalizeShopDomain(string input)
    {
        var s = input.Trim().ToLowerInvariant().Replace("https://", "").Replace("http://", "").TrimEnd('/');
        if (s.Contains('/') || !s.EndsWith(".myshopify.com")) throw new BadRequestException("Enter the shop address as your-shop.myshopify.com.");
        return s;
    }

    /// <summary>The server will call this address, so refuse local and private ones outside development.</summary>
    private void GuardHost(string host)
    {
        if (_env.IsDevelopment()) return;
        if (host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || host.EndsWith(".local", StringComparison.OrdinalIgnoreCase))
            throw new BadRequestException("That address is not reachable from the internet.");
        if (IPAddress.TryParse(host, out var ip))
        {
            var b = ip.GetAddressBytes();
            var isPrivate = IPAddress.IsLoopback(ip) || (b.Length == 4 && (b[0] == 10 || b[0] == 127 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168) || (b[0] == 169 && b[1] == 254) || b[0] == 0));
            if (isPrivate || ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal) throw new BadRequestException("That address is not reachable from the internet.");
        }
    }

    private IntegrationDto ToDto(PosIntegration i, string? apiKey)
    {
        var req = _http.HttpContext?.Request;
        var root = req is null ? "" : $"{req.Scheme}://{req.Host}/api/v1";
        return new IntegrationDto
        {
            Id = i.Id, Provider = i.Provider.ToString(), BusinessId = i.BusinessId, Name = i.Name, BaseUrl = i.BaseUrl, Database = i.Database, Username = i.Username,
            HasCredential = !string.IsNullOrEmpty(i.CredentialProtected), HasWebhookSecret = !string.IsNullOrEmpty(i.WebhookSecretProtected),
            ApiKeyPrefix = i.ApiKeyPrefix, DefaultBranchId = i.DefaultBranchId, IsActive = i.IsActive, AutoSyncDisabled = i.AutoSyncDisabled, LastSyncAt = i.LastSyncAt, LastSyncMessage = i.LastSyncMessage,
            WebhookUrl = i.Provider == PosProvider.Shopify ? $"{root}/integrations/shopify/webhooks/orders-paid" : $"{root}/integrations/odoo/{i.Id}/webhook",
            CreatedAt = i.CreatedAt, ApiKey = apiKey
        };
    }
}