# MASKHŪR Platform API (Modular Monolith, ASP.NET Core)

## Run
```bash
cd src/Maskhur.Api
dotnet restore
dotnet user-secrets set "Jwt:Key" "<random 64+ char string>"
dotnet user-secrets set "Otp:Pepper" "<random string>"
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate
dotnet run
```
Swagger: https://localhost:7001/swagger
Dev login: admin@maskhur.local / ChangeMe!12345 (seeded only in Development).

## Build order
| Step | Milestone | Where | Status |
|---|---|---|---|
| 1 | Project setup & DB foundation | Common/, Config/, Data/AppDbContext, Middleware/, Program.cs | DONE in scaffold |
| 2 | Authentication | Modules/Authentication | DONE (OTP, staff login, MFA, JWT, refresh rotation) |
| 3 | Users, roles, permissions | Modules/Users, Modules/Roles, Authorization/ | Authorization DONE; services = stubs |
| 4 | Members | Modules/Members | stubs |
| 5 | Businesses & branches | Modules/Businesses, Modules/Branches | BusinessesService DONE (reference); Branches = stubs |
| 6 | Staff & cashiers | Modules/Staff | stubs |
| 7 | Loyalty configuration | Modules/Loyalty | stubs |
| 8 | Wallet & ledger | Modules/Wallet | LedgerService DONE; WalletService = stubs |
| 9 | Earning | Modules/Earning | stubs |
| 10 | Redemption | Modules/Redemptions | stubs |
| 11 | Refunds & adjustments | Modules/Refunds | stubs |
| 12 | Offers & directory | Modules/Offers (+ Businesses/Branches public endpoints) | stubs |
| 13 | Digital card & notifications | Modules/CardNotifications | SmsService DONE; rest = stubs |
| 14 | POS & business portal | Modules/Reports + pos/* endpoints | stubs |
| 15 | Support, settlement, finance | Modules/Support, Modules/Settlements | stubs |
| 16 | Admin reports, audit, security | Modules/Audit, Modules/Reports | AuditService DONE |

Every stub throws `NotImplementedException("Step N: ...")` so Swagger shows all 100+ endpoints from day one.


## Authentication & first-run setup

### Twilio (SMS OTP)
Never put the SID / token in appsettings.json or git. Use user-secrets (dev) or environment variables (prod):
```bash
cd src/Maskhur.Api
dotnet user-secrets set "Twilio:AccountSid" "ACxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx"
dotnet user-secrets set "Twilio:AuthToken"  "<your auth token>"
dotnet user-secrets set "Twilio:FromNumber" "+1XXXXXXXXXX"     # your Twilio trial number (or use Twilio:MessagingServiceSid)
dotnet user-secrets set "Setup:AllowedPhoneNumber" "+965XXXXXXXX"   # only YOUR number may create the first Super Admin
# production env vars: Twilio__AccountSid, Twilio__AuthToken, Twilio__FromNumber, Setup__AllowedPhoneNumber
```
Twilio trial limits: SMS only goes to *Verified Caller IDs* (Twilio Console > Phone Numbers > Verified), and the destination country
(Kuwait) must be enabled under Messaging > Settings > Geo permissions. If Twilio is not configured, in Development the OTP is printed in the console.

### Flow
1. **First Super Admin (no token)** - only works while no Super Admin exists:
   `POST /api/v1/setup/super-admin/otp/request {phoneNumber}` -> `POST /api/v1/setup/super-admin {phoneNumber, code, fullName, email, password}`
   (`GET /api/v1/setup/status` tells if it is already done). Requires roles to be seeded once (`Seed:Enabled=true`).
2. **Staff (admin, finance, cashier...)**: Super Admin logs in (`/staff/auth/login`) and calls `POST /api/v1/admin/users` with `roleId`.
   If no `password` is sent, a temporary one is returned once in `temporaryPassword`.
3. **Members (no token, self-service)**: `POST /auth/otp/request` -> `POST /auth/otp/verify` (new phone returns `registrationToken`)
   -> `POST /members/register {registrationToken, fullName, acceptTerms:true,...}` returns member + access/refresh tokens.
   Existing members just do request/verify and get tokens directly.
