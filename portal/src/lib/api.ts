import { demoRequest } from './demo'
export const API = import.meta.env.VITE_API_URL ?? 'http://localhost:5001/api/v1'
export const DEMO = import.meta.env.VITE_DEMO === 'true'

export type Tokens = { accessToken: string; refreshToken: string }
export type Session = Tokens & { permissions: string[]; businessId?: string; branchIds: string[] }

const KEY = 'maskhur.session'
let session: Session | null = (() => { try { return JSON.parse(sessionStorage.getItem(KEY) ?? 'null') } catch { return null } })()
const listeners = new Set<() => void>()
export const getSession = () => session
export const subscribe = (f: () => void) => { listeners.add(f); return () => { listeners.delete(f) } }
function store(s: Session | null) {
  session = s
  try { s ? sessionStorage.setItem(KEY, JSON.stringify(s)) : sessionStorage.removeItem(KEY) } catch { /* ignore */ }
  listeners.forEach(f => f())
}
const list = (v: unknown): string[] => v == null ? [] : Array.isArray(v) ? v as string[] : [v as string]
export function signIn(t: Tokens) {
  const part = t.accessToken.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')
  const c = JSON.parse(new TextDecoder().decode(Uint8Array.from(atob(part), ch => ch.charCodeAt(0))))
  store({ ...t, permissions: list(c.permission), businessId: c.business_id, branchIds: list(c.branch_id) })
}
export function signInDemo(s: Session) { store(s) }
export async function signOut() {
  const s = session
  if (s && !DEMO) await api('/staff/auth/logout', { method: 'POST', body: { refreshToken: s.refreshToken } }).catch(() => {})
  store(null)
}

/** Uploads a picture to the server and returns its address. In demo mode the picture stays in the browser. */
export async function uploadImage(file: File): Promise<string> {
  if (DEMO) return await new Promise<string>((ok, bad) => { const r = new FileReader(); r.onload = () => ok(String(r.result)); r.onerror = () => bad(new Error('Cannot read the file.')); r.readAsDataURL(file) })
  const form = new FormData(); form.append('file', file)
  const r = await api<{ url: string; path: string }>('/admin/uploads/image', { method: 'POST', form })
  return r.url
}

export class ApiError extends Error { constructor(message: string, public status: number) { super(message) } }
type Opts = { method?: string; body?: unknown; form?: FormData; idempotencyKey?: string; blob?: boolean }

// Refresh tokens rotate and reuse revokes every session, so only one refresh may run at a time.
let refreshing: Promise<boolean> | null = null
function refresh() {
  refreshing ??= (async () => {
    const r = await fetch(`${API}/staff/auth/token/refresh`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ refreshToken: session?.refreshToken }) })
    if (!r.ok) { store(null); return false }
    signIn((await r.json()).data); return true
  })().finally(() => { refreshing = null })
  return refreshing
}

export async function api<T = any>(path: string, opts: Opts = {}, retried = false): Promise<T> {
  if (DEMO) return demoRequest(path, opts.method ?? 'GET', opts.body) as T
  const headers: Record<string, string> = {}
  if (opts.body !== undefined && !opts.form) headers['Content-Type'] = 'application/json'
  if (session) headers.Authorization = `Bearer ${session.accessToken}`
  if (opts.idempotencyKey) headers['Idempotency-Key'] = opts.idempotencyKey
  let res: Response
  try { res = await fetch(API + path, { method: opts.method ?? 'GET', headers, body: opts.form ?? (opts.body === undefined ? undefined : JSON.stringify(opts.body)) }) }
  catch { throw new ApiError('Cannot reach the server. Check your connection and the API address.', 0) }
  if (res.status === 401 && session && !retried && !path.startsWith('/staff/auth/') && await refresh()) return api(path, opts, true)
  if (opts.blob && res.ok) return await res.blob() as T
  const json = await res.json().catch(() => null)
  if (!res.ok || json?.success === false) {
    const detail = json?.errors ? ' ' + Object.values(json.errors).flat().join(' ') : ''
    throw new ApiError(res.status >= 500 ? `Server error (${res.status}) on ${opts.method ?? 'GET'} ${path.split('?')[0]}: ${json?.message ?? 'no details'}` : (json?.message ?? `Request failed (${res.status})`) + detail, res.status)
  }
  return json?.data as T
}
