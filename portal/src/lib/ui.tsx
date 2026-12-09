import { FormEvent, ReactNode, useEffect, useState } from 'react'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { Search, X, Inbox, ImagePlus, Trash2 } from 'lucide-react'
import { api, uploadImage } from './api'
import { useI18n } from './i18n'

export const num = (v: number) => new Intl.NumberFormat('en-US').format(v ?? 0)
export const kwd = (v: number) => `KWD ${(v ?? 0).toFixed(3)}`
export const date = (v?: string) => v ? new Date(v).toLocaleDateString('en-GB', { day: '2-digit', month: 'short', year: 'numeric' }) : '—'

export function Badge({ value }: { value: string | boolean }) {
  const s = typeof value === 'boolean' ? (value ? 'Active' : 'Inactive') : value
  const tone = /^(Active|Approved|Paid|Completed|Confirmed|Resolved)$/.test(s) ? 'good' : /^(Pending|PendingApproval|Generated|Hold|Open|InProgress|PartiallyRefunded)$/.test(s) ? 'warn' : /^(Rejected|Blocked|Suspended|Inactive|Voided|Deleted|Cancelled)$/.test(s) ? 'bad' : ''
  return <span className={`badge ${tone}`}>{s.replace(/([a-z])([A-Z])/g, '$1 $2')}</span>
}
export function Page({ title, hint, actions, children }: { title: string; hint?: string; actions?: ReactNode; children: ReactNode }) {
  const { t } = useI18n()
  return <><header className="page-head"><div><h1>{t(title)}</h1>{hint && <p>{hint}</p>}</div><div className="actions">{actions}</div></header>{children}</>
}
export const ErrorBox = ({ error }: { error: unknown }) => error ? <div className="alert bad" role="alert">{(error as Error).message}</div> : null
export const Stat = ({ label, value }: { label: string; value: ReactNode }) => { const { t } = useI18n(); return <div className="card stat"><span>{t(label)}</span><strong>{value}</strong></div> }

export function Modal({ title, onClose, children }: { title: string; onClose: () => void; children: ReactNode }) {
  useEffect(() => { const f = (e: KeyboardEvent) => e.key === 'Escape' && onClose(); addEventListener('keydown', f); return () => removeEventListener('keydown', f) }, [onClose])
  return <div className="overlay" onMouseDown={e => e.target === e.currentTarget && onClose()}><div className="modal" role="dialog" aria-modal="true" aria-label={title}>
    <div className="modal-head"><h2>{title}</h2><button className="icon" onClick={onClose} aria-label="Close"><X size={18} /></button></div>{children}</div></div>
}

/** Picture picker: choose or drop a file, it is uploaded at once and the form keeps its address. */
export function ImageField({ name, value, onChange }: { name: string; value: string; onChange?: (v: string) => void }) {
  const { t } = useI18n(); const [url, setUrl] = useState(value); const [busy, setBusy] = useState(false); const [err, setErr] = useState(''); const [over, setOver] = useState(false)
  async function pick(f?: File) {
    if (!f) return
    if (!/^image\/(jpeg|png|webp|gif)$/.test(f.type)) { setErr(t('Only JPG, PNG, WEBP or GIF pictures.')); return }
    if (f.size > 5 * 1024 * 1024) { setErr(t('The picture is larger than 5 MB.')); return }
    setErr(''); setBusy(true)
    try { const u = await uploadImage(f); setUrl(u); onChange?.(u) } catch (e) { setErr((e as Error).message) } finally { setBusy(false) }
  }
  return <div className={`imgfield${over ? ' over' : ''}`} onDragOver={e => { e.preventDefault(); setOver(true) }} onDragLeave={() => setOver(false)} onDrop={e => { e.preventDefault(); setOver(false); pick(e.dataTransfer.files?.[0]) }}>
    <input type="hidden" name={name} value={url} />
    {url ? <img src={url} alt="" /> : <div className="ph"><ImagePlus size={28} /><span>{t('Drop a picture here or choose one')}</span></div>}
    <div className="imgbtns">
      <label className="small filebtn">{busy ? t('Uploading…') : url ? t('Change picture') : t('Choose picture')}<input type="file" accept="image/jpeg,image/png,image/webp,image/gif" hidden disabled={busy} onChange={e => { pick(e.target.files?.[0]); e.target.value = '' }} /></label>
      {url && !busy && <button type="button" className="small danger" onClick={() => { setUrl(''); onChange?.('') }}><Trash2 size={14} /> {t('Remove')}</button>}
    </div>
    {err && <div className="alert bad" role="alert">{err}</div>}
  </div>
}

export const Thumb = ({ src, wide }: { src?: string | null; wide?: boolean }) =>
  src ? <img className={wide ? 'thumb wide' : 'thumb'} src={src} alt="" loading="lazy" onError={e => { (e.target as HTMLImageElement).style.visibility = 'hidden' }} /> : <span className={wide ? 'thumb wide none' : 'thumb none'} />

export type Field = { name: string; label: string; type?: 'text' | 'number' | 'email' | 'tel' | 'date' | 'textarea' | 'checkbox' | 'select' | 'password' | 'image'; required?: boolean; options?: { value: string; label: string }[]; list?: boolean }
export function Form({ fields, initial = {}, submit, onSubmit }: { fields: Field[]; initial?: any; submit: string; onSubmit: (v: any) => Promise<unknown> }) {
  const { t } = useI18n(); const [busy, setBusy] = useState(false); const [error, setError] = useState<unknown>(null)
  async function send(e: FormEvent<HTMLFormElement>) {
    e.preventDefault(); const d = new FormData(e.currentTarget); const out: any = {}
    for (const f of fields) {
      const raw = String(d.get(f.name) ?? '').trim()
      if (f.required && f.type === 'image' && !raw) { setError(new Error(`${t(f.label)} — ${t('choose a picture first')}`)); return }
      if (f.type === 'checkbox') out[f.name] = d.has(f.name)
      else if (f.list) out[f.name] = raw ? raw.split(',').map(s => s.trim()) : []
      else if (!raw) out[f.name] = null
      else if (f.type === 'number') out[f.name] = Number(raw)
      else if (f.type === 'date') out[f.name] = new Date(raw).toISOString()
      else out[f.name] = raw
    }
    setBusy(true); setError(null)
    try { await onSubmit(out) } catch (x) { setError(x) } finally { setBusy(false) }
  }
  return <form onSubmit={send} className="form">
    {fields.map(f => f.type === 'image' ? <div key={f.name} className="wide imgwrap"><span>{t(f.label)}{f.required && ' *'}</span><ImageField name={f.name} value={initial[f.name] ?? ''} /></div> : <label key={f.name} className={f.type === 'checkbox' ? 'check' : f.type === 'textarea' ? 'wide' : ''}>
      <span>{t(f.label)}{f.required && ' *'}</span>
      {f.type === 'textarea' ? <textarea name={f.name} required={f.required} defaultValue={initial[f.name] ?? ''} rows={3} />
        : f.type === 'select' ? <select name={f.name} required={f.required} defaultValue={initial[f.name] ?? ''}><option value="">—</option>{f.options?.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select>
        : f.type === 'checkbox' ? <input type="checkbox" name={f.name} defaultChecked={initial[f.name] ?? true} />
        : <input name={f.name} type={f.type ?? 'text'} step={f.type === 'number' ? 'any' : undefined} required={f.required} defaultValue={f.type === 'date' ? initial[f.name]?.slice(0, 10) : initial[f.name] ?? ''} />}
    </label>)}
    <div className="wide"><ErrorBox error={error} /><button className="primary" disabled={busy}>{busy ? t('Loading…') : t(submit)}</button></div>
  </form>
}

export type Column = { key: string; label: string; render?: (row: any) => ReactNode }
export function Table({ columns, rows, actions }: { columns: Column[]; rows: any[]; actions?: (row: any) => ReactNode }) {
  const { t } = useI18n()
  if (!rows.length) return <div className="empty"><Inbox size={28} /><p>{t('Nothing here yet')}</p></div>
  return <div className="table-wrap"><table><thead><tr>{columns.map(c => <th key={c.key}>{t(c.label)}</th>)}{actions && <th />}</tr></thead>
    <tbody>{rows.map(r => <tr key={r.id ?? r.label}>{columns.map(c => <td key={c.key}>{c.render ? c.render(r) : String(r[c.key] ?? '—')}</td>)}{actions && <td className="row-actions">{actions(r)}</td>}</tr>)}</tbody></table></div>
}

export function useData<T = any>(path: string | null) { return useQuery<T>({ queryKey: [path], queryFn: () => api<T>(path!), enabled: !!path }) }

/** Searchable, paged list backed by one endpoint. Handles both paged and plain-array responses. */
export function DataList({ path, columns, actions, searchable = true }: { path: string; columns: Column[]; actions?: (row: any, reload: () => void) => ReactNode; searchable?: boolean }) {
  const { t } = useI18n(); const qc = useQueryClient()
  const [search, setSearch] = useState(''); const [page, setPage] = useState(1)
  useEffect(() => { setPage(1); setSearch('') }, [path])
  const q = useData<any>(`${path}?page=${page}&pageSize=10${search ? `&search=${encodeURIComponent(search)}` : ''}`)
  const rows = Array.isArray(q.data) ? q.data : q.data?.items ?? []
  const reload = () => { qc.invalidateQueries() }
  return <div className="card">
    {searchable && <div className="toolbar"><div className="search"><Search size={16} /><input aria-label={t('Search')} placeholder={t('Search')} value={search} onChange={e => { setSearch(e.target.value); setPage(1) }} /></div></div>}
    {q.isLoading ? <div className="empty">{t('Loading…')}</div> : q.error ? <ErrorBox error={q.error} /> : <Table columns={columns} rows={rows} actions={actions && (r => actions(r, reload))} />}
    {q.data?.totalPages > 1 && <div className="pager"><button disabled={page <= 1} onClick={() => setPage(page - 1)}>{t('Previous')}</button><span>{page} / {q.data.totalPages}</span><button disabled={page >= q.data.totalPages} onClick={() => setPage(page + 1)}>{t('Next')}</button></div>}
  </div>
}

/** Runs a one-click action, confirming first and surfacing failures. */
export function Action({ label, run, done, danger }: { label: string; run: () => Promise<unknown>; done: () => void; danger?: boolean }) {
  const { t } = useI18n(); const [busy, setBusy] = useState(false)
  return <button className={danger ? 'small danger' : 'small'} disabled={busy} onClick={async () => {
    if (danger && !confirm(`${t(label)}?`)) return
    setBusy(true); try { await run(); done() } catch (e) { alert((e as Error).message) } finally { setBusy(false) }
  }}>{t(label)}</button>
}
