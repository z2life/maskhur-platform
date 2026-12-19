// // // // // using System.Net.Http.Json;
// // // // // using System.Text.Json;
// // // // // using Maskhur.Api.Common;

// // // // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // // // public class ShopifyProduct
// // // // // {
// // // // //     public string Code { get; set; } = string.Empty;
// // // // //     public string Name { get; set; } = string.Empty;
// // // // //     public string? Category { get; set; }
// // // // //     public decimal? Price { get; set; }
// // // // // }

// // // // // /// <summary>Shopify Admin GraphQL: read the product list, and create a one-time discount code for a redemption.</summary>
// // // // // public class ShopifyClient
// // // // // {
// // // // //     // Pin the version so a Shopify release cannot change responses under us. Raise it when you test a newer one.
// // // // //     public const string ApiVersion = "2026-10";
// // // // //     private readonly IHttpClientFactory _factory;

// // // // //     public ShopifyClient(IHttpClientFactory factory) => _factory = factory;

// // // // //     public async Task<JsonElement> Query(string shop, string token, string query, object? variables, CancellationToken ct)
// // // // //     {
// // // // //         var http = _factory.CreateClient();
// // // // //         http.Timeout = TimeSpan.FromSeconds(30);
// // // // //         using var req = new HttpRequestMessage(HttpMethod.Post, $"https://{shop}/admin/api/{ApiVersion}/graphql.json")
// // // // //         {
// // // // //             Content = JsonContent.Create(new { query, variables })
// // // // //         };
// // // // //         req.Headers.Add("X-Shopify-Access-Token", token);
// // // // //         HttpResponseMessage res;
// // // // //         try { res = await http.SendAsync(req, ct); }
// // // // //         catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
// // // // //         { throw new BadRequestException("Cannot reach Shopify."); }
// // // // //         using (res)
// // // // //         {
// // // // //             if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized || res.StatusCode == System.Net.HttpStatusCode.Forbidden)
// // // // //                 throw new BadRequestException("Shopify refused the access token. Check the token and its scopes.");
// // // // //             if (!res.IsSuccessStatusCode) throw new BadRequestException($"Shopify answered {(int)res.StatusCode}. Check the shop address.");
// // // // //             var doc = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
// // // // //             if (doc.TryGetProperty("errors", out var errs) && errs.ValueKind != JsonValueKind.Null)
// // // // //                 throw new BadRequestException("Shopify said: " + errs.ToString());
// // // // //             return doc.GetProperty("data");
// // // // //         }
// // // // //     }

// // // // //     public async Task<string> ShopName(string shop, string token, CancellationToken ct)
// // // // //     {
// // // // //         var d = await Query(shop, token, "{ shop { name } }", null, ct);
// // // // //         return d.GetProperty("shop").GetProperty("name").GetString() ?? shop;
// // // // //     }

// // // // //     /// <summary>Needs the read_products scope.</summary>
// // // // //     public async Task<List<ShopifyProduct>> ListProducts(string shop, string token, CancellationToken ct)
// // // // //     {
// // // // //         const string q = "query($cursor: String) { productVariants(first: 100, after: $cursor) { pageInfo { hasNextPage endCursor } nodes { sku barcode displayName price product { productType } } } }";
// // // // //         var result = new List<ShopifyProduct>();
// // // // //         string? cursor = null;
// // // // //         for (var i = 0; i < 500; i++)
// // // // //         {
// // // // //             var d = await Query(shop, token, q, new { cursor }, ct);
// // // // //             var conn = d.GetProperty("productVariants");
// // // // //             foreach (var n in conn.GetProperty("nodes").EnumerateArray())
// // // // //             {
// // // // //                 var sku = n.TryGetProperty("sku", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
// // // // //                 var barcode = n.TryGetProperty("barcode", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() : null;
// // // // //                 var code = !string.IsNullOrWhiteSpace(sku) ? sku : barcode;
// // // // //                 if (string.IsNullOrWhiteSpace(code)) continue;
// // // // //                 var type = n.TryGetProperty("product", out var p) && p.TryGetProperty("productType", out var pt) ? pt.GetString() : null;
// // // // //                 decimal? price = null;
// // // // //                 if (n.TryGetProperty("price", out var pr) && pr.ValueKind == JsonValueKind.String
// // // // //                     && decimal.TryParse(pr.GetString(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var pv)) price = pv;
// // // // //                 result.Add(new ShopifyProduct { Code = code.Trim(), Name = n.GetProperty("displayName").GetString() ?? code, Category = type, Price = price });
// // // // //             }
// // // // //             var page = conn.GetProperty("pageInfo");
// // // // //             if (!page.GetProperty("hasNextPage").GetBoolean()) break;
// // // // //             cursor = page.GetProperty("endCursor").GetString();
// // // // //         }
// // // // //         return result;
// // // // //     }

// // // // //     /// <summary>Creates a single-use fixed-amount code that expires soon. Needs the write_discounts scope.</summary>
// // // // //     public async Task CreateDiscountCode(string shop, string token, string code, decimal amount, DateTime expiresAt, CancellationToken ct)
// // // // //     {
// // // // //         const string m = "mutation($d: DiscountCodeBasicInput!) { discountCodeBasicCreate(basicCodeDiscount: $d) { codeDiscountNode { id } userErrors { field message } } }";
// // // // //         var vars = new
// // // // //         {
// // // // //             d = new
// // // // //             {
// // // // //                 title = $"Maskhur points {code}", code, startsAt = DateTime.UtcNow.AddMinutes(-1).ToString("o"), endsAt = expiresAt.ToString("o"),
// // // // //                 usageLimit = 1, appliesOncePerCustomer = true,
// // // // //                 customerGets = new { value = new { discountAmount = new { amount = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), appliesOnEachItem = false } }, items = new { all = true } }
// // // // //             }
// // // // //         };
// // // // //         var d = await Query(shop, token, m, vars, ct);
// // // // //         var errors = d.GetProperty("discountCodeBasicCreate").GetProperty("userErrors");
// // // // //         if (errors.GetArrayLength() > 0)
// // // // //             throw new BadRequestException("Shopify could not create the discount code: " + errors[0].GetProperty("message").GetString());
// // // // //     }
// // // // // }

// // // // using System.Net.Http.Json;
// // // // using System.Text.Json;
// // // // using Maskhur.Api.Common;

// // // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // // public class ShopifyProduct
// // // // {
// // // //     public string Code { get; set; } = string.Empty;
// // // //     public string Name { get; set; } = string.Empty;
// // // //     public string? Category { get; set; }
// // // //     public decimal? Price { get; set; }
// // // // }

// // // // /// <summary>
// // // // /// Shopify Admin GraphQL:
// // // // /// Read products and create loyalty discount codes.
// // // // /// </summary>
// // // // public class ShopifyClient
// // // // {
// // // //     public const string ApiVersion = "2026-10";

// // // //     private readonly IHttpClientFactory _factory;

// // // //     public ShopifyClient(IHttpClientFactory factory)
// // // //         => _factory = factory;

// // // //     public async Task<JsonElement> Query(
// // // //         string shop,
// // // //         string token,
// // // //         string query,
// // // //         object? variables,
// // // //         CancellationToken ct)
// // // //     {
// // // //         var http = _factory.CreateClient();

// // // //         http.Timeout = TimeSpan.FromSeconds(30);

// // // //         using var req = new HttpRequestMessage(
// // // //             HttpMethod.Post,
// // // //             $"https://{shop}/admin/api/{ApiVersion}/graphql.json")
// // // //         {
// // // //             Content = JsonContent.Create(
// // // //                 new { query, variables })
// // // //         };

// // // //         req.Headers.Add(
// // // //             "X-Shopify-Access-Token",
// // // //             token);

// // // //         HttpResponseMessage res;

// // // //         try
// // // //         {
// // // //             res = await http.SendAsync(req, ct);
// // // //         }
// // // //         catch (Exception e) when (
// // // //             e is HttpRequestException or
// // // //             TaskCanceledException)
// // // //         {
// // // //             throw new BadRequestException(
// // // //                 "Cannot reach Shopify.");
// // // //         }

// // // //         using (res)
// // // //         {
// // // //             if (
// // // //                 res.StatusCode ==
// // // //                     System.Net.HttpStatusCode.Unauthorized ||
// // // //                 res.StatusCode ==
// // // //                     System.Net.HttpStatusCode.Forbidden)
// // // //             {
// // // //                 throw new BadRequestException(
// // // //                     "Shopify refused the access token. " +
// // // //                     "Check the token and its scopes.");
// // // //             }

// // // //             if (!res.IsSuccessStatusCode)
// // // //             {
// // // //                 throw new BadRequestException(
// // // //                     $"Shopify answered {(int)res.StatusCode}. " +
// // // //                     "Check the shop address.");
// // // //             }

// // // //             var doc =
// // // //                 await res.Content.ReadFromJsonAsync<JsonElement>(
// // // //                     cancellationToken: ct);

// // // //             if (
// // // //                 doc.TryGetProperty("errors", out var errs) &&
// // // //                 errs.ValueKind != JsonValueKind.Null)
// // // //             {
// // // //                 throw new BadRequestException(
// // // //                     "Shopify said: " + errs.ToString());
// // // //             }

// // // //             return doc.GetProperty("data");
// // // //         }
// // // //     }

// // // //     public async Task<string> ShopName(
// // // //         string shop,
// // // //         string token,
// // // //         CancellationToken ct)
// // // //     {
// // // //         var d = await Query(
// // // //             shop,
// // // //             token,
// // // //             "{ shop { name } }",
// // // //             null,
// // // //             ct);

// // // //         return d.GetProperty("shop")
// // // //             .GetProperty("name")
// // // //             .GetString() ?? shop;
// // // //     }

// // // //     /// <summary>
// // // //     /// Needs the read_products scope.
// // // //     /// </summary>
// // // //     public async Task<List<ShopifyProduct>> ListProducts(
// // // //         string shop,
// // // //         string token,
// // // //         CancellationToken ct)
// // // //     {
// // // //         const string q =
// // // //             "query($cursor: String) {" +
// // // //             " productVariants(first: 100, after: $cursor) {" +
// // // //             " pageInfo { hasNextPage endCursor }" +
// // // //             " nodes {" +
// // // //             " sku barcode displayName price" +
// // // //             " product { productType }" +
// // // //             " } } }";

// // // //         var result = new List<ShopifyProduct>();

// // // //         string? cursor = null;

// // // //         for (var i = 0; i < 500; i++)
// // // //         {
// // // //             var d = await Query(
// // // //                 shop,
// // // //                 token,
// // // //                 q,
// // // //                 new { cursor },
// // // //                 ct);

// // // //             var conn = d.GetProperty("productVariants");

// // // //             foreach (
// // // //                 var n in conn.GetProperty("nodes")
// // // //                     .EnumerateArray())
// // // //             {
// // // //                 var sku =
// // // //                     n.TryGetProperty("sku", out var s) &&
// // // //                     s.ValueKind == JsonValueKind.String
// // // //                         ? s.GetString()
// // // //                         : null;

// // // //                 var barcode =
// // // //                     n.TryGetProperty("barcode", out var b) &&
// // // //                     b.ValueKind == JsonValueKind.String
// // // //                         ? b.GetString()
// // // //                         : null;

// // // //                 var code =
// // // //                     !string.IsNullOrWhiteSpace(sku)
// // // //                         ? sku
// // // //                         : barcode;

// // // //                 if (string.IsNullOrWhiteSpace(code))
// // // //                     continue;

// // // //                 var type =
// // // //                     n.TryGetProperty("product", out var p) &&
// // // //                     p.TryGetProperty("productType", out var pt)
// // // //                         ? pt.GetString()
// // // //                         : null;

// // // //                 decimal? price = null;

// // // //                 if (
// // // //                     n.TryGetProperty("price", out var pr) &&
// // // //                     pr.ValueKind == JsonValueKind.String &&
// // // //                     decimal.TryParse(
// // // //                         pr.GetString(),
// // // //                         System.Globalization.NumberStyles.Number,
// // // //                         System.Globalization.CultureInfo.InvariantCulture,
// // // //                         out var pv))
// // // //                 {
// // // //                     price = pv;
// // // //                 }

// // // //                 result.Add(new ShopifyProduct
// // // //                 {
// // // //                     Code = code.Trim(),

// // // //                     Name = n.GetProperty("displayName")
// // // //                         .GetString() ?? code,

// // // //                     Category = type,

// // // //                     Price = price
// // // //                 });
// // // //             }

// // // //             var page = conn.GetProperty("pageInfo");

// // // //             if (!page.GetProperty("hasNextPage")
// // // //                 .GetBoolean())
// // // //             {
// // // //                 break;
// // // //             }

// // // //             cursor = page.GetProperty("endCursor")
// // // //                 .GetString();
// // // //         }

// // // //         return result;
// // // //     }

// // // //     /// <summary>
// // // //     /// Creates a single-use fixed-amount discount.
// // // //     /// Requires the write_discounts scope.
// // // //     /// All-customer eligibility is for demo testing.
// // // //     /// </summary>
// // // //     public async Task CreateDiscountCode(
// // // //         string shop,
// // // //         string token,
// // // //         string code,
// // // //         decimal amount,
// // // //         DateTime expiresAt,
// // // //         CancellationToken ct)
// // // //     {
// // // //         // Restrict this diagnostic implementation
// // // //         // to the Mobile 2000 demo store.
// // // //         if (!string.Equals(
// // // //                 shop,
// // // //                 "lzel-demo.myshopify.com",
// // // //                 StringComparison.OrdinalIgnoreCase))
// // // //         {
// // // //             throw new BadRequestException(
// // // //                 "Diagnostic discount creation is restricted " +
// // // //                 "to the demo store.");
// // // //         }

// // // //         if (string.IsNullOrWhiteSpace(code))
// // // //         {
// // // //             throw new BadRequestException(
// // // //                 "Discount code is required.");
// // // //         }

// // // //         if (amount <= 0)
// // // //         {
// // // //             throw new BadRequestException(
// // // //                 "Invalid discount amount.");
// // // //         }

// // // //         if (expiresAt.ToUniversalTime() <= DateTime.UtcNow)
// // // //         {
// // // //             throw new BadRequestException(
// // // //                 "Invalid discount expiration.");
// // // //         }

// // // //         const string m = @"
// // // //             mutation($d: DiscountCodeBasicInput!) {
// // // //                 discountCodeBasicCreate(
// // // //                     basicCodeDiscount: $d
// // // //                 ) {
// // // //                     codeDiscountNode {
// // // //                         id
// // // //                     }
// // // //                     userErrors {
// // // //                         field
// // // //                         code
// // // //                         message
// // // //                     }
// // // //                 }
// // // //             }";

// // // //         var vars = new
// // // //         {
// // // //             d = new
// // // //             {
// // // //                 title = $"Maskhur points {code}",

// // // //                 code,

// // // //                 startsAt = DateTime.UtcNow
// // // //                     .AddMinutes(-1)
// // // //                     .ToString("o"),

// // // //                 endsAt = expiresAt
// // // //                     .ToUniversalTime()
// // // //                     .ToString("o"),

// // // //                 // FIX 1:
// // // //                 // Required Shopify eligibility context.
// // // //                 context = new
// // // //                 {
// // // //                     all = "ALL"
// // // //                 },

// // // //                 usageLimit = 1,

// // // //                 appliesOncePerCustomer = true,

// // // //                 customerGets = new
// // // //                 {
// // // //                     value = new
// // // //                     {
// // // //                         discountAmount = new
// // // //                         {
// // // //                             // FIX 2:
// // // //                             // Preserve KWD precision.
// // // //                             amount = amount.ToString(
// // // //                                 "0.000",
// // // //                                 System.Globalization
// // // //                                     .CultureInfo
// // // //                                     .InvariantCulture),

// // // //                             appliesOnEachItem = false
// // // //                         }
// // // //                     },

// // // //                     items = new
// // // //                     {
// // // //                         all = true
// // // //                     }
// // // //                 }
// // // //             }
// // // //         };

// // // //         var d = await Query(
// // // //             shop,
// // // //             token,
// // // //             m,
// // // //             vars,
// // // //             ct);

// // // //         var result = d.GetProperty(
// // // //             "discountCodeBasicCreate");

// // // //         var errors = result.GetProperty(
// // // //             "userErrors");

// // // //         if (errors.GetArrayLength() > 0)
// // // //         {
// // // //             throw new BadRequestException(
// // // //                 "Shopify could not create the discount code: "
// // // //                 + errors.ToString());
// // // //         }

// // // //         // FIX 3:
// // // //         // Verify Shopify actually created the discount.
// // // //         if (
// // // //             !result.TryGetProperty(
// // // //                 "codeDiscountNode",
// // // //                 out var node) ||

// // // //             node.ValueKind != JsonValueKind.Object ||

// // // //             !node.TryGetProperty(
// // // //                 "id",
// // // //                 out var discountId) ||

// // // //             string.IsNullOrWhiteSpace(
// // // //                 discountId.GetString()))
// // // //         {
// // // //             throw new BadRequestException(
// // // //                 "Shopify did not return a valid discount ID.");
// // // //         }
// // // //     }
// // // // }

// // // using System.Net.Http.Json;
// // // using System.Text.Json;
// // // using Maskhur.Api.Common;

// // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // public class ShopifyProduct
// // // {
// // //     public string Code { get; set; } = string.Empty;
// // //     public string Name { get; set; } = string.Empty;
// // //     public string? Category { get; set; }
// // //     public decimal? Price { get; set; }
// // // }

// // // /// <summary>Shopify Admin GraphQL: read the product list, and create a one-time discount code for a redemption.</summary>
// // // public class ShopifyClient
// // // {
// // //     // Pin the version so a Shopify release cannot change responses under us. Raise it when you test a newer one.
// // //     public const string ApiVersion = "2026-10";
// // //     private readonly IHttpClientFactory _factory;

// // //     public ShopifyClient(IHttpClientFactory factory) => _factory = factory;

// // //     public async Task<JsonElement> Query(string shop, string token, string query, object? variables, CancellationToken ct)
// // //     {
// // //         var http = _factory.CreateClient();
// // //         http.Timeout = TimeSpan.FromSeconds(30);
// // //         using var req = new HttpRequestMessage(HttpMethod.Post, $"https://{shop}/admin/api/{ApiVersion}/graphql.json")
// // //         {
// // //             Content = JsonContent.Create(new { query, variables })
// // //         };
// // //         req.Headers.Add("X-Shopify-Access-Token", token);
// // //         HttpResponseMessage res;
// // //         try { res = await http.SendAsync(req, ct); }
// // //         catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
// // //         { throw new BadRequestException("Cannot reach Shopify."); }
// // //         using (res)
// // //         {
// // //             if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized || res.StatusCode == System.Net.HttpStatusCode.Forbidden)
// // //                 throw new BadRequestException("Shopify refused the access token. Check the token and its scopes.");
// // //             if (!res.IsSuccessStatusCode) throw new BadRequestException($"Shopify answered {(int)res.StatusCode}. Check the shop address.");
// // //             var doc = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
// // //             if (doc.TryGetProperty("errors", out var errs) && errs.ValueKind != JsonValueKind.Null)
// // //                 throw new BadRequestException("Shopify said: " + errs.ToString());
// // //             return doc.GetProperty("data");
// // //         }
// // //     }

// // //     public async Task<string> ShopName(string shop, string token, CancellationToken ct)
// // //     {
// // //         var d = await Query(shop, token, "{ shop { name } }", null, ct);
// // //         return d.GetProperty("shop").GetProperty("name").GetString() ?? shop;
// // //     }

// // //     /// <summary>Needs the read_products scope.</summary>
// // //     public async Task<List<ShopifyProduct>> ListProducts(string shop, string token, CancellationToken ct)
// // //     {
// // //         const string q = "query($cursor: String) { productVariants(first: 100, after: $cursor) { pageInfo { hasNextPage endCursor } nodes { sku barcode displayName price product { productType } } } }";
// // //         var result = new List<ShopifyProduct>();
// // //         string? cursor = null;
// // //         for (var i = 0; i < 500; i++)
// // //         {
// // //             var d = await Query(shop, token, q, new { cursor }, ct);
// // //             var conn = d.GetProperty("productVariants");
// // //             foreach (var n in conn.GetProperty("nodes").EnumerateArray())
// // //             {
// // //                 var sku = n.TryGetProperty("sku", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
// // //                 var barcode = n.TryGetProperty("barcode", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() : null;
// // //                 var code = !string.IsNullOrWhiteSpace(sku) ? sku : barcode;
// // //                 if (string.IsNullOrWhiteSpace(code)) continue;
// // //                 var type = n.TryGetProperty("product", out var p) && p.TryGetProperty("productType", out var pt) ? pt.GetString() : null;
// // //                 decimal? price = null;
// // //                 if (n.TryGetProperty("price", out var pr) && pr.ValueKind == JsonValueKind.String
// // //                     && decimal.TryParse(pr.GetString(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var pv)) price = pv;
// // //                 result.Add(new ShopifyProduct { Code = code.Trim(), Name = n.GetProperty("displayName").GetString() ?? code, Category = type, Price = price });
// // //             }
// // //             var page = conn.GetProperty("pageInfo");
// // //             if (!page.GetProperty("hasNextPage").GetBoolean()) break;
// // //             cursor = page.GetProperty("endCursor").GetString();
// // //         }
// // //         return result;
// // //     }

// // //     /// <summary>Creates a single-use fixed-amount code that expires soon. Needs the write_discounts scope.</summary>
// // //     public async Task CreateDiscountCode(string shop, string token, string code, decimal amount, DateTime expiresAt, CancellationToken ct, decimal? minimumSubtotal = null)
// // //     {
// // //         const string m = "mutation($d: DiscountCodeBasicInput!) { discountCodeBasicCreate(basicCodeDiscount: $d) { codeDiscountNode { id } userErrors { field message } } }";
// // //         var vars = new
// // //         {
// // //             d = new
// // //             {
// // //                 title = $"Maskhur points {code}", code, startsAt = DateTime.UtcNow.AddMinutes(-1).ToString("o"), endsAt = expiresAt.ToString("o"),
// // //                 usageLimit = 1, appliesOncePerCustomer = true,
// // //                 // The code only works on a cart at least as big as the one the points were reserved for.
// // //                 minimumRequirement = minimumSubtotal is > 0 ? new { subtotal = new { greaterThanOrEqualToSubtotal = minimumSubtotal.Value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) } } : null,
// // //                 customerGets = new { value = new { discountAmount = new { amount = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), appliesOnEachItem = false } }, items = new { all = true } }
// // //             }
// // //         };
// // //         var d = await Query(shop, token, m, vars, ct);
// // //         var errors = d.GetProperty("discountCodeBasicCreate").GetProperty("userErrors");
// // //         if (errors.GetArrayLength() > 0)
// // //             throw new BadRequestException("Shopify could not create the discount code: " + errors[0].GetProperty("message").GetString());
// // //     }

// // //     /// <summary>Switches a discount code off (used when a redemption is cancelled). Never throws: the points are returned either way.</summary>
// // //     public async Task DeactivateDiscountCode(string shop, string token, string code, CancellationToken ct)
// // //     {
// // //         try
// // //         {
// // //             const string find = "query($code: String!) { codeDiscountNodeByCode(code: $code) { id } }";
// // //             var d = await Query(shop, token, find, new { code }, ct);
// // //             if (!d.TryGetProperty("codeDiscountNodeByCode", out var node) || node.ValueKind != JsonValueKind.Object) return;
// // //             var id = node.GetProperty("id").GetString();
// // //             if (string.IsNullOrEmpty(id)) return;
// // //             const string off = "mutation($id: ID!) { discountCodeDeactivate(id: $id) { codeDiscountNode { id } userErrors { message } } }";
// // //             await Query(shop, token, off, new { id }, ct);
// // //         }
// // //         catch (Exception) { /* best effort */ }
// // //     }
// // // }

// // using System.Net.Http.Json;
// // using System.Text.Json;
// // using Maskhur.Api.Common;

// // namespace Maskhur.Api.Modules.Integrations.Services;

// // public class ShopifyProduct
// // {
// //     public string Code { get; set; } = string.Empty;
// //     public string Name { get; set; } = string.Empty;
// //     public string? Category { get; set; }
// //     public decimal? Price { get; set; }
// //     /// <summary>Pieces in stock (all locations), or null when Shopify does not track this item.</summary>
// //     public int? Stock { get; set; }
// // }

// // /// <summary>Shopify Admin GraphQL: read the product list, and create a one-time discount code for a redemption.</summary>
// // public class ShopifyClient
// // {
// //     // Pin the version so a Shopify release cannot change responses under us. Raise it when you test a newer one.
// //     public const string ApiVersion = "2026-10";
// //     private readonly IHttpClientFactory _factory;

// //     public ShopifyClient(IHttpClientFactory factory) => _factory = factory;

// //     public async Task<JsonElement> Query(string shop, string token, string query, object? variables, CancellationToken ct)
// //     {
// //         var http = _factory.CreateClient();
// //         http.Timeout = TimeSpan.FromSeconds(30);
// //         using var req = new HttpRequestMessage(HttpMethod.Post, $"https://{shop}/admin/api/{ApiVersion}/graphql.json")
// //         {
// //             Content = JsonContent.Create(new { query, variables })
// //         };
// //         req.Headers.Add("X-Shopify-Access-Token", token);
// //         HttpResponseMessage res;
// //         try { res = await http.SendAsync(req, ct); }
// //         catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
// //         { throw new BadRequestException("Cannot reach Shopify."); }
// //         using (res)
// //         {
// //             if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized || res.StatusCode == System.Net.HttpStatusCode.Forbidden)
// //                 throw new BadRequestException("Shopify refused the access token. Check the token and its scopes.");
// //             if (!res.IsSuccessStatusCode) throw new BadRequestException($"Shopify answered {(int)res.StatusCode}. Check the shop address.");
// //             var doc = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
// //             if (doc.TryGetProperty("errors", out var errs) && errs.ValueKind != JsonValueKind.Null)
// //                 throw new BadRequestException("Shopify said: " + errs.ToString());
// //             return doc.GetProperty("data");
// //         }
// //     }

// //     public async Task<string> ShopName(string shop, string token, CancellationToken ct)
// //     {
// //         var d = await Query(shop, token, "{ shop { name } }", null, ct);
// //         return d.GetProperty("shop").GetProperty("name").GetString() ?? shop;
// //     }

// //     /// <summary>Needs the read_products scope.</summary>
// //     public async Task<List<ShopifyProduct>> ListProducts(string shop, string token, CancellationToken ct)
// //     {
// //         const string q = "query($cursor: String) { productVariants(first: 100, after: $cursor) { pageInfo { hasNextPage endCursor } nodes { sku barcode displayName price inventoryQuantity product { productType } } } }";
// //         var result = new List<ShopifyProduct>();
// //         string? cursor = null;
// //         for (var i = 0; i < 500; i++)
// //         {
// //             var d = await Query(shop, token, q, new { cursor }, ct);
// //             var conn = d.GetProperty("productVariants");
// //             foreach (var n in conn.GetProperty("nodes").EnumerateArray())
// //             {
// //                 var sku = n.TryGetProperty("sku", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
// //                 var barcode = n.TryGetProperty("barcode", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() : null;
// //                 var code = !string.IsNullOrWhiteSpace(sku) ? sku : barcode;
// //                 if (string.IsNullOrWhiteSpace(code)) continue;
// //                 var type = n.TryGetProperty("product", out var p) && p.TryGetProperty("productType", out var pt) ? pt.GetString() : null;
// //                 decimal? price = null;
// //                 if (n.TryGetProperty("price", out var pr) && pr.ValueKind == JsonValueKind.String
// //                     && decimal.TryParse(pr.GetString(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var pv)) price = pv;
// //                 int? stock = n.TryGetProperty("inventoryQuantity", out var iq) && iq.ValueKind == JsonValueKind.Number ? iq.GetInt32() : null;
// //                 result.Add(new ShopifyProduct { Code = code.Trim(), Name = n.GetProperty("displayName").GetString() ?? code, Category = type, Price = price, Stock = stock });
// //             }
// //             var page = conn.GetProperty("pageInfo");
// //             if (!page.GetProperty("hasNextPage").GetBoolean()) break;
// //             cursor = page.GetProperty("endCursor").GetString();
// //         }
// //         return result;
// //     }

// //     /// <summary>Creates a single-use fixed-amount code that expires soon. Needs the write_discounts scope.</summary>
// //     public async Task CreateDiscountCode(string shop, string token, string code, decimal amount, DateTime expiresAt, CancellationToken ct, decimal? minimumSubtotal = null)
// //     {
// //         const string m = "mutation($d: DiscountCodeBasicInput!) { discountCodeBasicCreate(basicCodeDiscount: $d) { codeDiscountNode { id } userErrors { field message } } }";
// //         var vars = new
// //         {
// //             d = new
// //             {
// //                 title = $"Maskhur points {code}", code, startsAt = DateTime.UtcNow.AddMinutes(-1).ToString("o"), endsAt = expiresAt.ToString("o"),
// //                 usageLimit = 1, appliesOncePerCustomer = true,
// //                 // The code only works on a cart at least as big as the one the points were reserved for.
// //                 minimumRequirement = minimumSubtotal is > 0 ? new { subtotal = new { greaterThanOrEqualToSubtotal = minimumSubtotal.Value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) } } : null,
// //                 customerGets = new { value = new { discountAmount = new { amount = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), appliesOnEachItem = false } }, items = new { all = true } }
// //             }
// //         };
// //         var d = await Query(shop, token, m, vars, ct);
// //         var errors = d.GetProperty("discountCodeBasicCreate").GetProperty("userErrors");
// //         if (errors.GetArrayLength() > 0)
// //             throw new BadRequestException("Shopify could not create the discount code: " + errors[0].GetProperty("message").GetString());
// //     }

// //     /// <summary>Switches a discount code off (used when a redemption is cancelled). Never throws: the points are returned either way.</summary>
// //     public async Task DeactivateDiscountCode(string shop, string token, string code, CancellationToken ct)
// //     {
// //         try
// //         {
// //             const string find = "query($code: String!) { codeDiscountNodeByCode(code: $code) { id } }";
// //             var d = await Query(shop, token, find, new { code }, ct);
// //             if (!d.TryGetProperty("codeDiscountNodeByCode", out var node) || node.ValueKind != JsonValueKind.Object) return;
// //             var id = node.GetProperty("id").GetString();
// //             if (string.IsNullOrEmpty(id)) return;
// //             const string off = "mutation($id: ID!) { discountCodeDeactivate(id: $id) { codeDiscountNode { id } userErrors { message } } }";
// //             await Query(shop, token, off, new { id }, ct);
// //         }
// //         catch (Exception) { /* best effort */ }
// //     }
// // }

// using System.Net.Http.Json;
// using System.Text.Json;
// using Maskhur.Api.Common;

// namespace Maskhur.Api.Modules.Integrations.Services;

// public class ShopifyProduct
// {
//     public string Code { get; set; } = string.Empty;
//     public string Name { get; set; } = string.Empty;
//     public string? Category { get; set; }
//     public decimal? Price { get; set; }
//     /// <summary>Pieces in stock (all locations), or null when Shopify does not track this item.</summary>
//     public int? Stock { get; set; }
// }

// /// <summary>Shopify Admin GraphQL: read the product list, and create a one-time discount code for a redemption.</summary>
// public class ShopifyClient
// {
//     // Pin the version so a Shopify release cannot change responses under us. Raise it when you test a newer one.
//     public const string ApiVersion = "2026-10";
//     private readonly IHttpClientFactory _factory;

//     public ShopifyClient(IHttpClientFactory factory) => _factory = factory;

//     public async Task<JsonElement> Query(string shop, string token, string query, object? variables, CancellationToken ct)
//     {
//         var http = _factory.CreateClient();
//         http.Timeout = TimeSpan.FromSeconds(30);
//         using var req = new HttpRequestMessage(HttpMethod.Post, $"https://{shop}/admin/api/{ApiVersion}/graphql.json")
//         {
//             Content = JsonContent.Create(new { query, variables })
//         };
//         req.Headers.Add("X-Shopify-Access-Token", token);
//         HttpResponseMessage res;
//         try { res = await http.SendAsync(req, ct); }
//         catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
//         { throw new BadRequestException("Cannot reach Shopify."); }
//         using (res)
//         {
//             if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized || res.StatusCode == System.Net.HttpStatusCode.Forbidden)
//                 throw new BadRequestException("Shopify refused the access token. Check the token and its scopes.");
//             if (!res.IsSuccessStatusCode) throw new BadRequestException($"Shopify answered {(int)res.StatusCode}. Check the shop address.");
//             var doc = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
//             if (doc.TryGetProperty("errors", out var errs) && errs.ValueKind != JsonValueKind.Null)
//                 throw new BadRequestException("Shopify said: " + errs.ToString());
//             return doc.GetProperty("data");
//         }
//     }

//     public async Task<string> ShopName(string shop, string token, CancellationToken ct)
//     {
//         var d = await Query(shop, token, "{ shop { name } }", null, ct);
//         return d.GetProperty("shop").GetProperty("name").GetString() ?? shop;
//     }

//     /// <summary>Needs the read_products scope.</summary>
//     public async Task<List<ShopifyProduct>> ListProducts(string shop, string token, CancellationToken ct)
//     {
//         const string q = "query($cursor: String) { productVariants(first: 100, after: $cursor) { pageInfo { hasNextPage endCursor } nodes { sku barcode displayName price inventoryQuantity product { productType } } } }";
//         var result = new List<ShopifyProduct>();
//         string? cursor = null;
//         for (var i = 0; i < 500; i++)
//         {
//             var d = await Query(shop, token, q, new { cursor }, ct);
//             var conn = d.GetProperty("productVariants");
//             foreach (var n in conn.GetProperty("nodes").EnumerateArray())
//             {
//                 var sku = n.TryGetProperty("sku", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
//                 var barcode = n.TryGetProperty("barcode", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() : null;
//                 var code = !string.IsNullOrWhiteSpace(sku) ? sku : barcode;
//                 if (string.IsNullOrWhiteSpace(code)) continue;
//                 var type = n.TryGetProperty("product", out var p) && p.TryGetProperty("productType", out var pt) ? pt.GetString() : null;
//                 decimal? price = null;
//                 if (n.TryGetProperty("price", out var pr) && pr.ValueKind == JsonValueKind.String
//                     && decimal.TryParse(pr.GetString(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var pv)) price = pv;
//                 int? stock = n.TryGetProperty("inventoryQuantity", out var iq) && iq.ValueKind == JsonValueKind.Number ? iq.GetInt32() : null;
//                 result.Add(new ShopifyProduct { Code = code.Trim(), Name = n.GetProperty("displayName").GetString() ?? code, Category = type, Price = price, Stock = stock });
//             }
//             var page = conn.GetProperty("pageInfo");
//             if (!page.GetProperty("hasNextPage").GetBoolean()) break;
//             cursor = page.GetProperty("endCursor").GetString();
//         }
//         return result;
//     }

//     /// <summary>Creates a single-use fixed-amount code that expires soon. Needs the write_discounts scope.</summary>
//     public async Task CreateDiscountCode(string shop, string token, string code, decimal amount, DateTime expiresAt, CancellationToken ct, decimal? minimumSubtotal = null)
//     {
//         const string m = "mutation($d: DiscountCodeBasicInput!) { discountCodeBasicCreate(basicCodeDiscount: $d) { codeDiscountNode { id } userErrors { field message } } }";
//         var vars = new
//         {
//             d = new
//             {
//                 title = $"Maskhur points {code}", code, startsAt = DateTime.UtcNow.AddMinutes(-1).ToString("o"), endsAt = expiresAt.ToString("o"),
//                 context = new { all = "ALL" },
//                 usageLimit = 1, appliesOncePerCustomer = true,
//                 minimumRequirement = minimumSubtotal is > 0 ? new { subtotal = new { greaterThanOrEqualToSubtotal = minimumSubtotal.Value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) } } : null,
//                 customerGets = new { value = new { discountAmount = new { amount = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), appliesOnEachItem = false } }, items = new { all = true } }
//             }
//         };
//         var d = await Query(shop, token, m, vars, ct);
//         var errors = d.GetProperty("discountCodeBasicCreate").GetProperty("userErrors");
//         if (errors.GetArrayLength() > 0)
//             throw new BadRequestException("Shopify could not create the discount code: " + errors[0].GetProperty("message").GetString());
//     }

//     /// <summary>
//     /// Switches a discount code off (used when a redemption is cancelled).
//     /// Returns true when the code is off or does not exist any more; false when Shopify could not switch it off.
//     /// </summary>
//     public async Task<bool> DeactivateDiscountCode(string shop, string token, string code, CancellationToken ct)
//     {
//         try
//         {
//             const string find = "query($code: String!) { codeDiscountNodeByCode(code: $code) { id } }";
//             var d = await Query(shop, token, find, new { code }, ct);
//             if (!d.TryGetProperty("codeDiscountNodeByCode", out var node) || node.ValueKind != JsonValueKind.Object) return true;   // no such code: nothing to switch off
//             var id = node.GetProperty("id").GetString();
//             if (string.IsNullOrEmpty(id)) return true;
//             const string off = "mutation($id: ID!) { discountCodeDeactivate(id: $id) { codeDiscountNode { id } userErrors { message } } }";
//             var r = await Query(shop, token, off, new { id }, ct);
//             return r.GetProperty("discountCodeDeactivate").GetProperty("userErrors").GetArrayLength() == 0;
//         }
//         catch (Exception) { return false; }
//     }
// }

using System.Net.Http.Json;
using System.Text.Json;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Integrations.Services;

public class ShopifyProduct
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Category { get; set; }
    public decimal? Price { get; set; }
    /// <summary>Pieces in stock (all locations), or null when Shopify does not track this item.</summary>
    public int? Stock { get; set; }
}

/// <summary>Shopify Admin GraphQL: read the product list, and create a one-time discount code for a redemption.</summary>
public class ShopifyClient
{
    // Pin the version so a Shopify release cannot change responses under us. Raise it when you test a newer one.
    public const string ApiVersion = "2026-10";
    private readonly IHttpClientFactory _factory;

    public ShopifyClient(IHttpClientFactory factory) => _factory = factory;

    public async Task<JsonElement> Query(string shop, string token, string query, object? variables, CancellationToken ct)
    {
        var http = _factory.CreateClient();
        http.Timeout = TimeSpan.FromSeconds(30);
        using var req = new HttpRequestMessage(HttpMethod.Post, $"https://{shop}/admin/api/{ApiVersion}/graphql.json")
        {
            Content = JsonContent.Create(new { query, variables })
        };
        req.Headers.Add("X-Shopify-Access-Token", token);
        HttpResponseMessage res;
        try { res = await http.SendAsync(req, ct); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        { throw new BadRequestException("Cannot reach Shopify."); }
        using (res)
        {
            if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized || res.StatusCode == System.Net.HttpStatusCode.Forbidden)
                throw new BadRequestException("Shopify refused the access token. Check the token and its scopes.");
            if (!res.IsSuccessStatusCode) throw new BadRequestException($"Shopify answered {(int)res.StatusCode}. Check the shop address.");
            var doc = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
            if (doc.TryGetProperty("errors", out var errs) && errs.ValueKind != JsonValueKind.Null)
                throw new BadRequestException("Shopify said: " + errs.ToString());
            return doc.GetProperty("data");
        }
    }

    public async Task<string> ShopName(string shop, string token, CancellationToken ct)
    {
        var d = await Query(shop, token, "{ shop { name } }", null, ct);
        return d.GetProperty("shop").GetProperty("name").GetString() ?? shop;
    }

    /// <summary>Needs the read_products scope.</summary>
    public async Task<List<ShopifyProduct>> ListProducts(string shop, string token, CancellationToken ct)
    {
        const string q = "query($cursor: String) { productVariants(first: 100, after: $cursor) { pageInfo { hasNextPage endCursor } nodes { sku barcode displayName price inventoryQuantity product { productType } } } }";
        var result = new List<ShopifyProduct>();
        string? cursor = null;
        for (var i = 0; i < 500; i++)
        {
            var d = await Query(shop, token, q, new { cursor }, ct);
            var conn = d.GetProperty("productVariants");
            foreach (var n in conn.GetProperty("nodes").EnumerateArray())
            {
                var sku = n.TryGetProperty("sku", out var s) && s.ValueKind == JsonValueKind.String ? s.GetString() : null;
                var barcode = n.TryGetProperty("barcode", out var b) && b.ValueKind == JsonValueKind.String ? b.GetString() : null;
                var code = !string.IsNullOrWhiteSpace(sku) ? sku : barcode;
                if (string.IsNullOrWhiteSpace(code)) continue;
                var type = n.TryGetProperty("product", out var p) && p.TryGetProperty("productType", out var pt) ? pt.GetString() : null;
                decimal? price = null;
                if (n.TryGetProperty("price", out var pr) && pr.ValueKind == JsonValueKind.String
                    && decimal.TryParse(pr.GetString(), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var pv)) price = pv;
                int? stock = n.TryGetProperty("inventoryQuantity", out var iq) && iq.ValueKind == JsonValueKind.Number ? iq.GetInt32() : null;
                result.Add(new ShopifyProduct { Code = code.Trim(), Name = n.GetProperty("displayName").GetString() ?? code, Category = type, Price = price, Stock = stock });
            }
            var page = conn.GetProperty("pageInfo");
            if (!page.GetProperty("hasNextPage").GetBoolean()) break;
            cursor = page.GetProperty("endCursor").GetString();
        }
        return result;
    }

    /// <summary>Creates a single-use fixed-amount code that expires soon. Needs the write_discounts scope.</summary>
    public async Task CreateDiscountCode(string shop, string token, string code, decimal amount, DateTime expiresAt, CancellationToken ct, decimal? minimumSubtotal = null, decimal? percent = null)
    {
        const string m = "mutation($d: DiscountCodeBasicInput!) { discountCodeBasicCreate(basicCodeDiscount: $d) { codeDiscountNode { id } userErrors { field message } } }";
        var vars = new
        {
            d = new
            {
                title = $"Maskhur points {code}", code, startsAt = DateTime.UtcNow.AddMinutes(-1).ToString("o"), endsAt = expiresAt.ToString("o"),
                // Newer Shopify API versions require this: who may use the code (all buyers; the code itself is single-use).
                context = new { all = "ALL" },
                usageLimit = 1, appliesOncePerCustomer = true,
                // The code only works on a cart at least as big as the one the points were reserved for.
                minimumRequirement = minimumSubtotal is > 0 ? new { subtotal = new { greaterThanOrEqualToSubtotal = minimumSubtotal.Value.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture) } } : null,
                customerGets = new { value = percent is > 0 ? (object)new { percentage = Math.Min(percent.Value, 100m) / 100m } : new { discountAmount = new { amount = amount.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), appliesOnEachItem = false } }, items = new { all = true } }
            }
        };
        var d = await Query(shop, token, m, vars, ct);
        var errors = d.GetProperty("discountCodeBasicCreate").GetProperty("userErrors");
        if (errors.GetArrayLength() > 0)
            throw new BadRequestException("Shopify could not create the discount code: " + errors[0].GetProperty("message").GetString());
    }

    /// <summary>
    /// Switches a discount code off (used when a redemption is cancelled).
    /// Returns true when the code is off or does not exist any more; false when Shopify could not switch it off.
    /// </summary>
    public async Task<bool> DeactivateDiscountCode(string shop, string token, string code, CancellationToken ct)
    {
        try
        {
            const string find = "query($code: String!) { codeDiscountNodeByCode(code: $code) { id } }";
            var d = await Query(shop, token, find, new { code }, ct);
            if (!d.TryGetProperty("codeDiscountNodeByCode", out var node) || node.ValueKind != JsonValueKind.Object) return true;   // no such code: nothing to switch off
            var id = node.GetProperty("id").GetString();
            if (string.IsNullOrEmpty(id)) return true;
            const string off = "mutation($id: ID!) { discountCodeDeactivate(id: $id) { codeDiscountNode { id } userErrors { message } } }";
            var r = await Query(shop, token, off, new { id }, ct);
            return r.GetProperty("discountCodeDeactivate").GetProperty("userErrors").GetArrayLength() == 0;
        }
        catch (Exception) { return false; }
    }
}