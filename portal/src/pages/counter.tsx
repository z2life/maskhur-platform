import { useEffect, useRef, useState } from 'react'
import { WifiOff, Plus, X } from 'lucide-react'
import { api, getSession } from '../lib/api'
import { useI18n } from '../lib/i18n'
import { Action, ErrorBox, Field, Form, Page, kwd, num } from '../lib/ui'

function useOnline() { const [on, set] = useState(navigator.onLine); useEffect(() => { const f = () => set(navigator.onLine); addEventListener('online', f); addEventListener('offline', f); return () => { removeEventListener('online', f); removeEventListener('offline', f) } }, []); return on }
/** Same key while the same payload is retried; a new key once the payload changes or succeeds. */
function useIdempotent() {
  const ref = useRef<{ sig: string; key: string } | null>(null)
  return async <T,>(path: string, body: unknown) => {
    const sig = path + JSON.stringify(body)
    if (ref.current?.sig !== sig) ref.current = { sig, key: crypto.randomUUID() }
    const r = await api<T>(path, { method: 'POST', body, idempotencyKey: ref.current.key }); ref.current = null; return r
  }
}

type Line = { productCode: string; quantity: string; lineAmount: string }
const emptyLine = (): Line => ({ productCode: '', quantity: '1', lineAmount: '' })

/** Scan the card (the barcode is the customer number), see the card level and points, then earn, redeem or refund. */
export function Counter() {
  const { t } = useI18n(); const online = useOnline(); const send = useIdempotent()
  const [member, setMember] = useState<any>(null); const [tab, setTab] = useState<'earn' | 'redeem' | 'refund'>('earn')
  const [branch, setBranch] = useState(getSession()?.branchIds[0] ?? ''); const [hold, setHold] = useState<any>(null); const [note, setNote] = useState(''); const [n, setN] = useState(0)
  const done = (m: string) => { setNote(m); setN(x => x + 1) }
  const need = () => { if (!branch) throw new Error('Enter the branch ID first.') }
  return <Page title="Counter" hint="Scan the member's card, then record the sale, redeem points or refund." actions={<input className="branch" placeholder="Branch ID" aria-label="Branch ID" value={branch} onChange={e => setBranch(e.target.value)} />}>
    {!online && <div className="alert bad"><WifiOff size={16} /> You are offline. Redemption is paused until the connection returns.</div>}
    {note && <div className="alert good" role="status">{note}</div>}
    <div className="counter">
      <div className="card pad"><h3>1 · {t('Find member')}</h3>
        <Form key={'f' + n} submit="Find member" fields={[{ name: 'q', label: 'Scan card barcode (customer number) or enter phone', required: true }]} onSubmit={async ({ q }) => {
          setNote(''); setHold(null); setMember(null)
          const v = String(q).trim()
          const body = /^MSK/i.test(v) ? { barcode: v } : /^\+?[\d ]{8,15}$/.test(v) ? { phoneNumber: v } : { cardToken: v }
          setMember(await api('/pos/members/lookup', { method: 'POST', body }))
        }} />
        {member && <div className="member" style={{ background: member.tierColor ? `linear-gradient(135deg, ${member.tierColor}, #082e28)` : undefined }}>
          <div className="chip-row"><strong>{member.fullName}</strong><span className="tier-chip" style={{ background: '#0004' }}>{member.tierName}</span></div>
          <span>{member.membershipNumber}</span><b>{num(member.availablePoints)}</b><span>{t('Available points')}</span>
          <span>Worth {kwd(member.redeemableValue)} · {num(member.pendingPoints)} pending · ×{member.earnMultiplier} points on purchases</span>
          <span>{member.canRedeem ? 'Can redeem points' : member.redeemMessage ?? 'Cannot redeem yet'}</span>
        </div>}
      </div>
      <div className="card pad"><h3>2 · Record</h3>
        <div className="tabs">{(['earn', 'redeem', 'refund'] as const).map(k => <button key={k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}>{t(k === 'earn' ? 'Earn points' : k === 'redeem' ? 'Redeem' : 'Refund')}</button>)}</div>
        {tab !== 'refund' && !member ? <div className="empty">Find a member first.</div>
        : tab === 'earn' ? <EarnForm key={'e' + n} onSubmit={async body => {
            need()
            // Time is rounded to the minute so an immediate retry sends the same payload and key.
            const at = new Date(); at.setSeconds(0, 0)
            const r: any = await send('/pos/transactions', { ...body, branchId: branch, memberId: member.memberId, currency: 'KWD', transactionTime: at.toISOString() })
            const lines = (r.lines ?? []).map((l: any) => `${l.productCode ?? l.productName ?? 'Item'}${l.category ? ` (${l.category})` : ''}: ${num(l.pointsAwarded)}`).join(' · ')
            done(`Sale recorded. ${num(r.pointsAwarded)} points awarded${r.pointsArePending ? ' (pending)' : ''}. ${lines}${r.tierUpgradedTo ? ` 🎉 Member moved up to ${r.tierUpgradedTo}!` : ''} Transaction ID: ${r.id}`); setMember(null) }} />
        : tab === 'redeem' ? (hold ? <div className="hold"><p>Holding <b>{num(hold.points)}</b> points = <b>{kwd(hold.discountAmount)}</b> off the bill.</p><p>Ask the member to approve in the app, then complete.</p><div className="actions gap">
              <Action label="Complete redemption" done={() => { done(`Redemption confirmed. Take KWD ${hold.discountAmount.toFixed(3)} off the bill. Reference: ${hold.id}`); setHold(null); setMember(null) }} run={() => { if (!navigator.onLine) throw new Error('Offline'); return api(`/pos/redemptions/${hold.id}/confirm`, { method: 'POST' }) }} />
              <Action label="Cancel" danger done={() => { setHold(null); done('Hold cancelled.') }} run={() => api(`/pos/redemptions/${hold.id}/cancel`, { method: 'POST' })} /></div></div>
            : <RedeemForm key={'r' + n} member={member} online={online} onHold={async v => { need(); if (!online) throw new Error('Redemption needs a live connection.'); setNote(''); setHold(await send('/pos/redemptions', { ...v, branchId: branch, memberId: member.memberId })) }} />)
        : <Form key={'x' + n} submit="Refund" fields={[{ name: 'transactionId', label: 'Original transaction ID', required: true }, { name: 'type', label: 'Type', type: 'select', required: true, options: [{ value: 'Full', label: 'Full' }, { value: 'Partial', label: 'Partial' }] }, { name: 'amount', label: 'Amount (partial only)', type: 'number' }, { name: 'reason', label: 'Reason', required: true }] as Field[]} onSubmit={async ({ transactionId, ...v }) => {
            if (v.type === 'Partial' && !(v.amount > 0)) throw new Error('Enter the partial amount.')
            const r: any = await send(`/pos/transactions/${encodeURIComponent(transactionId)}/refund`, v); done(`Refund recorded. ${num(r.pointsReversed)} points reversed.`) }} />}
      </div></div>
  </Page>
}

/** Product lines: each product code is matched to a category on the server and earns by that category's rule. */
function EarnForm({ onSubmit }: { onSubmit: (body: any) => Promise<unknown> }) {
  const { t } = useI18n(); const [receipt, setReceipt] = useState(''); const [gross, setGross] = useState(''); const [lines, setLines] = useState<Line[]>([emptyLine()]); const [category, setCategory] = useState('')
  const [busy, setBusy] = useState(false); const [error, setError] = useState<unknown>(null)
  const sum = lines.reduce((s, l) => s + (Number(l.lineAmount) || 0), 0)
  const set = (i: number, patch: Partial<Line>) => setLines(lines.map((l, k) => k === i ? { ...l, ...patch } : l))
  async function submit(e: React.FormEvent) {
    e.preventDefault(); setBusy(true); setError(null)
    try {
      const used = lines.filter(l => Number(l.lineAmount) > 0)
      if (!used.length) throw new Error('Add at least one product with an amount.')
      const total = Number(gross) || sum
      if (sum > total + 0.001) throw new Error('The products add up to more than the bill total.')
      await onSubmit({ receiptNumber: receipt.trim(), grossAmount: total, lines: used.map(l => ({ productCode: l.productCode.trim() || null, quantity: Number(l.quantity) || 1, lineAmount: Number(l.lineAmount), category: category.trim() || null })) })
    } catch (x) { setError(x) } finally { setBusy(false) }
  }
  return <form onSubmit={submit} className="form">
    <label><span>{t('Receipt number')} *</span><input value={receipt} onChange={e => setReceipt(e.target.value)} required /></label>
    <label><span>Bill total (KWD) — empty = sum of products</span><input type="number" step="any" value={gross} onChange={e => setGross(e.target.value)} placeholder={sum ? sum.toFixed(3) : ''} /></label>
    <div className="wide"><span>Products on the bill</span>
      <div className="lines">{lines.map((l, i) => <div className="line" key={i}>
        <input placeholder="Product code" aria-label="Product code" value={l.productCode} onChange={e => set(i, { productCode: e.target.value })} />
        <input type="number" min="1" step="any" placeholder="Qty" aria-label="Quantity" value={l.quantity} onChange={e => set(i, { quantity: e.target.value })} />
        <input type="number" step="any" min="0" placeholder="Amount KWD" aria-label="Amount" value={l.lineAmount} onChange={e => set(i, { lineAmount: e.target.value })} />
        <button type="button" className="icon" aria-label="Remove" disabled={lines.length === 1} onClick={() => setLines(lines.filter((_, k) => k !== i))}><X size={16} /></button></div>)}
        <button type="button" className="small" onClick={() => setLines([...lines, emptyLine()])}><Plus size={14} />Add product</button></div></div>
    <label className="wide"><span>Category if a code is not in the list (optional)</span><input value={category} onChange={e => setCategory(e.target.value)} placeholder="Accessories, Devices, Services, Gadgets" /></label>
    <div className="wide"><ErrorBox error={error} /><button className="primary" disabled={busy}>{busy ? t('Loading…') : t('Earn points')}</button></div>
  </form>
}

/** Shows how many points this bill can pay for before the cashier holds them. */
function RedeemForm({ member, online, onHold }: { member: any; online: boolean; onHold: (v: any) => Promise<unknown> }) {
  const { t } = useI18n(); const [bill, setBill] = useState(''); const [points, setPoints] = useState(''); const [limit, setLimit] = useState<any>(null)
  const [busy, setBusy] = useState(false); const [error, setError] = useState<unknown>(null)
  async function check(v: string) {
    setBill(v); setLimit(null)
    if (!(Number(v) > 0) || !online) return
    try { setLimit(await api('/pos/members/lookup', { method: 'POST', body: { barcode: member.barcode, billAmount: Number(v) } })) } catch (x) { setError(x) }
  }
  async function submit(e: React.FormEvent) {
    e.preventDefault(); setBusy(true); setError(null)
    try {
      const p = Number(points); if (!(p > 0)) throw new Error('Enter the points to redeem.')
      if (p > member.availablePoints) throw new Error('Not enough available points.')
      if (limit && p > limit.maxRedeemablePoints) throw new Error(`At most ${num(limit.maxRedeemablePoints)} points can be used on this bill.`)
      await onHold({ billAmount: Number(bill), points: p })
    } catch (x) { setError(x) } finally { setBusy(false) }
  }
  return <form onSubmit={submit} className="form">
    <label><span>Bill total (KWD) *</span><input type="number" step="any" required value={bill} onChange={e => check(e.target.value)} /></label>
    <label><span>Points to redeem *</span><input type="number" required value={points} onChange={e => setPoints(e.target.value)} /></label>
    <div className="wide">{limit && (limit.canRedeem
      ? <p className="points-note">Up to <b>{num(limit.maxRedeemablePoints)}</b> points ({kwd(limit.maxDiscountAmount)}, {limit.maxRedeemPercent}% of this bill). Minimum {num(limit.minRedeemPoints)}. <button type="button" className="small" onClick={() => setPoints(String(limit.maxRedeemablePoints))}>Use maximum</button></p>
      : <p className="points-note">{limit.redeemMessage ?? 'Points cannot be used on this bill.'}</p>)}</div>
    <div className="wide"><ErrorBox error={error} /><button className="primary" disabled={busy}>{busy ? t('Loading…') : t('Hold points')}</button></div>
  </form>
}
