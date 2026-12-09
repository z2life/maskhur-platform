// ─────────────────────────────────────────────────────────────────────────────
// Maskhur API client for the public website.
//
// Set the server address when you build:   VITE_API_URL=https://api.example.com/api/v1
// (or in .env.local for development). With no address the site runs in DEMO mode
// on the sample data in data.js, exactly like before.
// Every call returns the `data` part of the backend's { success, message, data } envelope.
// ─────────────────────────────────────────────────────────────────────────────

const RAW = (import.meta.env.VITE_API_URL || (typeof window !== 'undefined' && window.MASKHUR_API) || '').trim()
export const API_BASE = RAW.replace(/\/+$/, '')
export const apiEnabled = API_BASE.length > 0

const AUTH_KEY = 'mk-auth'
export const getAuth = () => { try { return JSON.parse(localStorage.getItem(AUTH_KEY) || 'null') } catch { return null } }
export const setAuth = (t) => { try { t ? localStorage.setItem(AUTH_KEY, JSON.stringify({ access: t.accessToken, refresh: t.refreshToken })) : localStorage.removeItem(AUTH_KEY) } catch { /* storage blocked */ } }
export const isSignedIn = () => !!getAuth()?.access

export class ApiError extends Error {
  constructor(message, status, errors) { super(message); this.status = status; this.errors = errors }
}

let refreshing = null
async function refresh() {
  const a = getAuth()
  if (!a?.refresh) return false
  refreshing ||= fetch(`${API_BASE}/auth/token/refresh`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ refreshToken: a.refresh }) })
    .then(async (r) => { const j = await r.json().catch(() => null); if (r.ok && j?.data?.accessToken) { setAuth(j.data); return true } setAuth(null); return false })
    .catch(() => false)
    .finally(() => { refreshing = null })
  return refreshing
}

async function call(method, path, { body, auth = false, retry = true } = {}) {
  if (!apiEnabled) throw new ApiError('API is not configured', 0)
  const headers = { Accept: 'application/json' }
  if (body !== undefined) headers['Content-Type'] = 'application/json'
  if (auth) { const a = getAuth(); if (a?.access) headers.Authorization = `Bearer ${a.access}` }
  let res
  try { res = await fetch(API_BASE + path, { method, headers, body: body !== undefined ? JSON.stringify(body) : undefined }) }
  catch { throw new ApiError('Cannot reach the server. Check your connection.', 0) }
  if (res.status === 401 && auth && retry && (await refresh())) return call(method, path, { body, auth, retry: false })
  let json = null
  try { json = await res.json() } catch { /* empty body */ }
  if (!res.ok || json?.success === false) {
    const first = json?.errors ? Object.values(json.errors).flat()[0] : null
    throw new ApiError(first || json?.message || `Request failed (${res.status})`, res.status, json?.errors)
  }
  return json?.data ?? null
}
const get = (p, o) => call('GET', p, o)
const post = (p, body, o) => call('POST', p, { body, ...o })

const phoneOf = (p) => '+965' + String(p).replace(/\D/g, '')

export const Api = {
  // public
  businesses: async () => (await get('/businesses?pageSize=100')).items,
  offers: async () => (await get('/offers?pageSize=100')).items,
  banners: () => get('/banners'),
  tiers: () => get('/loyalty/tiers'),
  programme: () => get('/loyalty/programme'),
  contact: (b) => post('/contact', { name: b.name, contact: b.contact, topic: b.topic, message: b.message }),
  track: (reference, contact) => post('/contact/track', { reference, contact }),
  // sign in / join
  requestOtp: (phone) => post('/auth/otp/request', { phoneNumber: phoneOf(phone), purpose: 'login' }),
  resendOtp: (phone) => post('/auth/otp/resend', { phoneNumber: phoneOf(phone), purpose: 'login' }),
  verifyOtp: (phone, code) => post('/auth/otp/verify', { phoneNumber: phoneOf(phone), code, deviceId: 'web' }),
  register: (b) => post('/members/register', b),
  logout: async () => { const a = getAuth(); try { if (a?.refresh) await post('/auth/logout', { refreshToken: a.refresh }, { auth: true }) } finally { setAuth(null) } },
  // signed-in member
  me: () => get('/me', { auth: true }),
  card: () => get('/me/card', { auth: true }),
  wallet: () => get('/me/wallet', { auth: true }),
  transactions: async () => (await get('/me/transactions?pageSize=10', { auth: true })).items,
  tier: () => get('/me/tier', { auth: true }),
  cardToken: () => post('/me/card-token', undefined, { auth: true }),
  consent: (type, granted, version = '1.0') => post('/me/consents', { consentType: type, isGranted: granted, version }, { auth: true }),
  deleteAccount: (reason) => post('/me/account-deletion-requests', { reason }, { auth: true }),
}
