// // // // // // // // using System.Globalization;
// // // // // // // // using System.Security.Cryptography;
// // // // // // // // using System.Text;
// // // // // // // // using System.Text.Json;
// // // // // // // // using Maskhur.Api.Common;
// // // // // // // // using Maskhur.Api.Data;
// // // // // // // // using Maskhur.Api.Helpers;
// // // // // // // // using Maskhur.Api.Modules.Earning.Dtos;
// // // // // // // // using Maskhur.Api.Modules.Earning.Services;
// // // // // // // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // // // // // // using Maskhur.Api.Modules.Integrations.Models;
// // // // // // // // using Maskhur.Api.Modules.Loyalty.Services;
// // // // // // // // using Maskhur.Api.Modules.Members.Models;
// // // // // // // // using Maskhur.Api.Modules.Redemptions.Dtos;
// // // // // // // // using Maskhur.Api.Modules.Redemptions.Services;
// // // // // // // // using Microsoft.EntityFrameworkCore;

// // // // // // // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // // // // // // /// <summary>
// // // // // // // // /// What Odoo and Shopify call. Two ways in: (1) the REST endpoints with an API key, for a POS screen or script that wants to
// // // // // // // // /// scan a card, show points and redeem; (2) webhooks that report a paid order so points are awarded without anyone clicking.
// // // // // // // // /// Both end in the same earning and redeeming code the Maskhur counter uses, so the rules never differ between systems.
// // // // // // // // /// </summary>
// // // // // // // // public class PosApiService
// // // // // // // // {
// // // // // // // //     private readonly AppDbContext _db;
// // // // // // // //     private readonly EarningService _earning;
// // // // // // // //     private readonly RedemptionsService _redemptions;
// // // // // // // //     private readonly SecretProtector _secrets;
// // // // // // // //     private readonly OdooClient _odoo;
// // // // // // // //     private readonly ShopifyClient _shopify;

// // // // // // // //     public PosApiService(AppDbContext db, EarningService earning, RedemptionsService redemptions, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify)
// // // // // // // //     {
// // // // // // // //         _db = db; _earning = earning; _redemptions = redemptions; _secrets = secrets; _odoo = odoo; _shopify = shopify;
// // // // // // // //     }

// // // // // // // //     // ------------------------------------------------------------------ API key

// // // // // // // //     public async Task<PosIntegration> Authenticate(string? apiKey, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         if (string.IsNullOrWhiteSpace(apiKey)) throw new UnauthorizedException("Send your API key in the X-Api-Key header.");
// // // // // // // //         var hash = TokenHelper.Sha256(apiKey.Trim());
// // // // // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.ApiKeyHash == hash, ct);
// // // // // // // //         if (i is null || !i.IsActive) throw new UnauthorizedException("The API key is not valid.");
// // // // // // // //         var businessActive = await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == i.BusinessId && b.IsActive, ct);
// // // // // // // //         if (!businessActive) throw new ForbiddenException("This business is switched off.");
// // // // // // // //         return i;
// // // // // // // //     }

// // // // // // // //     private static SaleSource SourceOf(PosIntegration i) => i.Provider == PosProvider.Odoo ? SaleSource.Odoo : SaleSource.Shopify;

// // // // // // // //     private async Task<Guid> ResolveBranch(PosIntegration i, Guid? requested, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         var id = requested ?? i.DefaultBranchId;
// // // // // // // //         if (id.HasValue)
// // // // // // // //         {
// // // // // // // //             if (!await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == id && b.BusinessId == i.BusinessId && b.IsActive, ct))
// // // // // // // //                 throw new BadRequestException("That branch is not an active branch of this business.");
// // // // // // // //             return id.Value;
// // // // // // // //         }
// // // // // // // //         var first = await _db.Branches.AsNoTracking().Where(b => b.BusinessId == i.BusinessId && b.IsActive).OrderBy(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
// // // // // // // //         return first ?? throw new BadRequestException("This business has no active branch. Create one first.");
// // // // // // // //     }

// // // // // // // //     // ------------------------------------------------------------------ REST: scan, earn, redeem

// // // // // // // //     /// <summary>Scan the card barcode: returns the name, card level, points and whether they can be redeemed.</summary>
// // // // // // // //     public async Task<MemberLookupResultDto> Lookup(string? apiKey, MemberLookupDto request, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // // //         return await _earning.LookupMemberCore(i.BusinessId, request, ct);
// // // // // // // //     }

// // // // // // // //     public async Task<PosTransactionDto> Sale(string? apiKey, PosSaleRequestDto request, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.MemberBarcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // // // // // // //         return await ProcessSale(i, member, request.ExternalOrderId.Trim(), request.ReceiptNumber, request.TransactionTime, request.GrossAmount, request.Currency,
// // // // // // // //             request.Lines.Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category }).ToList(),
// // // // // // // //             request.BranchId, ct);
// // // // // // // //     }

// // // // // // // //     private async Task<PosTransactionDto> ProcessSale(PosIntegration i, Member member, string externalId, string? receipt, DateTime? at, decimal? gross, string? currency,
// // // // // // // //         List<EarnLineInput> lines, Guid? branchId, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         if (string.IsNullOrWhiteSpace(externalId)) throw new BadRequestException("ExternalOrderId is required.");
// // // // // // // //         var branch = await ResolveBranch(i, branchId, ct);
// // // // // // // //         var total = gross is > 0 ? gross.Value : lines.Sum(l => l.LineAmount);
// // // // // // // //         var source = SourceOf(i);
// // // // // // // //         var save = await _earning.RecordSaleAsync(new SaleCommand
// // // // // // // //         {
// // // // // // // //             BusinessId = i.BusinessId, BranchId = branch, PosIntegrationId = i.Id, Member = member, GrossAmount = total,
// // // // // // // //             Currency = string.IsNullOrWhiteSpace(currency) ? "KWD" : currency.Trim().ToUpperInvariant(),
// // // // // // // //             ReceiptNumber = string.IsNullOrWhiteSpace(receipt) ? externalId : receipt.Trim(), IdempotencyKey = $"{source}:{externalId}".ToLowerInvariant(),
// // // // // // // //             TransactionTime = at ?? DateTime.UtcNow, Source = source, ExternalReference = externalId, Lines = lines
// // // // // // // //         }, ct);
// // // // // // // //         return save;
// // // // // // // //     }

// // // // // // // //     public async Task<RedemptionDto> Redeem(string? apiKey, PosRedeemRequestDto request, string? idempotencyKey, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // // //         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot hold the points twice.");
// // // // // // // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.Barcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // // // // // // //         var branch = await ResolveBranch(i, request.BranchId, ct);
// // // // // // // //         await _db.SaveChangesAsync(ct);   // stores that a QR token was used
// // // // // // // //         return await _redemptions.CreateHoldCore(i.BusinessId, branch, null, i.Id,
// // // // // // // //             new CreateRedemptionDto { BranchId = branch, MemberId = member.Id, Points = request.Points, BillAmount = request.BillAmount }, idempotencyKey, ct);
// // // // // // // //     }

// // // // // // // //     public async Task<RedemptionDto> GetRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // // // //     }

// // // // // // // //     /// <summary>Completes the redemption once the member approved it. Shopify also gets a one-time discount code to apply to the order.</summary>
// // // // // // // //     public async Task<RedemptionDto> ConfirmRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // // // // // // //         string? code = null;
// // // // // // // //         if (i.Provider == PosProvider.Shopify)
// // // // // // // //         {
// // // // // // // //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // // // //             if (current.DiscountCode is null)
// // // // // // // //             {
// // // // // // // //                 var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");
// // // // // // // //                 code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // // // // // // //                 await _shopify.CreateDiscountCode(i.BaseUrl, token, code, current.DiscountAmount, DateTime.UtcNow.AddMinutes(30), ct);
// // // // // // // //             }
// // // // // // // //         }
// // // // // // // //         return await _redemptions.ConfirmCore(id, i.BusinessId, code, ct);
// // // // // // // //     }

// // // // // // // //     public async Task<RedemptionDto> CancelRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // // //         return await _redemptions.CancelCore(id, i.BusinessId, ct);
// // // // // // // //     }

// // // // // // // //     // ------------------------------------------------------------------ Shopify webhook (orders/paid)

// // // // // // // //     public async Task<WebhookResultDto> ShopifyOrderPaid(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         var shop = (shopDomain ?? "").Trim().ToLowerInvariant();
// // // // // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Provider == PosProvider.Shopify && x.IsActive && x.BaseUrl == shop, ct)
// // // // // // // //                 ?? throw new UnauthorizedException("Unknown shop.");
// // // // // // // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");

// // // // // // // //         byte[] sent;
// // // // // // // //         try { sent = Convert.FromBase64String(hmacHeader ?? ""); } catch (FormatException) { throw new UnauthorizedException("Bad signature."); }
// // // // // // // //         var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
// // // // // // // //         if (!CryptographicOperations.FixedTimeEquals(sent, expected)) throw new UnauthorizedException("Bad signature.");

// // // // // // // //         using var doc = JsonDocument.Parse(body);
// // // // // // // //         var o = doc.RootElement;
// // // // // // // //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// // // // // // // //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");
// // // // // // // //         var currency = Text(o, "currency") ?? "KWD";
// // // // // // // //         if (!currency.Equals("KWD", StringComparison.OrdinalIgnoreCase)) return Skipped($"Order is in {currency}; only KWD earns points.");

// // // // // // // //         // Who bought? A Maskhur card number saved on the order, else the customer's phone number.
// // // // // // // //         Member? member = null;
// // // // // // // //         var candidates = new List<MemberLookupDto>();
// // // // // // // //         if (o.TryGetProperty("note_attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
// // // // // // // //             foreach (var a in attrs.EnumerateArray())
// // // // // // // //             {
// // // // // // // //                 var n = Text(a, "name")?.ToLowerInvariant();
// // // // // // // //                 if (n is "maskhur_barcode" or "maskhur" or "membership" or "membership_number") candidates.Add(new MemberLookupDto { Barcode = Text(a, "value") });
// // // // // // // //             }
// // // // // // // //         foreach (var phone in new[] { Nested(o, "customer", "phone"), Text(o, "phone"), Nested(o, "billing_address", "phone"), Nested(o, "shipping_address", "phone") })
// // // // // // // //             if (!string.IsNullOrWhiteSpace(phone)) candidates.Add(new MemberLookupDto { PhoneNumber = phone });
// // // // // // // //         foreach (var c in candidates)
// // // // // // // //         {
// // // // // // // //             try { member = await _earning.ResolveMemberAsync(c, false, ct); break; }
// // // // // // // //             catch (AppException) { /* try the next way of identifying the customer */ }
// // // // // // // //         }
// // // // // // // //         if (member is null) return Skipped("No Maskhur member matched this order (no card number or known phone).");

// // // // // // // //         var lines = new List<EarnLineInput>();
// // // // // // // //         if (o.TryGetProperty("line_items", out var items) && items.ValueKind == JsonValueKind.Array)
// // // // // // // //             foreach (var l in items.EnumerateArray())
// // // // // // // //             {
// // // // // // // //                 var qty = Number(l, "quantity"); if (qty <= 0) qty = 1;
// // // // // // // //                 var amount = Number(l, "price") * qty - Number(l, "total_discount");
// // // // // // // //                 if (amount <= 0) continue;
// // // // // // // //                 lines.Add(new EarnLineInput { ProductCode = Text(l, "sku"), Name = Text(l, "name") ?? Text(l, "title"), Quantity = qty, LineAmount = amount });
// // // // // // // //             }
// // // // // // // //         if (lines.Count == 0) return Skipped("The order has no paid lines.");

// // // // // // // //         var tx = await ProcessSale(i, member, orderId, Text(o, "name"), ParseDate(Text(o, "processed_at") ?? Text(o, "created_at")), Number(o, "total_price"), currency, lines, null, ct);
// // // // // // // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded.", Transaction = tx };
// // // // // // // //     }

// // // // // // // //     // ------------------------------------------------------------------ Odoo webhook (order paid)

// // // // // // // //     public async Task<WebhookResultDto> OdooOrderPaid(Guid integrationId, string? secretHeader, JsonElement body, CancellationToken ct)
// // // // // // // //     {
// // // // // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == integrationId && x.Provider == PosProvider.Odoo && x.IsActive, ct)
// // // // // // // //                 ?? throw new UnauthorizedException("Unknown connection.");
// // // // // // // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");
// // // // // // // //         var a = Encoding.UTF8.GetBytes(secret);
// // // // // // // //         var b = Encoding.UTF8.GetBytes(secretHeader ?? "");
// // // // // // // //         if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b)) throw new UnauthorizedException("Bad secret.");

// // // // // // // //         var orderId = 0;
// // // // // // // //         if (body.ValueKind != JsonValueKind.Object || !(TryInt(body, "id", out orderId) || TryInt(body, "_id", out orderId)))
// // // // // // // //             return Skipped("The webhook body has no order id.");

// // // // // // // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Odoo API key is missing. Edit the connection.");
// // // // // // // //         var order = await _odoo.GetPosOrder(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, orderId, ct);
// // // // // // // //         if (order is null) return Skipped("Order not found in Odoo.");
// // // // // // // //         if (order.State is not ("paid" or "done" or "invoiced")) return Skipped($"Order is '{order.State}', not paid yet.");
// // // // // // // //         if (order.Total <= 0 || order.Lines.Any(l => l.Quantity < 0)) return Skipped("Returns and refunds are not handled by the webhook.");

// // // // // // // //         Member? member = null;
// // // // // // // //         var tries = new List<MemberLookupDto>();
// // // // // // // //         if (!string.IsNullOrWhiteSpace(order.PartnerBarcode)) tries.Add(new MemberLookupDto { Barcode = order.PartnerBarcode });
// // // // // // // //         if (!string.IsNullOrWhiteSpace(order.PartnerPhone)) tries.Add(new MemberLookupDto { PhoneNumber = order.PartnerPhone });
// // // // // // // //         foreach (var t in tries)
// // // // // // // //         {
// // // // // // // //             try { member = await _earning.ResolveMemberAsync(t, false, ct); break; }
// // // // // // // //             catch (AppException) { }
// // // // // // // //         }
// // // // // // // //         if (member is null) return Skipped("No Maskhur member matched the customer on this order. Put the card number in the customer's Barcode field in Odoo.");

// // // // // // // //         var lines = order.Lines.Where(l => l.Total > 0)
// // // // // // // //             .Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.Total }).ToList();
// // // // // // // //         var tx = await ProcessSale(i, member, orderId.ToString(CultureInfo.InvariantCulture), order.Reference, order.At, order.Total, "KWD", lines, null, ct);
// // // // // // // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded.", Transaction = tx };
// // // // // // // //     }

// // // // // // // //     // ------------------------------------------------------------------ small JSON helpers

// // // // // // // //     private static WebhookResultDto Skipped(string why) => new() { Processed = false, Message = why };

// // // // // // // //     private static string? Text(JsonElement e, string name) =>
// // // // // // // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

// // // // // // // //     private static string? Nested(JsonElement e, string parent, string name) =>
// // // // // // // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? Text(p, name) : null;

// // // // // // // //     /// <summary>Shopify sends money as strings ("12.500"); Odoo as numbers.</summary>
// // // // // // // //     private static decimal Number(JsonElement e, string name)
// // // // // // // //     {
// // // // // // // //         if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return 0m;
// // // // // // // //         if (v.ValueKind == JsonValueKind.Number) return v.GetDecimal();
// // // // // // // //         return v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
// // // // // // // //     }

// // // // // // // //     private static bool TryInt(JsonElement e, string name, out int value)
// // // // // // // //     {
// // // // // // // //         value = 0;
// // // // // // // //         return e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out value);
// // // // // // // //     }

// // // // // // // //     private static DateTime? ParseDate(string? s) =>
// // // // // // // //         DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
// // // // // // // // }


// // // // // // // using System.Globalization;
// // // // // // // using System.Security.Cryptography;
// // // // // // // using System.Text;
// // // // // // // using System.Text.Json;
// // // // // // // using Maskhur.Api.Common;
// // // // // // // using Maskhur.Api.Data;
// // // // // // // using Maskhur.Api.Helpers;
// // // // // // // using Maskhur.Api.Modules.Earning.Dtos;
// // // // // // // using Maskhur.Api.Modules.Earning.Services;
// // // // // // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // // // // // using Maskhur.Api.Modules.Integrations.Models;
// // // // // // // using Maskhur.Api.Modules.Loyalty.Services;
// // // // // // // using Maskhur.Api.Modules.Members.Models;
// // // // // // // using Maskhur.Api.Modules.Redemptions.Dtos;
// // // // // // // using Maskhur.Api.Modules.Redemptions.Services;
// // // // // // // using Microsoft.EntityFrameworkCore;

// // // // // // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // // // // // /// <summary>
// // // // // // // /// What Odoo and Shopify call. Two ways in: (1) the REST endpoints with an API key, for a POS screen or script that wants to
// // // // // // // /// scan a card, show points and redeem; (2) webhooks that report a paid order so points are awarded without anyone clicking.
// // // // // // // /// Both end in the same earning and redeeming code the Maskhur counter uses, so the rules never differ between systems.
// // // // // // // /// </summary>
// // // // // // // public class PosApiService
// // // // // // // {
// // // // // // //     private readonly AppDbContext _db;
// // // // // // //     private readonly EarningService _earning;
// // // // // // //     private readonly RedemptionsService _redemptions;
// // // // // // //     private readonly SecretProtector _secrets;
// // // // // // //     private readonly OdooClient _odoo;
// // // // // // //     private readonly ShopifyClient _shopify;
// // // // // // //     private readonly OnlineRedemptionService _online;

// // // // // // //     public PosApiService(AppDbContext db, EarningService earning, RedemptionsService redemptions, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify, OnlineRedemptionService online)
// // // // // // //     {
// // // // // // //         _db = db; _earning = earning; _redemptions = redemptions; _secrets = secrets; _odoo = odoo; _shopify = shopify; _online = online;
// // // // // // //     }

// // // // // // //     // ------------------------------------------------------------------ API key

// // // // // // //     public async Task<PosIntegration> Authenticate(string? apiKey, CancellationToken ct)
// // // // // // //     {
// // // // // // //         if (string.IsNullOrWhiteSpace(apiKey)) throw new UnauthorizedException("Send your API key in the X-Api-Key header.");
// // // // // // //         var hash = TokenHelper.Sha256(apiKey.Trim());
// // // // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.ApiKeyHash == hash, ct);
// // // // // // //         if (i is null || !i.IsActive) throw new UnauthorizedException("The API key is not valid.");
// // // // // // //         var businessActive = await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == i.BusinessId && b.IsActive, ct);
// // // // // // //         if (!businessActive) throw new ForbiddenException("This business is switched off.");
// // // // // // //         return i;
// // // // // // //     }

// // // // // // //     private static SaleSource SourceOf(PosIntegration i) => i.Provider == PosProvider.Odoo ? SaleSource.Odoo : SaleSource.Shopify;

// // // // // // //     private async Task<Guid> ResolveBranch(PosIntegration i, Guid? requested, CancellationToken ct)
// // // // // // //     {
// // // // // // //         var id = requested ?? i.DefaultBranchId;
// // // // // // //         if (id.HasValue)
// // // // // // //         {
// // // // // // //             if (!await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == id && b.BusinessId == i.BusinessId && b.IsActive, ct))
// // // // // // //                 throw new BadRequestException("That branch is not an active branch of this business.");
// // // // // // //             return id.Value;
// // // // // // //         }
// // // // // // //         var first = await _db.Branches.AsNoTracking().Where(b => b.BusinessId == i.BusinessId && b.IsActive).OrderBy(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
// // // // // // //         return first ?? throw new BadRequestException("This business has no active branch. Create one first.");
// // // // // // //     }

// // // // // // //     // ------------------------------------------------------------------ REST: scan, earn, redeem

// // // // // // //     /// <summary>Scan the card barcode: returns the name, card level, points and whether they can be redeemed.</summary>
// // // // // // //     public async Task<MemberLookupResultDto> Lookup(string? apiKey, MemberLookupDto request, CancellationToken ct)
// // // // // // //     {
// // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // //         return await _earning.LookupMemberCore(i.BusinessId, request, ct);
// // // // // // //     }

// // // // // // //     public async Task<PosTransactionDto> Sale(string? apiKey, PosSaleRequestDto request, CancellationToken ct)
// // // // // // //     {
// // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.MemberBarcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // // // // // //         return await ProcessSale(i, member, request.ExternalOrderId.Trim(), request.ReceiptNumber, request.TransactionTime, request.GrossAmount, request.Currency,
// // // // // // //             request.Lines.Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category }).ToList(),
// // // // // // //             request.BranchId, ct);
// // // // // // //     }

// // // // // // //     private async Task<PosTransactionDto> ProcessSale(PosIntegration i, Member member, string externalId, string? receipt, DateTime? at, decimal? gross, string? currency,
// // // // // // //         List<EarnLineInput> lines, Guid? branchId, CancellationToken ct)
// // // // // // //     {
// // // // // // //         if (string.IsNullOrWhiteSpace(externalId)) throw new BadRequestException("ExternalOrderId is required.");
// // // // // // //         var branch = await ResolveBranch(i, branchId, ct);
// // // // // // //         var total = gross is > 0 ? gross.Value : lines.Sum(l => l.LineAmount);
// // // // // // //         var source = SourceOf(i);
// // // // // // //         var save = await _earning.RecordSaleAsync(new SaleCommand
// // // // // // //         {
// // // // // // //             BusinessId = i.BusinessId, BranchId = branch, PosIntegrationId = i.Id, Member = member, GrossAmount = total,
// // // // // // //             Currency = string.IsNullOrWhiteSpace(currency) ? "KWD" : currency.Trim().ToUpperInvariant(),
// // // // // // //             ReceiptNumber = string.IsNullOrWhiteSpace(receipt) ? externalId : receipt.Trim(), IdempotencyKey = $"{source}:{externalId}".ToLowerInvariant(),
// // // // // // //             TransactionTime = at ?? DateTime.UtcNow, Source = source, ExternalReference = externalId, Lines = lines
// // // // // // //         }, ct);
// // // // // // //         return save;
// // // // // // //     }

// // // // // // //     public async Task<RedemptionDto> Redeem(string? apiKey, PosRedeemRequestDto request, string? idempotencyKey, CancellationToken ct)
// // // // // // //     {
// // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // //         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot hold the points twice.");
// // // // // // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.Barcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // // // // // //         var branch = await ResolveBranch(i, request.BranchId, ct);
// // // // // // //         await _db.SaveChangesAsync(ct);   // stores that a QR token was used
// // // // // // //         return await _redemptions.CreateHoldCore(i.BusinessId, branch, null, i.Id,
// // // // // // //             new CreateRedemptionDto { BranchId = branch, MemberId = member.Id, Points = request.Points, BillAmount = request.BillAmount }, idempotencyKey, ct);
// // // // // // //     }

// // // // // // //     public async Task<RedemptionDto> GetRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // // // //     {
// // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // // //     }

// // // // // // //     /// <summary>Completes the redemption once the member approved it. Shopify also gets a one-time discount code to apply to the order.</summary>
// // // // // // //     public async Task<RedemptionDto> ConfirmRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // // // //     {
// // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // // // // // //         string? code = null;
// // // // // // //         if (i.Provider == PosProvider.Shopify)
// // // // // // //         {
// // // // // // //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // // //             if (current.DiscountCode is null)
// // // // // // //             {
// // // // // // //                 var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");
// // // // // // //                 code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // // // // // //                 await _shopify.CreateDiscountCode(i.BaseUrl, token, code, current.DiscountAmount, DateTime.UtcNow.AddMinutes(30), ct);
// // // // // // //             }
// // // // // // //         }
// // // // // // //         return await _redemptions.ConfirmCore(id, i.BusinessId, code, ct);
// // // // // // //     }

// // // // // // //     /// <summary>
// // // // // // //     /// Shopify checkout flow. After the member approved in the app, this creates the one-time discount code and keeps the points on hold
// // // // // // //     /// (60 minutes). The points are spent only when Shopify says the order was paid with that code; if it is never paid, they return.
// // // // // // //     /// </summary>
// // // // // // //     public async Task<RedemptionDto> PrepareShopifyCode(string? apiKey, Guid id, CancellationToken ct)
// // // // // // //     {
// // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // //         if (i.Provider != PosProvider.Shopify) throw new BadRequestException("This call is only for Shopify connections.");
// // // // // // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // // // // // //         var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // // //         if (current.DiscountCode is not null) return current;   // a retry: hand back the same code
// // // // // // //         var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");

// // // // // // //         var code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // // // // // //         var now = DateTime.UtcNow;
// // // // // // //         var r = await _db.Redemptions.FirstAsync(x => x.Id == id && x.BusinessId == i.BusinessId, ct);
// // // // // // //         r.DiscountCode = code;
// // // // // // //         r.HoldExpiresAt = now.AddMinutes(OnlineRedemptionService.HoldMinutes);
// // // // // // //         await _db.SaveChangesAsync(ct);
// // // // // // //         try
// // // // // // //         {
// // // // // // //             await _shopify.CreateDiscountCode(i.BaseUrl, token, code, r.DiscountAmount, now.AddMinutes(OnlineRedemptionService.CodeMinutes), ct);
// // // // // // //         }
// // // // // // //         catch
// // // // // // //         {
// // // // // // //             r.DiscountCode = null;
// // // // // // //             await _db.SaveChangesAsync(ct);
// // // // // // //             await _redemptions.CancelCore(id, i.BusinessId, ct);   // no code could be made: give the points back
// // // // // // //             throw;
// // // // // // //         }
// // // // // // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // // //     }

// // // // // // //     public async Task<RedemptionDto> CancelRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // // // //     {
// // // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // // //         return await _redemptions.CancelCore(id, i.BusinessId, ct);
// // // // // // //     }

// // // // // // //     // ------------------------------------------------------------------ Shopify webhook (orders/paid)

// // // // // // //     public async Task<WebhookResultDto> ShopifyOrderPaid(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // // // //     {
// // // // // // //         var shop = (shopDomain ?? "").Trim().ToLowerInvariant();
// // // // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Provider == PosProvider.Shopify && x.IsActive && x.BaseUrl == shop, ct)
// // // // // // //                 ?? throw new UnauthorizedException("Unknown shop.");
// // // // // // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");

// // // // // // //         byte[] sent;
// // // // // // //         try { sent = Convert.FromBase64String(hmacHeader ?? ""); } catch (FormatException) { throw new UnauthorizedException("Bad signature."); }
// // // // // // //         var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
// // // // // // //         if (!CryptographicOperations.FixedTimeEquals(sent, expected)) throw new UnauthorizedException("Bad signature.");

// // // // // // //         using var doc = JsonDocument.Parse(body);
// // // // // // //         var o = doc.RootElement;
// // // // // // //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// // // // // // //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");

// // // // // // //         // A Maskhur points code used on this order? Then spend the held points. This never blocks earning below.
// // // // // // //         string? redeemNote = null;
// // // // // // //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// // // // // // //             redeemNote = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);

// // // // // // //         var currency = Text(o, "currency") ?? "KWD";
// // // // // // //         if (!currency.Equals("KWD", StringComparison.OrdinalIgnoreCase)) return Skipped($"Order is in {currency}; only KWD earns points.");

// // // // // // //         // Who bought? A Maskhur card number saved on the order, else the customer's phone number.
// // // // // // //         Member? member = null;
// // // // // // //         var candidates = new List<MemberLookupDto>();
// // // // // // //         if (o.TryGetProperty("note_attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
// // // // // // //             foreach (var a in attrs.EnumerateArray())
// // // // // // //             {
// // // // // // //                 var n = Text(a, "name")?.ToLowerInvariant();
// // // // // // //                 if (n is "maskhur_barcode" or "maskhur" or "membership" or "membership_number") candidates.Add(new MemberLookupDto { Barcode = Text(a, "value") });
// // // // // // //             }
// // // // // // //         foreach (var phone in new[] { Nested(o, "customer", "phone"), Text(o, "phone"), Nested(o, "billing_address", "phone"), Nested(o, "shipping_address", "phone") })
// // // // // // //             if (!string.IsNullOrWhiteSpace(phone)) candidates.Add(new MemberLookupDto { PhoneNumber = phone });
// // // // // // //         foreach (var c in candidates)
// // // // // // //         {
// // // // // // //             try { member = await _earning.ResolveMemberAsync(c, false, ct); break; }
// // // // // // //             catch (AppException) { /* try the next way of identifying the customer */ }
// // // // // // //         }
// // // // // // //         if (member is null) return Skipped("No Maskhur member matched this order (no card number or known phone).");

// // // // // // //         var lines = new List<EarnLineInput>();
// // // // // // //         if (o.TryGetProperty("line_items", out var items) && items.ValueKind == JsonValueKind.Array)
// // // // // // //             foreach (var l in items.EnumerateArray())
// // // // // // //             {
// // // // // // //                 var qty = Number(l, "quantity"); if (qty <= 0) qty = 1;
// // // // // // //                 var amount = Number(l, "price") * qty - Number(l, "total_discount");
// // // // // // //                 if (amount <= 0) continue;
// // // // // // //                 lines.Add(new EarnLineInput { ProductCode = Text(l, "sku"), Name = Text(l, "name") ?? Text(l, "title"), Quantity = qty, LineAmount = amount });
// // // // // // //             }
// // // // // // //         if (lines.Count == 0) return Skipped("The order has no paid lines.");

// // // // // // //         var tx = await ProcessSale(i, member, orderId, Text(o, "name"), ParseDate(Text(o, "processed_at") ?? Text(o, "created_at")), Number(o, "total_price"), currency, lines, null, ct);
// // // // // // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded." + (redeemNote is null ? "" : " " + redeemNote), Transaction = tx };
// // // // // // //     }

// // // // // // //     // ------------------------------------------------------------------ Odoo webhook (order paid)

// // // // // // //     public async Task<WebhookResultDto> OdooOrderPaid(Guid integrationId, string? secretHeader, JsonElement body, CancellationToken ct)
// // // // // // //     {
// // // // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == integrationId && x.Provider == PosProvider.Odoo && x.IsActive, ct)
// // // // // // //                 ?? throw new UnauthorizedException("Unknown connection.");
// // // // // // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");
// // // // // // //         var a = Encoding.UTF8.GetBytes(secret);
// // // // // // //         var b = Encoding.UTF8.GetBytes(secretHeader ?? "");
// // // // // // //         if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b)) throw new UnauthorizedException("Bad secret.");

// // // // // // //         var orderId = 0;
// // // // // // //         if (body.ValueKind != JsonValueKind.Object || !(TryInt(body, "id", out orderId) || TryInt(body, "_id", out orderId)))
// // // // // // //             return Skipped("The webhook body has no order id.");

// // // // // // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Odoo API key is missing. Edit the connection.");
// // // // // // //         var order = await _odoo.GetPosOrder(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, orderId, ct);
// // // // // // //         if (order is null) return Skipped("Order not found in Odoo.");
// // // // // // //         if (order.State is not ("paid" or "done" or "invoiced")) return Skipped($"Order is '{order.State}', not paid yet.");
// // // // // // //         if (order.Total <= 0 || order.Lines.Any(l => l.Quantity < 0)) return Skipped("Returns and refunds are not handled by the webhook.");

// // // // // // //         Member? member = null;
// // // // // // //         var tries = new List<MemberLookupDto>();
// // // // // // //         if (!string.IsNullOrWhiteSpace(order.PartnerBarcode)) tries.Add(new MemberLookupDto { Barcode = order.PartnerBarcode });
// // // // // // //         if (!string.IsNullOrWhiteSpace(order.PartnerPhone)) tries.Add(new MemberLookupDto { PhoneNumber = order.PartnerPhone });
// // // // // // //         foreach (var t in tries)
// // // // // // //         {
// // // // // // //             try { member = await _earning.ResolveMemberAsync(t, false, ct); break; }
// // // // // // //             catch (AppException) { }
// // // // // // //         }
// // // // // // //         if (member is null) return Skipped("No Maskhur member matched the customer on this order. Put the card number in the customer's Barcode field in Odoo.");

// // // // // // //         var lines = order.Lines.Where(l => l.Total > 0)
// // // // // // //             .Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.Total }).ToList();
// // // // // // //         var tx = await ProcessSale(i, member, orderId.ToString(CultureInfo.InvariantCulture), order.Reference, order.At, order.Total, "KWD", lines, null, ct);
// // // // // // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded.", Transaction = tx };
// // // // // // //     }

// // // // // // //     // ------------------------------------------------------------------ small JSON helpers

// // // // // // //     private static WebhookResultDto Skipped(string why) => new() { Processed = false, Message = why };

// // // // // // //     private static string? Text(JsonElement e, string name) =>
// // // // // // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

// // // // // // //     private static string? Nested(JsonElement e, string parent, string name) =>
// // // // // // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? Text(p, name) : null;

// // // // // // //     /// <summary>Shopify sends money as strings ("12.500"); Odoo as numbers.</summary>
// // // // // // //     private static decimal Number(JsonElement e, string name)
// // // // // // //     {
// // // // // // //         if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return 0m;
// // // // // // //         if (v.ValueKind == JsonValueKind.Number) return v.GetDecimal();
// // // // // // //         return v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
// // // // // // //     }

// // // // // // //     private static bool TryInt(JsonElement e, string name, out int value)
// // // // // // //     {
// // // // // // //         value = 0;
// // // // // // //         return e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out value);
// // // // // // //     }

// // // // // // //     private static DateTime? ParseDate(string? s) =>
// // // // // // //         DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
// // // // // // // }

// // // // // // using System.Globalization;
// // // // // // using System.Security.Cryptography;
// // // // // // using System.Text;
// // // // // // using System.Text.Json;
// // // // // // using Maskhur.Api.Common;
// // // // // // using Maskhur.Api.Data;
// // // // // // using Maskhur.Api.Helpers;
// // // // // // using Maskhur.Api.Modules.Earning.Dtos;
// // // // // // using Maskhur.Api.Modules.Earning.Services;
// // // // // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // // // // using Maskhur.Api.Modules.Integrations.Models;
// // // // // // using Maskhur.Api.Modules.Loyalty.Services;
// // // // // // using Maskhur.Api.Modules.Members.Models;
// // // // // // using Maskhur.Api.Modules.Redemptions.Dtos;
// // // // // // using Maskhur.Api.Modules.Redemptions.Services;
// // // // // // using Maskhur.Api.Modules.Refunds.Dtos;
// // // // // // using Maskhur.Api.Modules.Refunds.Services;
// // // // // // using Microsoft.EntityFrameworkCore;

// // // // // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // // // // /// <summary>
// // // // // // /// What Odoo and Shopify call. Two ways in: (1) the REST endpoints with an API key, for a POS screen or script that wants to
// // // // // // /// scan a card, show points and redeem; (2) webhooks that report a paid order so points are awarded without anyone clicking.
// // // // // // /// Both end in the same earning and redeeming code the Maskhur counter uses, so the rules never differ between systems.
// // // // // // /// </summary>
// // // // // // public class PosApiService
// // // // // // {
// // // // // //     private readonly AppDbContext _db;
// // // // // //     private readonly EarningService _earning;
// // // // // //     private readonly RedemptionsService _redemptions;
// // // // // //     private readonly SecretProtector _secrets;
// // // // // //     private readonly OdooClient _odoo;
// // // // // //     private readonly ShopifyClient _shopify;
// // // // // //     private readonly OnlineRedemptionService _online;
// // // // // //     private readonly RefundsService _refunds;

// // // // // //     public PosApiService(AppDbContext db, EarningService earning, RedemptionsService redemptions, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify, OnlineRedemptionService online, RefundsService refunds)
// // // // // //     {
// // // // // //         _db = db; _earning = earning; _redemptions = redemptions; _secrets = secrets; _odoo = odoo; _shopify = shopify; _online = online; _refunds = refunds;
// // // // // //     }

// // // // // //     // ------------------------------------------------------------------ API key

// // // // // //     public async Task<PosIntegration> Authenticate(string? apiKey, CancellationToken ct)
// // // // // //     {
// // // // // //         if (string.IsNullOrWhiteSpace(apiKey)) throw new UnauthorizedException("Send your API key in the X-Api-Key header.");
// // // // // //         var hash = TokenHelper.Sha256(apiKey.Trim());
// // // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.ApiKeyHash == hash, ct);
// // // // // //         if (i is null || !i.IsActive) throw new UnauthorizedException("The API key is not valid.");
// // // // // //         var businessActive = await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == i.BusinessId && b.IsActive, ct);
// // // // // //         if (!businessActive) throw new ForbiddenException("This business is switched off.");
// // // // // //         return i;
// // // // // //     }

// // // // // //     private static SaleSource SourceOf(PosIntegration i) => i.Provider == PosProvider.Odoo ? SaleSource.Odoo : SaleSource.Shopify;

// // // // // //     private async Task<Guid> ResolveBranch(PosIntegration i, Guid? requested, CancellationToken ct)
// // // // // //     {
// // // // // //         var id = requested ?? i.DefaultBranchId;
// // // // // //         if (id.HasValue)
// // // // // //         {
// // // // // //             if (!await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == id && b.BusinessId == i.BusinessId && b.IsActive, ct))
// // // // // //                 throw new BadRequestException("That branch is not an active branch of this business.");
// // // // // //             return id.Value;
// // // // // //         }
// // // // // //         var first = await _db.Branches.AsNoTracking().Where(b => b.BusinessId == i.BusinessId && b.IsActive).OrderBy(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
// // // // // //         return first ?? throw new BadRequestException("This business has no active branch. Create one first.");
// // // // // //     }

// // // // // //     // ------------------------------------------------------------------ REST: scan, earn, redeem

// // // // // //     /// <summary>Scan the card barcode: returns the name, card level, points and whether they can be redeemed.</summary>
// // // // // //     public async Task<MemberLookupResultDto> Lookup(string? apiKey, MemberLookupDto request, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // //         return await _earning.LookupMemberCore(i.BusinessId, request, ct);
// // // // // //     }

// // // // // //     public async Task<PosTransactionDto> Sale(string? apiKey, PosSaleRequestDto request, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.MemberBarcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // // // // //         return await ProcessSale(i, member, request.ExternalOrderId.Trim(), request.ReceiptNumber, request.TransactionTime, request.GrossAmount, request.Currency,
// // // // // //             request.Lines.Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category }).ToList(),
// // // // // //             request.BranchId, ct);
// // // // // //     }

// // // // // //     private async Task<PosTransactionDto> ProcessSale(PosIntegration i, Member member, string externalId, string? receipt, DateTime? at, decimal? gross, string? currency,
// // // // // //         List<EarnLineInput> lines, Guid? branchId, CancellationToken ct)
// // // // // //     {
// // // // // //         if (string.IsNullOrWhiteSpace(externalId)) throw new BadRequestException("ExternalOrderId is required.");
// // // // // //         var branch = await ResolveBranch(i, branchId, ct);
// // // // // //         var total = gross is > 0 ? gross.Value : lines.Sum(l => l.LineAmount);
// // // // // //         var source = SourceOf(i);
// // // // // //         var save = await _earning.RecordSaleAsync(new SaleCommand
// // // // // //         {
// // // // // //             BusinessId = i.BusinessId, BranchId = branch, PosIntegrationId = i.Id, Member = member, GrossAmount = total,
// // // // // //             Currency = string.IsNullOrWhiteSpace(currency) ? "KWD" : currency.Trim().ToUpperInvariant(),
// // // // // //             ReceiptNumber = string.IsNullOrWhiteSpace(receipt) ? externalId : receipt.Trim(), IdempotencyKey = $"{source}:{externalId}".ToLowerInvariant(),
// // // // // //             TransactionTime = at ?? DateTime.UtcNow, Source = source, ExternalReference = externalId, Lines = lines
// // // // // //         }, ct);
// // // // // //         return save;
// // // // // //     }

// // // // // //     public async Task<RedemptionDto> Redeem(string? apiKey, PosRedeemRequestDto request, string? idempotencyKey, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // //         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot hold the points twice.");
// // // // // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.Barcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // // // // //         var branch = await ResolveBranch(i, request.BranchId, ct);
// // // // // //         await _db.SaveChangesAsync(ct);   // stores that a QR token was used
// // // // // //         return await _redemptions.CreateHoldCore(i.BusinessId, branch, null, i.Id,
// // // // // //             new CreateRedemptionDto { BranchId = branch, MemberId = member.Id, Points = request.Points, BillAmount = request.BillAmount }, idempotencyKey, ct);
// // // // // //     }

// // // // // //     public async Task<RedemptionDto> GetRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // //     }

// // // // // //     /// <summary>Completes the redemption once the member approved it. Shopify also gets a one-time discount code to apply to the order.</summary>
// // // // // //     public async Task<RedemptionDto> ConfirmRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // // // // //         string? code = null;
// // // // // //         if (i.Provider == PosProvider.Shopify)
// // // // // //         {
// // // // // //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // //             if (current.DiscountCode is null)
// // // // // //             {
// // // // // //                 var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");
// // // // // //                 code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // // // // //                 await _shopify.CreateDiscountCode(i.BaseUrl, token, code, current.DiscountAmount, DateTime.UtcNow.AddMinutes(30), ct);
// // // // // //             }
// // // // // //         }
// // // // // //         return await _redemptions.ConfirmCore(id, i.BusinessId, code, ct);
// // // // // //     }

// // // // // //     /// <summary>
// // // // // //     /// Shopify checkout flow. After the member approved in the app, this creates the one-time discount code and keeps the points on hold
// // // // // //     /// (60 minutes). The points are spent only when Shopify says the order was paid with that code; if it is never paid, they return.
// // // // // //     /// </summary>
// // // // // //     public async Task<RedemptionDto> PrepareShopifyCode(string? apiKey, Guid id, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // //         if (i.Provider != PosProvider.Shopify) throw new BadRequestException("This call is only for Shopify connections.");
// // // // // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // // // // //         var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // //         if (current.DiscountCode is not null) return current;   // a retry: hand back the same code
// // // // // //         var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");

// // // // // //         var code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // // // // //         var now = DateTime.UtcNow;
// // // // // //         var r = await _db.Redemptions.FirstAsync(x => x.Id == id && x.BusinessId == i.BusinessId, ct);
// // // // // //         r.DiscountCode = code;
// // // // // //         r.HoldExpiresAt = now.AddMinutes(OnlineRedemptionService.HoldMinutes);
// // // // // //         await _db.SaveChangesAsync(ct);
// // // // // //         try
// // // // // //         {
// // // // // //             await _shopify.CreateDiscountCode(i.BaseUrl, token, code, r.DiscountAmount, now.AddMinutes(OnlineRedemptionService.CodeMinutes), ct, r.BillAmount);
// // // // // //         }
// // // // // //         catch
// // // // // //         {
// // // // // //             r.DiscountCode = null;
// // // // // //             await _db.SaveChangesAsync(ct);
// // // // // //             await _redemptions.CancelCore(id, i.BusinessId, ct);   // no code could be made: give the points back
// // // // // //             throw;
// // // // // //         }
// // // // // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // //     }

// // // // // //     public async Task<RedemptionDto> CancelRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await Authenticate(apiKey, ct);
// // // // // //         // If a Shopify code was already made, switch it off so it cannot be used after the points went back.
// // // // // //         if (i.Provider == PosProvider.Shopify)
// // // // // //         {
// // // // // //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // // //             var token = _secrets.Unprotect(i.CredentialProtected);
// // // // // //             if (current.DiscountCode is not null && current.Status == RedemptionStatus.Hold && token is not null)
// // // // // //                 await _shopify.DeactivateDiscountCode(i.BaseUrl, token, current.DiscountCode, ct);
// // // // // //         }
// // // // // //         return await _redemptions.CancelCore(id, i.BusinessId, ct);
// // // // // //     }

// // // // // //     // ------------------------------------------------------------------ Shopify webhook (orders/paid)

// // // // // //     /// <summary>Checks that a Shopify webhook really came from the connected shop (signature) and returns that connection.</summary>
// // // // // //     private async Task<PosIntegration> VerifyShopify(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // // //     {
// // // // // //         var shop = (shopDomain ?? "").Trim().ToLowerInvariant();
// // // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Provider == PosProvider.Shopify && x.IsActive && x.BaseUrl == shop, ct)
// // // // // //                 ?? throw new UnauthorizedException("Unknown shop.");
// // // // // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");

// // // // // //         byte[] sent;
// // // // // //         try { sent = Convert.FromBase64String(hmacHeader ?? ""); } catch (FormatException) { throw new UnauthorizedException("Bad signature."); }
// // // // // //         var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
// // // // // //         if (!CryptographicOperations.FixedTimeEquals(sent, expected)) throw new UnauthorizedException("Bad signature.");
// // // // // //         return i;
// // // // // //     }

// // // // // //     /// <summary>Shopify "Order creation": spends the held points when the order used a Maskhur code. This is what makes cash-on-delivery work, because such an order is only "paid" much later. Earning still happens on "paid".</summary>
// // // // // //     public async Task<WebhookResultDto> ShopifyOrderCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // // // // //         using var doc = JsonDocument.Parse(body);
// // // // // //         var o = doc.RootElement;
// // // // // //         if (!(o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)) return Skipped("No discount codes on this order.");
// // // // // //         var note = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
// // // // // //         return note is null ? Skipped("No held Maskhur code on this order.") : new WebhookResultDto { Processed = true, Message = note };
// // // // // //     }

// // // // // //     /// <summary>Shopify "Order cancellation": gives back the points the customer spent, and takes back the points the order earned.</summary>
// // // // // //     public async Task<WebhookResultDto> ShopifyOrderCancelled(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // // // // //         using var doc = JsonDocument.Parse(body);
// // // // // //         var o = doc.RootElement;
// // // // // //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// // // // // //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");
// // // // // //         var notes = new List<string>();
// // // // // //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// // // // // //         {
// // // // // //             var back = await _online.ReverseByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
// // // // // //             if (back is not null) notes.Add(back);
// // // // // //         }
// // // // // //         try
// // // // // //         {
// // // // // //             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
// // // // // //                 new RefundRequestDto { Type = RefundType.Full, Reason = "Order cancelled in Shopify" }, "shopify-cancel:" + orderId, ct);
// // // // // //             if (refund is not null) notes.Add($"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : "."));
// // // // // //         }
// // // // // //         catch (AppException e) { notes.Add(e.Message); }
// // // // // //         return notes.Count == 0 ? Skipped("Nothing to reverse for this order.") : new WebhookResultDto { Processed = true, Message = string.Join(" ", notes) };
// // // // // //     }

// // // // // //     /// <summary>Shopify "Refund creation": takes back the earned points in proportion to the refunded amount.</summary>
// // // // // //     public async Task<WebhookResultDto> ShopifyRefundCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // // // // //         using var doc = JsonDocument.Parse(body);
// // // // // //         var o = doc.RootElement;
// // // // // //         var refundId = o.TryGetProperty("id", out var rid) ? rid.ToString() : null;
// // // // // //         var orderId = o.TryGetProperty("order_id", out var oid) ? oid.ToString() : null;
// // // // // //         if (string.IsNullOrEmpty(refundId) || string.IsNullOrEmpty(orderId)) return Skipped("No refund or order id.");

// // // // // //         decimal amount = 0;
// // // // // //         if (o.TryGetProperty("refund_line_items", out var rli) && rli.ValueKind == JsonValueKind.Array)
// // // // // //             foreach (var l in rli.EnumerateArray()) amount += Number(l, "subtotal");
// // // // // //         if (amount <= 0 && o.TryGetProperty("transactions", out var trs) && trs.ValueKind == JsonValueKind.Array)
// // // // // //             foreach (var t in trs.EnumerateArray()) if ((Text(t, "kind") ?? "").Equals("refund", StringComparison.OrdinalIgnoreCase)) amount += Number(t, "amount");
// // // // // //         if (amount <= 0) return Skipped("This refund has no amount.");
// // // // // //         try
// // // // // //         {
// // // // // //             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
// // // // // //                 new RefundRequestDto { Type = RefundType.Partial, Amount = amount, Reason = "Refund " + refundId + " in Shopify" }, "shopify-refund:" + refundId, ct);
// // // // // //             if (refund is null) return Skipped("No points were earned on this order.");
// // // // // //             return new WebhookResultDto { Processed = true, Message = $"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : ".") };
// // // // // //         }
// // // // // //         catch (AppException e) { return Skipped(e.Message); }
// // // // // //     }

// // // // // //     public async Task<WebhookResultDto> ShopifyOrderPaid(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);

// // // // // //         using var doc = JsonDocument.Parse(body);
// // // // // //         var o = doc.RootElement;
// // // // // //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// // // // // //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");

// // // // // //         // A Maskhur points code used on this order? Then spend the held points. This never blocks earning below.
// // // // // //         string? redeemNote = null;
// // // // // //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// // // // // //             redeemNote = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);

// // // // // //         var currency = Text(o, "currency") ?? "KWD";
// // // // // //         if (!currency.Equals("KWD", StringComparison.OrdinalIgnoreCase)) return Skipped($"Order is in {currency}; only KWD earns points.");

// // // // // //         // Who bought? A Maskhur card number saved on the order, else the customer's phone number.
// // // // // //         Member? member = null;
// // // // // //         var candidates = new List<MemberLookupDto>();
// // // // // //         if (o.TryGetProperty("note_attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
// // // // // //             foreach (var a in attrs.EnumerateArray())
// // // // // //             {
// // // // // //                 var n = Text(a, "name")?.ToLowerInvariant();
// // // // // //                 if (n is "maskhur_barcode" or "maskhur" or "membership" or "membership_number") candidates.Add(new MemberLookupDto { Barcode = Text(a, "value") });
// // // // // //             }
// // // // // //         foreach (var phone in new[] { Nested(o, "customer", "phone"), Text(o, "phone"), Nested(o, "billing_address", "phone"), Nested(o, "shipping_address", "phone") })
// // // // // //             if (!string.IsNullOrWhiteSpace(phone)) candidates.Add(new MemberLookupDto { PhoneNumber = phone });
// // // // // //         foreach (var c in candidates)
// // // // // //         {
// // // // // //             try { member = await _earning.ResolveMemberAsync(c, false, ct); break; }
// // // // // //             catch (AppException) { /* try the next way of identifying the customer */ }
// // // // // //         }
// // // // // //         if (member is null) return Skipped("No Maskhur member matched this order (no card number or known phone).");

// // // // // //         var lines = new List<EarnLineInput>();
// // // // // //         if (o.TryGetProperty("line_items", out var items) && items.ValueKind == JsonValueKind.Array)
// // // // // //             foreach (var l in items.EnumerateArray())
// // // // // //             {
// // // // // //                 var qty = Number(l, "quantity"); if (qty <= 0) qty = 1;
// // // // // //                 var amount = Number(l, "price") * qty - Number(l, "total_discount");
// // // // // //                 if (amount <= 0) continue;
// // // // // //                 lines.Add(new EarnLineInput { ProductCode = Text(l, "sku"), Name = Text(l, "name") ?? Text(l, "title"), Quantity = qty, LineAmount = amount });
// // // // // //             }
// // // // // //         if (lines.Count == 0) return Skipped("The order has no paid lines.");

// // // // // //         var tx = await ProcessSale(i, member, orderId, Text(o, "name"), ParseDate(Text(o, "processed_at") ?? Text(o, "created_at")), Number(o, "total_price"), currency, lines, null, ct);
// // // // // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded." + (redeemNote is null ? "" : " " + redeemNote), Transaction = tx };
// // // // // //     }

// // // // // //     // ------------------------------------------------------------------ Odoo webhook (order paid)

// // // // // //     public async Task<WebhookResultDto> OdooOrderPaid(Guid integrationId, string? secretHeader, JsonElement body, CancellationToken ct)
// // // // // //     {
// // // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == integrationId && x.Provider == PosProvider.Odoo && x.IsActive, ct)
// // // // // //                 ?? throw new UnauthorizedException("Unknown connection.");
// // // // // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");
// // // // // //         var a = Encoding.UTF8.GetBytes(secret);
// // // // // //         var b = Encoding.UTF8.GetBytes(secretHeader ?? "");
// // // // // //         if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b)) throw new UnauthorizedException("Bad secret.");

// // // // // //         var orderId = 0;
// // // // // //         if (body.ValueKind != JsonValueKind.Object || !(TryInt(body, "id", out orderId) || TryInt(body, "_id", out orderId)))
// // // // // //             return Skipped("The webhook body has no order id.");

// // // // // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Odoo API key is missing. Edit the connection.");
// // // // // //         var order = await _odoo.GetPosOrder(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, orderId, ct);
// // // // // //         if (order is null) return Skipped("Order not found in Odoo.");
// // // // // //         if (order.State is not ("paid" or "done" or "invoiced")) return Skipped($"Order is '{order.State}', not paid yet.");
// // // // // //         if (order.Total <= 0 || order.Lines.Any(l => l.Quantity < 0)) return Skipped("Returns and refunds are not handled by the webhook.");

// // // // // //         Member? member = null;
// // // // // //         var tries = new List<MemberLookupDto>();
// // // // // //         if (!string.IsNullOrWhiteSpace(order.PartnerBarcode)) tries.Add(new MemberLookupDto { Barcode = order.PartnerBarcode });
// // // // // //         if (!string.IsNullOrWhiteSpace(order.PartnerPhone)) tries.Add(new MemberLookupDto { PhoneNumber = order.PartnerPhone });
// // // // // //         foreach (var t in tries)
// // // // // //         {
// // // // // //             try { member = await _earning.ResolveMemberAsync(t, false, ct); break; }
// // // // // //             catch (AppException) { }
// // // // // //         }
// // // // // //         if (member is null) return Skipped("No Maskhur member matched the customer on this order. Put the card number in the customer's Barcode field in Odoo.");

// // // // // //         var lines = order.Lines.Where(l => l.Total > 0)
// // // // // //             .Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.Total }).ToList();
// // // // // //         var tx = await ProcessSale(i, member, orderId.ToString(CultureInfo.InvariantCulture), order.Reference, order.At, order.Total, "KWD", lines, null, ct);
// // // // // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded.", Transaction = tx };
// // // // // //     }

// // // // // //     // ------------------------------------------------------------------ small JSON helpers

// // // // // //     private static WebhookResultDto Skipped(string why) => new() { Processed = false, Message = why };

// // // // // //     private static string? Text(JsonElement e, string name) =>
// // // // // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

// // // // // //     private static string? Nested(JsonElement e, string parent, string name) =>
// // // // // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? Text(p, name) : null;

// // // // // //     /// <summary>Shopify sends money as strings ("12.500"); Odoo as numbers.</summary>
// // // // // //     private static decimal Number(JsonElement e, string name)
// // // // // //     {
// // // // // //         if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return 0m;
// // // // // //         if (v.ValueKind == JsonValueKind.Number) return v.GetDecimal();
// // // // // //         return v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
// // // // // //     }

// // // // // //     private static bool TryInt(JsonElement e, string name, out int value)
// // // // // //     {
// // // // // //         value = 0;
// // // // // //         return e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out value);
// // // // // //     }

// // // // // //     private static DateTime? ParseDate(string? s) =>
// // // // // //         DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
// // // // // // }

// // // // // using System.Globalization;
// // // // // using System.Security.Cryptography;
// // // // // using System.Text;
// // // // // using System.Text.Json;
// // // // // using Maskhur.Api.Common;
// // // // // using Maskhur.Api.Data;
// // // // // using Maskhur.Api.Helpers;
// // // // // using Maskhur.Api.Modules.Earning.Dtos;
// // // // // using Maskhur.Api.Modules.Earning.Services;
// // // // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // // // using Maskhur.Api.Modules.Integrations.Models;
// // // // // using Maskhur.Api.Modules.Loyalty.Services;
// // // // // using Maskhur.Api.Modules.Members.Models;
// // // // // using Maskhur.Api.Modules.Redemptions.Dtos;
// // // // // using Maskhur.Api.Modules.Redemptions.Services;
// // // // // using Maskhur.Api.Modules.Refunds.Dtos;
// // // // // using Maskhur.Api.Modules.Refunds.Services;
// // // // // using Microsoft.EntityFrameworkCore;

// // // // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // // // /// <summary>
// // // // // /// What Odoo and Shopify call. Two ways in: (1) the REST endpoints with an API key, for a POS screen or script that wants to
// // // // // /// scan a card, show points and redeem; (2) webhooks that report a paid order so points are awarded without anyone clicking.
// // // // // /// Both end in the same earning and redeeming code the Maskhur counter uses, so the rules never differ between systems.
// // // // // /// </summary>
// // // // // public class PosApiService
// // // // // {
// // // // //     private readonly AppDbContext _db;
// // // // //     private readonly EarningService _earning;
// // // // //     private readonly RedemptionsService _redemptions;
// // // // //     private readonly SecretProtector _secrets;
// // // // //     private readonly OdooClient _odoo;
// // // // //     private readonly ShopifyClient _shopify;
// // // // //     private readonly OnlineRedemptionService _online;
// // // // //     private readonly RefundsService _refunds;

// // // // //     public PosApiService(AppDbContext db, EarningService earning, RedemptionsService redemptions, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify, OnlineRedemptionService online, RefundsService refunds)
// // // // //     {
// // // // //         _db = db; _earning = earning; _redemptions = redemptions; _secrets = secrets; _odoo = odoo; _shopify = shopify; _online = online; _refunds = refunds;
// // // // //     }

// // // // //     // ------------------------------------------------------------------ API key

// // // // //     public async Task<PosIntegration> Authenticate(string? apiKey, CancellationToken ct)
// // // // //     {
// // // // //         if (string.IsNullOrWhiteSpace(apiKey)) throw new UnauthorizedException("Send your API key in the X-Api-Key header.");
// // // // //         var hash = TokenHelper.Sha256(apiKey.Trim());
// // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.ApiKeyHash == hash, ct);
// // // // //         if (i is null || !i.IsActive) throw new UnauthorizedException("The API key is not valid.");
// // // // //         var businessActive = await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == i.BusinessId && b.IsActive, ct);
// // // // //         if (!businessActive) throw new ForbiddenException("This business is switched off.");
// // // // //         return i;
// // // // //     }

// // // // //     private static SaleSource SourceOf(PosIntegration i) => i.Provider == PosProvider.Odoo ? SaleSource.Odoo : SaleSource.Shopify;

// // // // //     private async Task<Guid> ResolveBranch(PosIntegration i, Guid? requested, CancellationToken ct)
// // // // //     {
// // // // //         var id = requested ?? i.DefaultBranchId;
// // // // //         if (id.HasValue)
// // // // //         {
// // // // //             if (!await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == id && b.BusinessId == i.BusinessId && b.IsActive, ct))
// // // // //                 throw new BadRequestException("That branch is not an active branch of this business.");
// // // // //             return id.Value;
// // // // //         }
// // // // //         var first = await _db.Branches.AsNoTracking().Where(b => b.BusinessId == i.BusinessId && b.IsActive).OrderBy(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
// // // // //         return first ?? throw new BadRequestException("This business has no active branch. Create one first.");
// // // // //     }

// // // // //     // ------------------------------------------------------------------ REST: scan, earn, redeem

// // // // //     /// <summary>Scan the card barcode: returns the name, card level, points and whether they can be redeemed.</summary>
// // // // //     public async Task<MemberLookupResultDto> Lookup(string? apiKey, MemberLookupDto request, CancellationToken ct)
// // // // //     {
// // // // //         var i = await Authenticate(apiKey, ct);
// // // // //         return await _earning.LookupMemberCore(i.BusinessId, request, ct);
// // // // //     }

// // // // //     public async Task<PosTransactionDto> Sale(string? apiKey, PosSaleRequestDto request, CancellationToken ct)
// // // // //     {
// // // // //         var i = await Authenticate(apiKey, ct);
// // // // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.MemberBarcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // // // //         return await ProcessSale(i, member, request.ExternalOrderId.Trim(), request.ReceiptNumber, request.TransactionTime, request.GrossAmount, request.Currency,
// // // // //             request.Lines.Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category }).ToList(),
// // // // //             request.BranchId, ct);
// // // // //     }

// // // // //     private async Task<PosTransactionDto> ProcessSale(PosIntegration i, Member member, string externalId, string? receipt, DateTime? at, decimal? gross, string? currency,
// // // // //         List<EarnLineInput> lines, Guid? branchId, CancellationToken ct)
// // // // //     {
// // // // //         if (string.IsNullOrWhiteSpace(externalId)) throw new BadRequestException("ExternalOrderId is required.");
// // // // //         var branch = await ResolveBranch(i, branchId, ct);
// // // // //         var total = gross is > 0 ? gross.Value : lines.Sum(l => l.LineAmount);
// // // // //         var source = SourceOf(i);
// // // // //         var save = await _earning.RecordSaleAsync(new SaleCommand
// // // // //         {
// // // // //             BusinessId = i.BusinessId, BranchId = branch, PosIntegrationId = i.Id, Member = member, GrossAmount = total,
// // // // //             Currency = string.IsNullOrWhiteSpace(currency) ? "KWD" : currency.Trim().ToUpperInvariant(),
// // // // //             ReceiptNumber = string.IsNullOrWhiteSpace(receipt) ? externalId : receipt.Trim(), IdempotencyKey = $"{source}:{externalId}".ToLowerInvariant(),
// // // // //             TransactionTime = at ?? DateTime.UtcNow, Source = source, ExternalReference = externalId, Lines = lines
// // // // //         }, ct);
// // // // //         return save;
// // // // //     }

// // // // //     public async Task<RedemptionDto> Redeem(string? apiKey, PosRedeemRequestDto request, string? idempotencyKey, CancellationToken ct)
// // // // //     {
// // // // //         var i = await Authenticate(apiKey, ct);
// // // // //         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot hold the points twice.");
// // // // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.Barcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // // // //         var branch = await ResolveBranch(i, request.BranchId, ct);
// // // // //         await _db.SaveChangesAsync(ct);   // stores that a QR token was used
// // // // //         return await _redemptions.CreateHoldCore(i.BusinessId, branch, null, i.Id,
// // // // //             new CreateRedemptionDto { BranchId = branch, MemberId = member.Id, Points = request.Points, BillAmount = request.BillAmount }, idempotencyKey, ct);
// // // // //     }

// // // // //     public async Task<RedemptionDto> GetRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // //     {
// // // // //         var i = await Authenticate(apiKey, ct);
// // // // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // //     }

// // // // //     /// <summary>Completes the redemption once the member approved it. Shopify also gets a one-time discount code to apply to the order.</summary>
// // // // //     public async Task<RedemptionDto> ConfirmRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // //     {
// // // // //         var i = await Authenticate(apiKey, ct);
// // // // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // // // //         string? code = null;
// // // // //         if (i.Provider == PosProvider.Shopify)
// // // // //         {
// // // // //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // //             if (current.DiscountCode is null)
// // // // //             {
// // // // //                 var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");
// // // // //                 code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // // // //                 await _shopify.CreateDiscountCode(i.BaseUrl, token, code, current.DiscountAmount, DateTime.UtcNow.AddMinutes(30), ct);
// // // // //             }
// // // // //         }
// // // // //         return await _redemptions.ConfirmCore(id, i.BusinessId, code, ct);
// // // // //     }

// // // // //     /// <summary>
// // // // //     /// Shopify checkout flow. After the member approved in the app, this creates the one-time discount code and keeps the points on hold
// // // // //     /// (60 minutes). The points are spent only when Shopify says the order was paid with that code; if it is never paid, they return.
// // // // //     /// </summary>
// // // // //     public async Task<RedemptionDto> PrepareShopifyCode(string? apiKey, Guid id, CancellationToken ct)
// // // // //     {
// // // // //         var i = await Authenticate(apiKey, ct);
// // // // //         if (i.Provider != PosProvider.Shopify) throw new BadRequestException("This call is only for Shopify connections.");
// // // // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // // // //         var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // //         if (current.DiscountCode is not null) return current;   // a retry: hand back the same code
// // // // //         var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");

// // // // //         var code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // // // //         var now = DateTime.UtcNow;
// // // // //         var r = await _db.Redemptions.FirstAsync(x => x.Id == id && x.BusinessId == i.BusinessId, ct);
// // // // //         r.DiscountCode = code;
// // // // //         r.HoldExpiresAt = now.AddMinutes(OnlineRedemptionService.HoldMinutes);
// // // // //         await _db.SaveChangesAsync(ct);
// // // // //         try
// // // // //         {
// // // // //             await _shopify.CreateDiscountCode(i.BaseUrl, token, code, r.DiscountAmount, now.AddMinutes(OnlineRedemptionService.CodeMinutes), ct, r.BillAmount);
// // // // //         }
// // // // //         catch
// // // // //         {
// // // // //             r.DiscountCode = null;
// // // // //             await _db.SaveChangesAsync(ct);
// // // // //             await _redemptions.CancelCore(id, i.BusinessId, ct);   // no code could be made: give the points back
// // // // //             throw;
// // // // //         }
// // // // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // //     }

// // // // //     public async Task<RedemptionDto> CancelRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // // //     {
// // // // //         var i = await Authenticate(apiKey, ct);
// // // // //         // If a Shopify code was already made, switch it off so it cannot be used after the points went back.
// // // // //         if (i.Provider == PosProvider.Shopify)
// // // // //         {
// // // // //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // // //             var token = _secrets.Unprotect(i.CredentialProtected);
// // // // //             if (current.DiscountCode is not null && current.Status == RedemptionStatus.Hold && token is not null)
// // // // //                 await _shopify.DeactivateDiscountCode(i.BaseUrl, token, current.DiscountCode, ct);
// // // // //         }
// // // // //         return await _redemptions.CancelCore(id, i.BusinessId, ct);
// // // // //     }

// // // // //     // ------------------------------------------------------------------ Shopify webhook (orders/paid)

// // // // //     /// <summary>Checks that a Shopify webhook really came from the connected shop (signature) and returns that connection.</summary>
// // // // //     private async Task<PosIntegration> VerifyShopify(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // //     {
// // // // //         var shop = (shopDomain ?? "").Trim().ToLowerInvariant();
// // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Provider == PosProvider.Shopify && x.IsActive && x.BaseUrl == shop, ct)
// // // // //                 ?? throw new UnauthorizedException("Unknown shop.");
// // // // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");

// // // // //         byte[] sent;
// // // // //         try { sent = Convert.FromBase64String(hmacHeader ?? ""); } catch (FormatException) { throw new UnauthorizedException("Bad signature."); }
// // // // //         var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
// // // // //         if (!CryptographicOperations.FixedTimeEquals(sent, expected)) throw new UnauthorizedException("Bad signature.");
// // // // //         return i;
// // // // //     }

// // // // //     /// <summary>Shopify "Order creation": spends the held points when the order used a Maskhur code. This is what makes cash-on-delivery work, because such an order is only "paid" much later. Earning still happens on "paid".</summary>
// // // // //     public async Task<WebhookResultDto> ShopifyOrderCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // //     {
// // // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // // // //         using var doc = JsonDocument.Parse(body);
// // // // //         var o = doc.RootElement;
// // // // //         await LowerStock(i.BusinessId, o, ct);   // keeps the stock numbers in the portal up to date between imports
// // // // //         if (!(o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)) return Skipped("No discount codes on this order.");
// // // // //         var note = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
// // // // //         return note is null ? Skipped("No held Maskhur code on this order.") : new WebhookResultDto { Processed = true, Message = note };
// // // // //     }

// // // // //     /// <summary>Takes the ordered pieces off the saved stock of each product. Only a display number: the shop stays the master, and the next import corrects it. Never fails the webhook.</summary>
// // // // //     private async Task LowerStock(Guid businessId, JsonElement order, CancellationToken ct)
// // // // //     {
// // // // //         try
// // // // //         {
// // // // //             if (!order.TryGetProperty("line_items", out var items) || items.ValueKind != JsonValueKind.Array) return;
// // // // //             var ordered = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
// // // // //             foreach (var l in items.EnumerateArray())
// // // // //             {
// // // // //                 var sku = Text(l, "sku")?.Trim();
// // // // //                 var q = (int)Number(l, "quantity");
// // // // //                 if (string.IsNullOrEmpty(sku) || q <= 0) continue;
// // // // //                 ordered[sku] = ordered.GetValueOrDefault(sku) + q;
// // // // //             }
// // // // //             if (ordered.Count == 0) return;
// // // // //             var codes = ordered.Keys.ToList();
// // // // //             var products = await _db.LoyaltyProducts.Where(p => p.BusinessId == businessId && p.StockQuantity != null && codes.Contains(p.ProductCode)).ToListAsync(ct);
// // // // //             foreach (var p in products) p.StockQuantity = Math.Max(0, p.StockQuantity!.Value - ordered[p.ProductCode]);
// // // // //             if (products.Count > 0) await _db.SaveChangesAsync(ct);
// // // // //         }
// // // // //         catch (Exception) { /* a display number must never stop an order from being processed */ }
// // // // //     }

// // // // //     /// <summary>Shopify "Order cancellation": gives back the points the customer spent, and takes back the points the order earned.</summary>
// // // // //     public async Task<WebhookResultDto> ShopifyOrderCancelled(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // //     {
// // // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // // // //         using var doc = JsonDocument.Parse(body);
// // // // //         var o = doc.RootElement;
// // // // //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// // // // //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");
// // // // //         var notes = new List<string>();
// // // // //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// // // // //         {
// // // // //             var back = await _online.ReverseByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
// // // // //             if (back is not null) notes.Add(back);
// // // // //         }
// // // // //         try
// // // // //         {
// // // // //             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
// // // // //                 new RefundRequestDto { Type = RefundType.Full, Reason = "Order cancelled in Shopify" }, "shopify-cancel:" + orderId, ct);
// // // // //             if (refund is not null) notes.Add($"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : "."));
// // // // //         }
// // // // //         catch (AppException e) { notes.Add(e.Message); }
// // // // //         return notes.Count == 0 ? Skipped("Nothing to reverse for this order.") : new WebhookResultDto { Processed = true, Message = string.Join(" ", notes) };
// // // // //     }

// // // // //     /// <summary>Shopify "Refund creation": takes back the earned points in proportion to the refunded amount.</summary>
// // // // //     public async Task<WebhookResultDto> ShopifyRefundCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // //     {
// // // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // // // //         using var doc = JsonDocument.Parse(body);
// // // // //         var o = doc.RootElement;
// // // // //         var refundId = o.TryGetProperty("id", out var rid) ? rid.ToString() : null;
// // // // //         var orderId = o.TryGetProperty("order_id", out var oid) ? oid.ToString() : null;
// // // // //         if (string.IsNullOrEmpty(refundId) || string.IsNullOrEmpty(orderId)) return Skipped("No refund or order id.");

// // // // //         decimal amount = 0;
// // // // //         if (o.TryGetProperty("refund_line_items", out var rli) && rli.ValueKind == JsonValueKind.Array)
// // // // //             foreach (var l in rli.EnumerateArray()) amount += Number(l, "subtotal");
// // // // //         if (amount <= 0 && o.TryGetProperty("transactions", out var trs) && trs.ValueKind == JsonValueKind.Array)
// // // // //             foreach (var t in trs.EnumerateArray()) if ((Text(t, "kind") ?? "").Equals("refund", StringComparison.OrdinalIgnoreCase)) amount += Number(t, "amount");
// // // // //         if (amount <= 0) return Skipped("This refund has no amount.");
// // // // //         try
// // // // //         {
// // // // //             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
// // // // //                 new RefundRequestDto { Type = RefundType.Partial, Amount = amount, Reason = "Refund " + refundId + " in Shopify" }, "shopify-refund:" + refundId, ct);
// // // // //             if (refund is null) return Skipped("No points were earned on this order.");
// // // // //             return new WebhookResultDto { Processed = true, Message = $"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : ".") };
// // // // //         }
// // // // //         catch (AppException e) { return Skipped(e.Message); }
// // // // //     }

// // // // //     public async Task<WebhookResultDto> ShopifyOrderPaid(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // // //     {
// // // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);

// // // // //         using var doc = JsonDocument.Parse(body);
// // // // //         var o = doc.RootElement;
// // // // //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// // // // //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");

// // // // //         // A Maskhur points code used on this order? Then spend the held points. This never blocks earning below.
// // // // //         string? redeemNote = null;
// // // // //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// // // // //             redeemNote = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);

// // // // //         var currency = Text(o, "currency") ?? "KWD";
// // // // //         if (!currency.Equals("KWD", StringComparison.OrdinalIgnoreCase)) return Skipped($"Order is in {currency}; only KWD earns points.");

// // // // //         // Who bought? A Maskhur card number saved on the order, else the customer's phone number.
// // // // //         Member? member = null;
// // // // //         var candidates = new List<MemberLookupDto>();
// // // // //         if (o.TryGetProperty("note_attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
// // // // //             foreach (var a in attrs.EnumerateArray())
// // // // //             {
// // // // //                 var n = Text(a, "name")?.ToLowerInvariant();
// // // // //                 if (n is "maskhur_barcode" or "maskhur" or "membership" or "membership_number") candidates.Add(new MemberLookupDto { Barcode = Text(a, "value") });
// // // // //             }
// // // // //         foreach (var phone in new[] { Nested(o, "customer", "phone"), Text(o, "phone"), Nested(o, "billing_address", "phone"), Nested(o, "shipping_address", "phone") })
// // // // //             if (!string.IsNullOrWhiteSpace(phone)) candidates.Add(new MemberLookupDto { PhoneNumber = phone });
// // // // //         foreach (var c in candidates)
// // // // //         {
// // // // //             try { member = await _earning.ResolveMemberAsync(c, false, ct); break; }
// // // // //             catch (AppException) { /* try the next way of identifying the customer */ }
// // // // //         }
// // // // //         if (member is null) return Skipped("No Maskhur member matched this order (no card number or known phone).");

// // // // //         var lines = new List<EarnLineInput>();
// // // // //         if (o.TryGetProperty("line_items", out var items) && items.ValueKind == JsonValueKind.Array)
// // // // //             foreach (var l in items.EnumerateArray())
// // // // //             {
// // // // //                 var qty = Number(l, "quantity"); if (qty <= 0) qty = 1;
// // // // //                 var amount = Number(l, "price") * qty - Number(l, "total_discount");
// // // // //                 if (amount <= 0) continue;
// // // // //                 lines.Add(new EarnLineInput { ProductCode = Text(l, "sku"), Name = Text(l, "name") ?? Text(l, "title"), Quantity = qty, LineAmount = amount });
// // // // //             }
// // // // //         if (lines.Count == 0) return Skipped("The order has no paid lines.");

// // // // //         var tx = await ProcessSale(i, member, orderId, Text(o, "name"), ParseDate(Text(o, "processed_at") ?? Text(o, "created_at")), Number(o, "total_price"), currency, lines, null, ct);
// // // // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded." + (redeemNote is null ? "" : " " + redeemNote), Transaction = tx };
// // // // //     }

// // // // //     // ------------------------------------------------------------------ Odoo webhook (order paid)

// // // // //     public async Task<WebhookResultDto> OdooOrderPaid(Guid integrationId, string? secretHeader, JsonElement body, CancellationToken ct)
// // // // //     {
// // // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == integrationId && x.Provider == PosProvider.Odoo && x.IsActive, ct)
// // // // //                 ?? throw new UnauthorizedException("Unknown connection.");
// // // // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");
// // // // //         var a = Encoding.UTF8.GetBytes(secret);
// // // // //         var b = Encoding.UTF8.GetBytes(secretHeader ?? "");
// // // // //         if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b)) throw new UnauthorizedException("Bad secret.");

// // // // //         var orderId = 0;
// // // // //         if (body.ValueKind != JsonValueKind.Object || !(TryInt(body, "id", out orderId) || TryInt(body, "_id", out orderId)))
// // // // //             return Skipped("The webhook body has no order id.");

// // // // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Odoo API key is missing. Edit the connection.");
// // // // //         var order = await _odoo.GetPosOrder(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, orderId, ct);
// // // // //         if (order is null) return Skipped("Order not found in Odoo.");
// // // // //         if (order.State is not ("paid" or "done" or "invoiced")) return Skipped($"Order is '{order.State}', not paid yet.");
// // // // //         if (order.Total <= 0 || order.Lines.Any(l => l.Quantity < 0)) return Skipped("Returns and refunds are not handled by the webhook.");

// // // // //         Member? member = null;
// // // // //         var tries = new List<MemberLookupDto>();
// // // // //         if (!string.IsNullOrWhiteSpace(order.PartnerBarcode)) tries.Add(new MemberLookupDto { Barcode = order.PartnerBarcode });
// // // // //         if (!string.IsNullOrWhiteSpace(order.PartnerPhone)) tries.Add(new MemberLookupDto { PhoneNumber = order.PartnerPhone });
// // // // //         foreach (var t in tries)
// // // // //         {
// // // // //             try { member = await _earning.ResolveMemberAsync(t, false, ct); break; }
// // // // //             catch (AppException) { }
// // // // //         }
// // // // //         if (member is null) return Skipped("No Maskhur member matched the customer on this order. Put the card number in the customer's Barcode field in Odoo.");

// // // // //         var lines = order.Lines.Where(l => l.Total > 0)
// // // // //             .Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.Total }).ToList();
// // // // //         var tx = await ProcessSale(i, member, orderId.ToString(CultureInfo.InvariantCulture), order.Reference, order.At, order.Total, "KWD", lines, null, ct);
// // // // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded.", Transaction = tx };
// // // // //     }

// // // // //     // ------------------------------------------------------------------ small JSON helpers

// // // // //     private static WebhookResultDto Skipped(string why) => new() { Processed = false, Message = why };

// // // // //     private static string? Text(JsonElement e, string name) =>
// // // // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

// // // // //     private static string? Nested(JsonElement e, string parent, string name) =>
// // // // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? Text(p, name) : null;

// // // // //     /// <summary>Shopify sends money as strings ("12.500"); Odoo as numbers.</summary>
// // // // //     private static decimal Number(JsonElement e, string name)
// // // // //     {
// // // // //         if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return 0m;
// // // // //         if (v.ValueKind == JsonValueKind.Number) return v.GetDecimal();
// // // // //         return v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
// // // // //     }

// // // // //     private static bool TryInt(JsonElement e, string name, out int value)
// // // // //     {
// // // // //         value = 0;
// // // // //         return e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out value);
// // // // //     }

// // // // //     private static DateTime? ParseDate(string? s) =>
// // // // //         DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
// // // // // }

// // // // using System.Globalization;
// // // // using System.Security.Cryptography;
// // // // using System.Text;
// // // // using System.Text.Json;
// // // // using Maskhur.Api.Common;
// // // // using Maskhur.Api.Data;
// // // // using Maskhur.Api.Helpers;
// // // // using Maskhur.Api.Modules.Earning.Dtos;
// // // // using Maskhur.Api.Modules.Earning.Services;
// // // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // // using Maskhur.Api.Modules.Integrations.Models;
// // // // using Maskhur.Api.Modules.Loyalty.Services;
// // // // using Maskhur.Api.Modules.Members.Models;
// // // // using Maskhur.Api.Modules.Redemptions.Dtos;
// // // // using Maskhur.Api.Modules.Redemptions.Services;
// // // // using Maskhur.Api.Modules.Refunds.Dtos;
// // // // using Maskhur.Api.Modules.Refunds.Services;
// // // // using Microsoft.EntityFrameworkCore;

// // // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // // /// <summary>
// // // // /// What Odoo and Shopify call. Two ways in: (1) the REST endpoints with an API key, for a POS screen or script that wants to
// // // // /// scan a card, show points and redeem; (2) webhooks that report a paid order so points are awarded without anyone clicking.
// // // // /// Both end in the same earning and redeeming code the Maskhur counter uses, so the rules never differ between systems.
// // // // /// </summary>
// // // // public class PosApiService
// // // // {
// // // //     private readonly AppDbContext _db;
// // // //     private readonly EarningService _earning;
// // // //     private readonly RedemptionsService _redemptions;
// // // //     private readonly SecretProtector _secrets;
// // // //     private readonly OdooClient _odoo;
// // // //     private readonly ShopifyClient _shopify;
// // // //     private readonly OnlineRedemptionService _online;
// // // //     private readonly RefundsService _refunds;

// // // //     public PosApiService(AppDbContext db, EarningService earning, RedemptionsService redemptions, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify, OnlineRedemptionService online, RefundsService refunds)
// // // //     {
// // // //         _db = db; _earning = earning; _redemptions = redemptions; _secrets = secrets; _odoo = odoo; _shopify = shopify; _online = online; _refunds = refunds;
// // // //     }

// // // //     // ------------------------------------------------------------------ API key

// // // //     public async Task<PosIntegration> Authenticate(string? apiKey, CancellationToken ct)
// // // //     {
// // // //         if (string.IsNullOrWhiteSpace(apiKey)) throw new UnauthorizedException("Send your API key in the X-Api-Key header.");
// // // //         var hash = TokenHelper.Sha256(apiKey.Trim());
// // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.ApiKeyHash == hash, ct);
// // // //         if (i is null || !i.IsActive) throw new UnauthorizedException("The API key is not valid.");
// // // //         var businessActive = await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == i.BusinessId && b.IsActive, ct);
// // // //         if (!businessActive) throw new ForbiddenException("This business is switched off.");
// // // //         return i;
// // // //     }

// // // //     private static SaleSource SourceOf(PosIntegration i) => i.Provider == PosProvider.Odoo ? SaleSource.Odoo : SaleSource.Shopify;

// // // //     private async Task<Guid> ResolveBranch(PosIntegration i, Guid? requested, CancellationToken ct)
// // // //     {
// // // //         var id = requested ?? i.DefaultBranchId;
// // // //         if (id.HasValue)
// // // //         {
// // // //             if (!await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == id && b.BusinessId == i.BusinessId && b.IsActive, ct))
// // // //                 throw new BadRequestException("That branch is not an active branch of this business.");
// // // //             return id.Value;
// // // //         }
// // // //         var first = await _db.Branches.AsNoTracking().Where(b => b.BusinessId == i.BusinessId && b.IsActive).OrderBy(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
// // // //         return first ?? throw new BadRequestException("This business has no active branch. Create one first.");
// // // //     }

// // // //     // ------------------------------------------------------------------ REST: scan, earn, redeem

// // // //     /// <summary>Scan the card barcode: returns the name, card level, points and whether they can be redeemed.</summary>
// // // //     public async Task<MemberLookupResultDto> Lookup(string? apiKey, MemberLookupDto request, CancellationToken ct)
// // // //     {
// // // //         var i = await Authenticate(apiKey, ct);
// // // //         return await _earning.LookupMemberCore(i.BusinessId, request, ct);
// // // //     }

// // // //     public async Task<PosTransactionDto> Sale(string? apiKey, PosSaleRequestDto request, CancellationToken ct)
// // // //     {
// // // //         var i = await Authenticate(apiKey, ct);
// // // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.MemberBarcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // // //         return await ProcessSale(i, member, request.ExternalOrderId.Trim(), request.ReceiptNumber, request.TransactionTime, request.GrossAmount, request.Currency,
// // // //             request.Lines.Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category }).ToList(),
// // // //             request.BranchId, ct);
// // // //     }

// // // //     private async Task<PosTransactionDto> ProcessSale(PosIntegration i, Member member, string externalId, string? receipt, DateTime? at, decimal? gross, string? currency,
// // // //         List<EarnLineInput> lines, Guid? branchId, CancellationToken ct)
// // // //     {
// // // //         if (string.IsNullOrWhiteSpace(externalId)) throw new BadRequestException("ExternalOrderId is required.");
// // // //         var branch = await ResolveBranch(i, branchId, ct);
// // // //         var total = gross is > 0 ? gross.Value : lines.Sum(l => l.LineAmount);
// // // //         var source = SourceOf(i);
// // // //         var save = await _earning.RecordSaleAsync(new SaleCommand
// // // //         {
// // // //             BusinessId = i.BusinessId, BranchId = branch, PosIntegrationId = i.Id, Member = member, GrossAmount = total,
// // // //             Currency = string.IsNullOrWhiteSpace(currency) ? "KWD" : currency.Trim().ToUpperInvariant(),
// // // //             ReceiptNumber = string.IsNullOrWhiteSpace(receipt) ? externalId : receipt.Trim(), IdempotencyKey = $"{source}:{externalId}".ToLowerInvariant(),
// // // //             TransactionTime = at ?? DateTime.UtcNow, Source = source, ExternalReference = externalId, Lines = lines
// // // //         }, ct);
// // // //         return save;
// // // //     }

// // // //     public async Task<RedemptionDto> Redeem(string? apiKey, PosRedeemRequestDto request, string? idempotencyKey, CancellationToken ct)
// // // //     {
// // // //         var i = await Authenticate(apiKey, ct);
// // // //         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot hold the points twice.");
// // // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.Barcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // // //         var branch = await ResolveBranch(i, request.BranchId, ct);
// // // //         await _db.SaveChangesAsync(ct);   // stores that a QR token was used
// // // //         return await _redemptions.CreateHoldCore(i.BusinessId, branch, null, i.Id,
// // // //             new CreateRedemptionDto { BranchId = branch, MemberId = member.Id, Points = request.Points, BillAmount = request.BillAmount }, idempotencyKey, ct);
// // // //     }

// // // //     public async Task<RedemptionDto> GetRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // //     {
// // // //         var i = await Authenticate(apiKey, ct);
// // // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // // //     }

// // // //     /// <summary>Completes the redemption once the member approved it. Shopify also gets a one-time discount code to apply to the order.</summary>
// // // //     public async Task<RedemptionDto> ConfirmRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // //     {
// // // //         var i = await Authenticate(apiKey, ct);
// // // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // // //         string? code = null;
// // // //         if (i.Provider == PosProvider.Shopify)
// // // //         {
// // // //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // //             if (current.DiscountCode is null)
// // // //             {
// // // //                 var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");
// // // //                 code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // // //                 await _shopify.CreateDiscountCode(i.BaseUrl, token, code, current.DiscountAmount, DateTime.UtcNow.AddMinutes(30), ct);
// // // //             }
// // // //         }
// // // //         return await _redemptions.ConfirmCore(id, i.BusinessId, code, ct);
// // // //     }

// // // //     /// <summary>
// // // //     /// Shopify checkout flow. After the member approved in the app, this creates the one-time discount code and keeps the points on hold
// // // //     /// (60 minutes). The points are spent only when Shopify says the order was paid with that code; if it is never paid, they return.
// // // //     /// </summary>
// // // //     public async Task<RedemptionDto> PrepareShopifyCode(string? apiKey, Guid id, CancellationToken ct)
// // // //     {
// // // //         var i = await Authenticate(apiKey, ct);
// // // //         if (i.Provider != PosProvider.Shopify) throw new BadRequestException("This call is only for Shopify connections.");
// // // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // // //         var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // //         if (current.DiscountCode is not null) return current;   // a retry: hand back the same code
// // // //         var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");

// // // //         var code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // // //         var now = DateTime.UtcNow;
// // // //         var r = await _db.Redemptions.FirstAsync(x => x.Id == id && x.BusinessId == i.BusinessId, ct);
// // // //         r.DiscountCode = code;
// // // //         r.HoldExpiresAt = now.AddMinutes(OnlineRedemptionService.HoldMinutes);
// // // //         await _db.SaveChangesAsync(ct);
// // // //         try
// // // //         {
// // // //             await _shopify.CreateDiscountCode(i.BaseUrl, token, code, r.DiscountAmount, now.AddMinutes(OnlineRedemptionService.CodeMinutes), ct, r.BillAmount);
// // // //         }
// // // //         catch
// // // //         {
// // // //             r.DiscountCode = null;
// // // //             await _db.SaveChangesAsync(ct);
// // // //             await _redemptions.CancelCore(id, i.BusinessId, ct);   // no code could be made: give the points back
// // // //             throw;
// // // //         }
// // // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // // //     }

// // // //     public async Task<RedemptionDto> CancelRedemption(string? apiKey, Guid id, CancellationToken ct)
// // // //     {
// // // //         var i = await Authenticate(apiKey, ct);
// // // //         // If a Shopify code was already made, switch it off so it cannot be used after the points went back.
// // // //         if (i.Provider == PosProvider.Shopify)
// // // //         {
// // // //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // // //             var token = _secrets.Unprotect(i.CredentialProtected);
// // // //             if (current.DiscountCode is not null && current.Status == RedemptionStatus.Hold)
// // // //             {
// // // //                 // The points must not come back while the code still works: if Shopify cannot switch it off now, keep everything as it is so the call can be repeated.
// // // //                 var off = token is not null && await _shopify.DeactivateDiscountCode(i.BaseUrl, token, current.DiscountCode, ct);
// // // //                 if (!off) throw new BadRequestException("The discount code could not be switched off in Shopify yet, so the points were not released. Please try cancelling again in a moment.");
// // // //             }
// // // //         }
// // // //         return await _redemptions.CancelCore(id, i.BusinessId, ct);
// // // //     }

// // // //     // ------------------------------------------------------------------ Shopify webhook (orders/paid)

// // // //     /// <summary>Checks that a Shopify webhook really came from the connected shop (signature) and returns that connection.</summary>
// // // //     private async Task<PosIntegration> VerifyShopify(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // //     {
// // // //         var shop = (shopDomain ?? "").Trim().ToLowerInvariant();
// // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Provider == PosProvider.Shopify && x.IsActive && x.BaseUrl == shop, ct)
// // // //                 ?? throw new UnauthorizedException("Unknown shop.");
// // // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");

// // // //         byte[] sent;
// // // //         try { sent = Convert.FromBase64String(hmacHeader ?? ""); } catch (FormatException) { throw new UnauthorizedException("Bad signature."); }
// // // //         var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
// // // //         if (!CryptographicOperations.FixedTimeEquals(sent, expected)) throw new UnauthorizedException("Bad signature.");
// // // //         return i;
// // // //     }

// // // //     /// <summary>Shopify "Order creation": spends the held points when the order used a Maskhur code. This is what makes cash-on-delivery work, because such an order is only "paid" much later. Earning still happens on "paid".</summary>
// // // //     public async Task<WebhookResultDto> ShopifyOrderCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // //     {
// // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // // //         using var doc = JsonDocument.Parse(body);
// // // //         var o = doc.RootElement;
// // // //         await LowerStock(i.BusinessId, o, ct);   // keeps the stock numbers in the portal up to date between imports
// // // //         if (!(o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)) return Skipped("No discount codes on this order.");
// // // //         var note = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
// // // //         return note is null ? Skipped("No held Maskhur code on this order.") : new WebhookResultDto { Processed = true, Message = note };
// // // //     }

// // // //     /// <summary>Takes the ordered pieces off the saved stock of each product. Only a display number: the shop stays the master, and the next import corrects it. Never fails the webhook.</summary>
// // // //     private async Task LowerStock(Guid businessId, JsonElement order, CancellationToken ct)
// // // //     {
// // // //         try
// // // //         {
// // // //             if (!order.TryGetProperty("line_items", out var items) || items.ValueKind != JsonValueKind.Array) return;
// // // //             var ordered = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
// // // //             foreach (var l in items.EnumerateArray())
// // // //             {
// // // //                 var sku = Text(l, "sku")?.Trim();
// // // //                 var q = (int)Number(l, "quantity");
// // // //                 if (string.IsNullOrEmpty(sku) || q <= 0) continue;
// // // //                 ordered[sku] = ordered.GetValueOrDefault(sku) + q;
// // // //             }
// // // //             if (ordered.Count == 0) return;
// // // //             var codes = ordered.Keys.ToList();
// // // //             var products = await _db.LoyaltyProducts.Where(p => p.BusinessId == businessId && p.StockQuantity != null && codes.Contains(p.ProductCode)).ToListAsync(ct);
// // // //             foreach (var p in products) p.StockQuantity = Math.Max(0, p.StockQuantity!.Value - ordered[p.ProductCode]);
// // // //             if (products.Count > 0) await _db.SaveChangesAsync(ct);
// // // //         }
// // // //         catch (Exception) { /* a display number must never stop an order from being processed */ }
// // // //     }

// // // //     /// <summary>Shopify "Order cancellation": gives back the points the customer spent, and takes back the points the order earned.</summary>
// // // //     public async Task<WebhookResultDto> ShopifyOrderCancelled(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // //     {
// // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // // //         using var doc = JsonDocument.Parse(body);
// // // //         var o = doc.RootElement;
// // // //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// // // //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");
// // // //         var notes = new List<string>();
// // // //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// // // //         {
// // // //             var back = await _online.ReverseByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
// // // //             if (back is not null) notes.Add(back);
// // // //         }
// // // //         try
// // // //         {
// // // //             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
// // // //                 new RefundRequestDto { Type = RefundType.Full, Reason = "Order cancelled in Shopify" }, "shopify-cancel:" + orderId, ct);
// // // //             if (refund is not null) notes.Add($"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : "."));
// // // //         }
// // // //         catch (AppException e) { notes.Add(e.Message); }
// // // //         return notes.Count == 0 ? Skipped("Nothing to reverse for this order.") : new WebhookResultDto { Processed = true, Message = string.Join(" ", notes) };
// // // //     }

// // // //     /// <summary>Shopify "Refund creation": takes back the earned points in proportion to the refunded amount.</summary>
// // // //     public async Task<WebhookResultDto> ShopifyRefundCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // //     {
// // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // // //         using var doc = JsonDocument.Parse(body);
// // // //         var o = doc.RootElement;
// // // //         var refundId = o.TryGetProperty("id", out var rid) ? rid.ToString() : null;
// // // //         var orderId = o.TryGetProperty("order_id", out var oid) ? oid.ToString() : null;
// // // //         if (string.IsNullOrEmpty(refundId) || string.IsNullOrEmpty(orderId)) return Skipped("No refund or order id.");

// // // //         decimal amount = 0;
// // // //         if (o.TryGetProperty("refund_line_items", out var rli) && rli.ValueKind == JsonValueKind.Array)
// // // //             foreach (var l in rli.EnumerateArray()) amount += Number(l, "subtotal");
// // // //         if (amount <= 0 && o.TryGetProperty("transactions", out var trs) && trs.ValueKind == JsonValueKind.Array)
// // // //             foreach (var t in trs.EnumerateArray()) if ((Text(t, "kind") ?? "").Equals("refund", StringComparison.OrdinalIgnoreCase)) amount += Number(t, "amount");
// // // //         if (amount <= 0) return Skipped("This refund has no amount.");
// // // //         try
// // // //         {
// // // //             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
// // // //                 new RefundRequestDto { Type = RefundType.Partial, Amount = amount, Reason = "Refund " + refundId + " in Shopify" }, "shopify-refund:" + refundId, ct);
// // // //             if (refund is null) return Skipped("No points were earned on this order.");
// // // //             return new WebhookResultDto { Processed = true, Message = $"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : ".") };
// // // //         }
// // // //         catch (AppException e) { return Skipped(e.Message); }
// // // //     }

// // // //     public async Task<WebhookResultDto> ShopifyOrderPaid(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // // //     {
// // // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);

// // // //         using var doc = JsonDocument.Parse(body);
// // // //         var o = doc.RootElement;
// // // //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// // // //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");

// // // //         // A Maskhur points code used on this order? Then spend the held points. This never blocks earning below.
// // // //         string? redeemNote = null;
// // // //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// // // //             redeemNote = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);

// // // //         var currency = Text(o, "currency") ?? "KWD";
// // // //         if (!currency.Equals("KWD", StringComparison.OrdinalIgnoreCase)) return Skipped($"Order is in {currency}; only KWD earns points.");

// // // //         // Who bought? A Maskhur card number saved on the order, else the customer's phone number.
// // // //         Member? member = null;
// // // //         var candidates = new List<MemberLookupDto>();
// // // //         if (o.TryGetProperty("note_attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
// // // //             foreach (var a in attrs.EnumerateArray())
// // // //             {
// // // //                 var n = Text(a, "name")?.ToLowerInvariant();
// // // //                 if (n is "maskhur_barcode" or "maskhur" or "membership" or "membership_number") candidates.Add(new MemberLookupDto { Barcode = Text(a, "value") });
// // // //             }
// // // //         foreach (var phone in new[] { Nested(o, "customer", "phone"), Text(o, "phone"), Nested(o, "billing_address", "phone"), Nested(o, "shipping_address", "phone") })
// // // //             if (!string.IsNullOrWhiteSpace(phone)) candidates.Add(new MemberLookupDto { PhoneNumber = phone });
// // // //         foreach (var c in candidates)
// // // //         {
// // // //             try { member = await _earning.ResolveMemberAsync(c, false, ct); break; }
// // // //             catch (AppException) { /* try the next way of identifying the customer */ }
// // // //         }
// // // //         if (member is null) return Skipped("No Maskhur member matched this order (no card number or known phone).");

// // // //         var lines = new List<EarnLineInput>();
// // // //         if (o.TryGetProperty("line_items", out var items) && items.ValueKind == JsonValueKind.Array)
// // // //             foreach (var l in items.EnumerateArray())
// // // //             {
// // // //                 var qty = Number(l, "quantity"); if (qty <= 0) qty = 1;
// // // //                 var amount = Number(l, "price") * qty - Number(l, "total_discount");
// // // //                 if (amount <= 0) continue;
// // // //                 lines.Add(new EarnLineInput { ProductCode = Text(l, "sku"), Name = Text(l, "name") ?? Text(l, "title"), Quantity = qty, LineAmount = amount });
// // // //             }
// // // //         if (lines.Count == 0) return Skipped("The order has no paid lines.");

// // // //         var tx = await ProcessSale(i, member, orderId, Text(o, "name"), ParseDate(Text(o, "processed_at") ?? Text(o, "created_at")), Number(o, "total_price"), currency, lines, null, ct);
// // // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded." + (redeemNote is null ? "" : " " + redeemNote), Transaction = tx };
// // // //     }

// // // //     // ------------------------------------------------------------------ Odoo webhook (order paid)

// // // //     public async Task<WebhookResultDto> OdooOrderPaid(Guid integrationId, string? secretHeader, JsonElement body, CancellationToken ct)
// // // //     {
// // // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == integrationId && x.Provider == PosProvider.Odoo && x.IsActive, ct)
// // // //                 ?? throw new UnauthorizedException("Unknown connection.");
// // // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");
// // // //         var a = Encoding.UTF8.GetBytes(secret);
// // // //         var b = Encoding.UTF8.GetBytes(secretHeader ?? "");
// // // //         if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b)) throw new UnauthorizedException("Bad secret.");

// // // //         var orderId = 0;
// // // //         if (body.ValueKind != JsonValueKind.Object || !(TryInt(body, "id", out orderId) || TryInt(body, "_id", out orderId)))
// // // //             return Skipped("The webhook body has no order id.");

// // // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Odoo API key is missing. Edit the connection.");
// // // //         var order = await _odoo.GetPosOrder(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, orderId, ct);
// // // //         if (order is null) return Skipped("Order not found in Odoo.");
// // // //         if (order.State is not ("paid" or "done" or "invoiced")) return Skipped($"Order is '{order.State}', not paid yet.");
// // // //         if (order.Total <= 0 || order.Lines.Any(l => l.Quantity < 0)) return Skipped("Returns and refunds are not handled by the webhook.");

// // // //         Member? member = null;
// // // //         var tries = new List<MemberLookupDto>();
// // // //         if (!string.IsNullOrWhiteSpace(order.PartnerBarcode)) tries.Add(new MemberLookupDto { Barcode = order.PartnerBarcode });
// // // //         if (!string.IsNullOrWhiteSpace(order.PartnerPhone)) tries.Add(new MemberLookupDto { PhoneNumber = order.PartnerPhone });
// // // //         foreach (var t in tries)
// // // //         {
// // // //             try { member = await _earning.ResolveMemberAsync(t, false, ct); break; }
// // // //             catch (AppException) { }
// // // //         }
// // // //         if (member is null) return Skipped("No Maskhur member matched the customer on this order. Put the card number in the customer's Barcode field in Odoo.");

// // // //         var lines = order.Lines.Where(l => l.Total > 0)
// // // //             .Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.Total }).ToList();
// // // //         var tx = await ProcessSale(i, member, orderId.ToString(CultureInfo.InvariantCulture), order.Reference, order.At, order.Total, "KWD", lines, null, ct);
// // // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded.", Transaction = tx };
// // // //     }

// // // //     // ------------------------------------------------------------------ small JSON helpers

// // // //     private static WebhookResultDto Skipped(string why) => new() { Processed = false, Message = why };

// // // //     private static string? Text(JsonElement e, string name) =>
// // // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

// // // //     private static string? Nested(JsonElement e, string parent, string name) =>
// // // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? Text(p, name) : null;

// // // //     /// <summary>Shopify sends money as strings ("12.500"); Odoo as numbers.</summary>
// // // //     private static decimal Number(JsonElement e, string name)
// // // //     {
// // // //         if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return 0m;
// // // //         if (v.ValueKind == JsonValueKind.Number) return v.GetDecimal();
// // // //         return v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
// // // //     }

// // // //     private static bool TryInt(JsonElement e, string name, out int value)
// // // //     {
// // // //         value = 0;
// // // //         return e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out value);
// // // //     }

// // // //     private static DateTime? ParseDate(string? s) =>
// // // //         DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
// // // // }

// // // using System.Globalization;
// // // using System.Security.Cryptography;
// // // using System.Text;
// // // using System.Text.Json;
// // // using Maskhur.Api.Common;
// // // using Maskhur.Api.Data;
// // // using Maskhur.Api.Helpers;
// // // using Maskhur.Api.Modules.Earning.Dtos;
// // // using Maskhur.Api.Modules.Earning.Services;
// // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // using Maskhur.Api.Modules.Integrations.Models;
// // // using Maskhur.Api.Modules.Loyalty.Services;
// // // using Maskhur.Api.Modules.Members.Models;
// // // using Maskhur.Api.Modules.Redemptions.Dtos;
// // // using Maskhur.Api.Modules.Redemptions.Services;
// // // using Maskhur.Api.Modules.Refunds.Dtos;
// // // using Maskhur.Api.Modules.Refunds.Services;
// // // using Microsoft.EntityFrameworkCore;

// // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // /// <summary>
// // // /// What Odoo and Shopify call. Two ways in: (1) the REST endpoints with an API key, for a POS screen or script that wants to
// // // /// scan a card, show points and redeem; (2) webhooks that report a paid order so points are awarded without anyone clicking.
// // // /// Both end in the same earning and redeeming code the Maskhur counter uses, so the rules never differ between systems.
// // // /// </summary>
// // // public class PosApiService
// // // {
// // //     private readonly AppDbContext _db;
// // //     private readonly EarningService _earning;
// // //     private readonly RedemptionsService _redemptions;
// // //     private readonly SecretProtector _secrets;
// // //     private readonly OdooClient _odoo;
// // //     private readonly ShopifyClient _shopify;
// // //     private readonly OnlineRedemptionService _online;
// // //     private readonly RefundsService _refunds;

// // //     public PosApiService(AppDbContext db, EarningService earning, RedemptionsService redemptions, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify, OnlineRedemptionService online, RefundsService refunds)
// // //     {
// // //         _db = db; _earning = earning; _redemptions = redemptions; _secrets = secrets; _odoo = odoo; _shopify = shopify; _online = online; _refunds = refunds;
// // //     }

// // //     // ------------------------------------------------------------------ API key

// // //     public async Task<PosIntegration> Authenticate(string? apiKey, CancellationToken ct)
// // //     {
// // //         if (string.IsNullOrWhiteSpace(apiKey)) throw new UnauthorizedException("Send your API key in the X-Api-Key header.");
// // //         var hash = TokenHelper.Sha256(apiKey.Trim());
// // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.ApiKeyHash == hash, ct);
// // //         if (i is null || !i.IsActive) throw new UnauthorizedException("The API key is not valid.");
// // //         var businessActive = await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == i.BusinessId && b.IsActive, ct);
// // //         if (!businessActive) throw new ForbiddenException("This business is switched off.");
// // //         return i;
// // //     }

// // //     private static SaleSource SourceOf(PosIntegration i) => i.Provider == PosProvider.Odoo ? SaleSource.Odoo : SaleSource.Shopify;

// // //     private async Task<Guid> ResolveBranch(PosIntegration i, Guid? requested, CancellationToken ct)
// // //     {
// // //         var id = requested ?? i.DefaultBranchId;
// // //         if (id.HasValue)
// // //         {
// // //             if (!await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == id && b.BusinessId == i.BusinessId && b.IsActive, ct))
// // //                 throw new BadRequestException("That branch is not an active branch of this business.");
// // //             return id.Value;
// // //         }
// // //         var first = await _db.Branches.AsNoTracking().Where(b => b.BusinessId == i.BusinessId && b.IsActive).OrderBy(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
// // //         return first ?? throw new BadRequestException("This business has no active branch. Create one first.");
// // //     }

// // //     // ------------------------------------------------------------------ REST: scan, earn, redeem

// // //     /// <summary>Scan the card barcode: returns the name, card level, points and whether they can be redeemed.</summary>
// // //     public async Task<MemberLookupResultDto> Lookup(string? apiKey, MemberLookupDto request, CancellationToken ct)
// // //     {
// // //         var i = await Authenticate(apiKey, ct);
// // //         return await _earning.LookupMemberCore(i.BusinessId, request, ct);
// // //     }

// // //     public async Task<PosTransactionDto> Sale(string? apiKey, PosSaleRequestDto request, CancellationToken ct)
// // //     {
// // //         var i = await Authenticate(apiKey, ct);
// // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.MemberBarcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // //         return await ProcessSale(i, member, request.ExternalOrderId.Trim(), request.ReceiptNumber, request.TransactionTime, request.GrossAmount, request.Currency,
// // //             request.Lines.Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category }).ToList(),
// // //             request.BranchId, ct);
// // //     }

// // //     private async Task<PosTransactionDto> ProcessSale(PosIntegration i, Member member, string externalId, string? receipt, DateTime? at, decimal? gross, string? currency,
// // //         List<EarnLineInput> lines, Guid? branchId, CancellationToken ct)
// // //     {
// // //         if (string.IsNullOrWhiteSpace(externalId)) throw new BadRequestException("ExternalOrderId is required.");
// // //         var branch = await ResolveBranch(i, branchId, ct);
// // //         var total = gross is > 0 ? gross.Value : lines.Sum(l => l.LineAmount);
// // //         var source = SourceOf(i);
// // //         var save = await _earning.RecordSaleAsync(new SaleCommand
// // //         {
// // //             BusinessId = i.BusinessId, BranchId = branch, PosIntegrationId = i.Id, Member = member, GrossAmount = total,
// // //             Currency = string.IsNullOrWhiteSpace(currency) ? "KWD" : currency.Trim().ToUpperInvariant(),
// // //             ReceiptNumber = string.IsNullOrWhiteSpace(receipt) ? externalId : receipt.Trim(), IdempotencyKey = $"{source}:{externalId}".ToLowerInvariant(),
// // //             TransactionTime = at ?? DateTime.UtcNow, Source = source, ExternalReference = externalId, Lines = lines
// // //         }, ct);
// // //         return save;
// // //     }

// // //     /// <summary>A customer returned goods in the shop. Takes back the points earned on that sale (all of them, or in proportion to the returned amount).</summary>
// // //     public async Task<RefundDto> Refund(string? apiKey, PosRefundRequestDto request, string? idempotencyKey, CancellationToken ct)
// // //     {
// // //         var i = await Authenticate(apiKey, ct);
// // //         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot take the points back twice.");
// // //         if (string.IsNullOrWhiteSpace(request.ExternalOrderId)) throw new BadRequestException("ExternalOrderId is required.");
// // //         var codes = (request.ProductCodes ?? new List<string>()).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
// // //         if (codes.Count == 0 && request.Type == RefundType.Partial && (request.Amount ?? 0) <= 0) throw new BadRequestException("For a partial return send the ProductCodes of the returned products (or the Amount of the returned goods).");
// // //         var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Goods returned" : request.Reason.Trim();
// // //         var refundRequest = new RefundRequestDto { Type = request.Type, Amount = request.Amount, Reason = reason };
// // //         if (codes.Count > 0)
// // //         {
// // //             // Return of chosen products: take back exactly the points those products earned.
// // //             var externalId = request.ExternalOrderId.Trim();
// // //             var sale = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.BusinessId == i.BusinessId && t.ExternalReference == externalId, ct)
// // //                 ?? throw new NotFoundException("No sale with this ExternalOrderId was recorded, so there are no points to take back.");
// // //             var open = await _db.PosTransactionLines.AsNoTracking().Where(l => l.PosTransactionId == sale.Id && l.RefundedAt == null).ToListAsync(ct);
// // //             var ids = new List<Guid>();
// // //             foreach (var code in codes)
// // //             {
// // //                 var line = open.FirstOrDefault(l => !ids.Contains(l.Id) && string.Equals(l.ProductCode, code, StringComparison.OrdinalIgnoreCase));
// // //                 if (line is null) throw new BadRequestException($"Product '{code}' is not on this sale, or it was already returned.");
// // //                 ids.Add(line.Id);
// // //             }
// // //             refundRequest.LineIds = ids;
// // //             refundRequest.Type = RefundType.Partial;
// // //         }
// // //         var refund = await _refunds.RefundFromIntegration(i.BusinessId, request.ExternalOrderId.Trim(),
// // //             refundRequest, "pos-refund:" + idempotencyKey.Trim(), ct);
// // //         return refund ?? throw new NotFoundException("No sale with this ExternalOrderId was recorded, so there are no points to take back.");
// // //     }

// // //     public async Task<RedemptionDto> Redeem(string? apiKey, PosRedeemRequestDto request, string? idempotencyKey, CancellationToken ct)
// // //     {
// // //         var i = await Authenticate(apiKey, ct);
// // //         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot hold the points twice.");
// // //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.Barcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// // //         var branch = await ResolveBranch(i, request.BranchId, ct);
// // //         await _db.SaveChangesAsync(ct);   // stores that a QR token was used
// // //         return await _redemptions.CreateHoldCore(i.BusinessId, branch, null, i.Id,
// // //             new CreateRedemptionDto { BranchId = branch, MemberId = member.Id, Points = request.Points, BillAmount = request.BillAmount }, idempotencyKey, ct);
// // //     }

// // //     public async Task<RedemptionDto> GetRedemption(string? apiKey, Guid id, CancellationToken ct)
// // //     {
// // //         var i = await Authenticate(apiKey, ct);
// // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // //     }

// // //     /// <summary>Completes the redemption once the member approved it. Shopify also gets a one-time discount code to apply to the order.</summary>
// // //     public async Task<RedemptionDto> ConfirmRedemption(string? apiKey, Guid id, CancellationToken ct)
// // //     {
// // //         var i = await Authenticate(apiKey, ct);
// // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // //         string? code = null;
// // //         if (i.Provider == PosProvider.Shopify)
// // //         {
// // //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // //             if (current.DiscountCode is null)
// // //             {
// // //                 var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");
// // //                 code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // //                 await _shopify.CreateDiscountCode(i.BaseUrl, token, code, current.DiscountAmount, DateTime.UtcNow.AddMinutes(30), ct);
// // //             }
// // //         }
// // //         return await _redemptions.ConfirmCore(id, i.BusinessId, code, ct);
// // //     }

// // //     /// <summary>
// // //     /// Shopify checkout flow. After the member approved in the app, this creates the one-time discount code and keeps the points on hold
// // //     /// (60 minutes). The points are spent only when Shopify says the order was paid with that code; if it is never paid, they return.
// // //     /// </summary>
// // //     public async Task<RedemptionDto> PrepareShopifyCode(string? apiKey, Guid id, CancellationToken ct)
// // //     {
// // //         var i = await Authenticate(apiKey, ct);
// // //         if (i.Provider != PosProvider.Shopify) throw new BadRequestException("This call is only for Shopify connections.");
// // //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// // //         var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // //         if (current.DiscountCode is not null) return current;   // a retry: hand back the same code
// // //         var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");

// // //         var code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// // //         var now = DateTime.UtcNow;
// // //         var r = await _db.Redemptions.FirstAsync(x => x.Id == id && x.BusinessId == i.BusinessId, ct);
// // //         r.DiscountCode = code;
// // //         r.HoldExpiresAt = now.AddMinutes(OnlineRedemptionService.HoldMinutes);
// // //         await _db.SaveChangesAsync(ct);
// // //         try
// // //         {
// // //             await _shopify.CreateDiscountCode(i.BaseUrl, token, code, r.DiscountAmount, now.AddMinutes(OnlineRedemptionService.CodeMinutes), ct, r.BillAmount);
// // //         }
// // //         catch
// // //         {
// // //             r.DiscountCode = null;
// // //             await _db.SaveChangesAsync(ct);
// // //             await _redemptions.CancelCore(id, i.BusinessId, ct);   // no code could be made: give the points back
// // //             throw;
// // //         }
// // //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// // //     }

// // //     public async Task<RedemptionDto> CancelRedemption(string? apiKey, Guid id, CancellationToken ct)
// // //     {
// // //         var i = await Authenticate(apiKey, ct);
// // //         // If a Shopify code was already made, switch it off so it cannot be used after the points went back.
// // //         if (i.Provider == PosProvider.Shopify)
// // //         {
// // //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// // //             var token = _secrets.Unprotect(i.CredentialProtected);
// // //             if (current.DiscountCode is not null && current.Status == RedemptionStatus.Hold)
// // //             {
// // //                 // The points must not come back while the code still works: if Shopify cannot switch it off now, keep everything as it is so the call can be repeated.
// // //                 var off = token is not null && await _shopify.DeactivateDiscountCode(i.BaseUrl, token, current.DiscountCode, ct);
// // //                 if (!off) throw new BadRequestException("The discount code could not be switched off in Shopify yet, so the points were not released. Please try cancelling again in a moment.");
// // //             }
// // //         }
// // //         return await _redemptions.CancelCore(id, i.BusinessId, ct);
// // //     }

// // //     // ------------------------------------------------------------------ Shopify webhook (orders/paid)

// // //     /// <summary>Checks that a Shopify webhook really came from the connected shop (signature) and returns that connection.</summary>
// // //     private async Task<PosIntegration> VerifyShopify(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // //     {
// // //         var shop = (shopDomain ?? "").Trim().ToLowerInvariant();
// // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Provider == PosProvider.Shopify && x.IsActive && x.BaseUrl == shop, ct)
// // //                 ?? throw new UnauthorizedException("Unknown shop.");
// // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");

// // //         byte[] sent;
// // //         try { sent = Convert.FromBase64String(hmacHeader ?? ""); } catch (FormatException) { throw new UnauthorizedException("Bad signature."); }
// // //         var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
// // //         if (!CryptographicOperations.FixedTimeEquals(sent, expected)) throw new UnauthorizedException("Bad signature.");
// // //         return i;
// // //     }

// // //     /// <summary>Shopify "Order creation": spends the held points when the order used a Maskhur code. This is what makes cash-on-delivery work, because such an order is only "paid" much later. Earning still happens on "paid".</summary>
// // //     public async Task<WebhookResultDto> ShopifyOrderCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // //     {
// // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // //         using var doc = JsonDocument.Parse(body);
// // //         var o = doc.RootElement;
// // //         await LowerStock(i.BusinessId, o, ct);   // keeps the stock numbers in the portal up to date between imports
// // //         if (!(o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)) return Skipped("No discount codes on this order.");
// // //         var note = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
// // //         return note is null ? Skipped("No held Maskhur code on this order.") : new WebhookResultDto { Processed = true, Message = note };
// // //     }

// // //     /// <summary>Takes the ordered pieces off the saved stock of each product. Only a display number: the shop stays the master, and the next import corrects it. Never fails the webhook.</summary>
// // //     private async Task LowerStock(Guid businessId, JsonElement order, CancellationToken ct)
// // //     {
// // //         try
// // //         {
// // //             if (!order.TryGetProperty("line_items", out var items) || items.ValueKind != JsonValueKind.Array) return;
// // //             var ordered = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
// // //             foreach (var l in items.EnumerateArray())
// // //             {
// // //                 var sku = Text(l, "sku")?.Trim();
// // //                 var q = (int)Number(l, "quantity");
// // //                 if (string.IsNullOrEmpty(sku) || q <= 0) continue;
// // //                 ordered[sku] = ordered.GetValueOrDefault(sku) + q;
// // //             }
// // //             if (ordered.Count == 0) return;
// // //             var codes = ordered.Keys.ToList();
// // //             var products = await _db.LoyaltyProducts.Where(p => p.BusinessId == businessId && p.StockQuantity != null && codes.Contains(p.ProductCode)).ToListAsync(ct);
// // //             foreach (var p in products) p.StockQuantity = Math.Max(0, p.StockQuantity!.Value - ordered[p.ProductCode]);
// // //             if (products.Count > 0) await _db.SaveChangesAsync(ct);
// // //         }
// // //         catch (Exception) { /* a display number must never stop an order from being processed */ }
// // //     }

// // //     /// <summary>Shopify "Order cancellation": gives back the points the customer spent, and takes back the points the order earned.</summary>
// // //     public async Task<WebhookResultDto> ShopifyOrderCancelled(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // //     {
// // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // //         using var doc = JsonDocument.Parse(body);
// // //         var o = doc.RootElement;
// // //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// // //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");
// // //         var notes = new List<string>();
// // //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// // //         {
// // //             var back = await _online.ReverseByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
// // //             if (back is not null) notes.Add(back);
// // //         }
// // //         try
// // //         {
// // //             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
// // //                 new RefundRequestDto { Type = RefundType.Full, Reason = "Order cancelled in Shopify" }, "shopify-cancel:" + orderId, ct);
// // //             if (refund is not null) notes.Add($"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : "."));
// // //         }
// // //         catch (AppException e) { notes.Add(e.Message); }
// // //         return notes.Count == 0 ? Skipped("Nothing to reverse for this order.") : new WebhookResultDto { Processed = true, Message = string.Join(" ", notes) };
// // //     }

// // //     /// <summary>Shopify "Refund creation": takes back the earned points in proportion to the refunded amount.</summary>
// // //     public async Task<WebhookResultDto> ShopifyRefundCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // //     {
// // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// // //         using var doc = JsonDocument.Parse(body);
// // //         var o = doc.RootElement;
// // //         var refundId = o.TryGetProperty("id", out var rid) ? rid.ToString() : null;
// // //         var orderId = o.TryGetProperty("order_id", out var oid) ? oid.ToString() : null;
// // //         if (string.IsNullOrEmpty(refundId) || string.IsNullOrEmpty(orderId)) return Skipped("No refund or order id.");

// // //         decimal amount = 0;
// // //         if (o.TryGetProperty("refund_line_items", out var rli) && rli.ValueKind == JsonValueKind.Array)
// // //             foreach (var l in rli.EnumerateArray()) amount += Number(l, "subtotal");
// // //         if (amount <= 0 && o.TryGetProperty("transactions", out var trs) && trs.ValueKind == JsonValueKind.Array)
// // //             foreach (var t in trs.EnumerateArray()) if ((Text(t, "kind") ?? "").Equals("refund", StringComparison.OrdinalIgnoreCase)) amount += Number(t, "amount");
// // //         if (amount <= 0) return Skipped("This refund has no amount.");
// // //         try
// // //         {
// // //             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
// // //                 new RefundRequestDto { Type = RefundType.Partial, Amount = amount, Reason = "Refund " + refundId + " in Shopify" }, "shopify-refund:" + refundId, ct);
// // //             if (refund is null) return Skipped("No points were earned on this order.");
// // //             return new WebhookResultDto { Processed = true, Message = $"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : ".") };
// // //         }
// // //         catch (AppException e) { return Skipped(e.Message); }
// // //     }

// // //     public async Task<WebhookResultDto> ShopifyOrderPaid(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// // //     {
// // //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);

// // //         using var doc = JsonDocument.Parse(body);
// // //         var o = doc.RootElement;
// // //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// // //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");

// // //         // A Maskhur points code used on this order? Then spend the held points. This never blocks earning below.
// // //         string? redeemNote = null;
// // //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// // //             redeemNote = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);

// // //         var currency = Text(o, "currency") ?? "KWD";
// // //         if (!currency.Equals("KWD", StringComparison.OrdinalIgnoreCase)) return Skipped($"Order is in {currency}; only KWD earns points.");

// // //         // Who bought? A Maskhur card number saved on the order, else the customer's phone number.
// // //         Member? member = null;
// // //         var candidates = new List<MemberLookupDto>();
// // //         if (o.TryGetProperty("note_attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
// // //             foreach (var a in attrs.EnumerateArray())
// // //             {
// // //                 var n = Text(a, "name")?.ToLowerInvariant();
// // //                 if (n is "maskhur_barcode" or "maskhur" or "membership" or "membership_number") candidates.Add(new MemberLookupDto { Barcode = Text(a, "value") });
// // //             }
// // //         foreach (var phone in new[] { Nested(o, "customer", "phone"), Text(o, "phone"), Nested(o, "billing_address", "phone"), Nested(o, "shipping_address", "phone") })
// // //             if (!string.IsNullOrWhiteSpace(phone)) candidates.Add(new MemberLookupDto { PhoneNumber = phone });
// // //         foreach (var c in candidates)
// // //         {
// // //             try { member = await _earning.ResolveMemberAsync(c, false, ct); break; }
// // //             catch (AppException) { /* try the next way of identifying the customer */ }
// // //         }
// // //         if (member is null) return Skipped("No Maskhur member matched this order (no card number or known phone).");

// // //         var lines = new List<EarnLineInput>();
// // //         if (o.TryGetProperty("line_items", out var items) && items.ValueKind == JsonValueKind.Array)
// // //             foreach (var l in items.EnumerateArray())
// // //             {
// // //                 var qty = Number(l, "quantity"); if (qty <= 0) qty = 1;
// // //                 // Order-level discount codes (including a Maskhur points code) are listed in discount_allocations, not always in total_discount.
// // //                 var allocated = 0m;
// // //                 if (l.TryGetProperty("discount_allocations", out var das) && das.ValueKind == JsonValueKind.Array)
// // //                     foreach (var da in das.EnumerateArray()) allocated += Number(da, "amount");
// // //                 var amount = Number(l, "price") * qty - Math.Max(Number(l, "total_discount"), allocated);
// // //                 if (amount <= 0) continue;
// // //                 lines.Add(new EarnLineInput { ProductCode = Text(l, "sku"), Name = Text(l, "name") ?? Text(l, "title"), Quantity = qty, LineAmount = amount });
// // //             }
// // //         if (lines.Count == 0) return Skipped("The order has no paid lines.");

// // //         var tx = await ProcessSale(i, member, orderId, Text(o, "name"), ParseDate(Text(o, "processed_at") ?? Text(o, "created_at")), Math.Max(Number(o, "total_price"), lines.Sum(x => x.LineAmount)), currency, lines, null, ct);
// // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded." + (redeemNote is null ? "" : " " + redeemNote), Transaction = tx };
// // //     }

// // //     // ------------------------------------------------------------------ Odoo webhook (order paid)

// // //     public async Task<WebhookResultDto> OdooOrderPaid(Guid integrationId, string? secretHeader, JsonElement body, CancellationToken ct)
// // //     {
// // //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == integrationId && x.Provider == PosProvider.Odoo && x.IsActive, ct)
// // //                 ?? throw new UnauthorizedException("Unknown connection.");
// // //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");
// // //         var a = Encoding.UTF8.GetBytes(secret);
// // //         var b = Encoding.UTF8.GetBytes(secretHeader ?? "");
// // //         if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b)) throw new UnauthorizedException("Bad secret.");

// // //         var orderId = 0;
// // //         if (body.ValueKind != JsonValueKind.Object || !(TryInt(body, "id", out orderId) || TryInt(body, "_id", out orderId)))
// // //             return Skipped("The webhook body has no order id.");

// // //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Odoo API key is missing. Edit the connection.");
// // //         var order = await _odoo.GetPosOrder(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, orderId, ct);
// // //         if (order is null) return Skipped("Order not found in Odoo.");
// // //         if (order.State is not ("paid" or "done" or "invoiced")) return Skipped($"Order is '{order.State}', not paid yet.");
// // //         if (order.Total <= 0 || order.Lines.Any(l => l.Quantity < 0)) return Skipped("Returns and refunds are not handled by the webhook.");

// // //         Member? member = null;
// // //         var tries = new List<MemberLookupDto>();
// // //         if (!string.IsNullOrWhiteSpace(order.PartnerBarcode)) tries.Add(new MemberLookupDto { Barcode = order.PartnerBarcode });
// // //         if (!string.IsNullOrWhiteSpace(order.PartnerPhone)) tries.Add(new MemberLookupDto { PhoneNumber = order.PartnerPhone });
// // //         foreach (var t in tries)
// // //         {
// // //             try { member = await _earning.ResolveMemberAsync(t, false, ct); break; }
// // //             catch (AppException) { }
// // //         }
// // //         if (member is null) return Skipped("No Maskhur member matched the customer on this order. Put the card number in the customer's Barcode field in Odoo.");

// // //         var lines = order.Lines.Where(l => l.Total > 0)
// // //             .Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.Total }).ToList();
// // //         var tx = await ProcessSale(i, member, orderId.ToString(CultureInfo.InvariantCulture), order.Reference, order.At, order.Total, "KWD", lines, null, ct);
// // //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded.", Transaction = tx };
// // //     }

// // //     // ------------------------------------------------------------------ small JSON helpers

// // //     private static WebhookResultDto Skipped(string why) => new() { Processed = false, Message = why };

// // //     private static string? Text(JsonElement e, string name) =>
// // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

// // //     private static string? Nested(JsonElement e, string parent, string name) =>
// // //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? Text(p, name) : null;

// // //     /// <summary>Shopify sends money as strings ("12.500"); Odoo as numbers.</summary>
// // //     private static decimal Number(JsonElement e, string name)
// // //     {
// // //         if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return 0m;
// // //         if (v.ValueKind == JsonValueKind.Number) return v.GetDecimal();
// // //         return v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
// // //     }

// // //     private static bool TryInt(JsonElement e, string name, out int value)
// // //     {
// // //         value = 0;
// // //         return e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out value);
// // //     }

// // //     private static DateTime? ParseDate(string? s) =>
// // //         DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
// // // }
// // using System.Globalization;
// // using System.Security.Cryptography;
// // using System.Text;
// // using System.Text.Json;
// // using Maskhur.Api.Common;
// // using Maskhur.Api.Data;
// // using Maskhur.Api.Helpers;
// // using Maskhur.Api.Modules.Earning.Dtos;
// // using Maskhur.Api.Modules.Earning.Services;
// // using Maskhur.Api.Modules.Integrations.Dtos;
// // using Maskhur.Api.Modules.Integrations.Models;
// // using Maskhur.Api.Modules.Loyalty.Services;
// // using Maskhur.Api.Modules.Members.Models;
// // using Maskhur.Api.Modules.Redemptions.Dtos;
// // using Maskhur.Api.Modules.Redemptions.Services;
// // using Maskhur.Api.Modules.Refunds.Dtos;
// // using Maskhur.Api.Modules.Refunds.Services;
// // using Microsoft.EntityFrameworkCore;

// // namespace Maskhur.Api.Modules.Integrations.Services;

// // /// <summary>
// // /// What Odoo and Shopify call. Two ways in: (1) the REST endpoints with an API key, for a POS screen or script that wants to
// // /// scan a card, show points and redeem; (2) webhooks that report a paid order so points are awarded without anyone clicking.
// // /// Both end in the same earning and redeeming code the Maskhur counter uses, so the rules never differ between systems.
// // /// </summary>
// // public class PosApiService
// // {
// //     private readonly AppDbContext _db;
// //     private readonly EarningService _earning;
// //     private readonly RedemptionsService _redemptions;
// //     private readonly SecretProtector _secrets;
// //     private readonly OdooClient _odoo;
// //     private readonly ShopifyClient _shopify;
// //     private readonly OnlineRedemptionService _online;
// //     private readonly RefundsService _refunds;

// //     public PosApiService(AppDbContext db, EarningService earning, RedemptionsService redemptions, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify, OnlineRedemptionService online, RefundsService refunds)
// //     {
// //         _db = db; _earning = earning; _redemptions = redemptions; _secrets = secrets; _odoo = odoo; _shopify = shopify; _online = online; _refunds = refunds;
// //     }

// //     // ------------------------------------------------------------------ API key

// //     public async Task<PosIntegration> Authenticate(string? apiKey, CancellationToken ct)
// //     {
// //         if (string.IsNullOrWhiteSpace(apiKey)) throw new UnauthorizedException("Send your API key in the X-Api-Key header.");
// //         var hash = TokenHelper.Sha256(apiKey.Trim());
// //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.ApiKeyHash == hash, ct);
// //         if (i is null || !i.IsActive) throw new UnauthorizedException("The API key is not valid.");
// //         var businessActive = await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == i.BusinessId && b.IsActive, ct);
// //         if (!businessActive) throw new ForbiddenException("This business is switched off.");
// //         return i;
// //     }

// //     private static SaleSource SourceOf(PosIntegration i) => i.Provider == PosProvider.Odoo ? SaleSource.Odoo : SaleSource.Shopify;

// //     private async Task<Guid> ResolveBranch(PosIntegration i, Guid? requested, CancellationToken ct)
// //     {
// //         var id = requested ?? i.DefaultBranchId;
// //         if (id.HasValue)
// //         {
// //             if (!await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == id && b.BusinessId == i.BusinessId && b.IsActive, ct))
// //                 throw new BadRequestException("That branch is not an active branch of this business.");
// //             return id.Value;
// //         }
// //         var first = await _db.Branches.AsNoTracking().Where(b => b.BusinessId == i.BusinessId && b.IsActive).OrderBy(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
// //         return first ?? throw new BadRequestException("This business has no active branch. Create one first.");
// //     }

// //     // ------------------------------------------------------------------ REST: scan, earn, redeem

// //     /// <summary>Scan the card barcode: returns the name, card level, points and whether they can be redeemed.</summary>
// //     public async Task<MemberLookupResultDto> Lookup(string? apiKey, MemberLookupDto request, CancellationToken ct)
// //     {
// //         var i = await Authenticate(apiKey, ct);
// //         return await _earning.LookupMemberCore(i.BusinessId, request, ct);
// //     }

// //     public async Task<PosTransactionDto> Sale(string? apiKey, PosSaleRequestDto request, CancellationToken ct)
// //     {
// //         var i = await Authenticate(apiKey, ct);
// //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.MemberBarcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// //         return await ProcessSale(i, member, request.ExternalOrderId.Trim(), request.ReceiptNumber, request.TransactionTime, request.GrossAmount, request.Currency,
// //             request.Lines.Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category }).ToList(),
// //             request.BranchId, ct);
// //     }

// //     private async Task<PosTransactionDto> ProcessSale(PosIntegration i, Member member, string externalId, string? receipt, DateTime? at, decimal? gross, string? currency,
// //         List<EarnLineInput> lines, Guid? branchId, CancellationToken ct)
// //     {
// //         if (string.IsNullOrWhiteSpace(externalId)) throw new BadRequestException("ExternalOrderId is required.");
// //         var branch = await ResolveBranch(i, branchId, ct);
// //         var total = gross is > 0 ? gross.Value : lines.Sum(l => l.LineAmount);
// //         var source = SourceOf(i);
// //         var save = await _earning.RecordSaleAsync(new SaleCommand
// //         {
// //             BusinessId = i.BusinessId, BranchId = branch, PosIntegrationId = i.Id, Member = member, GrossAmount = total,
// //             Currency = string.IsNullOrWhiteSpace(currency) ? "KWD" : currency.Trim().ToUpperInvariant(),
// //             ReceiptNumber = string.IsNullOrWhiteSpace(receipt) ? externalId : receipt.Trim(), IdempotencyKey = $"{source}:{externalId}".ToLowerInvariant(),
// //             TransactionTime = at ?? DateTime.UtcNow, Source = source, ExternalReference = externalId, Lines = lines
// //         }, ct);
// //         return save;
// //     }

// //     /// <summary>A customer returned goods in the shop. Takes back the points earned on that sale (all of them, or in proportion to the returned amount).</summary>
// //     public async Task<RefundDto> Refund(string? apiKey, PosRefundRequestDto request, string? idempotencyKey, CancellationToken ct)
// //     {
// //         var i = await Authenticate(apiKey, ct);
// //         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot take the points back twice.");
// //         if (string.IsNullOrWhiteSpace(request.ExternalOrderId)) throw new BadRequestException("ExternalOrderId is required.");
// //         var codes = (request.ProductCodes ?? new List<string>()).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
// //         if (codes.Count == 0 && request.Type == RefundType.Partial && (request.Amount ?? 0) <= 0) throw new BadRequestException("For a partial return send the ProductCodes of the returned products (or the Amount of the returned goods).");
// //         var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Goods returned" : request.Reason.Trim();
// //         var refundRequest = new RefundRequestDto { Type = request.Type, Amount = request.Amount, Reason = reason };
// //         if (codes.Count > 0)
// //         {
// //             // Return of chosen products: take back exactly the points those products earned.
// //             var externalId = request.ExternalOrderId.Trim();
// //             var sale = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.BusinessId == i.BusinessId && t.ExternalReference == externalId, ct)
// //                 ?? await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.BusinessId == i.BusinessId && t.ReceiptNumber == externalId, ct)
// //                 ?? throw new NotFoundException("No sale with this ExternalOrderId was recorded, so there are no points to take back.");
// //             var open = await _db.PosTransactionLines.AsNoTracking().Where(l => l.PosTransactionId == sale.Id && l.RefundedAt == null).ToListAsync(ct);
// //             var ids = new List<Guid>();
// //             foreach (var code in codes)
// //             {
// //                 var line = open.FirstOrDefault(l => !ids.Contains(l.Id) && string.Equals(l.ProductCode, code, StringComparison.OrdinalIgnoreCase));
// //                 if (line is null) throw new BadRequestException($"Product '{code}' is not on this sale, or it was already returned.");
// //                 ids.Add(line.Id);
// //             }
// //             refundRequest.LineIds = ids;
// //             refundRequest.Type = RefundType.Partial;
// //         }
// //         var refund = await _refunds.RefundFromIntegration(i.BusinessId, request.ExternalOrderId.Trim(),
// //             refundRequest, "pos-refund:" + idempotencyKey.Trim(), ct);
// //         return refund ?? throw new NotFoundException("No sale with this ExternalOrderId was recorded, so there are no points to take back.");
// //     }

// //     public async Task<RedemptionDto> Redeem(string? apiKey, PosRedeemRequestDto request, string? idempotencyKey, CancellationToken ct)
// //     {
// //         var i = await Authenticate(apiKey, ct);
// //         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot hold the points twice.");
// //         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.Barcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
// //         var branch = await ResolveBranch(i, request.BranchId, ct);
// //         await _db.SaveChangesAsync(ct);   // stores that a QR token was used
// //         return await _redemptions.CreateHoldCore(i.BusinessId, branch, null, i.Id,
// //             new CreateRedemptionDto { BranchId = branch, MemberId = member.Id, Points = request.Points, BillAmount = request.BillAmount }, idempotencyKey, ct);
// //     }

// //     public async Task<RedemptionDto> GetRedemption(string? apiKey, Guid id, CancellationToken ct)
// //     {
// //         var i = await Authenticate(apiKey, ct);
// //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// //     }

// //     /// <summary>Completes the redemption once the member approved it. Shopify also gets a one-time discount code to apply to the order.</summary>
// //     public async Task<RedemptionDto> ConfirmRedemption(string? apiKey, Guid id, CancellationToken ct)
// //     {
// //         var i = await Authenticate(apiKey, ct);
// //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// //         string? code = null;
// //         if (i.Provider == PosProvider.Shopify)
// //         {
// //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// //             if (current.DiscountCode is null)
// //             {
// //                 var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");
// //                 code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// //                 await _shopify.CreateDiscountCode(i.BaseUrl, token, code, current.DiscountAmount, DateTime.UtcNow.AddMinutes(30), ct);
// //             }
// //         }
// //         return await _redemptions.ConfirmCore(id, i.BusinessId, code, ct);
// //     }

// //     /// <summary>
// //     /// Shopify checkout flow. After the member approved in the app, this creates the one-time discount code and keeps the points on hold
// //     /// (60 minutes). The points are spent only when Shopify says the order was paid with that code; if it is never paid, they return.
// //     /// </summary>
// //     public async Task<RedemptionDto> PrepareShopifyCode(string? apiKey, Guid id, CancellationToken ct)
// //     {
// //         var i = await Authenticate(apiKey, ct);
// //         if (i.Provider != PosProvider.Shopify) throw new BadRequestException("This call is only for Shopify connections.");
// //         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
// //         var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// //         if (current.DiscountCode is not null) return current;   // a retry: hand back the same code
// //         var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");

// //         var code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
// //         var now = DateTime.UtcNow;
// //         var r = await _db.Redemptions.FirstAsync(x => x.Id == id && x.BusinessId == i.BusinessId, ct);
// //         r.DiscountCode = code;
// //         r.HoldExpiresAt = now.AddMinutes(OnlineRedemptionService.HoldMinutes);
// //         await _db.SaveChangesAsync(ct);
// //         try
// //         {
// //             await _shopify.CreateDiscountCode(i.BaseUrl, token, code, r.DiscountAmount, now.AddMinutes(OnlineRedemptionService.CodeMinutes), ct, r.BillAmount);
// //         }
// //         catch
// //         {
// //             r.DiscountCode = null;
// //             await _db.SaveChangesAsync(ct);
// //             await _redemptions.CancelCore(id, i.BusinessId, ct);   // no code could be made: give the points back
// //             throw;
// //         }
// //         return await _redemptions.GetCore(id, i.BusinessId, ct);
// //     }

// //     public async Task<RedemptionDto> CancelRedemption(string? apiKey, Guid id, CancellationToken ct)
// //     {
// //         var i = await Authenticate(apiKey, ct);
// //         // If a Shopify code was already made, switch it off so it cannot be used after the points went back.
// //         if (i.Provider == PosProvider.Shopify)
// //         {
// //             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
// //             var token = _secrets.Unprotect(i.CredentialProtected);
// //             if (current.DiscountCode is not null && current.Status == RedemptionStatus.Hold)
// //             {
// //                 // The points must not come back while the code still works: if Shopify cannot switch it off now, keep everything as it is so the call can be repeated.
// //                 var off = token is not null && await _shopify.DeactivateDiscountCode(i.BaseUrl, token, current.DiscountCode, ct);
// //                 if (!off) throw new BadRequestException("The discount code could not be switched off in Shopify yet, so the points were not released. Please try cancelling again in a moment.");
// //             }
// //         }
// //         return await _redemptions.CancelCore(id, i.BusinessId, ct);
// //     }

// //     // ------------------------------------------------------------------ Shopify webhook (orders/paid)

// //     /// <summary>Checks that a Shopify webhook really came from the connected shop (signature) and returns that connection.</summary>
// //     private async Task<PosIntegration> VerifyShopify(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// //     {
// //         var shop = (shopDomain ?? "").Trim().ToLowerInvariant();
// //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Provider == PosProvider.Shopify && x.IsActive && x.BaseUrl == shop, ct)
// //                 ?? throw new UnauthorizedException("Unknown shop.");
// //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");

// //         byte[] sent;
// //         try { sent = Convert.FromBase64String(hmacHeader ?? ""); } catch (FormatException) { throw new UnauthorizedException("Bad signature."); }
// //         var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
// //         if (!CryptographicOperations.FixedTimeEquals(sent, expected)) throw new UnauthorizedException("Bad signature.");
// //         return i;
// //     }

// //     /// <summary>Shopify "Order creation": spends the held points when the order used a Maskhur code. This is what makes cash-on-delivery work, because such an order is only "paid" much later. Earning still happens on "paid".</summary>
// //     public async Task<WebhookResultDto> ShopifyOrderCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// //     {
// //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// //         using var doc = JsonDocument.Parse(body);
// //         var o = doc.RootElement;
// //         await LowerStock(i.BusinessId, o, ct);   // keeps the stock numbers in the portal up to date between imports
// //         if (!(o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)) return Skipped("No discount codes on this order.");
// //         var note = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
// //         return note is null ? Skipped("No held Maskhur code on this order.") : new WebhookResultDto { Processed = true, Message = note };
// //     }

// //     /// <summary>Takes the ordered pieces off the saved stock of each product. Only a display number: the shop stays the master, and the next import corrects it. Never fails the webhook.</summary>
// //     private async Task LowerStock(Guid businessId, JsonElement order, CancellationToken ct)
// //     {
// //         try
// //         {
// //             if (!order.TryGetProperty("line_items", out var items) || items.ValueKind != JsonValueKind.Array) return;
// //             var ordered = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
// //             foreach (var l in items.EnumerateArray())
// //             {
// //                 var sku = Text(l, "sku")?.Trim();
// //                 var q = (int)Number(l, "quantity");
// //                 if (string.IsNullOrEmpty(sku) || q <= 0) continue;
// //                 ordered[sku] = ordered.GetValueOrDefault(sku) + q;
// //             }
// //             if (ordered.Count == 0) return;
// //             var codes = ordered.Keys.ToList();
// //             var products = await _db.LoyaltyProducts.Where(p => p.BusinessId == businessId && p.StockQuantity != null && codes.Contains(p.ProductCode)).ToListAsync(ct);
// //             foreach (var p in products) p.StockQuantity = Math.Max(0, p.StockQuantity!.Value - ordered[p.ProductCode]);
// //             if (products.Count > 0) await _db.SaveChangesAsync(ct);
// //         }
// //         catch (Exception) { /* a display number must never stop an order from being processed */ }
// //     }

// //     /// <summary>Shopify "Order cancellation": gives back the points the customer spent, and takes back the points the order earned.</summary>
// //     public async Task<WebhookResultDto> ShopifyOrderCancelled(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// //     {
// //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// //         using var doc = JsonDocument.Parse(body);
// //         var o = doc.RootElement;
// //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");
// //         var notes = new List<string>();
// //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// //         {
// //             var back = await _online.ReverseByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
// //             if (back is not null) notes.Add(back);
// //         }
// //         try
// //         {
// //             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
// //                 new RefundRequestDto { Type = RefundType.Full, Reason = "Order cancelled in Shopify" }, "shopify-cancel:" + orderId, ct);
// //             if (refund is not null) notes.Add($"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : "."));
// //         }
// //         catch (AppException e) { notes.Add(e.Message); }
// //         return notes.Count == 0 ? Skipped("Nothing to reverse for this order.") : new WebhookResultDto { Processed = true, Message = string.Join(" ", notes) };
// //     }

// //     /// <summary>Shopify "Refund creation": takes back the earned points in proportion to the refunded amount.</summary>
// //     public async Task<WebhookResultDto> ShopifyRefundCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// //     {
// //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
// //         using var doc = JsonDocument.Parse(body);
// //         var o = doc.RootElement;
// //         var refundId = o.TryGetProperty("id", out var rid) ? rid.ToString() : null;
// //         var orderId = o.TryGetProperty("order_id", out var oid) ? oid.ToString() : null;
// //         if (string.IsNullOrEmpty(refundId) || string.IsNullOrEmpty(orderId)) return Skipped("No refund or order id.");

// //         decimal amount = 0;
// //         if (o.TryGetProperty("refund_line_items", out var rli) && rli.ValueKind == JsonValueKind.Array)
// //             foreach (var l in rli.EnumerateArray()) amount += Number(l, "subtotal");
// //         if (amount <= 0 && o.TryGetProperty("transactions", out var trs) && trs.ValueKind == JsonValueKind.Array)
// //             foreach (var t in trs.EnumerateArray()) if ((Text(t, "kind") ?? "").Equals("refund", StringComparison.OrdinalIgnoreCase)) amount += Number(t, "amount");
// //         if (amount <= 0) return Skipped("This refund has no amount.");
// //         try
// //         {
// //             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
// //                 new RefundRequestDto { Type = RefundType.Partial, Amount = amount, Reason = "Refund " + refundId + " in Shopify" }, "shopify-refund:" + refundId, ct);
// //             if (refund is null) return Skipped("No points were earned on this order.");
// //             return new WebhookResultDto { Processed = true, Message = $"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : ".") };
// //         }
// //         catch (AppException e) { return Skipped(e.Message); }
// //     }

// //     public async Task<WebhookResultDto> ShopifyOrderPaid(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
// //     {
// //         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);

// //         using var doc = JsonDocument.Parse(body);
// //         var o = doc.RootElement;
// //         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
// //         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");

// //         // A Maskhur points code used on this order? Then spend the held points. This never blocks earning below.
// //         string? redeemNote = null;
// //         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
// //             redeemNote = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);

// //         var currency = Text(o, "currency") ?? "KWD";
// //         if (!currency.Equals("KWD", StringComparison.OrdinalIgnoreCase)) return Skipped($"Order is in {currency}; only KWD earns points.");

// //         // Who bought? A Maskhur card number saved on the order, else the customer's phone number.
// //         Member? member = null;
// //         var candidates = new List<MemberLookupDto>();
// //         if (o.TryGetProperty("note_attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
// //             foreach (var a in attrs.EnumerateArray())
// //             {
// //                 var n = Text(a, "name")?.ToLowerInvariant();
// //                 if (n is "maskhur_barcode" or "maskhur" or "membership" or "membership_number") candidates.Add(new MemberLookupDto { Barcode = Text(a, "value") });
// //             }
// //         foreach (var phone in new[] { Nested(o, "customer", "phone"), Text(o, "phone"), Nested(o, "billing_address", "phone"), Nested(o, "shipping_address", "phone") })
// //             if (!string.IsNullOrWhiteSpace(phone)) candidates.Add(new MemberLookupDto { PhoneNumber = phone });
// //         foreach (var c in candidates)
// //         {
// //             try { member = await _earning.ResolveMemberAsync(c, false, ct); break; }
// //             catch (AppException) { /* try the next way of identifying the customer */ }
// //         }
// //         if (member is null) return Skipped("No Maskhur member matched this order (no card number or known phone).");

// //         var lines = new List<EarnLineInput>();
// //         if (o.TryGetProperty("line_items", out var items) && items.ValueKind == JsonValueKind.Array)
// //             foreach (var l in items.EnumerateArray())
// //             {
// //                 var qty = Number(l, "quantity"); if (qty <= 0) qty = 1;
// //                 // Order-level discount codes (including a Maskhur points code) are listed in discount_allocations, not always in total_discount.
// //                 var allocated = 0m;
// //                 if (l.TryGetProperty("discount_allocations", out var das) && das.ValueKind == JsonValueKind.Array)
// //                     foreach (var da in das.EnumerateArray()) allocated += Number(da, "amount");
// //                 var amount = Number(l, "price") * qty - Math.Max(Number(l, "total_discount"), allocated);
// //                 if (amount <= 0) continue;
// //                 lines.Add(new EarnLineInput { ProductCode = Text(l, "sku"), Name = Text(l, "name") ?? Text(l, "title"), Quantity = qty, LineAmount = amount });
// //             }
// //         if (lines.Count == 0) return Skipped("The order has no paid lines.");

// //         var tx = await ProcessSale(i, member, orderId, Text(o, "name"), ParseDate(Text(o, "processed_at") ?? Text(o, "created_at")), Math.Max(Number(o, "total_price"), lines.Sum(x => x.LineAmount)), currency, lines, null, ct);
// //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded." + (redeemNote is null ? "" : " " + redeemNote), Transaction = tx };
// //     }

// //     // ------------------------------------------------------------------ Odoo webhook (order paid)

// //     public async Task<WebhookResultDto> OdooOrderPaid(Guid integrationId, string? secretHeader, JsonElement body, CancellationToken ct)
// //     {
// //         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == integrationId && x.Provider == PosProvider.Odoo && x.IsActive, ct)
// //                 ?? throw new UnauthorizedException("Unknown connection.");
// //         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");
// //         var a = Encoding.UTF8.GetBytes(secret);
// //         var b = Encoding.UTF8.GetBytes(secretHeader ?? "");
// //         if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b)) throw new UnauthorizedException("Bad secret.");

// //         var orderId = 0;
// //         if (body.ValueKind != JsonValueKind.Object || !(TryInt(body, "id", out orderId) || TryInt(body, "_id", out orderId)))
// //             return Skipped("The webhook body has no order id.");

// //         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Odoo API key is missing. Edit the connection.");
// //         var order = await _odoo.GetPosOrder(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, orderId, ct);
// //         if (order is null) return Skipped("Order not found in Odoo.");
// //         if (order.State is not ("paid" or "done" or "invoiced")) return Skipped($"Order is '{order.State}', not paid yet.");
// //         if (order.Total <= 0 || order.Lines.Any(l => l.Quantity < 0)) return Skipped("Returns and refunds are not handled by the webhook.");

// //         Member? member = null;
// //         var tries = new List<MemberLookupDto>();
// //         if (!string.IsNullOrWhiteSpace(order.PartnerBarcode)) tries.Add(new MemberLookupDto { Barcode = order.PartnerBarcode });
// //         if (!string.IsNullOrWhiteSpace(order.PartnerPhone)) tries.Add(new MemberLookupDto { PhoneNumber = order.PartnerPhone });
// //         foreach (var t in tries)
// //         {
// //             try { member = await _earning.ResolveMemberAsync(t, false, ct); break; }
// //             catch (AppException) { }
// //         }
// //         if (member is null) return Skipped("No Maskhur member matched the customer on this order. Put the card number in the customer's Barcode field in Odoo.");

// //         var lines = order.Lines.Where(l => l.Total > 0)
// //             .Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.Total }).ToList();
// //         var tx = await ProcessSale(i, member, orderId.ToString(CultureInfo.InvariantCulture), order.Reference, order.At, order.Total, "KWD", lines, null, ct);
// //         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded.", Transaction = tx };
// //     }

// //     // ------------------------------------------------------------------ small JSON helpers

// //     private static WebhookResultDto Skipped(string why) => new() { Processed = false, Message = why };

// //     private static string? Text(JsonElement e, string name) =>
// //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

// //     private static string? Nested(JsonElement e, string parent, string name) =>
// //         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? Text(p, name) : null;

// //     /// <summary>Shopify sends money as strings ("12.500"); Odoo as numbers.</summary>
// //     private static decimal Number(JsonElement e, string name)
// //     {
// //         if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return 0m;
// //         if (v.ValueKind == JsonValueKind.Number) return v.GetDecimal();
// //         return v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
// //     }

// //     private static bool TryInt(JsonElement e, string name, out int value)
// //     {
// //         value = 0;
// //         return e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out value);
// //     }

// //     private static DateTime? ParseDate(string? s) =>
// //         DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
// // }

// using System.Globalization;
// using System.Security.Cryptography;
// using System.Text;
// using System.Text.Json;
// using Maskhur.Api.Common;
// using Maskhur.Api.Data;
// using Maskhur.Api.Helpers;
// using Maskhur.Api.Modules.Earning.Dtos;
// using Maskhur.Api.Modules.Earning.Services;
// using Maskhur.Api.Modules.Integrations.Dtos;
// using Maskhur.Api.Modules.Integrations.Models;
// using Maskhur.Api.Modules.Loyalty.Services;
// using Maskhur.Api.Modules.Members.Models;
// using Maskhur.Api.Modules.Redemptions.Dtos;
// using Maskhur.Api.Modules.Redemptions.Services;
// using Maskhur.Api.Modules.Refunds.Dtos;
// using Maskhur.Api.Modules.Refunds.Services;
// using Microsoft.EntityFrameworkCore;

// namespace Maskhur.Api.Modules.Integrations.Services;

// /// <summary>
// /// What Odoo and Shopify call. Two ways in: (1) the REST endpoints with an API key, for a POS screen or script that wants to
// /// scan a card, show points and redeem; (2) webhooks that report a paid order so points are awarded without anyone clicking.
// /// Both end in the same earning and redeeming code the Maskhur counter uses, so the rules never differ between systems.
// /// </summary>
// public class PosApiService
// {
//     private readonly AppDbContext _db;
//     private readonly EarningService _earning;
//     private readonly RedemptionsService _redemptions;
//     private readonly SecretProtector _secrets;
//     private readonly OdooClient _odoo;
//     private readonly ShopifyClient _shopify;
//     private readonly OnlineRedemptionService _online;
//     private readonly RefundsService _refunds;

//     public PosApiService(AppDbContext db, EarningService earning, RedemptionsService redemptions, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify, OnlineRedemptionService online, RefundsService refunds)
//     {
//         _db = db; _earning = earning; _redemptions = redemptions; _secrets = secrets; _odoo = odoo; _shopify = shopify; _online = online; _refunds = refunds;
//     }

//     // ------------------------------------------------------------------ API key

//     public async Task<PosIntegration> Authenticate(string? apiKey, CancellationToken ct)
//     {
//         if (string.IsNullOrWhiteSpace(apiKey)) throw new UnauthorizedException("Send your API key in the X-Api-Key header.");
//         var hash = TokenHelper.Sha256(apiKey.Trim());
//         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.ApiKeyHash == hash, ct);
//         if (i is null || !i.IsActive) throw new UnauthorizedException("The API key is not valid.");
//         var businessActive = await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == i.BusinessId && b.IsActive, ct);
//         if (!businessActive) throw new ForbiddenException("This business is switched off.");
//         return i;
//     }

//     // ------------------------------------------------------------------ one billing system for several businesses and branches

//     /// <summary>
//     /// A connection with a Shops table serves several businesses. The call must say which shop it is for (branchId or shopId); the connection is then
//     /// treated as belonging to that shop's business, and the shop's branch is returned. A connection without shops works as before.
//     /// </summary>
//     private async Task<(PosIntegration I, Guid? Branch)> Scope(PosIntegration i, Guid? branchId, string? shopId, CancellationToken ct)
//     {
//         var shops = await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == i.Id).ToListAsync(ct);
//         if (shops.Count == 0) return (i, branchId);
//         PosShop? shop = null;
//         if (branchId.HasValue) shop = shops.FirstOrDefault(x => x.BranchId == branchId.Value);
//         else if (!string.IsNullOrWhiteSpace(shopId)) shop = shops.FirstOrDefault(x => x.ExternalId == shopId.Trim());
//         if (shop is null) throw new BadRequestException("This connection serves several shops. Send the branchId (or the shopId) of a shop that is mapped in the portal.");
//         if (!await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == shop.BusinessId && b.IsActive, ct)) throw new ForbiddenException("This business is switched off.");
//         i.BusinessId = shop.BusinessId;   // i was read without tracking, so this is never saved
//         return (i, shop.BranchId);
//     }

//     /// <summary>For a call that only carries a redemption id: the redemption already knows its business.</summary>
//     private async Task<PosIntegration> ScopeByRedemption(PosIntegration i, Guid redemptionId, CancellationToken ct)
//     {
//         var businesses = await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == i.Id).Select(s => s.BusinessId).Distinct().ToListAsync(ct);
//         if (businesses.Count == 0) return i;
//         var b = await _db.Redemptions.AsNoTracking().Where(r => r.Id == redemptionId).Select(r => (Guid?)r.BusinessId).FirstOrDefaultAsync(ct);
//         if (b.HasValue && businesses.Contains(b.Value)) i.BusinessId = b.Value;
//         return i;
//     }

//     /// <summary>For a return: the original sale knows its business.</summary>
//     private async Task<PosIntegration> ScopeBySale(PosIntegration i, string externalOrderId, CancellationToken ct)
//     {
//         if (!await _db.PosShops.AsNoTracking().AnyAsync(s => s.PosIntegrationId == i.Id, ct)) return i;
//         var id = externalOrderId.Trim();
//         var b = await _db.PosTransactions.AsNoTracking().Where(t => t.PosIntegrationId == i.Id && (t.ExternalReference == id || t.ReceiptNumber == id))
//             .Select(t => (Guid?)t.BusinessId).FirstOrDefaultAsync(ct);
//         if (b.HasValue) i.BusinessId = b.Value;
//         return i;
//     }

//     private static SaleSource SourceOf(PosIntegration i) => i.Provider == PosProvider.Odoo ? SaleSource.Odoo : SaleSource.Shopify;

//     private async Task<Guid> ResolveBranch(PosIntegration i, Guid? requested, CancellationToken ct)
//     {
//         var id = requested ?? i.DefaultBranchId;
//         if (id.HasValue)
//         {
//             if (!await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == id && b.BusinessId == i.BusinessId && b.IsActive, ct))
//                 throw new BadRequestException("That branch is not an active branch of this business.");
//             return id.Value;
//         }
//         var first = await _db.Branches.AsNoTracking().Where(b => b.BusinessId == i.BusinessId && b.IsActive).OrderBy(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
//         return first ?? throw new BadRequestException("This business has no active branch. Create one first.");
//     }

//     // ------------------------------------------------------------------ REST: scan, earn, redeem

//     /// <summary>Scan the card barcode: returns the name, card level, points and whether they can be redeemed.</summary>
//     public async Task<MemberLookupResultDto> Lookup(string? apiKey, MemberLookupDto request, CancellationToken ct)
//     {
//         var (i, _) = await Scope(await Authenticate(apiKey, ct), request.BranchId, request.ShopId, ct);
//         return await _earning.LookupMemberCore(i.BusinessId, request, ct);
//     }

//     public async Task<PosTransactionDto> Sale(string? apiKey, PosSaleRequestDto request, CancellationToken ct)
//     {
//         var (i, scopedBranch) = await Scope(await Authenticate(apiKey, ct), request.BranchId, request.ShopId, ct);
//         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.MemberBarcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
//         return await ProcessSale(i, member, request.ExternalOrderId.Trim(), request.ReceiptNumber, request.TransactionTime, request.GrossAmount, request.Currency,
//             request.Lines.Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category }).ToList(),
//             scopedBranch ?? request.BranchId, ct);
//     }

//     private async Task<PosTransactionDto> ProcessSale(PosIntegration i, Member member, string externalId, string? receipt, DateTime? at, decimal? gross, string? currency,
//         List<EarnLineInput> lines, Guid? branchId, CancellationToken ct)
//     {
//         if (string.IsNullOrWhiteSpace(externalId)) throw new BadRequestException("ExternalOrderId is required.");
//         var branch = await ResolveBranch(i, branchId, ct);
//         var total = gross is > 0 ? gross.Value : lines.Sum(l => l.LineAmount);
//         var source = SourceOf(i);
//         var save = await _earning.RecordSaleAsync(new SaleCommand
//         {
//             BusinessId = i.BusinessId, BranchId = branch, PosIntegrationId = i.Id, Member = member, GrossAmount = total,
//             Currency = string.IsNullOrWhiteSpace(currency) ? "KWD" : currency.Trim().ToUpperInvariant(),
//             ReceiptNumber = string.IsNullOrWhiteSpace(receipt) ? externalId : receipt.Trim(), IdempotencyKey = $"{source}:{externalId}".ToLowerInvariant(),
//             TransactionTime = at ?? DateTime.UtcNow, Source = source, ExternalReference = externalId, Lines = lines
//         }, ct);
//         return save;
//     }

//     /// <summary>A customer returned goods in the shop. Takes back the points earned on that sale (all of them, or in proportion to the returned amount).</summary>
//     public async Task<RefundDto> Refund(string? apiKey, PosRefundRequestDto request, string? idempotencyKey, CancellationToken ct)
//     {
//         var i = await Authenticate(apiKey, ct);
//         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot take the points back twice.");
//         if (string.IsNullOrWhiteSpace(request.ExternalOrderId)) throw new BadRequestException("ExternalOrderId is required.");
//         i = await ScopeBySale(i, request.ExternalOrderId, ct);
//         var codes = (request.ProductCodes ?? new List<string>()).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
//         if (codes.Count == 0 && request.Type == RefundType.Partial && (request.Amount ?? 0) <= 0) throw new BadRequestException("For a partial return send the ProductCodes of the returned products (or the Amount of the returned goods).");
//         var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Goods returned" : request.Reason.Trim();
//         var refundRequest = new RefundRequestDto { Type = request.Type, Amount = request.Amount, Reason = reason };
//         if (codes.Count > 0)
//         {
//             // Return of chosen products: take back exactly the points those products earned.
//             var externalId = request.ExternalOrderId.Trim();
//             var sale = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.BusinessId == i.BusinessId && t.ExternalReference == externalId, ct)
//                 ?? await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.BusinessId == i.BusinessId && t.ReceiptNumber == externalId, ct)
//                 ?? throw new NotFoundException("No sale with this ExternalOrderId was recorded, so there are no points to take back.");
//             var open = await _db.PosTransactionLines.AsNoTracking().Where(l => l.PosTransactionId == sale.Id && l.RefundedAt == null).ToListAsync(ct);
//             var ids = new List<Guid>();
//             foreach (var code in codes)
//             {
//                 var line = open.FirstOrDefault(l => !ids.Contains(l.Id) && string.Equals(l.ProductCode, code, StringComparison.OrdinalIgnoreCase));
//                 if (line is null) throw new BadRequestException($"Product '{code}' is not on this sale, or it was already returned.");
//                 ids.Add(line.Id);
//             }
//             refundRequest.LineIds = ids;
//             refundRequest.Type = RefundType.Partial;
//         }
//         var refund = await _refunds.RefundFromIntegration(i.BusinessId, request.ExternalOrderId.Trim(),
//             refundRequest, "pos-refund:" + idempotencyKey.Trim(), ct);
//         return refund ?? throw new NotFoundException("No sale with this ExternalOrderId was recorded, so there are no points to take back.");
//     }

//     public async Task<RedemptionDto> Redeem(string? apiKey, PosRedeemRequestDto request, string? idempotencyKey, CancellationToken ct)
//     {
//         var (i, scopedBranch) = await Scope(await Authenticate(apiKey, ct), request.BranchId, request.ShopId, ct);
//         if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot hold the points twice.");
//         var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.Barcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
//         var branch = await ResolveBranch(i, scopedBranch ?? request.BranchId, ct);
//         await _db.SaveChangesAsync(ct);   // stores that a QR token was used
//         return await _redemptions.CreateHoldCore(i.BusinessId, branch, null, i.Id,
//             new CreateRedemptionDto { BranchId = branch, MemberId = member.Id, Points = request.Points, BillAmount = request.BillAmount }, idempotencyKey, ct);
//     }

//     public async Task<RedemptionDto> GetRedemption(string? apiKey, Guid id, CancellationToken ct)
//     {
//         var i = await ScopeByRedemption(await Authenticate(apiKey, ct), id, ct);
//         return await _redemptions.GetCore(id, i.BusinessId, ct);
//     }

//     /// <summary>Completes the redemption once the member approved it. Shopify also gets a one-time discount code to apply to the order.</summary>
//     public async Task<RedemptionDto> ConfirmRedemption(string? apiKey, Guid id, CancellationToken ct)
//     {
//         var i = await ScopeByRedemption(await Authenticate(apiKey, ct), id, ct);
//         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
//         string? code = null;
//         if (i.Provider == PosProvider.Shopify)
//         {
//             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
//             if (current.DiscountCode is null)
//             {
//                 var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");
//                 code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
//                 await _shopify.CreateDiscountCode(i.BaseUrl, token, code, current.DiscountAmount, DateTime.UtcNow.AddMinutes(30), ct);
//             }
//         }
//         return await _redemptions.ConfirmCore(id, i.BusinessId, code, ct);
//     }

//     /// <summary>
//     /// Shopify checkout flow. After the member approved in the app, this creates the one-time discount code and keeps the points on hold
//     /// (60 minutes). The points are spent only when Shopify says the order was paid with that code; if it is never paid, they return.
//     /// </summary>
//     public async Task<RedemptionDto> PrepareShopifyCode(string? apiKey, Guid id, CancellationToken ct)
//     {
//         var i = await Authenticate(apiKey, ct);
//         if (i.Provider != PosProvider.Shopify) throw new BadRequestException("This call is only for Shopify connections.");
//         await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
//         var current = await _redemptions.GetCore(id, i.BusinessId, ct);
//         if (current.DiscountCode is not null) return current;   // a retry: hand back the same code
//         var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");

//         var code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
//         var now = DateTime.UtcNow;
//         var r = await _db.Redemptions.FirstAsync(x => x.Id == id && x.BusinessId == i.BusinessId, ct);
//         r.DiscountCode = code;
//         r.HoldExpiresAt = now.AddMinutes(OnlineRedemptionService.HoldMinutes);
//         await _db.SaveChangesAsync(ct);
//         try
//         {
//             await _shopify.CreateDiscountCode(i.BaseUrl, token, code, r.DiscountAmount, now.AddMinutes(OnlineRedemptionService.CodeMinutes), ct, r.BillAmount);
//         }
//         catch
//         {
//             r.DiscountCode = null;
//             await _db.SaveChangesAsync(ct);
//             await _redemptions.CancelCore(id, i.BusinessId, ct);   // no code could be made: give the points back
//             throw;
//         }
//         return await _redemptions.GetCore(id, i.BusinessId, ct);
//     }

//     public async Task<RedemptionDto> CancelRedemption(string? apiKey, Guid id, CancellationToken ct)
//     {
//         var i = await ScopeByRedemption(await Authenticate(apiKey, ct), id, ct);
//         // If a Shopify code was already made, switch it off so it cannot be used after the points went back.
//         if (i.Provider == PosProvider.Shopify)
//         {
//             var current = await _redemptions.GetCore(id, i.BusinessId, ct);
//             var token = _secrets.Unprotect(i.CredentialProtected);
//             if (current.DiscountCode is not null && current.Status == RedemptionStatus.Hold)
//             {
//                 // The points must not come back while the code still works: if Shopify cannot switch it off now, keep everything as it is so the call can be repeated.
//                 var off = token is not null && await _shopify.DeactivateDiscountCode(i.BaseUrl, token, current.DiscountCode, ct);
//                 if (!off) throw new BadRequestException("The discount code could not be switched off in Shopify yet, so the points were not released. Please try cancelling again in a moment.");
//             }
//         }
//         return await _redemptions.CancelCore(id, i.BusinessId, ct);
//     }

//     // ------------------------------------------------------------------ Shopify webhook (orders/paid)

//     /// <summary>Checks that a Shopify webhook really came from the connected shop (signature) and returns that connection.</summary>
//     private async Task<PosIntegration> VerifyShopify(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
//     {
//         var shop = (shopDomain ?? "").Trim().ToLowerInvariant();
//         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Provider == PosProvider.Shopify && x.IsActive && x.BaseUrl == shop, ct)
//                 ?? throw new UnauthorizedException("Unknown shop.");
//         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");

//         byte[] sent;
//         try { sent = Convert.FromBase64String(hmacHeader ?? ""); } catch (FormatException) { throw new UnauthorizedException("Bad signature."); }
//         var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
//         if (!CryptographicOperations.FixedTimeEquals(sent, expected)) throw new UnauthorizedException("Bad signature.");
//         return i;
//     }

//     /// <summary>Shopify "Order creation": spends the held points when the order used a Maskhur code. This is what makes cash-on-delivery work, because such an order is only "paid" much later. Earning still happens on "paid".</summary>
//     public async Task<WebhookResultDto> ShopifyOrderCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
//     {
//         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
//         using var doc = JsonDocument.Parse(body);
//         var o = doc.RootElement;
//         await LowerStock(i.BusinessId, o, ct);   // keeps the stock numbers in the portal up to date between imports
//         if (!(o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)) return Skipped("No discount codes on this order.");
//         var note = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
//         return note is null ? Skipped("No held Maskhur code on this order.") : new WebhookResultDto { Processed = true, Message = note };
//     }

//     /// <summary>Takes the ordered pieces off the saved stock of each product. Only a display number: the shop stays the master, and the next import corrects it. Never fails the webhook.</summary>
//     private async Task LowerStock(Guid businessId, JsonElement order, CancellationToken ct)
//     {
//         try
//         {
//             if (!order.TryGetProperty("line_items", out var items) || items.ValueKind != JsonValueKind.Array) return;
//             var ordered = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
//             foreach (var l in items.EnumerateArray())
//             {
//                 var sku = Text(l, "sku")?.Trim();
//                 var q = (int)Number(l, "quantity");
//                 if (string.IsNullOrEmpty(sku) || q <= 0) continue;
//                 ordered[sku] = ordered.GetValueOrDefault(sku) + q;
//             }
//             if (ordered.Count == 0) return;
//             var codes = ordered.Keys.ToList();
//             var products = await _db.LoyaltyProducts.Where(p => p.BusinessId == businessId && p.StockQuantity != null && codes.Contains(p.ProductCode)).ToListAsync(ct);
//             foreach (var p in products) p.StockQuantity = Math.Max(0, p.StockQuantity!.Value - ordered[p.ProductCode]);
//             if (products.Count > 0) await _db.SaveChangesAsync(ct);
//         }
//         catch (Exception) { /* a display number must never stop an order from being processed */ }
//     }

//     /// <summary>Shopify "Order cancellation": gives back the points the customer spent, and takes back the points the order earned.</summary>
//     public async Task<WebhookResultDto> ShopifyOrderCancelled(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
//     {
//         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
//         using var doc = JsonDocument.Parse(body);
//         var o = doc.RootElement;
//         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
//         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");
//         var notes = new List<string>();
//         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
//         {
//             var back = await _online.ReverseByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);
//             if (back is not null) notes.Add(back);
//         }
//         try
//         {
//             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
//                 new RefundRequestDto { Type = RefundType.Full, Reason = "Order cancelled in Shopify" }, "shopify-cancel:" + orderId, ct);
//             if (refund is not null) notes.Add($"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : "."));
//         }
//         catch (AppException e) { notes.Add(e.Message); }
//         return notes.Count == 0 ? Skipped("Nothing to reverse for this order.") : new WebhookResultDto { Processed = true, Message = string.Join(" ", notes) };
//     }

//     /// <summary>Shopify "Refund creation": takes back the earned points in proportion to the refunded amount.</summary>
//     public async Task<WebhookResultDto> ShopifyRefundCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
//     {
//         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
//         using var doc = JsonDocument.Parse(body);
//         var o = doc.RootElement;
//         var refundId = o.TryGetProperty("id", out var rid) ? rid.ToString() : null;
//         var orderId = o.TryGetProperty("order_id", out var oid) ? oid.ToString() : null;
//         if (string.IsNullOrEmpty(refundId) || string.IsNullOrEmpty(orderId)) return Skipped("No refund or order id.");

//         decimal amount = 0;
//         if (o.TryGetProperty("refund_line_items", out var rli) && rli.ValueKind == JsonValueKind.Array)
//             foreach (var l in rli.EnumerateArray()) amount += Number(l, "subtotal");
//         if (amount <= 0 && o.TryGetProperty("transactions", out var trs) && trs.ValueKind == JsonValueKind.Array)
//             foreach (var t in trs.EnumerateArray()) if ((Text(t, "kind") ?? "").Equals("refund", StringComparison.OrdinalIgnoreCase)) amount += Number(t, "amount");
//         if (amount <= 0) return Skipped("This refund has no amount.");
//         try
//         {
//             var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
//                 new RefundRequestDto { Type = RefundType.Partial, Amount = amount, Reason = "Refund " + refundId + " in Shopify" }, "shopify-refund:" + refundId, ct);
//             if (refund is null) return Skipped("No points were earned on this order.");
//             return new WebhookResultDto { Processed = true, Message = $"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : ".") };
//         }
//         catch (AppException e) { return Skipped(e.Message); }
//     }

//     public async Task<WebhookResultDto> ShopifyOrderPaid(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
//     {
//         var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);

//         using var doc = JsonDocument.Parse(body);
//         var o = doc.RootElement;
//         var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
//         if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");

//         // A Maskhur points code used on this order? Then spend the held points. This never blocks earning below.
//         string? redeemNote = null;
//         if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
//             redeemNote = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);

//         var currency = Text(o, "currency") ?? "KWD";
//         if (!currency.Equals("KWD", StringComparison.OrdinalIgnoreCase)) return Skipped($"Order is in {currency}; only KWD earns points.");

//         // Who bought? A Maskhur card number saved on the order, else the customer's phone number.
//         Member? member = null;
//         var candidates = new List<MemberLookupDto>();
//         if (o.TryGetProperty("note_attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
//             foreach (var a in attrs.EnumerateArray())
//             {
//                 var n = Text(a, "name")?.ToLowerInvariant();
//                 if (n is "maskhur_barcode" or "maskhur" or "membership" or "membership_number") candidates.Add(new MemberLookupDto { Barcode = Text(a, "value") });
//             }
//         foreach (var phone in new[] { Nested(o, "customer", "phone"), Text(o, "phone"), Nested(o, "billing_address", "phone"), Nested(o, "shipping_address", "phone") })
//             if (!string.IsNullOrWhiteSpace(phone)) candidates.Add(new MemberLookupDto { PhoneNumber = phone });
//         foreach (var c in candidates)
//         {
//             try { member = await _earning.ResolveMemberAsync(c, false, ct); break; }
//             catch (AppException) { /* try the next way of identifying the customer */ }
//         }
//         if (member is null) return Skipped("No Maskhur member matched this order (no card number or known phone).");

//         var lines = new List<EarnLineInput>();
//         if (o.TryGetProperty("line_items", out var items) && items.ValueKind == JsonValueKind.Array)
//             foreach (var l in items.EnumerateArray())
//             {
//                 var qty = Number(l, "quantity"); if (qty <= 0) qty = 1;
//                 // Order-level discount codes (including a Maskhur points code) are listed in discount_allocations, not always in total_discount.
//                 var allocated = 0m;
//                 if (l.TryGetProperty("discount_allocations", out var das) && das.ValueKind == JsonValueKind.Array)
//                     foreach (var da in das.EnumerateArray()) allocated += Number(da, "amount");
//                 var amount = Number(l, "price") * qty - Math.Max(Number(l, "total_discount"), allocated);
//                 if (amount <= 0) continue;
//                 lines.Add(new EarnLineInput { ProductCode = Text(l, "sku"), Name = Text(l, "name") ?? Text(l, "title"), Quantity = qty, LineAmount = amount });
//             }
//         if (lines.Count == 0) return Skipped("The order has no paid lines.");

//         var tx = await ProcessSale(i, member, orderId, Text(o, "name"), ParseDate(Text(o, "processed_at") ?? Text(o, "created_at")), Math.Max(Number(o, "total_price"), lines.Sum(x => x.LineAmount)), currency, lines, null, ct);
//         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded." + (redeemNote is null ? "" : " " + redeemNote), Transaction = tx };
//     }

//     // ------------------------------------------------------------------ Odoo webhook (order paid)

//     public async Task<WebhookResultDto> OdooOrderPaid(Guid integrationId, string? secretHeader, JsonElement body, CancellationToken ct)
//     {
//         var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == integrationId && x.Provider == PosProvider.Odoo && x.IsActive, ct)
//                 ?? throw new UnauthorizedException("Unknown connection.");
//         var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");
//         var a = Encoding.UTF8.GetBytes(secret);
//         var b = Encoding.UTF8.GetBytes(secretHeader ?? "");
//         if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b)) throw new UnauthorizedException("Bad secret.");

//         var orderId = 0;
//         if (body.ValueKind != JsonValueKind.Object || !(TryInt(body, "id", out orderId) || TryInt(body, "_id", out orderId)))
//             return Skipped("The webhook body has no order id.");

//         var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Odoo API key is missing. Edit the connection.");
//         var order = await _odoo.GetPosOrder(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, orderId, ct);
//         if (order is null) return Skipped("Order not found in Odoo.");
//         if (order.State is not ("paid" or "done" or "invoiced")) return Skipped($"Order is '{order.State}', not paid yet.");
//         if (order.Total <= 0 || order.Lines.Any(l => l.Quantity < 0)) return Skipped("Returns and refunds are not handled by the webhook.");

//         // One Odoo for several businesses: the shop the order was sold in decides the business and the branch.
//         Guid? shopBranch = null;
//         var shops = await _db.PosShops.AsNoTracking().Where(x => x.PosIntegrationId == i.Id).ToListAsync(ct);
//         if (shops.Count > 0)
//         {
//             var shop = order.ShopId.HasValue ? shops.FirstOrDefault(x => x.ExternalId == order.ShopId.Value.ToString(CultureInfo.InvariantCulture)) : null;
//             if (shop is null)
//                 return Skipped($"The Odoo shop '{order.ShopName ?? order.ShopId?.ToString() ?? "unknown"}' is not mapped to a Maskhur business and branch. Open the connection in the portal, Shops, and map it.");
//             if (!await _db.Businesses.AsNoTracking().AnyAsync(biz => biz.Id == shop.BusinessId && biz.IsActive, ct)) return Skipped("The business of this shop is switched off.");
//             i.BusinessId = shop.BusinessId;   // i was read without tracking, so this is never saved
//             shopBranch = shop.BranchId;
//         }

//         Member? member = null;
//         var tries = new List<MemberLookupDto>();
//         if (!string.IsNullOrWhiteSpace(order.PartnerBarcode)) tries.Add(new MemberLookupDto { Barcode = order.PartnerBarcode });
//         if (!string.IsNullOrWhiteSpace(order.PartnerPhone)) tries.Add(new MemberLookupDto { PhoneNumber = order.PartnerPhone });
//         foreach (var t in tries)
//         {
//             try { member = await _earning.ResolveMemberAsync(t, false, ct); break; }
//             catch (AppException) { }
//         }
//         if (member is null) return Skipped("No Maskhur member matched the customer on this order. Put the card number in the customer's Barcode field in Odoo.");

//         var lines = order.Lines.Where(l => l.Total > 0)
//             .Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.Total }).ToList();
//         var tx = await ProcessSale(i, member, orderId.ToString(CultureInfo.InvariantCulture), order.Reference, order.At, order.Total, "KWD", lines, shopBranch, ct);
//         return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded.", Transaction = tx };
//     }

//     // ------------------------------------------------------------------ small JSON helpers

//     private static WebhookResultDto Skipped(string why) => new() { Processed = false, Message = why };

//     private static string? Text(JsonElement e, string name) =>
//         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

//     private static string? Nested(JsonElement e, string parent, string name) =>
//         e.ValueKind == JsonValueKind.Object && e.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? Text(p, name) : null;

//     /// <summary>Shopify sends money as strings ("12.500"); Odoo as numbers.</summary>
//     private static decimal Number(JsonElement e, string name)
//     {
//         if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return 0m;
//         if (v.ValueKind == JsonValueKind.Number) return v.GetDecimal();
//         return v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
//     }

//     private static bool TryInt(JsonElement e, string name, out int value)
//     {
//         value = 0;
//         return e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out value);
//     }

//     private static DateTime? ParseDate(string? s) =>
//         DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
// }

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Maskhur.Api.Common;
using Maskhur.Api.Data;
using Maskhur.Api.Helpers;
using Maskhur.Api.Modules.Earning.Dtos;
using Maskhur.Api.Modules.Earning.Services;
using Maskhur.Api.Modules.Integrations.Dtos;
using Maskhur.Api.Modules.Integrations.Models;
using Maskhur.Api.Modules.Loyalty.Services;
using Maskhur.Api.Modules.Members.Models;
using Maskhur.Api.Modules.Redemptions.Dtos;
using Maskhur.Api.Modules.Redemptions.Services;
using Maskhur.Api.Modules.Refunds.Dtos;
using Maskhur.Api.Modules.Refunds.Services;
using Maskhur.Api.Modules.Rewards.Services;
using Microsoft.EntityFrameworkCore;

namespace Maskhur.Api.Modules.Integrations.Services;

/// <summary>
/// What Odoo and Shopify call. Two ways in: (1) the REST endpoints with an API key, for a POS screen or script that wants to
/// scan a card, show points and redeem; (2) webhooks that report a paid order so points are awarded without anyone clicking.
/// Both end in the same earning and redeeming code the Maskhur counter uses, so the rules never differ between systems.
/// </summary>
public class PosApiService
{
    private readonly AppDbContext _db;
    private readonly EarningService _earning;
    private readonly RedemptionsService _redemptions;
    private readonly SecretProtector _secrets;
    private readonly OdooClient _odoo;
    private readonly ShopifyClient _shopify;
    private readonly OnlineRedemptionService _online;
    private readonly RefundsService _refunds;
    private readonly CouponService _coupons;

    public PosApiService(AppDbContext db, EarningService earning, RedemptionsService redemptions, SecretProtector secrets, OdooClient odoo, ShopifyClient shopify, OnlineRedemptionService online, RefundsService refunds, CouponService coupons)
    {
        _db = db; _earning = earning; _redemptions = redemptions; _secrets = secrets; _odoo = odoo; _shopify = shopify; _online = online; _refunds = refunds; _coupons = coupons;
    }

    // ------------------------------------------------------------------ API key

    public async Task<PosIntegration> Authenticate(string? apiKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(apiKey)) throw new UnauthorizedException("Send your API key in the X-Api-Key header.");
        var hash = TokenHelper.Sha256(apiKey.Trim());
        var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.ApiKeyHash == hash, ct);
        if (i is null || !i.IsActive) throw new UnauthorizedException("The API key is not valid.");
        var businessActive = await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == i.BusinessId && b.IsActive, ct);
        if (!businessActive) throw new ForbiddenException("This business is switched off.");
        return i;
    }

    // ------------------------------------------------------------------ one billing system for several businesses and branches

    /// <summary>
    /// A connection with a Shops table serves several businesses. The call must say which shop it is for (branchId or shopId); the connection is then
    /// treated as belonging to that shop's business, and the shop's branch is returned. A connection without shops works as before.
    /// </summary>
    public async Task<(PosIntegration I, Guid? Branch)> Scope(PosIntegration i, Guid? branchId, string? shopId, CancellationToken ct)
    {
        var shops = await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == i.Id).ToListAsync(ct);
        if (shops.Count == 0) return (i, branchId);
        PosShop? shop = null;
        if (branchId.HasValue) shop = shops.FirstOrDefault(x => x.BranchId == branchId.Value);
        else if (!string.IsNullOrWhiteSpace(shopId)) shop = shops.FirstOrDefault(x => x.ExternalId == shopId.Trim());
        if (shop is null) throw new BadRequestException("This connection serves several shops. Send the branchId (or the shopId) of a shop that is mapped in the portal.");
        if (!await _db.Businesses.AsNoTracking().AnyAsync(b => b.Id == shop.BusinessId && b.IsActive, ct)) throw new ForbiddenException("This business is switched off.");
        i.BusinessId = shop.BusinessId;   // i was read without tracking, so this is never saved
        return (i, shop.BranchId);
    }

    /// <summary>For a call that only carries a redemption id: the redemption already knows its business.</summary>
    private async Task<PosIntegration> ScopeByRedemption(PosIntegration i, Guid redemptionId, CancellationToken ct)
    {
        var businesses = await _db.PosShops.AsNoTracking().Where(s => s.PosIntegrationId == i.Id).Select(s => s.BusinessId).Distinct().ToListAsync(ct);
        if (businesses.Count == 0) return i;
        var b = await _db.Redemptions.AsNoTracking().Where(r => r.Id == redemptionId).Select(r => (Guid?)r.BusinessId).FirstOrDefaultAsync(ct);
        if (b.HasValue && businesses.Contains(b.Value)) i.BusinessId = b.Value;
        return i;
    }

    /// <summary>For a return: the original sale knows its business.</summary>
    private async Task<PosIntegration> ScopeBySale(PosIntegration i, string externalOrderId, CancellationToken ct)
    {
        if (!await _db.PosShops.AsNoTracking().AnyAsync(s => s.PosIntegrationId == i.Id, ct)) return i;
        var id = externalOrderId.Trim();
        var b = await _db.PosTransactions.AsNoTracking().Where(t => t.PosIntegrationId == i.Id && (t.ExternalReference == id || t.ReceiptNumber == id))
            .Select(t => (Guid?)t.BusinessId).FirstOrDefaultAsync(ct);
        if (b.HasValue) i.BusinessId = b.Value;
        return i;
    }

    private static SaleSource SourceOf(PosIntegration i) => i.Provider == PosProvider.Odoo ? SaleSource.Odoo : SaleSource.Shopify;

    private async Task<Guid> ResolveBranch(PosIntegration i, Guid? requested, CancellationToken ct)
    {
        var id = requested ?? i.DefaultBranchId;
        if (id.HasValue)
        {
            if (!await _db.Branches.AsNoTracking().AnyAsync(b => b.Id == id && b.BusinessId == i.BusinessId && b.IsActive, ct))
                throw new BadRequestException("That branch is not an active branch of this business.");
            return id.Value;
        }
        var first = await _db.Branches.AsNoTracking().Where(b => b.BusinessId == i.BusinessId && b.IsActive).OrderBy(b => b.CreatedAt).Select(b => (Guid?)b.Id).FirstOrDefaultAsync(ct);
        return first ?? throw new BadRequestException("This business has no active branch. Create one first.");
    }

    // ------------------------------------------------------------------ REST: scan, earn, redeem

    /// <summary>Scan the card barcode: returns the name, card level, points and whether they can be redeemed.</summary>
    public async Task<MemberLookupResultDto> Lookup(string? apiKey, MemberLookupDto request, CancellationToken ct)
    {
        var (i, _) = await Scope(await Authenticate(apiKey, ct), request.BranchId, request.ShopId, ct);
        return await _earning.LookupMemberCore(i.BusinessId, request, ct);
    }

    public async Task<PosTransactionDto> Sale(string? apiKey, PosSaleRequestDto request, CancellationToken ct)
    {
        var (i, scopedBranch) = await Scope(await Authenticate(apiKey, ct), request.BranchId, request.ShopId, ct);
        var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.MemberBarcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
        return await ProcessSale(i, member, request.ExternalOrderId.Trim(), request.ReceiptNumber, request.TransactionTime, request.GrossAmount, request.Currency,
            request.Lines.Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.LineAmount, CategoryHint = l.Category }).ToList(),
            scopedBranch ?? request.BranchId, ct);
    }

    private async Task<PosTransactionDto> ProcessSale(PosIntegration i, Member member, string externalId, string? receipt, DateTime? at, decimal? gross, string? currency,
        List<EarnLineInput> lines, Guid? branchId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(externalId)) throw new BadRequestException("ExternalOrderId is required.");
        var branch = await ResolveBranch(i, branchId, ct);
        var total = gross is > 0 ? gross.Value : lines.Sum(l => l.LineAmount);
        var source = SourceOf(i);
        var save = await _earning.RecordSaleAsync(new SaleCommand
        {
            BusinessId = i.BusinessId, BranchId = branch, PosIntegrationId = i.Id, Member = member, GrossAmount = total,
            Currency = string.IsNullOrWhiteSpace(currency) ? "KWD" : currency.Trim().ToUpperInvariant(),
            ReceiptNumber = string.IsNullOrWhiteSpace(receipt) ? externalId : receipt.Trim(), IdempotencyKey = $"{source}:{externalId}".ToLowerInvariant(),
            TransactionTime = at ?? DateTime.UtcNow, Source = source, ExternalReference = externalId, Lines = lines
        }, ct);
        return save;
    }

    /// <summary>A customer returned goods in the shop. Takes back the points earned on that sale (all of them, or in proportion to the returned amount).</summary>
    public async Task<RefundDto> Refund(string? apiKey, PosRefundRequestDto request, string? idempotencyKey, CancellationToken ct)
    {
        var i = await Authenticate(apiKey, ct);
        if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot take the points back twice.");
        if (string.IsNullOrWhiteSpace(request.ExternalOrderId)) throw new BadRequestException("ExternalOrderId is required.");
        i = await ScopeBySale(i, request.ExternalOrderId, ct);
        var codes = (request.ProductCodes ?? new List<string>()).Where(c => !string.IsNullOrWhiteSpace(c)).Select(c => c.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (codes.Count == 0 && request.Type == RefundType.Partial && (request.Amount ?? 0) <= 0) throw new BadRequestException("For a partial return send the ProductCodes of the returned products (or the Amount of the returned goods).");
        var reason = string.IsNullOrWhiteSpace(request.Reason) ? "Goods returned" : request.Reason.Trim();
        var refundRequest = new RefundRequestDto { Type = request.Type, Amount = request.Amount, Reason = reason };
        if (codes.Count > 0)
        {
            // Return of chosen products: take back exactly the points those products earned.
            var externalId = request.ExternalOrderId.Trim();
            var sale = await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.BusinessId == i.BusinessId && t.ExternalReference == externalId, ct)
                ?? await _db.PosTransactions.AsNoTracking().FirstOrDefaultAsync(t => t.BusinessId == i.BusinessId && t.ReceiptNumber == externalId, ct)
                ?? throw new NotFoundException("No sale with this ExternalOrderId was recorded, so there are no points to take back.");
            var open = await _db.PosTransactionLines.AsNoTracking().Where(l => l.PosTransactionId == sale.Id && l.RefundedAt == null).ToListAsync(ct);
            var ids = new List<Guid>();
            foreach (var code in codes)
            {
                var line = open.FirstOrDefault(l => !ids.Contains(l.Id) && string.Equals(l.ProductCode, code, StringComparison.OrdinalIgnoreCase));
                if (line is null) throw new BadRequestException($"Product '{code}' is not on this sale, or it was already returned.");
                ids.Add(line.Id);
            }
            refundRequest.LineIds = ids;
            refundRequest.Type = RefundType.Partial;
        }
        var refund = await _refunds.RefundFromIntegration(i.BusinessId, request.ExternalOrderId.Trim(),
            refundRequest, "pos-refund:" + idempotencyKey.Trim(), ct);
        return refund ?? throw new NotFoundException("No sale with this ExternalOrderId was recorded, so there are no points to take back.");
    }

    public async Task<RedemptionDto> Redeem(string? apiKey, PosRedeemRequestDto request, string? idempotencyKey, CancellationToken ct)
    {
        var (i, scopedBranch) = await Scope(await Authenticate(apiKey, ct), request.BranchId, request.ShopId, ct);
        if (string.IsNullOrWhiteSpace(idempotencyKey)) throw new BadRequestException("Send an Idempotency-Key header so a retry cannot hold the points twice.");
        var member = await _earning.ResolveMemberAsync(new MemberLookupDto { Barcode = request.Barcode, PhoneNumber = request.PhoneNumber, CardToken = request.CardToken }, true, ct);
        var branch = await ResolveBranch(i, scopedBranch ?? request.BranchId, ct);
        await _db.SaveChangesAsync(ct);   // stores that a QR token was used
        return await _redemptions.CreateHoldCore(i.BusinessId, branch, null, i.Id,
            new CreateRedemptionDto { BranchId = branch, MemberId = member.Id, Points = request.Points, BillAmount = request.BillAmount }, idempotencyKey, ct);
    }

    public async Task<RedemptionDto> GetRedemption(string? apiKey, Guid id, CancellationToken ct)
    {
        var i = await ScopeByRedemption(await Authenticate(apiKey, ct), id, ct);
        return await _redemptions.GetCore(id, i.BusinessId, ct);
    }

    /// <summary>Completes the redemption once the member approved it. Shopify also gets a one-time discount code to apply to the order.</summary>
    public async Task<RedemptionDto> ConfirmRedemption(string? apiKey, Guid id, CancellationToken ct)
    {
        var i = await ScopeByRedemption(await Authenticate(apiKey, ct), id, ct);
        await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
        string? code = null;
        if (i.Provider == PosProvider.Shopify)
        {
            var current = await _redemptions.GetCore(id, i.BusinessId, ct);
            if (current.DiscountCode is null)
            {
                var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");
                code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
                await _shopify.CreateDiscountCode(i.BaseUrl, token, code, current.DiscountAmount, DateTime.UtcNow.AddMinutes(30), ct);
            }
        }
        return await _redemptions.ConfirmCore(id, i.BusinessId, code, ct);
    }

    /// <summary>
    /// Shopify checkout flow. After the member approved in the app, this creates the one-time discount code and keeps the points on hold
    /// (60 minutes). The points are spent only when Shopify says the order was paid with that code; if it is never paid, they return.
    /// </summary>
    public async Task<RedemptionDto> PrepareShopifyCode(string? apiKey, Guid id, CancellationToken ct)
    {
        var i = await Authenticate(apiKey, ct);
        if (i.Provider != PosProvider.Shopify) throw new BadRequestException("This call is only for Shopify connections.");
        await _redemptions.CheckConfirmableAsync(id, i.BusinessId, ct);
        var current = await _redemptions.GetCore(id, i.BusinessId, ct);
        if (current.DiscountCode is not null) return current;   // a retry: hand back the same code
        var token = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Shopify access token is missing. Edit the connection.");

        var code = "MSK" + TokenHelper.GenerateSecureToken(12).Replace("-", "").Replace("_", "").ToUpperInvariant()[..8];
        var now = DateTime.UtcNow;
        var r = await _db.Redemptions.FirstAsync(x => x.Id == id && x.BusinessId == i.BusinessId, ct);
        r.DiscountCode = code;
        r.HoldExpiresAt = now.AddMinutes(OnlineRedemptionService.HoldMinutes);
        await _db.SaveChangesAsync(ct);
        try
        {
            await _shopify.CreateDiscountCode(i.BaseUrl, token, code, r.DiscountAmount, now.AddMinutes(OnlineRedemptionService.CodeMinutes), ct, r.BillAmount);
        }
        catch
        {
            r.DiscountCode = null;
            await _db.SaveChangesAsync(ct);
            await _redemptions.CancelCore(id, i.BusinessId, ct);   // no code could be made: give the points back
            throw;
        }
        return await _redemptions.GetCore(id, i.BusinessId, ct);
    }

    public async Task<RedemptionDto> CancelRedemption(string? apiKey, Guid id, CancellationToken ct)
    {
        var i = await ScopeByRedemption(await Authenticate(apiKey, ct), id, ct);
        // If a Shopify code was already made, switch it off so it cannot be used after the points went back.
        if (i.Provider == PosProvider.Shopify)
        {
            var current = await _redemptions.GetCore(id, i.BusinessId, ct);
            var token = _secrets.Unprotect(i.CredentialProtected);
            if (current.DiscountCode is not null && current.Status == RedemptionStatus.Hold)
            {
                // The points must not come back while the code still works: if Shopify cannot switch it off now, keep everything as it is so the call can be repeated.
                var off = token is not null && await _shopify.DeactivateDiscountCode(i.BaseUrl, token, current.DiscountCode, ct);
                if (!off) throw new BadRequestException("The discount code could not be switched off in Shopify yet, so the points were not released. Please try cancelling again in a moment.");
            }
        }
        return await _redemptions.CancelCore(id, i.BusinessId, ct);
    }

    // ------------------------------------------------------------------ Shopify webhook (orders/paid)

    /// <summary>Checks that a Shopify webhook really came from the connected shop (signature) and returns that connection.</summary>
    private async Task<PosIntegration> VerifyShopify(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
    {
        var shop = (shopDomain ?? "").Trim().ToLowerInvariant();
        var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Provider == PosProvider.Shopify && x.IsActive && x.BaseUrl == shop, ct)
                ?? throw new UnauthorizedException("Unknown shop.");
        var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");

        byte[] sent;
        try { sent = Convert.FromBase64String(hmacHeader ?? ""); } catch (FormatException) { throw new UnauthorizedException("Bad signature."); }
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body);
        if (!CryptographicOperations.FixedTimeEquals(sent, expected)) throw new UnauthorizedException("Bad signature.");
        return i;
    }

    /// <summary>Shopify "Order creation": spends the held points when the order used a Maskhur code. This is what makes cash-on-delivery work, because such an order is only "paid" much later. Earning still happens on "paid".</summary>
    public async Task<WebhookResultDto> ShopifyOrderCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
    {
        var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
        using var doc = JsonDocument.Parse(body);
        var o = doc.RootElement;
        await LowerStock(i.BusinessId, o, ct);   // keeps the stock numbers in the portal up to date between imports
        if (!(o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)) return Skipped("No discount codes on this order.");
        var codes = dcs.EnumerateArray().Select(d => Text(d, "code") ?? "").ToList();
        var note = await _online.ConfirmByOrderCodes(i, codes, ct);
        var used = await _coupons.MarkUsedByOrder(i, codes, o.TryGetProperty("id", out var oid) ? oid.ToString() : null, ct);   // reward coupons
        var all = string.Join(" ", new[] { note, used }.Where(x => x is not null));
        return all.Length == 0 ? Skipped("No Maskhur code on this order.") : new WebhookResultDto { Processed = true, Message = all };
    }

    /// <summary>Takes the ordered pieces off the saved stock of each product. Only a display number: the shop stays the master, and the next import corrects it. Never fails the webhook.</summary>
    private async Task LowerStock(Guid businessId, JsonElement order, CancellationToken ct)
    {
        try
        {
            if (!order.TryGetProperty("line_items", out var items) || items.ValueKind != JsonValueKind.Array) return;
            var ordered = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var l in items.EnumerateArray())
            {
                var sku = Text(l, "sku")?.Trim();
                var q = (int)Number(l, "quantity");
                if (string.IsNullOrEmpty(sku) || q <= 0) continue;
                ordered[sku] = ordered.GetValueOrDefault(sku) + q;
            }
            if (ordered.Count == 0) return;
            var codes = ordered.Keys.ToList();
            var products = await _db.LoyaltyProducts.Where(p => p.BusinessId == businessId && p.StockQuantity != null && codes.Contains(p.ProductCode)).ToListAsync(ct);
            foreach (var p in products) p.StockQuantity = Math.Max(0, p.StockQuantity!.Value - ordered[p.ProductCode]);
            if (products.Count > 0) await _db.SaveChangesAsync(ct);
        }
        catch (Exception) { /* a display number must never stop an order from being processed */ }
    }

    /// <summary>Shopify "Order cancellation": gives back the points the customer spent, and takes back the points the order earned.</summary>
    public async Task<WebhookResultDto> ShopifyOrderCancelled(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
    {
        var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
        using var doc = JsonDocument.Parse(body);
        var o = doc.RootElement;
        var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
        if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");
        var notes = new List<string>();
        if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
        {
            var codes = dcs.EnumerateArray().Select(d => Text(d, "code") ?? "").ToList();
            var back = await _online.ReverseByOrderCodes(i, codes, ct);
            if (back is not null) notes.Add(back);
            var coupons = await _coupons.ReleaseByOrder(i, codes, orderId, ct);   // reward coupons
            if (coupons is not null) notes.Add(coupons);
        }
        try
        {
            var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
                new RefundRequestDto { Type = RefundType.Full, Reason = "Order cancelled in Shopify" }, "shopify-cancel:" + orderId, ct);
            if (refund is not null) notes.Add($"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : "."));
        }
        catch (AppException e) { notes.Add(e.Message); }
        return notes.Count == 0 ? Skipped("Nothing to reverse for this order.") : new WebhookResultDto { Processed = true, Message = string.Join(" ", notes) };
    }

    /// <summary>Shopify "Refund creation": takes back the earned points in proportion to the refunded amount.</summary>
    public async Task<WebhookResultDto> ShopifyRefundCreated(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
    {
        var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);
        using var doc = JsonDocument.Parse(body);
        var o = doc.RootElement;
        var refundId = o.TryGetProperty("id", out var rid) ? rid.ToString() : null;
        var orderId = o.TryGetProperty("order_id", out var oid) ? oid.ToString() : null;
        if (string.IsNullOrEmpty(refundId) || string.IsNullOrEmpty(orderId)) return Skipped("No refund or order id.");

        decimal amount = 0;
        if (o.TryGetProperty("refund_line_items", out var rli) && rli.ValueKind == JsonValueKind.Array)
            foreach (var l in rli.EnumerateArray()) amount += Number(l, "subtotal");
        if (amount <= 0 && o.TryGetProperty("transactions", out var trs) && trs.ValueKind == JsonValueKind.Array)
            foreach (var t in trs.EnumerateArray()) if ((Text(t, "kind") ?? "").Equals("refund", StringComparison.OrdinalIgnoreCase)) amount += Number(t, "amount");
        if (amount <= 0) return Skipped("This refund has no amount.");
        try
        {
            var refund = await _refunds.RefundFromIntegration(i.BusinessId, orderId,
                new RefundRequestDto { Type = RefundType.Partial, Amount = amount, Reason = "Refund " + refundId + " in Shopify" }, "shopify-refund:" + refundId, ct);
            if (refund is null) return Skipped("No points were earned on this order.");
            return new WebhookResultDto { Processed = true, Message = $"{refund.PointsReversed} earned points taken back" + (refund.PointsNotRecovered > 0 ? $" ({refund.PointsNotRecovered} already spent by the member)." : ".") };
        }
        catch (AppException e) { return Skipped(e.Message); }
    }

    public async Task<WebhookResultDto> ShopifyOrderPaid(string? shopDomain, string? hmacHeader, byte[] body, CancellationToken ct)
    {
        var i = await VerifyShopify(shopDomain, hmacHeader, body, ct);

        using var doc = JsonDocument.Parse(body);
        var o = doc.RootElement;
        var orderId = o.TryGetProperty("id", out var idEl) ? idEl.ToString() : null;
        if (string.IsNullOrEmpty(orderId)) return Skipped("No order id.");

        // A Maskhur points code used on this order? Then spend the held points. This never blocks earning below.
        string? redeemNote = null;
        if (o.TryGetProperty("discount_codes", out var dcs) && dcs.ValueKind == JsonValueKind.Array)
            redeemNote = await _online.ConfirmByOrderCodes(i, dcs.EnumerateArray().Select(d => Text(d, "code") ?? ""), ct);

        var currency = Text(o, "currency") ?? "KWD";
        if (!currency.Equals("KWD", StringComparison.OrdinalIgnoreCase)) return Skipped($"Order is in {currency}; only KWD earns points.");

        // Who bought? A Maskhur card number saved on the order, else the customer's phone number.
        Member? member = null;
        var candidates = new List<MemberLookupDto>();
        if (o.TryGetProperty("note_attributes", out var attrs) && attrs.ValueKind == JsonValueKind.Array)
            foreach (var a in attrs.EnumerateArray())
            {
                var n = Text(a, "name")?.ToLowerInvariant();
                if (n is "maskhur_barcode" or "maskhur" or "membership" or "membership_number") candidates.Add(new MemberLookupDto { Barcode = Text(a, "value") });
            }
        foreach (var phone in new[] { Nested(o, "customer", "phone"), Text(o, "phone"), Nested(o, "billing_address", "phone"), Nested(o, "shipping_address", "phone") })
            if (!string.IsNullOrWhiteSpace(phone)) candidates.Add(new MemberLookupDto { PhoneNumber = phone });
        foreach (var c in candidates)
        {
            try { member = await _earning.ResolveMemberAsync(c, false, ct); break; }
            catch (AppException) { /* try the next way of identifying the customer */ }
        }
        if (member is null) return Skipped("No Maskhur member matched this order (no card number or known phone).");

        var lines = new List<EarnLineInput>();
        if (o.TryGetProperty("line_items", out var items) && items.ValueKind == JsonValueKind.Array)
            foreach (var l in items.EnumerateArray())
            {
                var qty = Number(l, "quantity"); if (qty <= 0) qty = 1;
                // Order-level discount codes (including a Maskhur points code) are listed in discount_allocations, not always in total_discount.
                var allocated = 0m;
                if (l.TryGetProperty("discount_allocations", out var das) && das.ValueKind == JsonValueKind.Array)
                    foreach (var da in das.EnumerateArray()) allocated += Number(da, "amount");
                var amount = Number(l, "price") * qty - Math.Max(Number(l, "total_discount"), allocated);
                if (amount <= 0) continue;
                lines.Add(new EarnLineInput { ProductCode = Text(l, "sku"), Name = Text(l, "name") ?? Text(l, "title"), Quantity = qty, LineAmount = amount });
            }
        if (lines.Count == 0) return Skipped("The order has no paid lines.");

        var tx = await ProcessSale(i, member, orderId, Text(o, "name"), ParseDate(Text(o, "processed_at") ?? Text(o, "created_at")), Math.Max(Number(o, "total_price"), lines.Sum(x => x.LineAmount)), currency, lines, null, ct);
        return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded." + (redeemNote is null ? "" : " " + redeemNote), Transaction = tx };
    }

    // ------------------------------------------------------------------ Odoo webhook (order paid)

    public async Task<WebhookResultDto> OdooOrderPaid(Guid integrationId, string? secretHeader, JsonElement body, CancellationToken ct)
    {
        var i = await _db.PosIntegrations.AsNoTracking().FirstOrDefaultAsync(x => x.Id == integrationId && x.Provider == PosProvider.Odoo && x.IsActive, ct)
                ?? throw new UnauthorizedException("Unknown connection.");
        var secret = _secrets.Unprotect(i.WebhookSecretProtected) ?? throw new UnauthorizedException("This connection has no webhook secret.");
        var a = Encoding.UTF8.GetBytes(secret);
        var b = Encoding.UTF8.GetBytes(secretHeader ?? "");
        if (a.Length != b.Length || !CryptographicOperations.FixedTimeEquals(a, b)) throw new UnauthorizedException("Bad secret.");

        var orderId = 0;
        if (body.ValueKind != JsonValueKind.Object || !(TryInt(body, "id", out orderId) || TryInt(body, "_id", out orderId)))
            return Skipped("The webhook body has no order id.");

        var credential = _secrets.Unprotect(i.CredentialProtected) ?? throw new BadRequestException("The Odoo API key is missing. Edit the connection.");
        var order = await _odoo.GetPosOrder(i.BaseUrl, i.Database ?? "", i.Username ?? "", credential, orderId, ct);
        if (order is null) return Skipped("Order not found in Odoo.");
        if (order.State is not ("paid" or "done" or "invoiced")) return Skipped($"Order is '{order.State}', not paid yet.");
        if (order.Total <= 0 || order.Lines.Any(l => l.Quantity < 0)) return Skipped("Returns and refunds are not handled by the webhook.");

        // One Odoo for several businesses: the shop the order was sold in decides the business and the branch.
        Guid? shopBranch = null;
        var shops = await _db.PosShops.AsNoTracking().Where(x => x.PosIntegrationId == i.Id).ToListAsync(ct);
        if (shops.Count > 0)
        {
            var shop = order.ShopId.HasValue ? shops.FirstOrDefault(x => x.ExternalId == order.ShopId.Value.ToString(CultureInfo.InvariantCulture)) : null;
            if (shop is null)
                return Skipped($"The Odoo shop '{order.ShopName ?? order.ShopId?.ToString() ?? "unknown"}' is not mapped to a Maskhur business and branch. Open the connection in the portal, Shops, and map it.");
            if (!await _db.Businesses.AsNoTracking().AnyAsync(biz => biz.Id == shop.BusinessId && biz.IsActive, ct)) return Skipped("The business of this shop is switched off.");
            i.BusinessId = shop.BusinessId;   // i was read without tracking, so this is never saved
            shopBranch = shop.BranchId;
        }

        Member? member = null;
        var tries = new List<MemberLookupDto>();
        if (!string.IsNullOrWhiteSpace(order.PartnerBarcode)) tries.Add(new MemberLookupDto { Barcode = order.PartnerBarcode });
        if (!string.IsNullOrWhiteSpace(order.PartnerPhone)) tries.Add(new MemberLookupDto { PhoneNumber = order.PartnerPhone });
        foreach (var t in tries)
        {
            try { member = await _earning.ResolveMemberAsync(t, false, ct); break; }
            catch (AppException) { }
        }
        if (member is null) return Skipped("No Maskhur member matched the customer on this order. Put the card number in the customer's Barcode field in Odoo.");

        var lines = order.Lines.Where(l => l.Total > 0)
            .Select(l => new EarnLineInput { ProductCode = l.ProductCode, Name = l.Name, Quantity = l.Quantity <= 0 ? 1 : l.Quantity, LineAmount = l.Total }).ToList();
        var tx = await ProcessSale(i, member, orderId.ToString(CultureInfo.InvariantCulture), order.Reference, order.At, order.Total, "KWD", lines, shopBranch, ct);
        return new WebhookResultDto { Processed = true, Message = $"{tx.PointsAwarded} points awarded.", Transaction = tx };
    }

    // ------------------------------------------------------------------ small JSON helpers

    private static WebhookResultDto Skipped(string why) => new() { Processed = false, Message = why };

    private static string? Text(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static string? Nested(JsonElement e, string parent, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(parent, out var p) && p.ValueKind == JsonValueKind.Object ? Text(p, name) : null;

    /// <summary>Shopify sends money as strings ("12.500"); Odoo as numbers.</summary>
    private static decimal Number(JsonElement e, string name)
    {
        if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty(name, out var v)) return 0m;
        if (v.ValueKind == JsonValueKind.Number) return v.GetDecimal();
        return v.ValueKind == JsonValueKind.String && decimal.TryParse(v.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var d) ? d : 0m;
    }

    private static bool TryInt(JsonElement e, string name, out int value)
    {
        value = 0;
        return e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out value);
    }

    private static DateTime? ParseDate(string? s) =>
        DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var d) ? d : null;
}