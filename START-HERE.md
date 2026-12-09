# Maskhur Platform: run everything

| Folder | What it is | Address in development |
|---|---|---|
| `backend` | ASP.NET Core 8 API + SQL Server | http://localhost:5001 (Swagger at /swagger) |
| `portal` | Admin / business portal (React) | http://localhost:5173 |
| `website` | Public website (React, Arabic + English) | http://localhost:5174 |
| `mobile` | Member app (Flutter) | phone or emulator |
| `docs` | Workflow PDF and integration guide | |
| `archive/website-nextjs-old` | The earlier Next.js website, kept for reference only | |

## 1. Backend (first)
```
cd backend/src/Maskhur.Api
dotnet user-secrets init
dotnet user-secrets set "Seed:SuperAdmin:Email" "admin@maskhur.local"
dotnet user-secrets set "Seed:SuperAdmin:Password" "ChangeMe#2026!"
dotnet user-secrets set "Seed:SuperAdmin:FullName" "Platform Admin"
dotnet tool install --global dotnet-ef --version 8.*      # once
dotnet ef migrations add Initial                          # only if the Migrations folder is empty or you changed models
dotnet ef database update
dotnet run
```
Check http://localhost:5001/health shows Healthy. Edit the connection string in `appsettings.json` if your SQL Server is not the default. Change the example email and password to your own.

### If an API call fails (500 or "Invalid object name")
The database is missing tables. Easiest fix on a development machine: delete the database and build it again from the current code.
```
cd backend\src\Maskhur.Api
dotnet ef database drop --force
rmdir /s /q Migrations
dotnet ef migrations add Initial
dotnet ef database update
dotnet run
```
Then check every list endpoint at once (it prints which ones fail and why):
```
cd ..\..\..
node tools\api-smoke-test.mjs admin@maskhur.local "ChangeMe#2026!"
```
In development the server now includes the real cause in 500 errors, and the portal shows it.

## 2. Portal
```
cd portal
npm install
npm run dev
```
Sign in with the Super Admin email and password above. Then:
1. **Loyalty rules > Categories**: add each category with its code prefixes (for example ACC- for Accessories) and name words.
2. **Products > Upload Excel / CSV**: choose your file (an Odoo export with Internal Reference, Name works as it is), check the detected columns, press Import. Products get their category from the prefixes or name words. "Template" downloads a sample file. Products without a category earn no points until one is set.
3. **Loyalty rules > Card levels** and **Odoo and Shopify** as needed.
No backend yet? `set VITE_DEMO=true` (Windows: `$env:VITE_DEMO="true"`) before `npm run dev` for sample data.

## 3. Public website
```
cd website
npm install
npm run dev
```
`.env.development` already points it at http://localhost:5001/api/v1. For a production build set `VITE_API_URL` first (see `.env.example`). With no address it shows sample content.

## 4. Mobile app
Flutter makes the Android project files for your own Flutter version, so they are not in the zip. One script does the whole setup, including the permissions a release APK needs (INTERNET, local network, plain http):
```
cd mobile
setup_android.bat           (or: powershell -ExecutionPolicy Bypass -File .\setup_android.ps1)
flutter run                 # phone plugged in with USB debugging, or an emulator
build_apk.bat               # release APK -> build\app\outputs\flutter-apk\app-release.apk
```
- On a real phone the server address is your PC's IP, e.g. `192.168.8.107:5001`. Set it from the server icon on the login screen. Phone and PC on the same Wi-Fi; allow port 5001 in Windows Firewall:
  `netsh advfirewall firewall add rule name="Maskhur API" dir=in action=allow protocol=TCP localport=5001`
- Check first that `http://192.168.8.107:5001/health` opens in the phone's browser. If Chrome says ERR_LOCAL_NETWORK_PERMISSION_MISSING, allow Nearby devices / Local network for Chrome in the phone's app settings.
- Android emulator uses `http://10.0.2.2:5001`.
- After installing a new APK, also allow Nearby devices / Local network for the Maskhur app if the phone lists it.
- The app's error message shows the address it tried and why it failed.

## Things that are placeholders until the business decides
Tier thresholds, earn rates, point value, expiry, and the settlement amount formula. See `BACKEND-GAPS.md`.
## Not built yet
Push notifications, points expiry job, Odoo partner sync, Odoo/Shopify POS screen add-ons, automated tests. See `BACKEND-GAPS.md`.
## Honest status
Backend C# and the Flutter app were not compiled by the person who wrote this round; the portal and public website were built and clicked through in a browser. Paste any build error and it will be fixed.


## Products and categories: the flow (read this once)

A product only earns points if it has a **category**. A category earns points by the rates set in Loyalty rules.

**How a product gets its category (in this order)**
1. The sheet has a "Category" column that matches a category code or name -> used directly.
2. **Code prefix** -> the product code *starts with* the text in the category's "Code starts with" box (example: `ACC-` matches `ACC-1001`). Useful only if your codes have a pattern. Odoo codes that are plain numbers cannot use this.
3. **Name words** -> categories are checked in **Sort order**; the first category whose name words appear in the product name wins.
   That is why Services = 1, Accessories = 2, Gadgets = 3, Devices = 4: "IPHONE 15 CASE" is an Accessory, not a Device.

**Where to set it:** Portal -> Loyalty rules -> Categories -> Edit. Fields: *Code starts with*, *Name words* (comma separated), *Sort order*.
A fresh database already comes with suggested name words (about 93% of the sample Odoo sheet gets a category). If your database already exists, edit the 4 categories and paste the words yourself.

**Steps**
1. Loyalty rules -> Categories: check/edit name words and sort order.
2. Products -> Upload Excel/CSV (columns auto-detected: Internal Reference, Name).
3. Products -> **Apply category rules** (assigns every product that has none). Tick "Only without a category" to see what is left.
4. Fix leftovers with Edit on a product, or add a Category column to the sheet and upload again (uploading again only updates).
5. Add more name words for leftovers, press Apply category rules again.

## Images for offers and banners
Paste a **direct image link** (ending .jpg/.png/.webp). In Google Images: open the picture, right-click -> *Copy image address*. Do not paste the browser address bar of a Google Images page (`.../imgres?...`): the server now rejects it with a clear message. Max 2000 characters.
If your database already exists, the ImageUrl column must be widened: run the database reset steps above (drop, new migration, update).

## If a save fails with "String or binary data would be truncated"
Some text columns defaulted to 256 characters. Fixed: audit log snapshots (nvarchar max), image/logo links (2000). After updating, run the database reset steps once so the columns are widened.

## Test POS and how loyalty works
Folder `pos-test/` has a small cashier screen (`node serve.mjs`, then http://localhost:5175) that calls the real APIs. See `pos-test/README.md` for the 10 minute test script.

Flow in one line: **Super Admin sets rules -> product has a category -> cashier sells -> points = line amount x category rate x card multiplier -> points wait (pending) then become usable -> customer uses points as a discount on a later bill -> refunds take the points back -> spending moves the card Blue > Silver > Gold > Platinum.**

## Product price and the POS code lookup
Products now keep a **selling price**. The portal upload picks up a "Sales Price" / "Price" column automatically (shown in the preview). In the test POS, type or scan a product code and press Enter: name, price and category fill in and the item is added. Cashiers use `GET pos/products/{code}` (permission `pos.lookup`).
Existing database? Either run the reset steps, or just: `ALTER TABLE LoyaltyProducts ADD SalePrice DECIMAL(18,4) NULL;` then upload the sheet again (uploading again only updates).

## Why points are "pending"
After a sale the points are first **pending**, then become **available** after the "pending days" in Loyalty rules > Point settings (default 7). This protects against refunds and returns: if the customer returns the item inside those days, the points are simply cancelled instead of already being spent. A background job releases due points every few minutes (first run about 30 seconds after the backend starts).
For testing set **Pending days = 0**: new sales give usable points immediately. The setting only affects sales made after you save it.

## "String or binary data would be truncated" keeps coming back
It means the database was built from an old Migrations folder. From this version the backend widens those columns by itself on start (Development, Database:AutoMigrate = true) and adds the new product price column. Just replace the backend and run it. For a clean production database always delete the Migrations folder and create a new Initial migration.

## Database build (do this once, PowerShell, in backend\src\Maskhur.Api)
```
dotnet ef database drop --force
if (Test-Path Migrations) { Remove-Item -Recurse -Force Migrations }
dotnet ef migrations add Initial
dotnet ef database update
dotnet run
```
(`rmdir /s /q` is a Command Prompt command and does not work in PowerShell.)
Check: `Select-String -Path Migrations\*Initial.cs -Pattern "NameKeywords"` must show `maxLength: 4000`.

## Redeem pop-ups and refund by product
- **Redeem (POS):** pressing "Start redemption" opens a confirm pop-up ("Use 300 points now?"). The customer gets an in-app notification AND a pop-up in the Maskhur app (appears within ~4 seconds anywhere in the app) with Confirm / Cancel. The POS screen shows "Waiting for the customer", then "Customer approved" by itself, then you press Confirm to finish.
- **Refund (POS):** type the receipt number, "Load bill", tick the products being returned, "Refund selected products". Only the points earned by those products are taken back (pending first, then available). Products already returned are locked. "Refund whole bill" returns everything left.
- **Upload (portal):** the preview shows how many products land in each category, and for each row the category and why (code prefix, name word or the sheet's category column).
New column: `PosTransactionLines.RefundedAt` (added automatically in Development; or recreate the migration).

## "FOREIGN KEY ... AuditLogs_StaffUsers" (500) after recreating the database
You are still signed in with a token of the OLD database. Sign out and sign in again. From this version the backend rejects such tokens with 401 so the portal / app sends you to the sign-in screen by itself.

## Redemption pop-up not showing in the app? (time zone)
Server dates were sent without "Z", so a phone in Riyadh read "16:07" as 16:07 local and thought a new request had already expired (the POS showed "hold ends 4:07 PM" at 7:05 PM). Fixed: all dates are now sent as UTC with "Z", and the app also treats zone-less dates as UTC. You need the NEW backend and a NEW APK. The app must be open and signed in as the same member that the cashier selected.

## Upload pictures (no more image links)
Offers, Banners and Business logos now have a picture box: choose a file (or drag it in), it uploads at once and shows a preview. JPG, PNG, WEBP or GIF up to 5 MB. Pictures are saved in the `uploads` folder next to the API (backend\src\Maskhur.Api\uploads) and served at `/uploads/...`. Back that folder up, and keep it when you redeploy. The lists in the portal show small thumbnails. The phone app and the website get a full address that works from where they are (including the Wi-Fi address of your PC).
API: `POST /api/v1/admin/uploads/image` (multipart form, field `file`) for staff who can manage offers, banners or businesses.

## Pop-ups in the mobile app
While the app is open and signed in, a pop-up appears for: a cashier's redemption request (Confirm / Cancel), and then a message for each new event: points earned, points redeemed, refund, level up. The first look after opening only remembers old messages, so they do not pop up again. (When the app is closed nothing is shown: real push notifications need Firebase and are not built yet.)

## How points are calculated (check your numbers with this)
Per product line: **points = line amount x earn rate of its category x card multiplier** (Blue x1 etc., set in Loyalty rules).
The bill earns the rounded-down total of the exact points (0.9 + 0.9 = 1 point, not 0). Fractions are never lost between lines.
Rate comes from: the business's own rule for that category, else the all-business rule for the category, else the "no category" rule. A product with no category and no fallback rule earns 0.
Redeem: discount = points x point value (default 0.010 KWD per point). Max points per bill = max % of the bill (+ card bonus %), and not more than the available points.
Points are earned on the bill amount you send (the full price). If you want points only on the amount paid after a points discount, tell us and it is a small change.

## One product code = one item
- When a product code is sold on a POS bill it is **not available** any more: the POS shows "not available, already sold on bill R-xxx" and will not add it. The server also refuses the sale, so it cannot be sold twice even from another screen.
- A code can be on a bill only once, with quantity 1.
- Refunding that product (or the whole bill) makes the code available again. A refund by amount only does not free the code.
- The portal Products page has a "Sale" column (Available / Sold (bill)).
- Sales that come from Odoo/Shopify sync are recorded as they are (the shop already sold them), so this rule applies to the POS/API screen only.

## Duplicate checks (the server answers with a clear message, HTTP 409)
Member email (register and profile) and phone; staff email and phone (create and edit); business English name, Arabic name, contact email and contact phone; branch name per business; offer title per business; banner title; loyalty category code, English name, Arabic name and code prefixes (one prefix can belong to only one category); level (card) name; role name; product code (also inside an import file).

## POS bill screen
After a sale the POS shows a bill: bill total, points discount (if redeemed), amount to pay, points earned with their KWD value (1 point = point value), pending/available, and the balance.
