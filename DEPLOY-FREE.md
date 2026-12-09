# Free deployment guide (Render + Vercel + Azure SQL)

What goes where
| Part | Host | Free? |
|---|---|---|
| Backend API (.NET) | Render (Docker web service) | Free, sleeps after 15 min idle, first request takes ~1 minute |
| Database (SQL Server) | Azure SQL Database free offer | Free every month (100,000 vCore seconds, 32 GB) |
| Admin portal | Vercel | Free |
| Public website | Vercel | Free |
| Mobile app | APK file (not a host) | Free |
| SMS | none is really free | use the fixed test code for testing |

Your project uses SQL Server, so the matching free database is Azure SQL. Timescale and TiDB are different database types; using them means rewriting the database layer.

## Step 1. Put the project on GitHub
1. Create a free GitHub account, create a new private repository.
2. Upload the whole `Maskhur-Platform` folder (backend, portal, website, render.yaml...). Do not upload `node_modules`, `bin`, `obj`.

## Step 2. Free database on Azure
1. Create an Azure account (portal.azure.com). A card is asked for sign-up only.
2. Create a resource > **SQL Database** > on the first page click **Apply offer / Start free**.
3. Create a new server: name e.g. `maskhur-sql`, authentication **SQL authentication**, choose an admin login and a strong password. Write them down.
4. Database name `MaskhurDb`. Behaviour when the free limit is reached: **Auto-pause until next month** (so you are never charged).
5. Networking: allow Azure services = Yes, and add a firewall rule for IP range `0.0.0.0` to `255.255.255.255` (Render's free IPs change). This is fine for a test; for real use restrict it.
6. Copy the connection string (ADO.NET) and write it like this:
   `Server=tcp:maskhur-sql.database.windows.net,1433;Database=MaskhurDb;User ID=YOURLOGIN;Password=YOURPASSWORD;Encrypt=True;TrustServerCertificate=False;Connect Timeout=60;`
   `Connect Timeout=60` matters: the free database sleeps when idle and needs a few seconds to wake.

## Step 3. Backend on Render
1. render.com > sign in with GitHub > **New > Blueprint** > choose your repo. It reads `render.yaml`.
   (Or New > Web Service > Docker, root directory `backend`, Dockerfile `backend/Dockerfile`, plan Free.)
2. Fill the environment values it asks for:
   - `ConnectionStrings__DefaultConnection` = the string from step 2
   - `Seed__SuperAdmin__Email` and `Seed__SuperAdmin__Password` = the first admin login you want
   - `Cors__Origins__0` = your portal address from step 4 (for example `https://maskhur-portal.vercel.app`), `Cors__Origins__1` = your website address. You can fill these after step 4 and redeploy.
   - `Jwt__Key` and `Otp__Pepper` are generated for you.
3. Deploy. First start creates all tables and the starting data. Open `https://YOUR-SERVICE.onrender.com/health` : it must say Healthy (wait a minute on first open).
4. After the first successful start, set `Seed__Enabled` to `false` (the seed is only for the first start).

## Step 4. Portal and website on Vercel
Do this twice (portal, then website):
1. vercel.com > sign in with GitHub > **Add New > Project** > pick the repo.
2. **Root Directory**: `portal` (second time: `website`). Framework: Vite (auto).
3. Environment variable `VITE_API_URL` = `https://YOUR-SERVICE.onrender.com/api/v1`
4. Deploy. Copy the address and put it into Render `Cors__Origins__0/1`, then redeploy Render.
5. Sign in to the portal with the Super Admin email and password from step 3.

## Step 5. Mobile app
Build with the server address:
`flutter build apk --release --dart-define=API_URL=https://YOUR-SERVICE.onrender.com/api/v1`
Send the APK from `build/app/outputs/flutter-apk/` to phones.

## SMS / OTP: which one?
- **Fixed code (Otp__StaticCode, default 123456)**: free, no SMS is sent, every phone gets the same code. Use it for testing and demos only. Anyone who knows the code can log in as any member, so do not give it to real customers.
- **Real SMS**: needed before real customers. Twilio is already wired in (`Twilio__AccountSid`, `Twilio__AuthToken`, `Twilio__FromNumber`). Free trial accounts only send to numbers you verified, so it is not free for real use; real SMS costs a small amount per message. Use the Kuwait/GCC provider price you prefer, then clear `Otp__StaticCode`.
Plan: test with the fixed code now, switch to real SMS when you launch.

## Limits of free hosting (read this)
- Render free sleeps after 15 minutes without requests: the first request waits about a minute. Do not try to keep it awake with pings; that is against their rules.
- Pictures uploaded in the portal (offers, banners, logos) are stored on the server's disk, and Render free **loses them on every restart or deploy**. For real use put them on a paid disk or an image service.
- The free database pauses when idle and has a monthly limit. When it is used up it stops until next month (or you choose to pay for extra).
- Free plans are for testing and demos, not for real customers.


---
# Option B: free Postgres database (Neon) instead of Azure SQL
Use this if Azure does not open or asks for things you cannot give. The backend now supports both databases (setting `Database__Provider`).

1. Go to **neon.tech**, sign up (GitHub login works), create a project named `maskhur`, choose the region nearest to you.
2. On the project dashboard click **Connect**. Turn **off** "Pooled connection" (use the direct one) and copy the connection string. It starts with `postgresql://`.
3. In Render use these values:
   - `Database__Provider` = `Postgres`
   - `ConnectionStrings__DefaultConnection` = the `postgresql://...` text exactly as Neon shows it (no editing needed)
4. Everything else is the same as Step 3 of the guide above. The first start creates all tables by itself.
5. Neon's free database sleeps when idle and wakes in a few seconds, so the first request after a pause is slow. That is normal.

Other free Postgres services work the same way (paste their `postgresql://` address). Supabase: use the **Session pooler** address, not the direct one. Timescale (Tiger Data) works too, but gives you nothing extra for this project.

Case-insensitive search and duplicate checks behave the same as on SQL Server (the tables use the `citext` text type).
