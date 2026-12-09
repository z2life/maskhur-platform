# Status and known gaps

## Backend services
Every service is implemented. No controller method throws NotImplementedException any more:
Authentication, Setup, Users, Members, Businesses, Branches, Staff, Roles, Loyalty (categories, earn rules, card levels, products, redeem rules), Earning, Redemptions, Wallet, Card, Notifications, Offers and banners, Refunds and point adjustments, Settlements, Reports, Support, Audit, Integrations (Odoo, Shopify).

## Rules worth knowing (decided in code, confirm with the business)
- **Refunds reverse points**, in proportion to the refunded amount: floor(points awarded x refunded / gross) minus what was already reversed. Pending points are removed first (ledger type PendingReversed), then available points (EarnReversed). Points the member has already spent are not clawed back; the refund response reports them as `pointsNotRecovered`. A card level is never lowered by a refund. Refunds require an idempotency key.
- **Point adjustments need two people**: the person who requests an adjustment cannot approve it.
- **Settlements**: one statement per business per month. NetPayable = redemption value. This is an assumption; Finance must confirm the formula. Only Generated or Rejected statements can be regenerated. Payments can be recorded in parts; the statement becomes Paid when covered.
- **Offers**: Draft, PendingApproval, Approved or Rejected. Public lists and banners show only approved offers inside their dates.
- **Support**: a member may have at most 5 open tickets.
- **Reports**: default range 30 days, maximum 400 days. Business reports need a business (platform staff must pass one).
- Tier thresholds, earn rates and redemption values are placeholders until Finance approves them.

## Public website endpoints (added for the Vite website)
- `GET /loyalty/programme` (anonymous): point value, pending days, expiry months, minimum redemption.
- `POST /contact` (anonymous, rate limited): website contact form; creates a support ticket with the sender's name and contact (new columns `ContactName`, `ContactInfo` on SupportTickets). Replies by staff show up in the portal's support list.
- `POST /contact/track` (anonymous, rate limited): status of a request, needs the reference (MSK-T-XXXXXXXX) and the contact used.
- Run a new migration for the two columns: `dotnet ef migrations add ContactTickets`.
- Add the website's address to `Cors:Origins`.

## Not built yet
- Push notifications on the phone (device registration API exists; Firebase is not set up in the app).
- Points expiry job.
- Syncing members to Odoo as partners.
- Odoo / Shopify POS screen add-ons (the integration endpoints are ready for them).
- Automated unit tests for C# and Flutter.
- Website: staff replies to contact requests are not emailed or texted to the visitor yet (they see the status via tracking only).

## Verification done and not done
Done: C# syntax parse of every file, controller/service signature check, route-versus-UI contract check (portal and mobile), portal type-check and production build, portal click-through in a real browser in demo mode (18 pages, all loyalty tabs).
Not done: C# compile of the newest services (no .NET SDK could be run here), Flutter build, and any run against a real database, Odoo or Shopify.
