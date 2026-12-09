# Maskhur Public Website v2 (React + Vite)

Bilingual (English / Arabic, RTL) public website for the Maskhur loyalty programme of the Mobile 2000 family.

## Quick preview (no install)
Double-click **`standalone/index.html`**. It is a single self-contained file.

## Develop
```
npm install
npm run dev            # http://localhost:5174
npm run build          # production build in /dist (upload to any static host)
npm run build:single   # rebuild standalone/index.html
```

## Pages (hash routes, work on any static host)
| Route | Page |
|---|---|
| `#/` | Home: hero card, how it works, app showcase, partners, calculator, tier cards, offers, FAQ |
| `#/businesses` | Business directory: search, sector filters, grid/list view |
| `#/business/<id>` | Business detail: how points work there, mini calculator, offers, branches placeholder |
| `#/offers` | Offers: filter by business and tier, sort by end date |
| `#/calculator` | Points calculator: Earn, Redeem, Plan (yearly forecast) |
| `#/card` | My card: premium flip/tilt card, live redemption code, wallet, activity, tiers |
| `#/join` | Join: mobile > OTP > profile > card (demo flow) |
| `#/help` | FAQ search, contact form, ticket tracking box |
| `#/terms` | Draft programme rules + privacy |

## Where to change things
- `src/data.js` : businesses, offers, FAQ, tiers, sample transactions and **`PROGRAMME`** (point value, example earn rate, minimum redemption, expiry). Change a value here and the calculator, FAQ-linked pages and terms follow.
- `src/styles.css` : all styling. Brand colours are the variables at the top.
- `src/pages/*` : one file per page. `src/components/MemberCard.jsx` : the card.
- Logo: `src/assets/mobile2000-logo.png`.

## Connecting to the Maskhur API
The site now talks to the Maskhur backend. Set the server address when you build or run it:
```
cp .env.example .env.local        # then edit VITE_API_URL, e.g. https://api.yourdomain.com/api/v1
npm run dev                       # or: npm run build
```
Leave `VITE_API_URL` empty and the site runs in **demo mode** on the sample data in `src/data.js`, exactly as before. The backend must allow the site's address in `Cors:Origins` (appsettings.json).

| Site feature | Endpoint | Notes |
|---|---|---|
| Businesses (home, directory, detail, calculator) | `GET /businesses` | public |
| Offers | `GET /offers` | public, approved and running only; offers for unknown businesses are hidden |
| Card levels (cards, tier section, offers filter) | `GET /loyalty/tiers` | public; the number of levels follows the Super Admin setup |
| Point value, minimum redemption, expiry | `GET /loyalty/programme` | public; feeds the calculator, terms and FAQ-linked pages |
| Join step 1 and resend | `POST /auth/otp/request`, `POST /auth/otp/resend` | Kuwait +965 added in front of the 8 digits |
| Join step 2 | `POST /auth/otp/verify` | returning members sign in here; new ones get a registration token |
| Join step 3 | `POST /members/register` | needs the registration token |
| My card | `GET /me/card`, `/me/wallet`, `/me/transactions`, `/me/tier` | signed in only |
| Redemption code | `POST /me/card-token` | renewed automatically before it expires |
| Sign out | `POST /auth/logout` | |
| Contact form | `POST /contact` | **new**, anonymous, rate limited |
| Track a request | `POST /contact/track` | **new**, needs the reference and the contact used |

If the server cannot be reached the site shows sample content and a notice. If a single call fails the rest still load.

## What is real and what is still sample
- With the API on: businesses, offers, levels, point value, minimum redemption, expiry, join, sign-in, card, wallet, activity, redemption code and the contact form are real.
- Still fixed text: FAQ answers, the hero phone picture, terms wording, per-business "branches and hours" placeholder (the API has branches at `GET /businesses/{id}/branches`; not shown yet).
- Offers have no badge or level in the API yet, so live offers show a plain "Offer" badge and are for everyone.
- Business names show in English on all pages (Arabic names are loaded as `nameAr` but not shown yet).
- Values are proposals until Finance approves them.
