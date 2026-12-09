# Loyalty, card levels and POS integrations

Status: written but **not yet compiled or run against real Odoo or Shopify** (see "Untested" at the end).

## Category rules (not tied to any product list)
The Super Admin sets, per category, **code prefixes** (e.g. `ACC-`) and optional **name words** (English or Arabic). A product line's category is the first that applies: set by hand in the Products tab -> longest code prefix -> longest name word -> category hint from the POS -> general earn rule. **Apply category rules** (Products tab) fills products that have no category and never overrides ones set by hand. Prefixes are empty after seeding on purpose; enter them in the portal.
**Database:** this adds the columns `CodePrefixes` and `NameKeywords` to `LoyaltyCategories`, so run `dotnet ef migrations add` again if you already created a migration before this update.

## How it works
1. **Categories** (Accessories, Devices, Services, Gadgets) and their **earn rules** are managed only by the Super Admin (portal: Loyalty rules).
2. Every product code in the billing system is linked to a category (Products tab: manual, CSV bulk import, or "Import products" from Odoo/Shopify, which matches categories by name).
3. A sale (from Odoo, Shopify, the REST API or the portal Counter) is split into lines. Each line earns `floor(amount x rate x card multiplier)`, where the rate comes from the line's category rule (business+category rule, then category rule, then the fallback rule).
4. After each sale the member's card level is checked. Blue -> Silver -> Gold -> Platinum moves up automatically when the net spend and purchase count in the rolling window meet the level's conditions. There is no automatic downgrade. Each upgrade gives bonus points, a notification and a history row.
5. At the POS the cashier scans the customer barcode (membership number without the dash, e.g. MSK-48201937 -> MSK48201937). Lookup returns the card level, points, and whether points can be redeemed on this bill and how much.
6. Redemption: hold -> member confirms in the app (`LoyaltyRuntime:RequireMemberConfirmation`) -> POS completes. On Shopify, completing creates a one-time discount code.

## Backend set-up
- Create the migration: `dotnet ef migrations add LoyaltyTiersAndIntegrations` and apply it.
- Run once with `Seed:Enabled=true` to create the four categories, four levels and the redeem rule. **All numbers (rates, thresholds, multipliers, bonuses) are placeholders; Finance must approve them before production.**
- ASP.NET Data Protection encrypts the stored Odoo/Shopify credentials. Persist the key ring (`PersistKeysTo...`) in production or saved credentials become unreadable after a restart.
- Only a Super Admin has `loyalty.manage`, `integrations.manage` and `integrations.view`; the seeder removes them from other system roles.

## Odoo
Portal -> Loyalty rules -> Odoo and Shopify -> Connect Odoo. Enter the address, database, an integration user login and an Odoo API key, and a shared secret of your choice. Save, then "Test connection" and "Import products".
- In Odoo create an Automated Action on `pos.order` (state becomes Paid) that calls the webhook with header `X-Maskhur-Secret: <shared secret>` and the order id. Webhook address: shown when you create/rotate the key (`/api/v1/integrations/odoo/{id}/webhook`).
- The backend then reads `pos.order`, `pos.order.line`, `product.product` and `res.partner` over JSON-RPC.
- The member is matched by the Odoo partner **barcode** (set it to the membership barcode, e.g. MSK48201937) or phone. Member -> partner sync is not built; fill the partner barcode in Odoo.
- Product code = `default_code`, else the product `barcode`.

## Shopify
Connect Shopify with the shop domain, an Admin API access token (scopes `read_products`, `write_discounts`) and the app **client secret** (used to verify webhooks).
- Create a webhook for `orders/paid` pointing at `/api/v1/integrations/shopify/webhooks/orders-paid`. The backend verifies `X-Shopify-Hmac-Sha256` on the raw body and finds the integration by `X-Shopify-Shop-Domain`.
- Member match: order phone, or a cart/order note attribute named `maskhur_barcode`.
- Product code = variant SKU. Duplicate webhooks cannot double-award (unique source + order reference).
- Admin API version is pinned to 2025-10.

## REST API for any POS (header `X-Api-Key`, shown once when created or rotated)
| Method | Path | Purpose |
|---|---|---|
| POST | `/api/v1/integrations/pos/members/lookup` | `{barcode \| phoneNumber \| cardToken, billAmount?}` -> level, points, redeemable amount |
| POST | `/api/v1/integrations/pos/sales` | `{receiptNumber, lines:[{productCode, quantity, lineAmount}]}` -> points per line, level change |
| POST | `/api/v1/integrations/pos/redemptions` | hold points for a bill |
| POST | `/api/v1/integrations/pos/redemptions/{id}/confirm` / `cancel` | complete or release |
| GET | `/api/v1/integrations/pos/redemptions/{id}` | status |

Send an `Idempotency-Key` header (or a unique receipt number) so retries do not double-award.

## Apps
- Portal: Loyalty rules (categories, earn rules, card levels, products, points, Odoo/Shopify), Counter (scan -> level/points/redeemable -> earn with product lines -> redeem -> refund), member detail shows the card level and progress.
- Mobile: tier-coloured card with the barcode, new "My level" screen (benefits, progress, history), link from Home.

## Untested / not built
- The C# was only syntax-checked (0 errors); `dotnet` could not be run here. Expect a few compile fixes.
- The Flutter code was not compiled. The portal builds with `tsc` and Vite.
- Nothing was run against a real Odoo or Shopify.
- Not built: Odoo/Shopify POS-screen add-ons (the cashier uses the portal Counter or calls the API from the POS), refund reversal of points and level, the points-expiry job, member -> Odoo partner sync.


## Refunds, adjustments and settlements
See BACKEND-GAPS.md: refunds reverse points proportionally (pending first, then available; spent points are reported, not clawed back); manual point adjustments need a second approver; settlement NetPayable equals redemption value until Finance confirms.
After pulling this version run `dotnet ef migrations add RefundsSettlementsOffers` then `dotnet ef database update` (new columns and the LedgerEntryType value).
