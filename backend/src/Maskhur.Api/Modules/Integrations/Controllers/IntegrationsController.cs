// // // // using Microsoft.AspNetCore.Authorization;
// // // // using Microsoft.AspNetCore.Mvc;
// // // // using System.Text.Json;
// // // // using Maskhur.Api.Authorization;
// // // // using Maskhur.Api.Common;
// // // // using Maskhur.Api.Modules.Earning.Dtos;
// // // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // // using Maskhur.Api.Modules.Integrations.Services;
// // // // using Maskhur.Api.Modules.Redemptions.Dtos;

// // // // namespace Maskhur.Api.Modules.Integrations.Controllers;

// // // // /// <summary>Super Admin screens: connect Odoo / Shopify.</summary>
// // // // public class IntegrationsController : BaseApiController
// // // // {
// // // //     private readonly IntegrationsService _service;

// // // //     public IntegrationsController(IntegrationsService service) => _service = service;

// // // //     [HttpGet("admin/integrations")]
// // // //     [RequirePermission(Permissions.IntegrationsView)]
// // // //     public async Task<ActionResult<ApiResponse<List<IntegrationDto>>>> List(CancellationToken ct) => Success(await _service.List(ct));

// // // //     [HttpPost("admin/integrations")]
// // // //     [RequirePermission(Permissions.IntegrationsManage)]
// // // //     public async Task<ActionResult<ApiResponse<IntegrationDto>>> Create([FromBody] IntegrationRequestDto request, CancellationToken ct)
// // // //         => CreatedResult(await _service.Create(request, ct), "Copy the API key now. It is not shown again.");

// // // //     [HttpPut("admin/integrations/{id:guid}")]
// // // //     [RequirePermission(Permissions.IntegrationsManage)]
// // // //     public async Task<ActionResult<ApiResponse<IntegrationDto>>> Update(Guid id, [FromBody] IntegrationRequestDto request, CancellationToken ct)
// // // //         => Success(await _service.Update(id, request, ct));

// // // //     [HttpPost("admin/integrations/{id:guid}/rotate-key")]
// // // //     [RequirePermission(Permissions.IntegrationsManage)]
// // // //     public async Task<ActionResult<ApiResponse<IntegrationDto>>> RotateKey(Guid id, CancellationToken ct)
// // // //         => Success(await _service.RotateKey(id, ct), "Copy the new API key now. The old one stopped working.");

// // // //     [HttpPost("admin/integrations/{id:guid}/test")]
// // // //     [RequirePermission(Permissions.IntegrationsManage)]
// // // //     public async Task<ActionResult<ApiResponse<IntegrationTestDto>>> Test(Guid id, CancellationToken ct) => Success(await _service.Test(id, ct));

// // // //     [HttpPost("admin/integrations/{id:guid}/sync-products")]
// // // //     [RequirePermission(Permissions.IntegrationsManage)]
// // // //     public async Task<ActionResult<ApiResponse<ProductSyncResultDto>>> Sync(Guid id, CancellationToken ct) => Success(await _service.SyncProducts(id, ct));
// // // // }

// // // // /// <summary>
// // // // /// Called by Odoo and Shopify, not by people. REST calls carry an X-Api-Key header; webhooks are checked by signature or secret.
// // // // /// </summary>
// // // // public class PosApiController : BaseApiController
// // // // {
// // // //     private const string KeyHeader = "X-Api-Key";
// // // //     private readonly PosApiService _service;

// // // //     public PosApiController(PosApiService service) => _service = service;

// // // //     /// <summary>Scan the card: name, card level, points, and whether they can be redeemed on this bill.</summary>
// // // //     [HttpPost("integrations/pos/members/lookup")]
// // // //     [AllowAnonymous]
// // // //     public async Task<ActionResult<ApiResponse<MemberLookupResultDto>>> Lookup([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] MemberLookupDto request, CancellationToken ct)
// // // //         => Success(await _service.Lookup(apiKey, request, ct));

// // // //     /// <summary>Report a finished sale. Points are worked out from the product codes. Sending the same order again is harmless.</summary>
// // // //     [HttpPost("integrations/pos/sales")]
// // // //     [AllowAnonymous]
// // // //     public async Task<ActionResult<ApiResponse<PosTransactionDto>>> Sale([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] PosSaleRequestDto request, CancellationToken ct)
// // // //         => Success(await _service.Sale(apiKey, request, ct));

// // // //     [HttpPost("integrations/pos/redemptions")]
// // // //     [AllowAnonymous]
// // // //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Redeem([FromHeader(Name = KeyHeader)] string? apiKey, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
// // // //         [FromBody] PosRedeemRequestDto request, CancellationToken ct)
// // // //         => CreatedResult(await _service.Redeem(apiKey, request, idempotencyKey, ct));

// // // //     [HttpGet("integrations/pos/redemptions/{id:guid}")]
// // // //     [AllowAnonymous]
// // // //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> GetRedemption([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// // // //         => Success(await _service.GetRedemption(apiKey, id, ct));

// // // //     [HttpPost("integrations/pos/redemptions/{id:guid}/confirm")]
// // // //     [AllowAnonymous]
// // // //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Confirm([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// // // //         => Success(await _service.ConfirmRedemption(apiKey, id, ct));

// // // //     [HttpPost("integrations/pos/redemptions/{id:guid}/cancel")]
// // // //     [AllowAnonymous]
// // // //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Cancel([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// // // //         => Success(await _service.CancelRedemption(apiKey, id, ct));

// // // //     /// <summary>Shopify "Order payment" webhook. The signature needs the exact bytes Shopify sent, so the body is read raw.</summary>
// // // //     [HttpPost("integrations/shopify/webhooks/orders-paid")]
// // // //     [AllowAnonymous]
// // // //     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderPaid(CancellationToken ct)
// // // //     {
// // // //         using var ms = new MemoryStream();
// // // //         await Request.Body.CopyToAsync(ms, ct);
// // // //         var result = await _service.ShopifyOrderPaid(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct);
// // // //         return Success(result);
// // // //     }

// // // //     /// <summary>Odoo automation rule "Send Webhook Notification" on a POS order that became paid. Body: {"id": 123}.</summary>
// // // //     [HttpPost("integrations/odoo/{integrationId:guid}/webhook")]
// // // //     [AllowAnonymous]
// // // //     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> OdooOrderPaid(Guid integrationId, [FromBody] JsonElement body, CancellationToken ct)
// // // //         => Success(await _service.OdooOrderPaid(integrationId, Request.Headers["X-Maskhur-Secret"].ToString(), body, ct));
// // // // }


// // // using Microsoft.AspNetCore.Authorization;
// // // using Microsoft.AspNetCore.Mvc;
// // // using System.Text.Json;
// // // using Maskhur.Api.Authorization;
// // // using Maskhur.Api.Common;
// // // using Maskhur.Api.Modules.Earning.Dtos;
// // // using Maskhur.Api.Modules.Integrations.Dtos;
// // // using Maskhur.Api.Modules.Integrations.Services;
// // // using Maskhur.Api.Modules.Redemptions.Dtos;

// // // namespace Maskhur.Api.Modules.Integrations.Controllers;

// // // /// <summary>Super Admin screens: connect Odoo / Shopify.</summary>
// // // public class IntegrationsController : BaseApiController
// // // {
// // //     private readonly IntegrationsService _service;

// // //     public IntegrationsController(IntegrationsService service) => _service = service;

// // //     [HttpGet("admin/integrations")]
// // //     [RequirePermission(Permissions.IntegrationsView)]
// // //     public async Task<ActionResult<ApiResponse<List<IntegrationDto>>>> List(CancellationToken ct) => Success(await _service.List(ct));

// // //     [HttpPost("admin/integrations")]
// // //     [RequirePermission(Permissions.IntegrationsManage)]
// // //     public async Task<ActionResult<ApiResponse<IntegrationDto>>> Create([FromBody] IntegrationRequestDto request, CancellationToken ct)
// // //         => CreatedResult(await _service.Create(request, ct), "Copy the API key now. It is not shown again.");

// // //     [HttpPut("admin/integrations/{id:guid}")]
// // //     [RequirePermission(Permissions.IntegrationsManage)]
// // //     public async Task<ActionResult<ApiResponse<IntegrationDto>>> Update(Guid id, [FromBody] IntegrationRequestDto request, CancellationToken ct)
// // //         => Success(await _service.Update(id, request, ct));

// // //     [HttpPost("admin/integrations/{id:guid}/rotate-key")]
// // //     [RequirePermission(Permissions.IntegrationsManage)]
// // //     public async Task<ActionResult<ApiResponse<IntegrationDto>>> RotateKey(Guid id, CancellationToken ct)
// // //         => Success(await _service.RotateKey(id, ct), "Copy the new API key now. The old one stopped working.");

// // //     [HttpPost("admin/integrations/{id:guid}/test")]
// // //     [RequirePermission(Permissions.IntegrationsManage)]
// // //     public async Task<ActionResult<ApiResponse<IntegrationTestDto>>> Test(Guid id, CancellationToken ct) => Success(await _service.Test(id, ct));

// // //     [HttpPost("admin/integrations/{id:guid}/sync-products")]
// // //     [RequirePermission(Permissions.IntegrationsManage)]
// // //     public async Task<ActionResult<ApiResponse<ProductSyncResultDto>>> Sync(Guid id, CancellationToken ct) => Success(await _service.SyncProducts(id, ct));
// // // }

// // // /// <summary>
// // // /// Called by Odoo and Shopify, not by people. REST calls carry an X-Api-Key header; webhooks are checked by signature or secret.
// // // /// </summary>
// // // public class PosApiController : BaseApiController
// // // {
// // //     private const string KeyHeader = "X-Api-Key";
// // //     private readonly PosApiService _service;

// // //     public PosApiController(PosApiService service) => _service = service;

// // //     /// <summary>Scan the card: name, card level, points, and whether they can be redeemed on this bill.</summary>
// // //     [HttpPost("integrations/pos/members/lookup")]
// // //     [AllowAnonymous]
// // //     public async Task<ActionResult<ApiResponse<MemberLookupResultDto>>> Lookup([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] MemberLookupDto request, CancellationToken ct)
// // //         => Success(await _service.Lookup(apiKey, request, ct));

// // //     /// <summary>Report a finished sale. Points are worked out from the product codes. Sending the same order again is harmless.</summary>
// // //     [HttpPost("integrations/pos/sales")]
// // //     [AllowAnonymous]
// // //     public async Task<ActionResult<ApiResponse<PosTransactionDto>>> Sale([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] PosSaleRequestDto request, CancellationToken ct)
// // //         => Success(await _service.Sale(apiKey, request, ct));

// // //     [HttpPost("integrations/pos/redemptions")]
// // //     [AllowAnonymous]
// // //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Redeem([FromHeader(Name = KeyHeader)] string? apiKey, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
// // //         [FromBody] PosRedeemRequestDto request, CancellationToken ct)
// // //         => CreatedResult(await _service.Redeem(apiKey, request, idempotencyKey, ct));

// // //     [HttpGet("integrations/pos/redemptions/{id:guid}")]
// // //     [AllowAnonymous]
// // //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> GetRedemption([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// // //         => Success(await _service.GetRedemption(apiKey, id, ct));

// // //     [HttpPost("integrations/pos/redemptions/{id:guid}/confirm")]
// // //     [AllowAnonymous]
// // //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Confirm([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// // //         => Success(await _service.ConfirmRedemption(apiKey, id, ct));

// // //     /// <summary>Shopify checkout: the member approved in the app. Creates the one-time discount code but does NOT spend the points yet; they are spent when Shopify reports the order paid with that code.</summary>
// // //     [HttpPost("integrations/pos/redemptions/{id:guid}/prepare-code")]
// // //     [AllowAnonymous]
// // //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> PrepareCode([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// // //         => Success(await _service.PrepareShopifyCode(apiKey, id, ct));

// // //     [HttpPost("integrations/pos/redemptions/{id:guid}/cancel")]
// // //     [AllowAnonymous]
// // //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Cancel([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// // //         => Success(await _service.CancelRedemption(apiKey, id, ct));

// // //     /// <summary>Shopify "Order payment" webhook. The signature needs the exact bytes Shopify sent, so the body is read raw.</summary>
// // //     [HttpPost("integrations/shopify/webhooks/orders-paid")]
// // //     [AllowAnonymous]
// // //     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderPaid(CancellationToken ct)
// // //     {
// // //         using var ms = new MemoryStream();
// // //         await Request.Body.CopyToAsync(ms, ct);
// // //         var result = await _service.ShopifyOrderPaid(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct);
// // //         return Success(result);
// // //     }

// // //     /// <summary>Odoo automation rule "Send Webhook Notification" on a POS order that became paid. Body: {"id": 123}.</summary>
// // //     [HttpPost("integrations/odoo/{integrationId:guid}/webhook")]
// // //     [AllowAnonymous]
// // //     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> OdooOrderPaid(Guid integrationId, [FromBody] JsonElement body, CancellationToken ct)
// // //         => Success(await _service.OdooOrderPaid(integrationId, Request.Headers["X-Maskhur-Secret"].ToString(), body, ct));
// // // }

// // using Microsoft.AspNetCore.Authorization;
// // using Microsoft.AspNetCore.Mvc;
// // using System.Text.Json;
// // using Maskhur.Api.Authorization;
// // using Maskhur.Api.Common;
// // using Maskhur.Api.Modules.Earning.Dtos;
// // using Maskhur.Api.Modules.Integrations.Dtos;
// // using Maskhur.Api.Modules.Integrations.Services;
// // using Maskhur.Api.Modules.Redemptions.Dtos;

// // namespace Maskhur.Api.Modules.Integrations.Controllers;

// // /// <summary>Super Admin screens: connect Odoo / Shopify.</summary>
// // public class IntegrationsController : BaseApiController
// // {
// //     private readonly IntegrationsService _service;

// //     public IntegrationsController(IntegrationsService service) => _service = service;

// //     [HttpGet("admin/integrations")]
// //     [RequirePermission(Permissions.IntegrationsView)]
// //     public async Task<ActionResult<ApiResponse<List<IntegrationDto>>>> List(CancellationToken ct) => Success(await _service.List(ct));

// //     [HttpPost("admin/integrations")]
// //     [RequirePermission(Permissions.IntegrationsManage)]
// //     public async Task<ActionResult<ApiResponse<IntegrationDto>>> Create([FromBody] IntegrationRequestDto request, CancellationToken ct)
// //         => CreatedResult(await _service.Create(request, ct), "Copy the API key now. It is not shown again.");

// //     [HttpPut("admin/integrations/{id:guid}")]
// //     [RequirePermission(Permissions.IntegrationsManage)]
// //     public async Task<ActionResult<ApiResponse<IntegrationDto>>> Update(Guid id, [FromBody] IntegrationRequestDto request, CancellationToken ct)
// //         => Success(await _service.Update(id, request, ct));

// //     [HttpPost("admin/integrations/{id:guid}/rotate-key")]
// //     [RequirePermission(Permissions.IntegrationsManage)]
// //     public async Task<ActionResult<ApiResponse<IntegrationDto>>> RotateKey(Guid id, CancellationToken ct)
// //         => Success(await _service.RotateKey(id, ct), "Copy the new API key now. The old one stopped working.");

// //     [HttpPost("admin/integrations/{id:guid}/test")]
// //     [RequirePermission(Permissions.IntegrationsManage)]
// //     public async Task<ActionResult<ApiResponse<IntegrationTestDto>>> Test(Guid id, CancellationToken ct) => Success(await _service.Test(id, ct));

// //     [HttpPost("admin/integrations/{id:guid}/sync-products")]
// //     [RequirePermission(Permissions.IntegrationsManage)]
// //     public async Task<ActionResult<ApiResponse<ProductSyncResultDto>>> Sync(Guid id, CancellationToken ct) => Success(await _service.SyncProducts(id, ct));
// // }

// // /// <summary>
// // /// Called by Odoo and Shopify, not by people. REST calls carry an X-Api-Key header; webhooks are checked by signature or secret.
// // /// </summary>
// // public class PosApiController : BaseApiController
// // {
// //     private const string KeyHeader = "X-Api-Key";
// //     private readonly PosApiService _service;

// //     public PosApiController(PosApiService service) => _service = service;

// //     /// <summary>Scan the card: name, card level, points, and whether they can be redeemed on this bill.</summary>
// //     [HttpPost("integrations/pos/members/lookup")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<MemberLookupResultDto>>> Lookup([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] MemberLookupDto request, CancellationToken ct)
// //         => Success(await _service.Lookup(apiKey, request, ct));

// //     /// <summary>Report a finished sale. Points are worked out from the product codes. Sending the same order again is harmless.</summary>
// //     [HttpPost("integrations/pos/sales")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<PosTransactionDto>>> Sale([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] PosSaleRequestDto request, CancellationToken ct)
// //         => Success(await _service.Sale(apiKey, request, ct));

// //     [HttpPost("integrations/pos/redemptions")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Redeem([FromHeader(Name = KeyHeader)] string? apiKey, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
// //         [FromBody] PosRedeemRequestDto request, CancellationToken ct)
// //         => CreatedResult(await _service.Redeem(apiKey, request, idempotencyKey, ct));

// //     [HttpGet("integrations/pos/redemptions/{id:guid}")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> GetRedemption([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// //         => Success(await _service.GetRedemption(apiKey, id, ct));

// //     [HttpPost("integrations/pos/redemptions/{id:guid}/confirm")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Confirm([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// //         => Success(await _service.ConfirmRedemption(apiKey, id, ct));

// //     /// <summary>Shopify checkout: the member approved in the app. Creates the one-time discount code but does NOT spend the points yet; they are spent when Shopify reports the order paid with that code.</summary>
// //     [HttpPost("integrations/pos/redemptions/{id:guid}/prepare-code")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> PrepareCode([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// //         => Success(await _service.PrepareShopifyCode(apiKey, id, ct));

// //     [HttpPost("integrations/pos/redemptions/{id:guid}/cancel")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Cancel([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
// //         => Success(await _service.CancelRedemption(apiKey, id, ct));

// //     /// <summary>Shopify "Order payment" webhook. The signature needs the exact bytes Shopify sent, so the body is read raw.</summary>
// //     [HttpPost("integrations/shopify/webhooks/orders-paid")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderPaid(CancellationToken ct)
// //     {
// //         using var ms = new MemoryStream();
// //         await Request.Body.CopyToAsync(ms, ct);
// //         var result = await _service.ShopifyOrderPaid(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct);
// //         return Success(result);
// //     }

// //     /// <summary>Shopify "Order creation" webhook: spends the held points when the order used a Maskhur code (needed for cash on delivery).</summary>
// //     [HttpPost("integrations/shopify/webhooks/orders-create")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderCreated(CancellationToken ct)
// //     {
// //         using var ms = new MemoryStream();
// //         await Request.Body.CopyToAsync(ms, ct);
// //         return Success(await _service.ShopifyOrderCreated(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct));
// //     }

// //     /// <summary>Shopify "Order cancellation" webhook: returns spent points and takes back earned points.</summary>
// //     [HttpPost("integrations/shopify/webhooks/orders-cancelled")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderCancelled(CancellationToken ct)
// //     {
// //         using var ms = new MemoryStream();
// //         await Request.Body.CopyToAsync(ms, ct);
// //         return Success(await _service.ShopifyOrderCancelled(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct));
// //     }

// //     /// <summary>Shopify "Refund creation" webhook: takes back earned points in proportion to the refund.</summary>
// //     [HttpPost("integrations/shopify/webhooks/refunds-create")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyRefundCreated(CancellationToken ct)
// //     {
// //         using var ms = new MemoryStream();
// //         await Request.Body.CopyToAsync(ms, ct);
// //         return Success(await _service.ShopifyRefundCreated(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct));
// //     }

// //     /// <summary>Odoo automation rule "Send Webhook Notification" on a POS order that became paid. Body: {"id": 123}.</summary>
// //     [HttpPost("integrations/odoo/{integrationId:guid}/webhook")]
// //     [AllowAnonymous]
// //     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> OdooOrderPaid(Guid integrationId, [FromBody] JsonElement body, CancellationToken ct)
// //         => Success(await _service.OdooOrderPaid(integrationId, Request.Headers["X-Maskhur-Secret"].ToString(), body, ct));
// // }

// using Microsoft.AspNetCore.Authorization;
// using Microsoft.AspNetCore.Mvc;
// using System.Text.Json;
// using Maskhur.Api.Authorization;
// using Maskhur.Api.Common;
// using Maskhur.Api.Modules.Earning.Dtos;
// using Maskhur.Api.Modules.Integrations.Dtos;
// using Maskhur.Api.Modules.Integrations.Services;
// using Maskhur.Api.Modules.Redemptions.Dtos;
// using Maskhur.Api.Modules.Refunds.Dtos;

// namespace Maskhur.Api.Modules.Integrations.Controllers;

// /// <summary>Super Admin screens: connect Odoo / Shopify.</summary>
// public class IntegrationsController : BaseApiController
// {
//     private readonly IntegrationsService _service;

//     public IntegrationsController(IntegrationsService service) => _service = service;

//     [HttpGet("admin/integrations")]
//     [RequirePermission(Permissions.IntegrationsView)]
//     public async Task<ActionResult<ApiResponse<List<IntegrationDto>>>> List(CancellationToken ct) => Success(await _service.List(ct));

//     [HttpPost("admin/integrations")]
//     [RequirePermission(Permissions.IntegrationsManage)]
//     public async Task<ActionResult<ApiResponse<IntegrationDto>>> Create([FromBody] IntegrationRequestDto request, CancellationToken ct)
//         => CreatedResult(await _service.Create(request, ct), "Copy the API key now. It is not shown again.");

//     [HttpPut("admin/integrations/{id:guid}")]
//     [RequirePermission(Permissions.IntegrationsManage)]
//     public async Task<ActionResult<ApiResponse<IntegrationDto>>> Update(Guid id, [FromBody] IntegrationRequestDto request, CancellationToken ct)
//         => Success(await _service.Update(id, request, ct));

//     [HttpPost("admin/integrations/{id:guid}/rotate-key")]
//     [RequirePermission(Permissions.IntegrationsManage)]
//     public async Task<ActionResult<ApiResponse<IntegrationDto>>> RotateKey(Guid id, CancellationToken ct)
//         => Success(await _service.RotateKey(id, ct), "Copy the new API key now. The old one stopped working.");

//     [HttpPost("admin/integrations/{id:guid}/test")]
//     [RequirePermission(Permissions.IntegrationsManage)]
//     public async Task<ActionResult<ApiResponse<IntegrationTestDto>>> Test(Guid id, CancellationToken ct) => Success(await _service.Test(id, ct));

//     [HttpPost("admin/integrations/{id:guid}/sync-products")]
//     [RequirePermission(Permissions.IntegrationsManage)]
//     public async Task<ActionResult<ApiResponse<ProductSyncResultDto>>> Sync(Guid id, CancellationToken ct) => Success(await _service.SyncProducts(id, ct));
// }

// /// <summary>
// /// Called by Odoo and Shopify, not by people. REST calls carry an X-Api-Key header; webhooks are checked by signature or secret.
// /// </summary>
// public class PosApiController : BaseApiController
// {
//     private const string KeyHeader = "X-Api-Key";
//     private readonly PosApiService _service;

//     public PosApiController(PosApiService service) => _service = service;

//     /// <summary>Scan the card: name, card level, points, and whether they can be redeemed on this bill.</summary>
//     [HttpPost("integrations/pos/members/lookup")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<MemberLookupResultDto>>> Lookup([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] MemberLookupDto request, CancellationToken ct)
//         => Success(await _service.Lookup(apiKey, request, ct));

//     /// <summary>Report a finished sale. Points are worked out from the product codes. Sending the same order again is harmless.</summary>
//     [HttpPost("integrations/pos/sales")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<PosTransactionDto>>> Sale([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] PosSaleRequestDto request, CancellationToken ct)
//         => Success(await _service.Sale(apiKey, request, ct));

//     /// <summary>A customer returned goods: takes back the points earned on that sale. Send the same order id used when the sale was reported.</summary>
//     [HttpPost("integrations/pos/refunds")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<RefundDto>>> Refund([FromHeader(Name = KeyHeader)] string? apiKey, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
//         [FromBody] PosRefundRequestDto request, CancellationToken ct)
//         => Success(await _service.Refund(apiKey, request, idempotencyKey, ct));

//     [HttpPost("integrations/pos/redemptions")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Redeem([FromHeader(Name = KeyHeader)] string? apiKey, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
//         [FromBody] PosRedeemRequestDto request, CancellationToken ct)
//         => CreatedResult(await _service.Redeem(apiKey, request, idempotencyKey, ct));

//     [HttpGet("integrations/pos/redemptions/{id:guid}")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<RedemptionDto>>> GetRedemption([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
//         => Success(await _service.GetRedemption(apiKey, id, ct));

//     [HttpPost("integrations/pos/redemptions/{id:guid}/confirm")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Confirm([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
//         => Success(await _service.ConfirmRedemption(apiKey, id, ct));

//     /// <summary>Shopify checkout: the member approved in the app. Creates the one-time discount code but does NOT spend the points yet; they are spent when Shopify reports the order paid with that code.</summary>
//     [HttpPost("integrations/pos/redemptions/{id:guid}/prepare-code")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<RedemptionDto>>> PrepareCode([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
//         => Success(await _service.PrepareShopifyCode(apiKey, id, ct));

//     [HttpPost("integrations/pos/redemptions/{id:guid}/cancel")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<RedemptionDto>>> Cancel([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
//         => Success(await _service.CancelRedemption(apiKey, id, ct));

//     /// <summary>Shopify "Order payment" webhook. The signature needs the exact bytes Shopify sent, so the body is read raw.</summary>
//     [HttpPost("integrations/shopify/webhooks/orders-paid")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderPaid(CancellationToken ct)
//     {
//         using var ms = new MemoryStream();
//         await Request.Body.CopyToAsync(ms, ct);
//         var result = await _service.ShopifyOrderPaid(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct);
//         return Success(result);
//     }

//     /// <summary>Shopify "Order creation" webhook: spends the held points when the order used a Maskhur code (needed for cash on delivery).</summary>
//     [HttpPost("integrations/shopify/webhooks/orders-create")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderCreated(CancellationToken ct)
//     {
//         using var ms = new MemoryStream();
//         await Request.Body.CopyToAsync(ms, ct);
//         return Success(await _service.ShopifyOrderCreated(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct));
//     }

//     /// <summary>Shopify "Order cancellation" webhook: returns spent points and takes back earned points.</summary>
//     [HttpPost("integrations/shopify/webhooks/orders-cancelled")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderCancelled(CancellationToken ct)
//     {
//         using var ms = new MemoryStream();
//         await Request.Body.CopyToAsync(ms, ct);
//         return Success(await _service.ShopifyOrderCancelled(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct));
//     }

//     /// <summary>Shopify "Refund creation" webhook: takes back earned points in proportion to the refund.</summary>
//     [HttpPost("integrations/shopify/webhooks/refunds-create")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyRefundCreated(CancellationToken ct)
//     {
//         using var ms = new MemoryStream();
//         await Request.Body.CopyToAsync(ms, ct);
//         return Success(await _service.ShopifyRefundCreated(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct));
//     }

//     /// <summary>Odoo automation rule "Send Webhook Notification" on a POS order that became paid. Body: {"id": 123} (Odoo's own "_id" is accepted too). The shared secret goes in the X-Maskhur-Secret header, or in the address as ?secret=.</summary>
//     [HttpPost("integrations/odoo/{integrationId:guid}/webhook")]
//     [AllowAnonymous]
//     public async Task<ActionResult<ApiResponse<WebhookResultDto>>> OdooOrderPaid(Guid integrationId, [FromBody] JsonElement body, CancellationToken ct)
//         => Success(await _service.OdooOrderPaid(integrationId,
//             // Odoo's "Send Webhook Notification" cannot add headers, so the secret may also come in the address as ?secret=...
//             !string.IsNullOrEmpty(Request.Headers["X-Maskhur-Secret"].ToString()) ? Request.Headers["X-Maskhur-Secret"].ToString() : Request.Query["secret"].ToString(),
//             body, ct));
// }

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using Maskhur.Api.Authorization;
using Maskhur.Api.Common;
using Maskhur.Api.Modules.Earning.Dtos;
using Maskhur.Api.Modules.Integrations.Dtos;
using Maskhur.Api.Modules.Integrations.Services;
using Maskhur.Api.Modules.Redemptions.Dtos;
using Maskhur.Api.Modules.Refunds.Dtos;

namespace Maskhur.Api.Modules.Integrations.Controllers;

/// <summary>Super Admin screens: connect Odoo / Shopify.</summary>
public class IntegrationsController : BaseApiController
{
    private readonly IntegrationsService _service;

    public IntegrationsController(IntegrationsService service) => _service = service;

    [HttpGet("admin/integrations")]
    [RequirePermission(Permissions.IntegrationsView)]
    public async Task<ActionResult<ApiResponse<List<IntegrationDto>>>> List(CancellationToken ct) => Success(await _service.List(ct));

    [HttpPost("admin/integrations")]
    [RequirePermission(Permissions.IntegrationsManage)]
    public async Task<ActionResult<ApiResponse<IntegrationDto>>> Create([FromBody] IntegrationRequestDto request, CancellationToken ct)
        => CreatedResult(await _service.Create(request, ct), "Copy the API key now. It is not shown again.");

    [HttpPut("admin/integrations/{id:guid}")]
    [RequirePermission(Permissions.IntegrationsManage)]
    public async Task<ActionResult<ApiResponse<IntegrationDto>>> Update(Guid id, [FromBody] IntegrationRequestDto request, CancellationToken ct)
        => Success(await _service.Update(id, request, ct));

    [HttpPost("admin/integrations/{id:guid}/rotate-key")]
    [RequirePermission(Permissions.IntegrationsManage)]
    public async Task<ActionResult<ApiResponse<IntegrationDto>>> RotateKey(Guid id, CancellationToken ct)
        => Success(await _service.RotateKey(id, ct), "Copy the new API key now. The old one stopped working.");

    [HttpPost("admin/integrations/{id:guid}/test")]
    [RequirePermission(Permissions.IntegrationsManage)]
    public async Task<ActionResult<ApiResponse<IntegrationTestDto>>> Test(Guid id, CancellationToken ct) => Success(await _service.Test(id, ct));

    [HttpPost("admin/integrations/{id:guid}/sync-products")]
    [RequirePermission(Permissions.IntegrationsManage)]
    public async Task<ActionResult<ApiResponse<ProductSyncResultDto>>> Sync(Guid id, CancellationToken ct) => Success(await _service.SyncProducts(id, ct));

    /// <summary>The shops saved on an Odoo connection (one Odoo serving several businesses and branches).</summary>
    [HttpGet("admin/integrations/{id:guid}/shops")]
    [RequirePermission(Permissions.IntegrationsView)]
    public async Task<ActionResult<ApiResponse<List<ShopMapDto>>>> Shops(Guid id, CancellationToken ct) => Success(await _service.ListShops(id, ct));

    /// <summary>Reads the shops from Odoo and shows each with its current mapping.</summary>
    [HttpPost("admin/integrations/{id:guid}/shops/fetch")]
    [RequirePermission(Permissions.IntegrationsManage)]
    public async Task<ActionResult<ApiResponse<List<ShopMapDto>>>> FetchShops(Guid id, CancellationToken ct) => Success(await _service.FetchShops(id, ct));

    [HttpPut("admin/integrations/{id:guid}/shops")]
    [RequirePermission(Permissions.IntegrationsManage)]
    public async Task<ActionResult<ApiResponse<List<ShopMapDto>>>> SaveShops(Guid id, [FromBody] ShopMapSaveDto request, CancellationToken ct)
        => Success(await _service.SaveShops(id, request, ct), "Shops saved.");
}

/// <summary>
/// Called by Odoo and Shopify, not by people. REST calls carry an X-Api-Key header; webhooks are checked by signature or secret.
/// </summary>
public class PosApiController : BaseApiController
{
    private const string KeyHeader = "X-Api-Key";
    private readonly PosApiService _service;

    public PosApiController(PosApiService service) => _service = service;

    /// <summary>Scan the card: name, card level, points, and whether they can be redeemed on this bill.</summary>
    [HttpPost("integrations/pos/members/lookup")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<MemberLookupResultDto>>> Lookup([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] MemberLookupDto request, CancellationToken ct)
        => Success(await _service.Lookup(apiKey, request, ct));

    /// <summary>Report a finished sale. Points are worked out from the product codes. Sending the same order again is harmless.</summary>
    [HttpPost("integrations/pos/sales")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PosTransactionDto>>> Sale([FromHeader(Name = KeyHeader)] string? apiKey, [FromBody] PosSaleRequestDto request, CancellationToken ct)
        => Success(await _service.Sale(apiKey, request, ct));

    /// <summary>A customer returned goods: takes back the points earned on that sale. Send the same order id used when the sale was reported.</summary>
    [HttpPost("integrations/pos/refunds")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<RefundDto>>> Refund([FromHeader(Name = KeyHeader)] string? apiKey, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] PosRefundRequestDto request, CancellationToken ct)
        => Success(await _service.Refund(apiKey, request, idempotencyKey, ct));

    [HttpPost("integrations/pos/redemptions")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> Redeem([FromHeader(Name = KeyHeader)] string? apiKey, [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] PosRedeemRequestDto request, CancellationToken ct)
        => CreatedResult(await _service.Redeem(apiKey, request, idempotencyKey, ct));

    [HttpGet("integrations/pos/redemptions/{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> GetRedemption([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
        => Success(await _service.GetRedemption(apiKey, id, ct));

    [HttpPost("integrations/pos/redemptions/{id:guid}/confirm")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> Confirm([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
        => Success(await _service.ConfirmRedemption(apiKey, id, ct));

    /// <summary>Shopify checkout: the member approved in the app. Creates the one-time discount code but does NOT spend the points yet; they are spent when Shopify reports the order paid with that code.</summary>
    [HttpPost("integrations/pos/redemptions/{id:guid}/prepare-code")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> PrepareCode([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
        => Success(await _service.PrepareShopifyCode(apiKey, id, ct));

    [HttpPost("integrations/pos/redemptions/{id:guid}/cancel")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<RedemptionDto>>> Cancel([FromHeader(Name = KeyHeader)] string? apiKey, Guid id, CancellationToken ct)
        => Success(await _service.CancelRedemption(apiKey, id, ct));

    /// <summary>Shopify "Order payment" webhook. The signature needs the exact bytes Shopify sent, so the body is read raw.</summary>
    [HttpPost("integrations/shopify/webhooks/orders-paid")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderPaid(CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await Request.Body.CopyToAsync(ms, ct);
        var result = await _service.ShopifyOrderPaid(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct);
        return Success(result);
    }

    /// <summary>Shopify "Order creation" webhook: spends the held points when the order used a Maskhur code (needed for cash on delivery).</summary>
    [HttpPost("integrations/shopify/webhooks/orders-create")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderCreated(CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await Request.Body.CopyToAsync(ms, ct);
        return Success(await _service.ShopifyOrderCreated(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct));
    }

    /// <summary>Shopify "Order cancellation" webhook: returns spent points and takes back earned points.</summary>
    [HttpPost("integrations/shopify/webhooks/orders-cancelled")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyOrderCancelled(CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await Request.Body.CopyToAsync(ms, ct);
        return Success(await _service.ShopifyOrderCancelled(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct));
    }

    /// <summary>Shopify "Refund creation" webhook: takes back earned points in proportion to the refund.</summary>
    [HttpPost("integrations/shopify/webhooks/refunds-create")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<WebhookResultDto>>> ShopifyRefundCreated(CancellationToken ct)
    {
        using var ms = new MemoryStream();
        await Request.Body.CopyToAsync(ms, ct);
        return Success(await _service.ShopifyRefundCreated(Request.Headers["X-Shopify-Shop-Domain"].ToString(), Request.Headers["X-Shopify-Hmac-Sha256"].ToString(), ms.ToArray(), ct));
    }

    /// <summary>Odoo automation rule "Send Webhook Notification" on a POS order that became paid. Body: {"id": 123} (Odoo's own "_id" is accepted too). The shared secret goes in the X-Maskhur-Secret header, or in the address as ?secret=.</summary>
    [HttpPost("integrations/odoo/{integrationId:guid}/webhook")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<WebhookResultDto>>> OdooOrderPaid(Guid integrationId, [FromBody] JsonElement body, CancellationToken ct)
        => Success(await _service.OdooOrderPaid(integrationId,
            // Odoo's "Send Webhook Notification" cannot add headers, so the secret may also come in the address as ?secret=...
            !string.IsNullOrEmpty(Request.Headers["X-Maskhur-Secret"].ToString()) ? Request.Headers["X-Maskhur-Secret"].ToString() : Request.Query["secret"].ToString(),
            body, ct));
}