// import { useState } from 'react'
// import { useParams, useSearchParams } from 'react-router-dom'
// import { useQueryClient } from '@tanstack/react-query'
// import { Plus } from 'lucide-react'
// import { api, getSession, signIn, signInDemo, DEMO } from '../lib/api'
// import { useI18n } from '../lib/i18n'
// import { Action, Badge, DataList, ErrorBox, Field, Form, Modal, Page, Stat, Table, date, kwd, num, useData } from '../lib/ui'
// import { can, useBusinesses } from './resources'
// import { TierCard } from './loyalty'

// export const ALL = ['users.create','users.view','users.update','users.status','roles.create','roles.view','roles.update','roles.assign','members.view','members.status','businesses.create','businesses.view','businesses.update','businesses.status','branches.create','branches.update','branches.status','business.staff.create','business.staff.view','business.staff.update','loyalty.view','loyalty.manage','integrations.view','integrations.manage','wallet.admin.view','pos.lookup','pos.transactions.create','pos.redemptions.create','pos.redemptions.confirm','pos.refunds.create','business.transactions.view','offers.create','offers.update','offers.approve','banners.manage','settlements.view','settlements.generate','settlements.approve','settlements.pay','support.manage','business.reports.view','reports.members','reports.points','reports.settlements','points.adjust','points.adjust.approve','audit.view']

// export function Login() {
//   const { t, toggle, lang } = useI18n(); const [mfa, setMfa] = useState('')
//   return <div className="login"><section className="login-art"><div className="logo big">م</div><h1>Maskhur</h1><p>One member. One wallet. Thirteen businesses.</p></section>
//     <section className="login-form"><button className="small lang" onClick={toggle}>{lang === 'en' ? 'العربية' : 'English'}</button>
//       <div><h2>{t(mfa ? 'Verification code' : 'Welcome back')}</h2>
//         {DEMO ? <><p>Demo mode: sample data only, no server.</p><button className="primary" onClick={() => signInDemo({ accessToken: 'demo', refreshToken: 'demo', permissions: ALL, branchIds: ['br1'] })}>Enter demo</button></>
//           : mfa ? <Form key="mfa" submit="Verify" fields={[{ name: 'code', label: 'Verification code', required: true }]} onSubmit={async v => signIn(await api('/staff/auth/mfa/verify', { method: 'POST', body: { mfaToken: mfa, code: v.code } }))} />
//           : <Form key="pw" submit="Sign in" fields={[{ name: 'email', label: 'Email', type: 'email', required: true }, { name: 'password', label: 'Password', type: 'password', required: true }]} onSubmit={async v => { const r: any = await api('/staff/auth/login', { method: 'POST', body: v }); r.mfaRequired ? setMfa(r.mfaToken) : signIn(r.tokens) }} />}
//       </div></section></div>
// }

// export function Bars({ rows }: { rows: { label: string; value: number }[] }) {
//   if (!rows?.length) return null
//   const max = Math.max(...rows.map(r => r.value), 1)
//   return <div className="bars">{rows.map(r => <div key={r.label} title={`${r.label}: ${num(r.value)}`}><b>{num(r.value)}</b><i style={{ height: `${(r.value / max) * 140}px` }} /><span>{r.label}</span></div>)}</div>
// }

// export function Overview() {
//   const own = !!getSession()?.businessId
//   const members = useData(can('reports.members') ? '/admin/reports/members' : null)
//   const points = useData(can('reports.points') ? '/admin/reports/points' : own && can('business.reports.view') ? '/business/reports/points' : null)
//   const sales = useData(own && can('business.reports.view') ? '/business/reports/sales' : null)
//   const money = useData(can('reports.settlements') ? '/admin/reports/settlements' : null)
//   return <Page title="Overview" hint="Programme performance at a glance.">
//     <ErrorBox error={members.error || points.error || sales.error || money.error} />
//     <div className="grid">
//       {members.data && <><Stat label="Total members" value={num(members.data.totalMembers)} /><Stat label="New members" value={num(members.data.newMembers)} /><Stat label="Active members" value={num(members.data.activeMembers)} /></>}
//       {sales.data && <><Stat label="Total sales" value={kwd(sales.data.totalSales)} /><Stat label="Transactions" value={num(sales.data.transactionCount)} /></>}
//       {points.data && <><Stat label="Points earned" value={num(points.data.earned)} /><Stat label="Points redeemed" value={num(points.data.redeemed)} /><Stat label="Points expired" value={num(points.data.expired)} /></>}
//       {money.data && <><Stat label="Net payable" value={kwd(money.data.totalPayable)} /><Stat label="Paid" value={kwd(money.data.totalPaid)} /></>}
//     </div>
//     <div className="grid two">{[['Members', members], ['Sales', sales], ['Points', points], ['Settlements', money]].map(([title, q]: any) => q.data?.rows?.length ? <div className="card pad" key={title}><h3>{title}</h3><Bars rows={q.data.rows} /></div> : null)}</div>
//     {!can('reports.members') && !can('business.reports.view') && !can('reports.settlements') && <div className="card pad">Use the menu to start working.</div>}
//   </Page>
// }

// export function Reports() {
//   const b = useBusinesses(); const [q, setQ] = useState({ from: '', to: '', businessId: '' })
//   const options = [['business/reports/sales', 'Business sales', 'business.reports.view'], ['business/reports/points', 'Business points', 'business.reports.view'], ['admin/reports/members', 'Members', 'reports.members'], ['admin/reports/points', 'Programme points', 'reports.points'], ['admin/reports/settlements', 'Settlements', 'reports.settlements']].filter(o => can(o[2]))
//   const [kind, setKind] = useState(options[0]?.[0] ?? '')
//   const params = new URLSearchParams(Object.entries(q).filter(([, v]) => v)).toString()
//   const r = useData(kind ? `/${kind}?${params}` : null)
//   const csv = () => { const lines = [['label', 'value'], ...r.data.rows.map((x: any) => [x.label, x.value])].map(l => l.map((c: unknown) => `"${String(c).replace(/"/g, '""').replace(/^[=+@]/, "'$&")}"`).join(',')).join('\n'); const a = document.createElement('a'); a.href = URL.createObjectURL(new Blob([lines], { type: 'text/csv' })); a.download = 'report.csv'; a.click() }
//   return <Page title="Reports" hint="Filter by date and business, then export." actions={r.data?.rows?.length ? <button onClick={csv}>Export CSV</button> : null}>
//     <div className="card pad filters"><select value={kind} onChange={e => setKind(e.target.value)}>{options.map(o => <option key={o[0]} value={o[0]}>{o[1]}</option>)}</select>
//       <input type="date" aria-label="From" value={q.from} onChange={e => setQ({ ...q, from: e.target.value })} /><input type="date" aria-label="To" value={q.to} onChange={e => setQ({ ...q, to: e.target.value })} />
//       {!getSession()?.businessId && <select value={q.businessId} onChange={e => setQ({ ...q, businessId: e.target.value })}><option value="">All businesses</option>{b.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select>}</div>
//     <ErrorBox error={r.error} />
//     {r.data && <><div className="grid">{Object.entries(r.data).filter(([, v]) => typeof v === 'number').map(([k, v]) => <Stat key={k} label={k.replace(/([A-Z])/g, ' $1').replace(/^./, c => c.toUpperCase())} value={num(v as number)} />)}</div>
//       <div className="card pad"><Bars rows={r.data.rows} /><Table columns={[{ key: 'label', label: 'Label' }, { key: 'value', label: 'Value' }]} rows={r.data.rows ?? []} /></div></>}
//   </Page>
// }

// export function MemberDetail() {
//   const { id } = useParams(); const [adj, setAdj] = useState(false); const [sent, setSent] = useState(''); const m = useData(`/members/${id}`); const w = useData(can('wallet.admin.view') ? `/admin/members/${id}/wallet` : null); const tr = useData(can('wallet.admin.view') ? `/admin/members/${id}/tier` : null)
//   return <Page title={m.data?.fullName ?? 'Member'} hint={m.data ? `${m.data.membershipNumber} · ${m.data.phoneNumber}` : ''} actions={m.data && <>{can('points.adjust') && <button onClick={() => { setSent(''); setAdj(true) }}>Adjust points</button>}<Badge value={m.data.status} /></>}>
//     <ErrorBox error={m.error || w.error || tr.error} />
//     {sent && <div className="alert good" role="status">{sent}</div>}
//     {adj && <Modal title="Request a points adjustment" onClose={() => setAdj(false)}><p className="points-note">A second person must approve it (Adjustments page) before the wallet changes.</p>
//       <Form submit="Send for approval" fields={[{ name: 'points', label: 'Points (negative to remove)', type: 'number', required: true }, { name: 'reason', label: 'Reason', type: 'textarea', required: true }]}
//         onSubmit={async v => { await api('/admin/points/adjustments', { method: 'POST', body: { memberId: id, points: Number(v.points), reason: v.reason } }); setAdj(false); setSent('Adjustment sent for approval.') }} /></Modal>}
//     {tr.data && <TierCard t={tr.data} />}
//     {w.data && <div className="grid"><Stat label="Available points" value={num(w.data.availablePoints)} /><Stat label="Pending points" value={num(w.data.pendingPoints)} /><Stat label="Expiring" value={num(w.data.expiringPoints)} /><Stat label="Points redeemed" value={num(w.data.totalRedeemed)} /></div>}
//     {can('wallet.admin.view') && <DataList path={`/admin/members/${id}/ledger`} searchable={false} columns={[{ key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'entryType', label: 'Type' }, { key: 'points', label: 'Points', render: r => <bdi className={r.points < 0 ? 'neg' : 'pos'}>{r.points > 0 ? '+' : ''}{num(r.points)}</bdi> }, { key: 'balanceAfter', label: 'Balance', render: r => num(r.balanceAfter) }]} />}
//   </Page>
// }

// export function Branches() {
//   const b = useBusinesses(); const qc = useQueryClient(); const [params, setParams] = useSearchParams()
//   const own = getSession()?.businessId; const business = own ?? params.get('business') ?? b.items[0]?.id
//   const q = useData<any[]>(business ? `/businesses/${business}/branches` : null); const [modal, setModal] = useState<{ row?: any } | null>(null)
//   const fields: Field[] = [{ name: 'name', label: 'Name', required: true }, { name: 'city', label: 'City', required: true }, { name: 'address', label: 'Address', required: true }, { name: 'phone', label: 'Phone', type: 'tel' }, { name: 'latitude', label: 'Latitude', type: 'number' }, { name: 'longitude', label: 'Longitude', type: 'number' }]
//   const reload = () => qc.invalidateQueries()
//   return <Page title="Branches" hint="Locations and contact details." actions={<>{!own && <select value={business ?? ''} onChange={e => setParams({ business: e.target.value })}>{b.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select>}{can('branches.create') && business && <button className="primary" onClick={() => setModal({})}><Plus size={16} />Create</button>}</>}>
//     <ErrorBox error={q.error} /><div className="card"><Table rows={q.data ?? []} columns={[{ key: 'name', label: 'Name' }, { key: 'city', label: 'City' }, { key: 'address', label: 'Address' }, { key: 'phone', label: 'Phone' }, { key: 'id', label: 'Branch ID', render: r => <code>{r.id}</code> }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
//       actions={r => <>{can('branches.update') && <button className="small" onClick={() => setModal({ row: r })}>Edit</button>}{can('branches.status') && <Action label={r.isActive ? 'Deactivate' : 'Activate'} danger={r.isActive} done={reload} run={() => api(`/admin/branches/${r.id}/status`, { method: 'PATCH', body: { isActive: !r.isActive } })} />}</>} /></div>
//     {modal && <Modal title="Branch" onClose={() => setModal(null)}><Form fields={fields} initial={modal.row} submit="Save" onSubmit={async v => { await api(modal.row ? `/admin/branches/${modal.row.id}` : `/admin/businesses/${business}/branches`, { method: modal.row ? 'PUT' : 'POST', body: v }); setModal(null); reload() }} /></Modal>}
//   </Page>
// }

// export function Support() {
//   const [open, setOpen] = useState<{ id: string; reload: () => void } | null>(null)
//   return <Page title="Support" hint="Member enquiries and ticket tracking."><DataList path="/support/tickets" columns={[{ key: 'subject', label: 'Subject' }, { key: 'category', label: 'Category' }, { key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }]} actions={(r, reload) => <button className="small" onClick={() => setOpen({ id: r.id, reload })}>View</button>} />
//     {open && <Ticket id={open.id} close={() => { open.reload(); setOpen(null) }} />}</Page>
// }
// function Ticket({ id, close }: { id: string; close: () => void }) {
//   const q = useData(`/support/tickets/${id}`); const [n, setN] = useState(0)
//   return <Modal title={q.data?.subject ?? 'Ticket'} onClose={close}><ErrorBox error={q.error} />
//     <div className="thread">{q.data?.messages?.map((m: any) => <div key={m.id} className={`msg ${String(m.senderType).toLowerCase()}`}><small>{m.senderType} · {date(m.createdAt)}</small><p>{m.body}</p></div>)}</div>
//     <Form key={n} submit="Send reply" fields={[{ name: 'body', label: 'Reply', type: 'textarea', required: true }]} onSubmit={async v => { await api(`/support/tickets/${id}/messages`, { method: 'POST', body: v }); await q.refetch(); setN(n + 1) }} />
//     {can('support.manage') && <div className="actions gap">{['InProgress', 'Resolved', 'Closed'].map(s => <Action key={s} label={s} done={() => q.refetch()} run={() => api(`/admin/support/tickets/${id}/status`, { method: 'PATCH', body: { status: s } })} />)}</div>}
//   </Modal>
// }

import { useState } from 'react'
import { useParams, useSearchParams } from 'react-router-dom'
import { useQueryClient } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { api, getSession, signIn, signInDemo, DEMO } from '../lib/api'
import { useI18n } from '../lib/i18n'
import { Action, Badge, DataList, ErrorBox, Field, Form, Modal, Page, Stat, Table, date, kwd, num, useData } from '../lib/ui'
import { can, useBusinesses } from './resources'
import { TierCard } from './loyalty'

export const ALL = ['users.create','users.view','users.update','users.status','roles.create','roles.view','roles.update','roles.assign','members.view','members.status','businesses.create','businesses.view','businesses.update','businesses.status','branches.create','branches.update','branches.status','business.staff.create','business.staff.view','business.staff.update','loyalty.view','loyalty.manage','integrations.view','integrations.manage','wallet.admin.view','pos.lookup','pos.transactions.create','pos.redemptions.create','pos.redemptions.confirm','pos.refunds.create','business.transactions.view','offers.create','offers.update','offers.approve','banners.manage','settlements.view','settlements.generate','settlements.approve','settlements.pay','support.manage','business.reports.view','reports.members','reports.points','reports.settlements','points.adjust','points.adjust.approve','audit.view']

/** First run only: the server has no Super Admin yet. Confirms the phone with a code, then creates the account. */
function FirstSetup({ onBack }: { onBack: () => void }) {
  const [phone, setPhone] = useState(''); const [made, setMade] = useState(false)
  if (made) return <><div className="alert good">The Super Admin was created. You can sign in now.</div><button className="primary" onClick={onBack}>Go to sign in</button></>
  return <>
    {!phone
      ? <Form key="ph" submit="Send code" fields={[{ name: 'phoneNumber', label: 'Phone number (with country code)', type: 'tel', required: true }]}
          onSubmit={async v => { await api('/setup/super-admin/otp/request', { method: 'POST', body: { phoneNumber: v.phoneNumber } }); setPhone(v.phoneNumber) }} />
      : <Form key="det" submit="Create Super Admin" fields={[{ name: 'code', label: 'Code sent to the phone', required: true }, { name: 'fullName', label: 'Name', required: true },
          { name: 'email', label: 'Email', type: 'email', required: true }, { name: 'password', label: 'Password (12+ characters: upper and lower case, a number and a symbol)', type: 'password', required: true }]}
          onSubmit={async v => { await api('/setup/super-admin', { method: 'POST', body: { ...v, phoneNumber: phone } }); setMade(true) }} />}
    <p><button className="small" onClick={onBack}>Back to sign in</button></p>
  </>
}

export function Login() {
  const { t, toggle, lang } = useI18n(); const [mfa, setMfa] = useState(''); const [setup, setSetup] = useState(false)
  const status = useData<{ superAdminExists: boolean }>(DEMO ? null : '/setup/status')
  return <div className="login"><section className="login-art"><div className="logo big">م</div><h1>Maskhur</h1><p>One member. One wallet. Thirteen businesses.</p></section>
    <section className="login-form"><button className="small lang" onClick={toggle}>{lang === 'en' ? 'العربية' : 'English'}</button>
      <div><h2>{t(setup ? 'Create the Super Admin' : mfa ? 'Verification code' : 'Welcome back')}</h2>
        {setup ? <FirstSetup onBack={() => setSetup(false)} /> : DEMO ? <><p>Demo mode: sample data only, no server.</p><button className="primary" onClick={() => signInDemo({ accessToken: 'demo', refreshToken: 'demo', permissions: ALL, branchIds: ['br1'] })}>Enter demo</button></>
          : mfa ? <Form key="mfa" submit="Verify" fields={[{ name: 'code', label: 'Verification code', required: true }]} onSubmit={async v => signIn(await api('/staff/auth/mfa/verify', { method: 'POST', body: { mfaToken: mfa, code: v.code } }))} />
          : <Form key="pw" submit="Sign in" fields={[{ name: 'email', label: 'Email', type: 'email', required: true }, { name: 'password', label: 'Password', type: 'password', required: true }]} onSubmit={async v => { const r: any = await api('/staff/auth/login', { method: 'POST', body: v }); r.mfaRequired ? setMfa(r.mfaToken) : signIn(r.tokens) }} />}
        {!setup && !mfa && status.data?.superAdminExists === false && <p><button className="small" onClick={() => setSetup(true)}>First time? Create the Super Admin</button></p>}
      </div></section></div>
}

export function Bars({ rows }: { rows: { label: string; value: number }[] }) {
  if (!rows?.length) return null
  const max = Math.max(...rows.map(r => r.value), 1)
  return <div className="bars">{rows.map(r => <div key={r.label} title={`${r.label}: ${num(r.value)}`}><b>{num(r.value)}</b><i style={{ height: `${(r.value / max) * 140}px` }} /><span>{r.label}</span></div>)}</div>
}

export function Overview() {
  const own = !!getSession()?.businessId
  const members = useData(can('reports.members') ? '/admin/reports/members' : null)
  const points = useData(can('reports.points') ? '/admin/reports/points' : own && can('business.reports.view') ? '/business/reports/points' : null)
  const sales = useData(own && can('business.reports.view') ? '/business/reports/sales' : null)
  const money = useData(can('reports.settlements') ? '/admin/reports/settlements' : null)
  return <Page title="Overview" hint="Programme performance at a glance.">
    <ErrorBox error={members.error || points.error || sales.error || money.error} />
    <div className="grid">
      {members.data && <><Stat label="Total members" value={num(members.data.totalMembers)} /><Stat label="New members" value={num(members.data.newMembers)} /><Stat label="Active members" value={num(members.data.activeMembers)} /></>}
      {sales.data && <><Stat label="Total sales" value={kwd(sales.data.totalSales)} /><Stat label="Transactions" value={num(sales.data.transactionCount)} /></>}
      {points.data && <><Stat label="Points earned" value={num(points.data.earned)} /><Stat label="Points redeemed" value={num(points.data.redeemed)} /><Stat label="Points expired" value={num(points.data.expired)} /></>}
      {money.data && <><Stat label="Net payable" value={kwd(money.data.totalPayable)} /><Stat label="Paid" value={kwd(money.data.totalPaid)} /></>}
    </div>
    <div className="grid two">{[['Members', members], ['Sales', sales], ['Points', points], ['Settlements', money]].map(([title, q]: any) => q.data?.rows?.length ? <div className="card pad" key={title}><h3>{title}</h3><Bars rows={q.data.rows} /></div> : null)}</div>
    {!can('reports.members') && !can('business.reports.view') && !can('reports.settlements') && <div className="card pad">Use the menu to start working.</div>}
  </Page>
}

export function Reports() {
  const b = useBusinesses(); const [q, setQ] = useState({ from: '', to: '', businessId: '' })
  const options = [['business/reports/sales', 'Business sales', 'business.reports.view'], ['business/reports/points', 'Business points', 'business.reports.view'], ['admin/reports/members', 'Members', 'reports.members'], ['admin/reports/points', 'Programme points', 'reports.points'], ['admin/reports/settlements', 'Settlements', 'reports.settlements']].filter(o => can(o[2]))
  const [kind, setKind] = useState(options[0]?.[0] ?? '')
  const params = new URLSearchParams(Object.entries(q).filter(([, v]) => v)).toString()
  const r = useData(kind ? `/${kind}?${params}` : null)
  const csv = () => { const lines = [['label', 'value'], ...r.data.rows.map((x: any) => [x.label, x.value])].map(l => l.map((c: unknown) => `"${String(c).replace(/"/g, '""').replace(/^[=+@]/, "'$&")}"`).join(',')).join('\n'); const a = document.createElement('a'); a.href = URL.createObjectURL(new Blob([lines], { type: 'text/csv' })); a.download = 'report.csv'; a.click() }
  return <Page title="Reports" hint="Filter by date and business, then export." actions={r.data?.rows?.length ? <button onClick={csv}>Export CSV</button> : null}>
    <div className="card pad filters"><select value={kind} onChange={e => setKind(e.target.value)}>{options.map(o => <option key={o[0]} value={o[0]}>{o[1]}</option>)}</select>
      <input type="date" aria-label="From" value={q.from} onChange={e => setQ({ ...q, from: e.target.value })} /><input type="date" aria-label="To" value={q.to} onChange={e => setQ({ ...q, to: e.target.value })} />
      {!getSession()?.businessId && <select value={q.businessId} onChange={e => setQ({ ...q, businessId: e.target.value })}><option value="">All businesses</option>{b.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select>}</div>
    <ErrorBox error={r.error} />
    {r.data && <><div className="grid">{Object.entries(r.data).filter(([, v]) => typeof v === 'number').map(([k, v]) => <Stat key={k} label={k.replace(/([A-Z])/g, ' $1').replace(/^./, c => c.toUpperCase())} value={num(v as number)} />)}</div>
      <div className="card pad"><Bars rows={r.data.rows} /><Table columns={[{ key: 'label', label: 'Label' }, { key: 'value', label: 'Value' }]} rows={r.data.rows ?? []} /></div></>}
  </Page>
}

export function MemberDetail() {
  const { id } = useParams(); const [adj, setAdj] = useState(false); const [sent, setSent] = useState(''); const m = useData(`/members/${id}`); const w = useData(can('wallet.admin.view') ? `/admin/members/${id}/wallet` : null); const tr = useData(can('wallet.admin.view') ? `/admin/members/${id}/tier` : null)
  return <Page title={m.data?.fullName ?? 'Member'} hint={m.data ? `${m.data.membershipNumber} · ${m.data.phoneNumber}` : ''} actions={m.data && <>{can('points.adjust') && <button onClick={() => { setSent(''); setAdj(true) }}>Adjust points</button>}<Badge value={m.data.status} /></>}>
    <ErrorBox error={m.error || w.error || tr.error} />
    {sent && <div className="alert good" role="status">{sent}</div>}
    {adj && <Modal title="Request a points adjustment" onClose={() => setAdj(false)}><p className="points-note">A second person must approve it (Adjustments page) before the wallet changes.</p>
      <Form submit="Send for approval" fields={[{ name: 'points', label: 'Points (negative to remove)', type: 'number', required: true }, { name: 'reason', label: 'Reason', type: 'textarea', required: true }]}
        onSubmit={async v => { await api('/admin/points/adjustments', { method: 'POST', body: { memberId: id, points: Number(v.points), reason: v.reason } }); setAdj(false); setSent('Adjustment sent for approval.') }} /></Modal>}
    {tr.data && <TierCard t={tr.data} />}
    {w.data && <div className="grid"><Stat label="Available points" value={num(w.data.availablePoints)} /><Stat label="Pending points" value={num(w.data.pendingPoints)} /><Stat label="Expiring" value={num(w.data.expiringPoints)} /><Stat label="Points redeemed" value={num(w.data.totalRedeemed)} /></div>}
    {can('wallet.admin.view') && <DataList path={`/admin/members/${id}/ledger`} searchable={false} columns={[{ key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'entryType', label: 'Type' }, { key: 'points', label: 'Points', render: r => <bdi className={r.points < 0 ? 'neg' : 'pos'}>{r.points > 0 ? '+' : ''}{num(r.points)}</bdi> }, { key: 'balanceAfter', label: 'Balance', render: r => num(r.balanceAfter) }]} />}
  </Page>
}

export function Branches() {
  const b = useBusinesses(); const qc = useQueryClient(); const [params, setParams] = useSearchParams()
  const own = getSession()?.businessId; const business = own ?? params.get('business') ?? b.items[0]?.id
  const q = useData<any[]>(business ? `/businesses/${business}/branches` : null); const [modal, setModal] = useState<{ row?: any } | null>(null)
  const fields: Field[] = [{ name: 'name', label: 'Name', required: true }, { name: 'city', label: 'City', required: true }, { name: 'address', label: 'Address', required: true }, { name: 'phone', label: 'Phone', type: 'tel' }, { name: 'latitude', label: 'Latitude', type: 'number' }, { name: 'longitude', label: 'Longitude', type: 'number' }]
  const reload = () => qc.invalidateQueries()
  return <Page title="Branches" hint="Locations and contact details." actions={<>{!own && <select value={business ?? ''} onChange={e => setParams({ business: e.target.value })}>{b.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select>}{can('branches.create') && business && <button className="primary" onClick={() => setModal({})}><Plus size={16} />Create</button>}</>}>
    <ErrorBox error={q.error} /><div className="card"><Table rows={q.data ?? []} columns={[{ key: 'name', label: 'Name' }, { key: 'city', label: 'City' }, { key: 'address', label: 'Address' }, { key: 'phone', label: 'Phone' }, { key: 'id', label: 'Branch ID', render: r => <code>{r.id}</code> }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
      actions={r => <>{can('branches.update') && <button className="small" onClick={() => setModal({ row: r })}>Edit</button>}{can('branches.status') && <Action label={r.isActive ? 'Deactivate' : 'Activate'} danger={r.isActive} done={reload} run={() => api(`/admin/branches/${r.id}/status`, { method: 'PATCH', body: { isActive: !r.isActive } })} />}</>} /></div>
    {modal && <Modal title="Branch" onClose={() => setModal(null)}><Form fields={fields} initial={modal.row} submit="Save" onSubmit={async v => { await api(modal.row ? `/admin/branches/${modal.row.id}` : `/admin/businesses/${business}/branches`, { method: modal.row ? 'PUT' : 'POST', body: v }); setModal(null); reload() }} /></Modal>}
  </Page>
}

export function Support() {
  const [open, setOpen] = useState<{ id: string; reload: () => void } | null>(null)
  return <Page title="Support" hint="Member enquiries and ticket tracking."><DataList path="/support/tickets" columns={[{ key: 'subject', label: 'Subject' }, { key: 'category', label: 'Category' }, { key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }]} actions={(r, reload) => <button className="small" onClick={() => setOpen({ id: r.id, reload })}>View</button>} />
    {open && <Ticket id={open.id} close={() => { open.reload(); setOpen(null) }} />}</Page>
}
function Ticket({ id, close }: { id: string; close: () => void }) {
  const q = useData(`/support/tickets/${id}`); const [n, setN] = useState(0)
  return <Modal title={q.data?.subject ?? 'Ticket'} onClose={close}><ErrorBox error={q.error} />
    <div className="thread">{q.data?.messages?.map((m: any) => <div key={m.id} className={`msg ${String(m.senderType).toLowerCase()}`}><small>{m.senderType} · {date(m.createdAt)}</small><p>{m.body}</p></div>)}</div>
    <Form key={n} submit="Send reply" fields={[{ name: 'body', label: 'Reply', type: 'textarea', required: true }]} onSubmit={async v => { await api(`/support/tickets/${id}/messages`, { method: 'POST', body: v }); await q.refetch(); setN(n + 1) }} />
    {can('support.manage') && <div className="actions gap">{['InProgress', 'Resolved', 'Closed'].map(s => <Action key={s} label={s} done={() => q.refetch()} run={() => api(`/admin/support/tickets/${id}/status`, { method: 'PATCH', body: { status: s } })} />)}</div>}
  </Modal>
}