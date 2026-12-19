// // // using System.Net.Http.Json;
// // // using System.Text.Json;
// // // using Maskhur.Api.Common;

// // // namespace Maskhur.Api.Modules.Integrations.Services;

// // // public class OdooProduct
// // // {
// // //     public string Code { get; set; } = string.Empty;
// // //     public string Name { get; set; } = string.Empty;
// // //     public string? Category { get; set; }
// // // }

// // // public class OdooOrderLine
// // // {
// // //     public string? ProductCode { get; set; }
// // //     public string Name { get; set; } = string.Empty;
// // //     public decimal Quantity { get; set; }
// // //     public decimal Total { get; set; }
// // // }

// // // public class OdooOrder
// // // {
// // //     public string Reference { get; set; } = string.Empty;
// // //     public string State { get; set; } = string.Empty;
// // //     public decimal Total { get; set; }
// // //     public DateTime? At { get; set; }
// // //     public string? PartnerBarcode { get; set; }
// // //     public string? PartnerPhone { get; set; }
// // //     public List<OdooOrderLine> Lines { get; set; } = new();
// // // }

// // // /// <summary>Talks to Odoo over its JSON-RPC endpoint (/jsonrpc) with an integration user and API key.</summary>
// // // public class OdooClient
// // // {
// // //     private readonly IHttpClientFactory _factory;

// // //     public OdooClient(IHttpClientFactory factory) => _factory = factory;

// // //     private async Task<JsonElement> Call(string baseUrl, string service, string method, object[] args, CancellationToken ct)
// // //     {
// // //         var http = _factory.CreateClient();
// // //         http.Timeout = TimeSpan.FromSeconds(30);
// // //         var body = new { jsonrpc = "2.0", method = "call", @params = new { service, method, args }, id = 1 };
// // //         HttpResponseMessage res;
// // //         try { res = await http.PostAsJsonAsync($"{baseUrl.TrimEnd('/')}/jsonrpc", body, ct); }
// // //         catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
// // //         { throw new BadRequestException("Cannot reach Odoo at that address."); }
// // //         using (res)
// // //         {
// // //             JsonElement doc;
// // //             try { doc = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct); }
// // //             catch (JsonException) { throw new BadRequestException("Odoo did not answer with JSON. Check the address."); }
// // //             if (doc.ValueKind == JsonValueKind.Object && doc.TryGetProperty("error", out var err))
// // //             {
// // //                 var msg = err.TryGetProperty("data", out var d) && d.TryGetProperty("message", out var m) ? m.GetString() : err.TryGetProperty("message", out var m2) ? m2.GetString() : "unknown error";
// // //                 throw new BadRequestException($"Odoo said: {msg}");
// // //             }
// // //             return doc.GetProperty("result");
// // //         }
// // //     }

// // //     public async Task<int> Authenticate(string baseUrl, string db, string login, string credential, CancellationToken ct)
// // //     {
// // //         var r = await Call(baseUrl, "common", "authenticate", new object[] { db, login, credential, new { } }, ct);
// // //         if (r.ValueKind != JsonValueKind.Number) throw new BadRequestException("Odoo refused the login. Check the database, user and API key.");
// // //         return r.GetInt32();
// // //     }

// // //     private Task<JsonElement> Exec(string baseUrl, string db, int uid, string credential, string model, string method, object[] args, object kwargs, CancellationToken ct) =>
// // //         Call(baseUrl, "object", "execute_kw", new object[] { db, uid, credential, model, method, args, kwargs }, ct);

// // //     private static string? Str(JsonElement e, string name) =>
// // //         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

// // //     private static decimal Dec(JsonElement e, string name) =>
// // //         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : 0m;

// // //     private static string? Many2OneName(JsonElement e, string name) =>
// // //         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() == 2 ? v[1].GetString() : null;

// // //     private static int? Many2OneId(JsonElement e, string name) =>
// // //         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() >= 1 && v[0].ValueKind == JsonValueKind.Number ? v[0].GetInt32() : null;

// // //     public async Task<List<OdooProduct>> ListProducts(string baseUrl, string db, string login, string credential, CancellationToken ct)
// // //     {
// // //         var uid = await Authenticate(baseUrl, db, login, credential, ct);
// // //         var result = new List<OdooProduct>();
// // //         const int page = 500;
// // //         for (var offset = 0; offset < 50000; offset += page)
// // //         {
// // //             var rows = await Exec(baseUrl, db, uid, credential, "product.product", "search_read",
// // //                 new object[] { new object[] { "|", new object[] { "default_code", "!=", false }, new object[] { "barcode", "!=", false } } },
// // //                 new { fields = new[] { "default_code", "barcode", "name", "categ_id" }, limit = page, offset, order = "id" }, ct);
// // //             foreach (var r in rows.EnumerateArray())
// // //             {
// // //                 var code = Str(r, "default_code") ?? Str(r, "barcode");
// // //                 if (string.IsNullOrWhiteSpace(code)) continue;
// // //                 result.Add(new OdooProduct { Code = code.Trim(), Name = Str(r, "name") ?? code, Category = Many2OneName(r, "categ_id") });
// // //             }
// // //             if (rows.GetArrayLength() < page) break;
// // //         }
// // //         return result;
// // //     }

// // //     /// <summary>Reads one POS order with its lines, product codes and customer.</summary>
// // //     public async Task<OdooOrder?> GetPosOrder(string baseUrl, string db, string login, string credential, int orderId, CancellationToken ct)
// // //     {
// // //         var uid = await Authenticate(baseUrl, db, login, credential, ct);
// // //         var orders = await Exec(baseUrl, db, uid, credential, "pos.order", "read", new object[] { new object[] { orderId } },
// // //             new { fields = new[] { "name", "pos_reference", "partner_id", "date_order", "amount_total", "state" } }, ct);
// // //         if (orders.GetArrayLength() == 0) return null;
// // //         var o = orders[0];

// // //         var order = new OdooOrder
// // //         {
// // //             Reference = Str(o, "pos_reference") ?? Str(o, "name") ?? $"ODOO-{orderId}",
// // //             State = Str(o, "state") ?? "", Total = Dec(o, "amount_total")
// // //         };
// // //         var when = Str(o, "date_order");
// // //         if (when is not null && DateTime.TryParse(when, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var dt))
// // //             order.At = dt;

// // //         var partnerId = Many2OneId(o, "partner_id");
// // //         if (partnerId.HasValue)
// // //         {
// // //             var partners = await Exec(baseUrl, db, uid, credential, "res.partner", "read", new object[] { new object[] { partnerId.Value } },
// // //                 new { fields = new[] { "barcode", "phone", "mobile" } }, ct);
// // //             if (partners.GetArrayLength() > 0)
// // //             {
// // //                 order.PartnerBarcode = Str(partners[0], "barcode");
// // //                 order.PartnerPhone = Str(partners[0], "mobile") ?? Str(partners[0], "phone");
// // //             }
// // //         }

// // //         var lines = await Exec(baseUrl, db, uid, credential, "pos.order.line", "search_read",
// // //             new object[] { new object[] { new object[] { "order_id", "=", orderId } } },
// // //             new { fields = new[] { "product_id", "full_product_name", "qty", "price_subtotal_incl" } }, ct);
// // //         var productIds = lines.EnumerateArray().Select(l => Many2OneId(l, "product_id")).Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToArray();
// // //         var codes = new Dictionary<int, string?>();
// // //         if (productIds.Length > 0)
// // //         {
// // //             var products = await Exec(baseUrl, db, uid, credential, "product.product", "read", new object[] { productIds },
// // //                 new { fields = new[] { "default_code", "barcode" } }, ct);
// // //             foreach (var p in products.EnumerateArray())
// // //                 codes[p.GetProperty("id").GetInt32()] = Str(p, "default_code") ?? Str(p, "barcode");
// // //         }
// // //         foreach (var l in lines.EnumerateArray())
// // //         {
// // //             var pid = Many2OneId(l, "product_id");
// // //             order.Lines.Add(new OdooOrderLine
// // //             {
// // //                 ProductCode = pid.HasValue ? codes.GetValueOrDefault(pid.Value) : null,
// // //                 Name = Str(l, "full_product_name") ?? Many2OneName(l, "product_id") ?? "Item",
// // //                 Quantity = Dec(l, "qty"), Total = Dec(l, "price_subtotal_incl")
// // //             });
// // //         }
// // //         return order;
// // //     }
// // // }


// // using System.Net.Http.Json;
// // using System.Text.Json;
// // using Maskhur.Api.Common;

// // namespace Maskhur.Api.Modules.Integrations.Services;

// // public class OdooProduct
// // {
// //     public decimal? Price { get; set; }
// //     public string Code { get; set; } = string.Empty;
// //     public string Name { get; set; } = string.Empty;
// //     public string? Category { get; set; }
// // }

// // public class OdooOrderLine
// // {
// //     public string? ProductCode { get; set; }
// //     public string Name { get; set; } = string.Empty;
// //     public decimal Quantity { get; set; }
// //     public decimal Total { get; set; }
// // }

// // public class OdooOrder
// // {
// //     public string Reference { get; set; } = string.Empty;
// //     public string State { get; set; } = string.Empty;
// //     public decimal Total { get; set; }
// //     public DateTime? At { get; set; }
// //     public string? PartnerBarcode { get; set; }
// //     public string? PartnerPhone { get; set; }
// //     public List<OdooOrderLine> Lines { get; set; } = new();
// // }

// // /// <summary>Talks to Odoo over its JSON-RPC endpoint (/jsonrpc) with an integration user and API key.</summary>
// // public class OdooClient
// // {
// //     private readonly IHttpClientFactory _factory;

// //     public OdooClient(IHttpClientFactory factory) => _factory = factory;

// //     private async Task<JsonElement> Call(string baseUrl, string service, string method, object[] args, CancellationToken ct)
// //     {
// //         var http = _factory.CreateClient();
// //         http.Timeout = TimeSpan.FromSeconds(30);
// //         var body = new { jsonrpc = "2.0", method = "call", @params = new { service, method, args }, id = 1 };
// //         HttpResponseMessage res;
// //         try { res = await http.PostAsJsonAsync($"{baseUrl.TrimEnd('/')}/jsonrpc", body, ct); }
// //         catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
// //         { throw new BadRequestException("Cannot reach Odoo at that address."); }
// //         using (res)
// //         {
// //             JsonElement doc;
// //             try { doc = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct); }
// //             catch (JsonException) { throw new BadRequestException("Odoo did not answer with JSON. Check the address."); }
// //             if (doc.ValueKind == JsonValueKind.Object && doc.TryGetProperty("error", out var err))
// //             {
// //                 var msg = err.TryGetProperty("data", out var d) && d.TryGetProperty("message", out var m) ? m.GetString() : err.TryGetProperty("message", out var m2) ? m2.GetString() : "unknown error";
// //                 throw new BadRequestException($"Odoo said: {msg}");
// //             }
// //             return doc.GetProperty("result");
// //         }
// //     }

// //     public async Task<int> Authenticate(string baseUrl, string db, string login, string credential, CancellationToken ct)
// //     {
// //         var r = await Call(baseUrl, "common", "authenticate", new object[] { db, login, credential, new { } }, ct);
// //         if (r.ValueKind != JsonValueKind.Number) throw new BadRequestException("Odoo refused the login. Check the database, user and API key.");
// //         return r.GetInt32();
// //     }

// //     private Task<JsonElement> Exec(string baseUrl, string db, int uid, string credential, string model, string method, object[] args, object kwargs, CancellationToken ct) =>
// //         Call(baseUrl, "object", "execute_kw", new object[] { db, uid, credential, model, method, args, kwargs }, ct);

// //     private static string? Str(JsonElement e, string name) =>
// //         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

// //     private static decimal Dec(JsonElement e, string name) =>
// //         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : 0m;

// //     private static string? Many2OneName(JsonElement e, string name) =>
// //         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() == 2 ? v[1].GetString() : null;

// //     private static int? Many2OneId(JsonElement e, string name) =>
// //         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() >= 1 && v[0].ValueKind == JsonValueKind.Number ? v[0].GetInt32() : null;

// //     public async Task<List<OdooProduct>> ListProducts(string baseUrl, string db, string login, string credential, CancellationToken ct)
// //     {
// //         var uid = await Authenticate(baseUrl, db, login, credential, ct);
// //         var result = new List<OdooProduct>();
// //         const int page = 500;
// //         for (var offset = 0; offset < 50000; offset += page)
// //         {
// //             var rows = await Exec(baseUrl, db, uid, credential, "product.product", "search_read",
// //                 new object[] { new object[] { "|", new object[] { "default_code", "!=", false }, new object[] { "barcode", "!=", false } } },
// //                 new { fields = new[] { "default_code", "barcode", "name", "categ_id", "list_price" }, limit = page, offset, order = "id" }, ct);
// //             foreach (var r in rows.EnumerateArray())
// //             {
// //                 var code = Str(r, "default_code") ?? Str(r, "barcode");
// //                 if (string.IsNullOrWhiteSpace(code)) continue;
// //                 result.Add(new OdooProduct { Code = code.Trim(), Name = Str(r, "name") ?? code, Category = Many2OneName(r, "categ_id"), Price = r.TryGetProperty("list_price", out var lp) && lp.ValueKind == JsonValueKind.Number ? lp.GetDecimal() : null });
// //             }
// //             if (rows.GetArrayLength() < page) break;
// //         }
// //         return result;
// //     }

// //     /// <summary>Reads one POS order with its lines, product codes and customer.</summary>
// //     public async Task<OdooOrder?> GetPosOrder(string baseUrl, string db, string login, string credential, int orderId, CancellationToken ct)
// //     {
// //         var uid = await Authenticate(baseUrl, db, login, credential, ct);
// //         var orders = await Exec(baseUrl, db, uid, credential, "pos.order", "read", new object[] { new object[] { orderId } },
// //             new { fields = new[] { "name", "pos_reference", "partner_id", "date_order", "amount_total", "state" } }, ct);
// //         if (orders.GetArrayLength() == 0) return null;
// //         var o = orders[0];

// //         var order = new OdooOrder
// //         {
// //             Reference = Str(o, "pos_reference") ?? Str(o, "name") ?? $"ODOO-{orderId}",
// //             State = Str(o, "state") ?? "", Total = Dec(o, "amount_total")
// //         };
// //         var when = Str(o, "date_order");
// //         if (when is not null && DateTime.TryParse(when, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var dt))
// //             order.At = dt;

// //         var partnerId = Many2OneId(o, "partner_id");
// //         if (partnerId.HasValue)
// //         {
// //             var partners = await Exec(baseUrl, db, uid, credential, "res.partner", "read", new object[] { new object[] { partnerId.Value } },
// //                 new { fields = new[] { "barcode", "phone", "mobile" } }, ct);
// //             if (partners.GetArrayLength() > 0)
// //             {
// //                 order.PartnerBarcode = Str(partners[0], "barcode");
// //                 order.PartnerPhone = Str(partners[0], "mobile") ?? Str(partners[0], "phone");
// //             }
// //         }

// //         var lines = await Exec(baseUrl, db, uid, credential, "pos.order.line", "search_read",
// //             new object[] { new object[] { new object[] { "order_id", "=", orderId } } },
// //             new { fields = new[] { "product_id", "full_product_name", "qty", "price_subtotal_incl" } }, ct);
// //         var productIds = lines.EnumerateArray().Select(l => Many2OneId(l, "product_id")).Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToArray();
// //         var codes = new Dictionary<int, string?>();
// //         if (productIds.Length > 0)
// //         {
// //             var products = await Exec(baseUrl, db, uid, credential, "product.product", "read", new object[] { productIds },
// //                 new { fields = new[] { "default_code", "barcode" } }, ct);
// //             foreach (var p in products.EnumerateArray())
// //                 codes[p.GetProperty("id").GetInt32()] = Str(p, "default_code") ?? Str(p, "barcode");
// //         }
// //         foreach (var l in lines.EnumerateArray())
// //         {
// //             var pid = Many2OneId(l, "product_id");
// //             order.Lines.Add(new OdooOrderLine
// //             {
// //                 ProductCode = pid.HasValue ? codes.GetValueOrDefault(pid.Value) : null,
// //                 Name = Str(l, "full_product_name") ?? Many2OneName(l, "product_id") ?? "Item",
// //                 Quantity = Dec(l, "qty"), Total = Dec(l, "price_subtotal_incl")
// //             });
// //         }
// //         return order;
// //     }
// // }

// using System.Net.Http.Json;
// using System.Text.Json;
// using Maskhur.Api.Common;

// namespace Maskhur.Api.Modules.Integrations.Services;

// public class OdooProduct
// {
//     public decimal? Price { get; set; }
//     public int? Stock { get; set; }
//     public string Code { get; set; } = string.Empty;
//     public string Name { get; set; } = string.Empty;
//     public string? Category { get; set; }
// }

// public class OdooOrderLine
// {
//     public string? ProductCode { get; set; }
//     public string Name { get; set; } = string.Empty;
//     public decimal Quantity { get; set; }
//     public decimal Total { get; set; }
// }

// public class OdooOrder
// {
//     public string Reference { get; set; } = string.Empty;
//     public string State { get; set; } = string.Empty;
//     public decimal Total { get; set; }
//     public DateTime? At { get; set; }
//     public string? PartnerBarcode { get; set; }
//     public string? PartnerPhone { get; set; }
//     public List<OdooOrderLine> Lines { get; set; } = new();
// }

// /// <summary>Talks to Odoo over its JSON-RPC endpoint (/jsonrpc) with an integration user and API key.</summary>
// public class OdooClient
// {
//     private readonly IHttpClientFactory _factory;

//     public OdooClient(IHttpClientFactory factory) => _factory = factory;

//     private async Task<JsonElement> Call(string baseUrl, string service, string method, object[] args, CancellationToken ct)
//     {
//         var http = _factory.CreateClient();
//         http.Timeout = TimeSpan.FromSeconds(30);
//         var body = new { jsonrpc = "2.0", method = "call", @params = new { service, method, args }, id = 1 };
//         HttpResponseMessage res;
//         try { res = await http.PostAsJsonAsync($"{baseUrl.TrimEnd('/')}/jsonrpc", body, ct); }
//         catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
//         { throw new BadRequestException("Cannot reach Odoo at that address."); }
//         using (res)
//         {
//             JsonElement doc;
//             try { doc = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct); }
//             catch (JsonException) { throw new BadRequestException("Odoo did not answer with JSON. Check the address."); }
//             if (doc.ValueKind == JsonValueKind.Object && doc.TryGetProperty("error", out var err))
//             {
//                 var msg = err.TryGetProperty("data", out var d) && d.TryGetProperty("message", out var m) ? m.GetString() : err.TryGetProperty("message", out var m2) ? m2.GetString() : "unknown error";
//                 throw new BadRequestException($"Odoo said: {msg}");
//             }
//             return doc.GetProperty("result");
//         }
//     }

//     public async Task<int> Authenticate(string baseUrl, string db, string login, string credential, CancellationToken ct)
//     {
//         var r = await Call(baseUrl, "common", "authenticate", new object[] { db, login, credential, new { } }, ct);
//         if (r.ValueKind != JsonValueKind.Number) throw new BadRequestException("Odoo refused the login. Check the database, user and API key.");
//         return r.GetInt32();
//     }

//     private Task<JsonElement> Exec(string baseUrl, string db, int uid, string credential, string model, string method, object[] args, object kwargs, CancellationToken ct) =>
//         Call(baseUrl, "object", "execute_kw", new object[] { db, uid, credential, model, method, args, kwargs }, ct);

//     private static string? Str(JsonElement e, string name) =>
//         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

//     private static decimal Dec(JsonElement e, string name) =>
//         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : 0m;

//     private static string? Many2OneName(JsonElement e, string name) =>
//         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() == 2 ? v[1].GetString() : null;

//     private static int? Many2OneId(JsonElement e, string name) =>
//         e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() >= 1 && v[0].ValueKind == JsonValueKind.Number ? v[0].GetInt32() : null;

//     public async Task<List<OdooProduct>> ListProducts(string baseUrl, string db, string login, string credential, CancellationToken ct)
//     {
//         var uid = await Authenticate(baseUrl, db, login, credential, ct);
//         var result = new List<OdooProduct>();
//         const int page = 500;
//         for (var offset = 0; offset < 50000; offset += page)
//         {
//             var rows = await Exec(baseUrl, db, uid, credential, "product.product", "search_read",
//                 new object[] { new object[] { "|", new object[] { "default_code", "!=", false }, new object[] { "barcode", "!=", false } } },
//                 new { fields = new[] { "default_code", "barcode", "name", "categ_id", "list_price", "qty_available" }, limit = page, offset, order = "id" }, ct);
//             foreach (var r in rows.EnumerateArray())
//             {
//                 var code = Str(r, "default_code") ?? Str(r, "barcode");
//                 if (string.IsNullOrWhiteSpace(code)) continue;
//                 result.Add(new OdooProduct { Code = code.Trim(), Name = Str(r, "name") ?? code, Category = Many2OneName(r, "categ_id"), Price = r.TryGetProperty("list_price", out var lp) && lp.ValueKind == JsonValueKind.Number ? lp.GetDecimal() : null,
//                     Stock = r.TryGetProperty("qty_available", out var qa) && qa.ValueKind == JsonValueKind.Number ? (int)Math.Floor(qa.GetDecimal()) : null });
//             }
//             if (rows.GetArrayLength() < page) break;
//         }
//         return result;
//     }

//     /// <summary>Reads one POS order with its lines, product codes and customer.</summary>
//     public async Task<OdooOrder?> GetPosOrder(string baseUrl, string db, string login, string credential, int orderId, CancellationToken ct)
//     {
//         var uid = await Authenticate(baseUrl, db, login, credential, ct);
//         var orders = await Exec(baseUrl, db, uid, credential, "pos.order", "read", new object[] { new object[] { orderId } },
//             new { fields = new[] { "name", "pos_reference", "partner_id", "date_order", "amount_total", "state" } }, ct);
//         if (orders.GetArrayLength() == 0) return null;
//         var o = orders[0];

//         var order = new OdooOrder
//         {
//             Reference = Str(o, "pos_reference") ?? Str(o, "name") ?? $"ODOO-{orderId}",
//             State = Str(o, "state") ?? "", Total = Dec(o, "amount_total")
//         };
//         var when = Str(o, "date_order");
//         if (when is not null && DateTime.TryParse(when, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var dt))
//             order.At = dt;

//         var partnerId = Many2OneId(o, "partner_id");
//         if (partnerId.HasValue)
//         {
//             var partners = await Exec(baseUrl, db, uid, credential, "res.partner", "read", new object[] { new object[] { partnerId.Value } },
//                 new { fields = new[] { "barcode", "phone", "mobile" } }, ct);
//             if (partners.GetArrayLength() > 0)
//             {
//                 order.PartnerBarcode = Str(partners[0], "barcode");
//                 order.PartnerPhone = Str(partners[0], "mobile") ?? Str(partners[0], "phone");
//             }
//         }

//         var lines = await Exec(baseUrl, db, uid, credential, "pos.order.line", "search_read",
//             new object[] { new object[] { new object[] { "order_id", "=", orderId } } },
//             new { fields = new[] { "product_id", "full_product_name", "qty", "price_subtotal_incl" } }, ct);
//         var productIds = lines.EnumerateArray().Select(l => Many2OneId(l, "product_id")).Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToArray();
//         var codes = new Dictionary<int, string?>();
//         if (productIds.Length > 0)
//         {
//             var products = await Exec(baseUrl, db, uid, credential, "product.product", "read", new object[] { productIds },
//                 new { fields = new[] { "default_code", "barcode" } }, ct);
//             foreach (var p in products.EnumerateArray())
//                 codes[p.GetProperty("id").GetInt32()] = Str(p, "default_code") ?? Str(p, "barcode");
//         }
//         foreach (var l in lines.EnumerateArray())
//         {
//             var pid = Many2OneId(l, "product_id");
//             order.Lines.Add(new OdooOrderLine
//             {
//                 ProductCode = pid.HasValue ? codes.GetValueOrDefault(pid.Value) : null,
//                 Name = Str(l, "full_product_name") ?? Many2OneName(l, "product_id") ?? "Item",
//                 Quantity = Dec(l, "qty"), Total = Dec(l, "price_subtotal_incl")
//             });
//         }
//         return order;
//     }
// }

using System.Net.Http.Json;
using System.Text.Json;
using Maskhur.Api.Common;

namespace Maskhur.Api.Modules.Integrations.Services;

public class OdooProduct
{
    public decimal? Price { get; set; }
    public int? Stock { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Category { get; set; }
    /// <summary>Odoo company the product belongs to (null = shared by all companies).</summary>
    public int? CompanyId { get; set; }
}

public class OdooShop
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int? CompanyId { get; set; }
    public string? CompanyName { get; set; }
}

public class OdooOrderLine
{
    public string? ProductCode { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Quantity { get; set; }
    public decimal Total { get; set; }
}

public class OdooOrder
{
    public string Reference { get; set; } = string.Empty;
    public string State { get; set; } = string.Empty;
    public decimal Total { get; set; }
    public DateTime? At { get; set; }
    public string? PartnerBarcode { get; set; }
    public string? PartnerPhone { get; set; }
    /// <summary>The POS shop (pos.config) the order was sold in.</summary>
    public int? ShopId { get; set; }
    public string? ShopName { get; set; }
    public List<OdooOrderLine> Lines { get; set; } = new();
}

/// <summary>Talks to Odoo over its JSON-RPC endpoint (/jsonrpc) with an integration user and API key.</summary>
public class OdooClient
{
    private readonly IHttpClientFactory _factory;

    public OdooClient(IHttpClientFactory factory) => _factory = factory;

    private async Task<JsonElement> Call(string baseUrl, string service, string method, object[] args, CancellationToken ct)
    {
        var http = _factory.CreateClient();
        http.Timeout = TimeSpan.FromSeconds(30);
        var body = new { jsonrpc = "2.0", method = "call", @params = new { service, method, args }, id = 1 };
        HttpResponseMessage res;
        try { res = await http.PostAsJsonAsync($"{baseUrl.TrimEnd('/')}/jsonrpc", body, ct); }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        { throw new BadRequestException("Cannot reach Odoo at that address."); }
        using (res)
        {
            JsonElement doc;
            try { doc = await res.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct); }
            catch (JsonException) { throw new BadRequestException("Odoo did not answer with JSON. Check the address."); }
            if (doc.ValueKind == JsonValueKind.Object && doc.TryGetProperty("error", out var err))
            {
                var msg = err.TryGetProperty("data", out var d) && d.TryGetProperty("message", out var m) ? m.GetString() : err.TryGetProperty("message", out var m2) ? m2.GetString() : "unknown error";
                throw new BadRequestException($"Odoo said: {msg}");
            }
            return doc.GetProperty("result");
        }
    }

    public async Task<int> Authenticate(string baseUrl, string db, string login, string credential, CancellationToken ct)
    {
        var r = await Call(baseUrl, "common", "authenticate", new object[] { db, login, credential, new { } }, ct);
        if (r.ValueKind != JsonValueKind.Number) throw new BadRequestException("Odoo refused the login. Check the database, user and API key.");
        return r.GetInt32();
    }

    private Task<JsonElement> Exec(string baseUrl, string db, int uid, string credential, string model, string method, object[] args, object kwargs, CancellationToken ct) =>
        Call(baseUrl, "object", "execute_kw", new object[] { db, uid, credential, model, method, args, kwargs }, ct);

    private static string? Str(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static decimal Dec(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : 0m;

    private static string? Many2OneName(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() == 2 ? v[1].GetString() : null;

    private static int? Many2OneId(JsonElement e, string name) =>
        e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array && v.GetArrayLength() >= 1 && v[0].ValueKind == JsonValueKind.Number ? v[0].GetInt32() : null;

    /// <summary>All companies the integration user may read. Without this Odoo only shows the user's current company.</summary>
    private async Task<int[]> AllowedCompanies(string baseUrl, string db, int uid, string credential, CancellationToken ct)
    {
        try
        {
            var users = await Exec(baseUrl, db, uid, credential, "res.users", "read", new object[] { new object[] { uid } }, new { fields = new[] { "company_ids" } }, ct);
            if (users.GetArrayLength() > 0 && users[0].TryGetProperty("company_ids", out var c) && c.ValueKind == JsonValueKind.Array)
                return c.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.Number).Select(x => x.GetInt32()).ToArray();
        }
        catch (BadRequestException) { }
        return Array.Empty<int>();
    }

    /// <summary>The POS shops (pos.config) of the database, with their company, so each can be mapped to a Maskhur branch.</summary>
    public async Task<List<OdooShop>> ListShops(string baseUrl, string db, string login, string credential, CancellationToken ct)
    {
        var uid = await Authenticate(baseUrl, db, login, credential, ct);
        var companies = await AllowedCompanies(baseUrl, db, uid, credential, ct);
        var rows = await Exec(baseUrl, db, uid, credential, "pos.config", "search_read", new object[] { new object[] { } },
            new { fields = new[] { "name", "company_id" }, order = "id", context = new { allowed_company_ids = companies } }, ct);
        var list = new List<OdooShop>();
        foreach (var r in rows.EnumerateArray())
            list.Add(new OdooShop { Id = r.GetProperty("id").GetInt32(), Name = Str(r, "name") ?? "Shop", CompanyId = Many2OneId(r, "company_id"), CompanyName = Many2OneName(r, "company_id") });
        return list;
    }

    public async Task<List<OdooProduct>> ListProducts(string baseUrl, string db, string login, string credential, CancellationToken ct)
    {
        var uid = await Authenticate(baseUrl, db, login, credential, ct);
        var companies = await AllowedCompanies(baseUrl, db, uid, credential, ct);
        var result = new List<OdooProduct>();
        const int page = 500;
        for (var offset = 0; offset < 50000; offset += page)
        {
            var rows = await Exec(baseUrl, db, uid, credential, "product.product", "search_read",
                new object[] { new object[] { "|", new object[] { "default_code", "!=", false }, new object[] { "barcode", "!=", false } } },
                new { fields = new[] { "default_code", "barcode", "name", "categ_id", "list_price", "qty_available", "company_id" }, limit = page, offset, order = "id", context = new { allowed_company_ids = companies } }, ct);
            foreach (var r in rows.EnumerateArray())
            {
                var code = Str(r, "default_code") ?? Str(r, "barcode");
                if (string.IsNullOrWhiteSpace(code)) continue;
                result.Add(new OdooProduct { Code = code.Trim(), Name = Str(r, "name") ?? code, Category = Many2OneName(r, "categ_id"), CompanyId = Many2OneId(r, "company_id"), Price = r.TryGetProperty("list_price", out var lp) && lp.ValueKind == JsonValueKind.Number ? lp.GetDecimal() : null,
                    Stock = r.TryGetProperty("qty_available", out var qa) && qa.ValueKind == JsonValueKind.Number ? (int)Math.Floor(qa.GetDecimal()) : null });
            }
            if (rows.GetArrayLength() < page) break;
        }
        return result;
    }

    /// <summary>Reads one POS order with its lines, product codes and customer.</summary>
    public async Task<OdooOrder?> GetPosOrder(string baseUrl, string db, string login, string credential, int orderId, CancellationToken ct)
    {
        var uid = await Authenticate(baseUrl, db, login, credential, ct);
        var companies = await AllowedCompanies(baseUrl, db, uid, credential, ct);
        var orders = await Exec(baseUrl, db, uid, credential, "pos.order", "read", new object[] { new object[] { orderId } },
            new { fields = new[] { "name", "pos_reference", "partner_id", "date_order", "amount_total", "state", "config_id" }, context = new { allowed_company_ids = companies } }, ct);
        if (orders.GetArrayLength() == 0) return null;
        var o = orders[0];

        var order = new OdooOrder
        {
            Reference = Str(o, "pos_reference") ?? Str(o, "name") ?? $"ODOO-{orderId}",
            State = Str(o, "state") ?? "", Total = Dec(o, "amount_total"),
            ShopId = Many2OneId(o, "config_id"), ShopName = Many2OneName(o, "config_id")
        };
        var when = Str(o, "date_order");
        if (when is not null && DateTime.TryParse(when, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.AssumeUniversal | System.Globalization.DateTimeStyles.AdjustToUniversal, out var dt))
            order.At = dt;

        var partnerId = Many2OneId(o, "partner_id");
        if (partnerId.HasValue)
        {
            var partners = await Exec(baseUrl, db, uid, credential, "res.partner", "read", new object[] { new object[] { partnerId.Value } },
                new { fields = new[] { "barcode", "phone", "mobile" }, context = new { allowed_company_ids = companies } }, ct);
            if (partners.GetArrayLength() > 0)
            {
                order.PartnerBarcode = Str(partners[0], "barcode");
                order.PartnerPhone = Str(partners[0], "mobile") ?? Str(partners[0], "phone");
            }
        }

        var lines = await Exec(baseUrl, db, uid, credential, "pos.order.line", "search_read",
            new object[] { new object[] { new object[] { "order_id", "=", orderId } } },
            new { fields = new[] { "product_id", "full_product_name", "qty", "price_subtotal_incl" }, context = new { allowed_company_ids = companies } }, ct);
        var productIds = lines.EnumerateArray().Select(l => Many2OneId(l, "product_id")).Where(i => i.HasValue).Select(i => i!.Value).Distinct().ToArray();
        var codes = new Dictionary<int, string?>();
        if (productIds.Length > 0)
        {
            var products = await Exec(baseUrl, db, uid, credential, "product.product", "read", new object[] { productIds },
                new { fields = new[] { "default_code", "barcode" }, context = new { allowed_company_ids = companies } }, ct);
            foreach (var p in products.EnumerateArray())
                codes[p.GetProperty("id").GetInt32()] = Str(p, "default_code") ?? Str(p, "barcode");
        }
        foreach (var l in lines.EnumerateArray())
        {
            var pid = Many2OneId(l, "product_id");
            order.Lines.Add(new OdooOrderLine
            {
                ProductCode = pid.HasValue ? codes.GetValueOrDefault(pid.Value) : null,
                Name = Str(l, "full_product_name") ?? Many2OneName(l, "product_id") ?? "Item",
                Quantity = Dec(l, "qty"), Total = Dec(l, "price_subtotal_incl")
            });
        }
        return order;
    }
}