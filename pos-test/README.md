# Maskhur test POS

A small cashier screen to test the loyalty APIs end to end. It calls the same endpoints Odoo / Shopify / a real POS will call:
`staff/auth/login`, `pos/members/lookup`, `pos/transactions` (earn), `pos/redemptions` (+ confirm / cancel), `pos/transactions/{id}/refund`.

## Run
1. Backend running on http://localhost:5001 (`dotnet run`).
2. In this folder: `node serve.mjs`  then open **http://localhost:5175**
   (CORS for port 5175 is already allowed in appsettings.json. Restart the backend once after updating.)
3. Sign in with your Super Admin (or a Cashier user). The black box at the bottom shows every API call and answer.

## Test script (about 10 minutes)
1. **Rules first (Portal)**: Loyalty rules -> earn rate per category (e.g. Accessories 2 points per 1 KWD), redeem rule (point value, min points, max % of bill), tiers (Blue/Silver/Gold/Platinum).
2. **Products**: upload the Excel and press *Apply category rules*, so products have categories.
3. **A member**: register one in the mobile app (phone + OTP; in Development the OTP is printed in the backend console).
4. **POS step 2**: choose business and branch (create them in the portal first).
5. **POS step 3**: find the customer by phone, or by the QR token shown in the app.
6. **POS step 4**: search a product, add it, complete the sale. The table shows each line, its category, rate and points. A line with "no category" earns nothing.
7. Open the mobile app: points appear (pending first if a waiting period is set; a Super Admin can release them in the portal).
8. **POS step 5**: enter points to use, Start redemption. If member confirmation is on, approve it in the app, then press *Refresh status* and *Confirm at counter*. Points go down.
9. **POS step 6**: refund the sale (full or partial): the earned points are taken back.
10. Spend enough to cross a tier limit and watch the card upgrade message appear on the sale.

## Product code lookup
Type or scan a code in "Code" and press Enter. The POS asks the backend (`GET pos/products/{code}`) and fills the name and price, then adds the item. Prices come from the "Sales Price" column of the product upload.

## Redeem and refund
- Redeem: confirm pop-up -> "Waiting for the customer" -> automatic "Customer approved" -> Confirm -> "Points redeemed" pop-up.
- Refund: receipt number -> Load bill -> tick products -> Refund selected products. Only those products' points come back.

The customer's app now also pops up "Points earned" after a sale and "Points redeemed" when you press Confirm.
