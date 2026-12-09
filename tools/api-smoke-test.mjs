// API smoke test: signs in as a staff user and calls every list endpoint, so you can see at once which ones fail and why.
//   node tools/api-smoke-test.mjs <email> <password> [apiBase]
// Needs Node 18 or newer. Example:
//   node tools/api-smoke-test.mjs admin@maskhur.local "ChangeMe#2026!"
import readline from 'node:readline/promises'

const [email, password, baseArg] = process.argv.slice(2)
const BASE = (baseArg || 'http://localhost:5001/api/v1').replace(/\/+$/, '')
if (!email || !password) { console.log('Usage: node tools/api-smoke-test.mjs <email> <password> [apiBase]'); process.exit(1) }

const ENDPOINTS = [
  "admin/audit-logs",
  "admin/banners",
  "admin/businesses",
  "admin/integrations",
  "admin/loyalty/categories",
  "admin/loyalty/point-settings",
  "admin/loyalty/products",
  "admin/loyalty/products/summary",
  "admin/loyalty/redeem-rules",
  "admin/loyalty/rules",
  "admin/loyalty/tiers",
  "admin/members",
  "admin/offers",
  "admin/permissions",
  "admin/points/adjustments",
  "admin/reports/members",
  "admin/reports/points",
  "admin/reports/settlements",
  "admin/roles",
  "admin/settlements",
  "admin/users",
  "business/reports/points",
  "business/reports/sales",
  "business/staff",
  "business/transactions",
  "members",
  "support/tickets"
]

async function call(method, path, body, token) {
  const res = await fetch(BASE + '/' + path, { method, headers: { 'Content-Type': 'application/json', ...(token ? { Authorization: 'Bearer ' + token } : {}) }, body: body ? JSON.stringify(body) : undefined })
  let json = null; try { json = await res.json() } catch { /* no body */ }
  return { status: res.status, ok: res.ok && json?.success !== false, json }
}

let r
try { r = await call('POST', 'staff/auth/login', { email, password }) } catch (e) { console.log('Cannot reach ' + BASE + ' : ' + e.message); process.exit(1) }
if (!r.ok) { console.log('Login failed (' + r.status + '): ' + (r.json?.message ?? 'no message') + (r.json?.errors ? ' ' + JSON.stringify(r.json.errors) : '')); process.exit(1) }
let tokens = r.json.data.tokens
if (r.json.data.mfaRequired) {
  const rl = readline.createInterface({ input: process.stdin, output: process.stdout })
  const code = (await rl.question('Enter the verification code sent to you: ')).trim(); rl.close()
  const m = await call('POST', 'staff/auth/mfa/verify', { mfaToken: r.json.data.mfaToken, code })
  if (!m.ok) { console.log('Verification failed: ' + (m.json?.message ?? m.status)); process.exit(1) }
  tokens = m.json.data
}
console.log('Signed in.\n')

let good = 0, bad = 0, skipped = 0
for (const p of ENDPOINTS) {
  let x; try { x = await call('GET', p + (p.includes('?') ? '' : '?pageSize=5'), null, tokens.accessToken) } catch (e) { x = { status: 0, ok: false, json: { message: e.message } } }
  if (x.ok) { good++; const d = x.json?.data; const n = Array.isArray(d) ? d.length : d?.items ? d.items.length : '-'; console.log('  OK    ' + p.padEnd(34) + 'rows: ' + n) }
  else if (x.status === 404) { skipped++; console.log('  skip  ' + p.padEnd(34) + 'no such route') }
  else if (x.status === 403) { skipped++; console.log('  skip  ' + p.padEnd(34) + 'this account has no permission (normal for business-only pages)') }
  else if (x.status === 400 && /business/i.test(x.json?.message ?? '')) { skipped++; console.log('  skip  ' + p.padEnd(34) + x.json.message) }
  else { bad++; console.log('  FAIL  ' + p.padEnd(34) + x.status + '  ' + (x.json?.message ?? 'no message')) }
}
console.log('\n' + good + ' ok, ' + bad + ' failed, ' + skipped + ' skipped.')
if (bad) console.log('Copy the FAIL lines and send them. A 500 about "Invalid object name" means a database migration is missing: run dotnet ef database update.')
