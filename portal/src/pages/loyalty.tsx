// // import { useState } from 'react'
// // import { useQueryClient } from '@tanstack/react-query'
// // import { Plus } from 'lucide-react'
// // import { api } from '../lib/api'
// // import { Action, Badge, ErrorBox, Field, Form, Modal, Page, Stat, Table, date, num, useData } from '../lib/ui'
// // import { can, useBusinesses } from './resources'
// // import { ProductList } from './products'

// // type Tab = 'categories' | 'earn' | 'tiers' | 'products' | 'integrations' | 'points'

// // /** One card level with its conditions and benefits. Also used on the member page for "where they stand". */
// // export function TierCard({ t }: { t: any }) {
// //   const cur = t.current, next = t.next
// //   return <div className="card pad">
// //     <h3>Card level <span className="tier-chip" style={{ background: cur.colorHex }}>{cur.nameEn}</span></h3>
// //     {next ? <>
// //       <p className="points-note">Next: <b>{next.nameEn}</b> — needs {next.minQualifyingSpend > 0 && <>KWD {num(next.minQualifyingSpend)} spend</>}{next.minQualifyingSpend > 0 && next.minTransactions > 0 && ' and '}{next.minTransactions > 0 && <>{next.minTransactions} purchases</>}{next.qualificationMonths > 0 ? ` within ${next.qualificationMonths} months` : ''}.</p>
// //       <div className="progress"><i style={{ width: `${t.progressPercent}%`, background: next.colorHex }} /></div>
// //       <p className="points-note">Now: KWD {num(t.qualifyingSpend)} · {t.qualifyingTransactions} purchases ({t.progressPercent}%). Left: KWD {num(t.spendRemaining)} / {t.transactionsRemaining} purchases.</p></>
// //       : <p className="points-note">Highest level reached.</p>}
// //     {t.history?.length > 0 && <Table columns={[{ key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'fromTier', label: 'From' }, { key: 'toTier', label: 'To' }, { key: 'reason', label: 'Reason' }]} rows={t.history} />}
// //   </div>
// // }

// // export function Loyalty() {
// //   const [tab, setTab] = useState<Tab>('categories')
// //   const q = useData('/admin/loyalty/rules')
// //   const manage = can('loyalty.manage')
// //   const tabs: [Tab, string][] = [['categories', 'Categories'], ['earn', 'Earn rules'], ['tiers', 'Card levels'], ['products', 'Products'], ['points', 'Points and redeeming']]
// //   if (can('integrations.view')) tabs.push(['integrations', 'Odoo and Shopify'])
// //   return <Page title="Loyalty rules" hint={manage ? 'Only a Super Admin can change these. Values must be approved by Finance before production use.' : 'View only. A Super Admin changes loyalty rules.'}>
// //     <ErrorBox error={q.error} />
// //     <div className="sub-tabs">{tabs.map(([k, label]) => <button key={k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}>{label}</button>)}</div>
// //     {tab === 'categories' && <Categories data={q.data} manage={manage} />}
// //     {tab === 'earn' && <EarnRules data={q.data} manage={manage} />}
// //     {tab === 'tiers' && <Tiers data={q.data} manage={manage} />}
// //     {tab === 'products' && <ProductList categories={q.data?.categories ?? []} embedded />}
// //     {tab === 'points' && <PointsAndRedeem data={q.data} manage={manage} />}
// //     {tab === 'integrations' && <Integrations />}
// //   </Page>
// // }

// // // ---------------------------------------------------------------- categories
// // function Categories({ data, manage }: { data: any; manage: boolean }) {
// //   const qc = useQueryClient(); const [m, setM] = useState<{ row?: any } | null>(null)
// //   const fields: Field[] = [{ name: 'code', label: 'Code (e.g. ACCESSORIES)', required: true }, { name: 'nameEn', label: 'Name (English)', required: true }, { name: 'nameAr', label: 'Name (Arabic)', required: true }, { name: 'codePrefixes', label: 'Product codes that start with (one per line or comma separated, e.g. ACC-)', type: 'textarea' }, { name: 'nameKeywords', label: 'Words in the product name (optional, English or Arabic, e.g. case, charger, كفر)', type: 'textarea' }, { name: 'sortOrder', label: 'Order', type: 'number' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
// //   return <div className="card pad"><div className="actions gap"><h3>Product categories</h3>{manage && <button className="primary" onClick={() => setM({})}><Plus size={16} />Create</button>}</div>
// //     <p className="points-note">Earn rules are written per category. A product joins a category by its code prefix (for example every code starting ACC- is Accessories), by a word in its name, or by being set by hand in the Products tab. The longest matching prefix wins.</p>
// //     <Table rows={data?.categories ?? []} columns={[{ key: 'code', label: 'Code' }, { key: 'nameEn', label: 'Name' }, { key: 'nameAr', label: 'Name (Arabic)' }, { key: 'codePrefixes', label: 'Code starts with', render: r => r.codePrefixes ? <code>{String(r.codePrefixes).split('\n').join(', ')}</code> : '—' }, { key: 'productCount', label: 'Products' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
// //       actions={manage ? r => <button className="small" onClick={() => setM({ row: r })}>Edit</button> : undefined} />
// //     {m && <Modal title="Category" onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? { sortOrder: 10 }} submit="Save" onSubmit={async v => { await api(m.row ? `/admin/loyalty/categories/${m.row.id}` : '/admin/loyalty/categories', { method: m.row ? 'PUT' : 'POST', body: { ...v, sortOrder: v.sortOrder ?? 0 } }); setM(null); qc.invalidateQueries() }} /></Modal>}
// //   </div>
// // }

// // // ---------------------------------------------------------------- earn rules
// // function EarnRules({ data, manage }: { data: any; manage: boolean }) {
// //   const qc = useQueryClient(); const b = useBusinesses(); const [m, setM] = useState<{ row?: any } | null>(null)
// //   const cats = (data?.categories ?? []).map((c: any) => ({ value: c.id, label: c.nameEn }))
// //   const fields: Field[] = [{ name: 'loyaltyCategoryId', label: 'Category (empty = any product without a category)', type: 'select', options: cats }, { name: 'businessId', label: 'Business (empty = all)', type: 'select', options: b.options }, { name: 'pointsPerCurrencyUnit', label: 'Points per KWD', type: 'number', required: true }, { name: 'effectiveFrom', label: 'Effective from', type: 'date', required: true }, { name: 'effectiveTo', label: 'Effective to', type: 'date' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
// //   return <div className="card pad"><div className="actions gap"><h3>Earn rules</h3>{manage && <button className="primary" onClick={() => setM({})}><Plus size={16} />Add earn rule</button>}</div>
// //     <p className="points-note">A business rule beats an all-business rule, and a category rule beats the fallback. The member's card level multiplier is added on top.</p>
// //     <Table rows={data?.earnRules ?? []} columns={[{ key: 'category', label: 'Category', render: r => r.category ?? 'Any (fallback)' }, { key: 'businessId', label: 'Business', render: r => r.businessId ? b.name(r.businessId) : 'All' }, { key: 'pointsPerCurrencyUnit', label: 'Points per KWD' }, { key: 'effectiveFrom', label: 'From', render: r => date(r.effectiveFrom) }, { key: 'effectiveTo', label: 'To', render: r => date(r.effectiveTo) }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
// //       actions={manage ? r => <button className="small" onClick={() => setM({ row: r })}>Edit</button> : undefined} />
// //     {m && <Modal title="Earn rule" onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? { effectiveFrom: new Date().toISOString() }} submit="Save" onSubmit={async v => { await api(m.row ? `/admin/loyalty/earn-rules/${m.row.id}` : '/admin/loyalty/earn-rules', { method: m.row ? 'PUT' : 'POST', body: v }); setM(null); qc.invalidateQueries() }} /></Modal>}
// //   </div>
// // }

// // // ---------------------------------------------------------------- card levels
// // function Tiers({ data, manage }: { data: any; manage: boolean }) {
// //   const qc = useQueryClient(); const [m, setM] = useState<any>(null); const [note, setNote] = useState('')
// //   const fields = (rank: number): Field[] => [{ name: 'nameEn', label: 'Name (English)', required: true }, { name: 'nameAr', label: 'Name (Arabic)', required: true }, { name: 'colorHex', label: 'Card colour (#RRGGBB)', required: true },
// //     ...(rank > 1 ? [{ name: 'minQualifyingSpend', label: 'Spend needed (KWD)', type: 'number' as const }, { name: 'minTransactions', label: 'Purchases needed', type: 'number' as const }, { name: 'qualificationMonths', label: 'Counted over (months, 0 = since joining)', type: 'number' as const }] : []),
// //     { name: 'earnMultiplier', label: 'Points multiplier (1.25 = 25% more)', type: 'number', required: true }, { name: 'redeemBonusPercent', label: 'Extra % of bill payable with points', type: 'number' }, { name: 'upgradeBonusPoints', label: 'Bonus points on reaching this level', type: 'number' },
// //     { name: 'benefitsEn', label: 'Benefits shown to members (English, one per line)', type: 'textarea' }, { name: 'benefitsAr', label: 'Benefits (Arabic)', type: 'textarea' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
// //   return <>
// //     {note && <div className="alert good" role="status">{note}</div>}
// //     <p className="points-note">Members start on Blue and move up automatically, one level at a time, as soon as a purchase makes them meet the next level's condition. They are never moved down.</p>
// //     {manage && <div className="actions gap"><Action label="Apply to existing members" done={() => qc.invalidateQueries()} run={async () => { const r: any = await api('/admin/loyalty/tiers/reevaluate', { method: 'POST' }); setNote(`${r?.moved ?? 0} members moved up.`) }} /></div>}
// //     <div className="tiers">{(data?.tiers ?? []).map((t: any) => <div className="tier-card" key={t.id}>
// //       <header style={{ background: t.colorHex }}><b>{t.nameEn}</b><span>×{t.earnMultiplier} points</span></header>
// //       <div className="body">
// //         <span>{t.rank === 1 ? 'Every new member starts here' : <>Needs {t.minQualifyingSpend > 0 ? `KWD ${num(t.minQualifyingSpend)}` : ''}{t.minQualifyingSpend > 0 && t.minTransactions > 0 ? ' and ' : ''}{t.minTransactions > 0 ? `${t.minTransactions} purchases` : ''}</>}</span>
// //         {t.rank > 1 && <small>{t.qualificationMonths > 0 ? `Counted over the last ${t.qualificationMonths} months` : 'Counted since joining'}</small>}
// //         <span>Pay up to +{t.redeemBonusPercent}% more of the bill with points</span>
// //         <span>Welcome bonus: {num(t.upgradeBonusPoints)} points</span>
// //         {t.benefitsEn && <pre>{t.benefitsEn}</pre>}
// //         {!t.isActive && <Badge value={false} />}
// //       </div>
// //       {manage && <footer><button className="small" onClick={() => setM(t)}>Edit</button></footer>}</div>)}</div>
// //     {m && <Modal title={`${m.nameEn} level`} onClose={() => setM(null)}><Form fields={fields(m.rank)} initial={m} submit="Save" onSubmit={async v => { await api(`/admin/loyalty/tiers/${m.id}`, { method: 'PUT', body: { ...v, minQualifyingSpend: v.minQualifyingSpend ?? 0, minTransactions: v.minTransactions ?? 0, qualificationMonths: v.qualificationMonths ?? 0, redeemBonusPercent: v.redeemBonusPercent ?? 0, upgradeBonusPoints: v.upgradeBonusPoints ?? 0 } }); setM(null); qc.invalidateQueries() }} /></Modal>}
// //   </>
// // }

// // // ---------------------------------------------------------------- point value and redeem rules
// // function PointsAndRedeem({ data, manage }: { data: any; manage: boolean }) {
// //   const qc = useQueryClient(); const b = useBusinesses(); const [m, setM] = useState<'setting' | 'redeem' | null>(null)
// //   const s = data?.pointSetting
// //   const common: Field[] = [{ name: 'businessId', label: 'Business (empty = all)', type: 'select', options: b.options }, { name: 'effectiveFrom', label: 'Effective from', type: 'date', required: true }, { name: 'effectiveTo', label: 'Effective to', type: 'date' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
// //   const forms = { setting: ['/admin/loyalty/point-settings', 'PUT', [{ name: 'pointValue', label: 'Value of 1 point (KWD)', type: 'number', required: true }, { name: 'pendingDays', label: 'Pending days (0 = usable at once)', type: 'number', required: true }, { name: 'expiryMonths', label: 'Expiry (months)', type: 'number', required: true }, { name: 'effectiveFrom', label: 'Effective from', type: 'date', required: true }]],
// //     redeem: ['/admin/loyalty/redeem-rules', 'POST', [{ name: 'minPoints', label: 'Minimum points', type: 'number', required: true }, { name: 'maxPercentOfBill', label: 'Max % of bill (before the level bonus)', type: 'number', required: true }, ...common]] } as const
// //   return <>
// //     {s && <div className="grid"><Stat label="Value of 1 point" value={`KWD ${s.pointValue}`} /><Stat label="Pending period" value={`${s.pendingDays} days`} /><Stat label="Expiry" value={`${s.expiryMonths} months`} /></div>}
// //     {manage && <div className="actions gap"><button onClick={() => setM('setting')}>Edit point settings</button><button onClick={() => setM('redeem')}>Add redeem rule</button></div>}
// //     <div className="card pad"><h3>Redeem rules</h3><Table rows={data?.redeemRules ?? []} columns={[{ key: 'businessId', label: 'Business', render: r => r.businessId ? b.name(r.businessId) : 'All' }, { key: 'minPoints', label: 'Min points', render: r => num(r.minPoints) }, { key: 'maxPercentOfBill', label: 'Max % of bill' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
// //       actions={manage ? r => <Action label={r.isActive ? 'Deactivate' : 'Activate'} danger={r.isActive} done={() => qc.invalidateQueries()} run={() => api(`/admin/loyalty/redeem-rules/${r.id}`, { method: 'PUT', body: { businessId: r.businessId, minPoints: r.minPoints, maxPercentOfBill: r.maxPercentOfBill, effectiveFrom: r.effectiveFrom, effectiveTo: r.effectiveTo, isActive: !r.isActive } })} /> : undefined} /></div>
// //     {m && <Modal title="Loyalty rule" onClose={() => setM(null)}><Form submit="Save" initial={m === 'setting' ? s : { effectiveFrom: new Date().toISOString() }} fields={forms[m][2] as unknown as Field[]} onSubmit={async v => { await api(forms[m][0], { method: forms[m][1], body: v }); setM(null); qc.invalidateQueries() }} /></Modal>}
// //   </>
// // }

// // // ---------------------------------------------------------------- Odoo and Shopify
// // function Integrations() {
// //   const qc = useQueryClient(); const b = useBusinesses(); const q = useData<any[]>('/admin/integrations'); const manage = can('integrations.manage')
// //   const [m, setM] = useState<{ provider?: 'Odoo' | 'Shopify'; row?: any } | null>(null); const [reveal, setReveal] = useState<any>(null); const [note, setNote] = useState('')
// //   const provider = m?.row?.provider ?? m?.provider
// //   const fields: Field[] = [{ name: 'name', label: 'Name', required: true }, { name: 'businessId', label: 'Business', type: 'select', required: true, options: b.options },
// //     { name: 'baseUrl', label: provider === 'Odoo' ? 'Odoo address (https://company.odoo.com)' : 'Shop address (your-shop.myshopify.com)', required: true },
// //     ...(provider === 'Odoo' ? [{ name: 'database', label: 'Odoo database name', required: true }, { name: 'username', label: 'Integration user login', required: true }] : []),
// //     { name: 'credential', label: provider === 'Odoo' ? 'Odoo API key (empty keeps the saved one)' : 'Admin API access token (empty keeps the saved one)', type: 'password' },
// //     { name: 'webhookSecret', label: provider === 'Odoo' ? 'Shared secret for the webhook (you choose it)' : 'App client secret (signs the webhooks)', type: 'password' },
// //     { name: 'defaultBranchId', label: 'Default branch ID (empty = first active branch)' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
// //   return <div className="card pad">
// //     <div className="actions gap"><h3>Billing systems</h3>{manage && <><button className="primary" onClick={() => setM({ provider: 'Odoo' })}><Plus size={16} />Connect Odoo</button><button className="primary" onClick={() => setM({ provider: 'Shopify' })}><Plus size={16} />Connect Shopify</button></>}</div>
// //     <p className="points-note">Paid orders reach Maskhur by webhook, points are awarded from the product codes, and the member's card level is checked straight away. The POS can also call the API to scan a card and redeem.</p>
// //     {note && <div className="alert good" role="status">{note}</div>}
// //     {reveal && <div className="alert good"><b>{reveal.name}</b>: copy the API key now, it is not shown again.<code className="secret">{reveal.apiKey}</code>Webhook address: <code className="secret">{reveal.webhookUrl}</code><button className="small" onClick={() => setReveal(null)}>Close</button></div>}
// //     <ErrorBox error={q.error} />
// //     <Table rows={q.data ?? []} columns={[{ key: 'name', label: 'Name' }, { key: 'provider', label: 'System' }, { key: 'businessId', label: 'Business', render: r => b.name(r.businessId) }, { key: 'baseUrl', label: 'Address' }, { key: 'apiKeyPrefix', label: 'API key', render: r => <code>{r.apiKeyPrefix}…</code> }, { key: 'lastSyncAt', label: 'Last product sync', render: r => r.lastSyncAt ? `${date(r.lastSyncAt)} · ${r.lastSyncMessage ?? ''}` : '—' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
// //       actions={manage ? r => <>
// //         <button className="small" onClick={() => setM({ row: r })}>Edit</button>
// //         <Action label="Test connection" done={() => { }} run={async () => { const t: any = await api(`/admin/integrations/${r.id}/test`, { method: 'POST' }); setNote(`${r.name}: ${t.message}`) }} />
// //         <Action label="Import products" done={() => qc.invalidateQueries()} run={async () => { const s: any = await api(`/admin/integrations/${r.id}/sync-products`, { method: 'POST' }); setNote(`${r.name}: ${s.message}`) }} />
// //         <Action label="New API key" danger done={() => { }} run={async () => setReveal(await api(`/admin/integrations/${r.id}/rotate-key`, { method: 'POST' }))} />
// //         <button className="small" onClick={() => setNote(`Webhook address for ${r.name}: ${r.webhookUrl}`)}>Webhook address</button></> : undefined} />
// //     {m && <Modal title={`${provider} connection`} onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? {}} submit="Save" onSubmit={async v => {
// //       const body = { ...v, provider }
// //       const r: any = await api(m.row ? `/admin/integrations/${m.row.id}` : '/admin/integrations', { method: m.row ? 'PUT' : 'POST', body })
// //       if (!m.row) setReveal(r); setM(null); qc.invalidateQueries() }} /></Modal>}
// //   </div>
// // }

// import { useEffect, useState } from 'react'
// import { useQueryClient } from '@tanstack/react-query'
// import { Plus } from 'lucide-react'
// import { api } from '../lib/api'
// import { Action, Badge, ErrorBox, Field, Form, Modal, Page, Stat, Table, date, num, useData } from '../lib/ui'
// import { can, useBusinesses } from './resources'
// import { ProductList } from './products'

// type Tab = 'categories' | 'earn' | 'tiers' | 'products' | 'integrations' | 'points'

// /** One card level with its conditions and benefits. Also used on the member page for "where they stand". */
// export function TierCard({ t }: { t: any }) {
//   const cur = t.current, next = t.next
//   return <div className="card pad">
//     <h3>Card level <span className="tier-chip" style={{ background: cur.colorHex }}>{cur.nameEn}</span></h3>
//     {next ? <>
//       <p className="points-note">Next: <b>{next.nameEn}</b> — needs {next.minQualifyingSpend > 0 && <>KWD {num(next.minQualifyingSpend)} spend</>}{next.minQualifyingSpend > 0 && next.minTransactions > 0 && ' and '}{next.minTransactions > 0 && <>{next.minTransactions} purchases</>}{next.qualificationMonths > 0 ? ` within ${next.qualificationMonths} months` : ''}.</p>
//       <div className="progress"><i style={{ width: `${t.progressPercent}%`, background: next.colorHex }} /></div>
//       <p className="points-note">Now: KWD {num(t.qualifyingSpend)} · {t.qualifyingTransactions} purchases ({t.progressPercent}%). Left: KWD {num(t.spendRemaining)} / {t.transactionsRemaining} purchases.</p></>
//       : <p className="points-note">Highest level reached.</p>}
//     {t.history?.length > 0 && <Table columns={[{ key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'fromTier', label: 'From' }, { key: 'toTier', label: 'To' }, { key: 'reason', label: 'Reason' }]} rows={t.history} />}
//   </div>
// }

// export function Loyalty() {
//   const [tab, setTab] = useState<Tab>('categories')
//   const q = useData('/admin/loyalty/rules')
//   const manage = can('loyalty.manage')
//   const tabs: [Tab, string][] = [['categories', 'Categories'], ['earn', 'Earn rules'], ['tiers', 'Card levels'], ['products', 'Products'], ['points', 'Points and redeeming']]
//   if (can('integrations.view')) tabs.push(['integrations', 'Odoo and Shopify'])
//   return <Page title="Loyalty rules" hint={manage ? 'Only a Super Admin can change these. Values must be approved by Finance before production use.' : 'View only. A Super Admin changes loyalty rules.'}>
//     <ErrorBox error={q.error} />
//     <div className="sub-tabs">{tabs.map(([k, label]) => <button key={k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}>{label}</button>)}</div>
//     {tab === 'categories' && <Categories data={q.data} manage={manage} />}
//     {tab === 'earn' && <EarnRules data={q.data} manage={manage} />}
//     {tab === 'tiers' && <Tiers data={q.data} manage={manage} />}
//     {tab === 'products' && <ProductList categories={q.data?.categories ?? []} embedded />}
//     {tab === 'points' && <PointsAndRedeem data={q.data} manage={manage} />}
//     {tab === 'integrations' && <Integrations />}
//   </Page>
// }

// // ---------------------------------------------------------------- categories
// function Categories({ data, manage }: { data: any; manage: boolean }) {
//   const qc = useQueryClient(); const [m, setM] = useState<{ row?: any } | null>(null)
//   const fields: Field[] = [{ name: 'code', label: 'Code (e.g. ACCESSORIES)', required: true }, { name: 'nameEn', label: 'Name (English)', required: true }, { name: 'nameAr', label: 'Name (Arabic)', required: true }, { name: 'codePrefixes', label: 'Product codes that start with (one per line or comma separated, e.g. ACC-)', type: 'textarea' }, { name: 'nameKeywords', label: 'Words in the product name (optional, English or Arabic, e.g. case, charger, كفر)', type: 'textarea' }, { name: 'sortOrder', label: 'Order', type: 'number' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
//   return <div className="card pad"><div className="actions gap"><h3>Product categories</h3>{manage && <button className="primary" onClick={() => setM({})}><Plus size={16} />Create</button>}</div>
//     <p className="points-note">Earn rules are written per category. A product joins a category by its code prefix (for example every code starting ACC- is Accessories), by a word in its name, or by being set by hand in the Products tab. The longest matching prefix wins.</p>
//     <Table rows={data?.categories ?? []} columns={[{ key: 'code', label: 'Code' }, { key: 'nameEn', label: 'Name' }, { key: 'nameAr', label: 'Name (Arabic)' }, { key: 'codePrefixes', label: 'Code starts with', render: r => r.codePrefixes ? <code>{String(r.codePrefixes).split('\n').join(', ')}</code> : '—' }, { key: 'productCount', label: 'Products' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
//       actions={manage ? r => <button className="small" onClick={() => setM({ row: r })}>Edit</button> : undefined} />
//     {m && <Modal title="Category" onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? { sortOrder: 10 }} submit="Save" onSubmit={async v => { await api(m.row ? `/admin/loyalty/categories/${m.row.id}` : '/admin/loyalty/categories', { method: m.row ? 'PUT' : 'POST', body: { ...v, sortOrder: v.sortOrder ?? 0 } }); setM(null); qc.invalidateQueries() }} /></Modal>}
//   </div>
// }

// // ---------------------------------------------------------------- earn rules
// function EarnRules({ data, manage }: { data: any; manage: boolean }) {
//   const qc = useQueryClient(); const b = useBusinesses(); const [m, setM] = useState<{ row?: any } | null>(null)
//   const cats = (data?.categories ?? []).map((c: any) => ({ value: c.id, label: c.nameEn }))
//   const fields: Field[] = [{ name: 'loyaltyCategoryId', label: 'Category (empty = any product without a category)', type: 'select', options: cats }, { name: 'businessId', label: 'Business (empty = all)', type: 'select', options: b.options }, { name: 'pointsPerCurrencyUnit', label: 'Points per KWD', type: 'number', required: true }, { name: 'effectiveFrom', label: 'Effective from', type: 'date', required: true }, { name: 'effectiveTo', label: 'Effective to', type: 'date' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
//   return <div className="card pad"><div className="actions gap"><h3>Earn rules</h3>{manage && <button className="primary" onClick={() => setM({})}><Plus size={16} />Add earn rule</button>}</div>
//     <p className="points-note">A business rule beats an all-business rule, and a category rule beats the fallback. The member's card level multiplier is added on top.</p>
//     <Table rows={data?.earnRules ?? []} columns={[{ key: 'category', label: 'Category', render: r => r.category ?? 'Any (fallback)' }, { key: 'businessId', label: 'Business', render: r => r.businessId ? b.name(r.businessId) : 'All' }, { key: 'pointsPerCurrencyUnit', label: 'Points per KWD' }, { key: 'effectiveFrom', label: 'From', render: r => date(r.effectiveFrom) }, { key: 'effectiveTo', label: 'To', render: r => date(r.effectiveTo) }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
//       actions={manage ? r => <button className="small" onClick={() => setM({ row: r })}>Edit</button> : undefined} />
//     {m && <Modal title="Earn rule" onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? { effectiveFrom: new Date().toISOString() }} submit="Save" onSubmit={async v => { await api(m.row ? `/admin/loyalty/earn-rules/${m.row.id}` : '/admin/loyalty/earn-rules', { method: m.row ? 'PUT' : 'POST', body: v }); setM(null); qc.invalidateQueries() }} /></Modal>}
//   </div>
// }

// // ---------------------------------------------------------------- card levels
// function Tiers({ data, manage }: { data: any; manage: boolean }) {
//   const qc = useQueryClient(); const [m, setM] = useState<any>(null); const [note, setNote] = useState('')
//   const fields = (rank: number): Field[] => [{ name: 'nameEn', label: 'Name (English)', required: true }, { name: 'nameAr', label: 'Name (Arabic)', required: true }, { name: 'colorHex', label: 'Card colour (#RRGGBB)', required: true },
//     ...(rank > 1 ? [{ name: 'minQualifyingSpend', label: 'Spend needed (KWD)', type: 'number' as const }, { name: 'minTransactions', label: 'Purchases needed', type: 'number' as const }, { name: 'qualificationMonths', label: 'Counted over (months, 0 = since joining)', type: 'number' as const }] : []),
//     { name: 'earnMultiplier', label: 'Points multiplier (1.25 = 25% more)', type: 'number', required: true }, { name: 'redeemBonusPercent', label: 'Extra % of bill payable with points', type: 'number' }, { name: 'upgradeBonusPoints', label: 'Bonus points on reaching this level', type: 'number' },
//     { name: 'benefitsEn', label: 'Benefits shown to members (English, one per line)', type: 'textarea' }, { name: 'benefitsAr', label: 'Benefits (Arabic)', type: 'textarea' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
//   return <>
//     {note && <div className="alert good" role="status">{note}</div>}
//     <p className="points-note">Members start on Blue and move up automatically, one level at a time, as soon as a purchase makes them meet the next level's condition. They are never moved down.</p>
//     {manage && <div className="actions gap"><Action label="Apply to existing members" done={() => qc.invalidateQueries()} run={async () => { const r: any = await api('/admin/loyalty/tiers/reevaluate', { method: 'POST' }); setNote(`${r?.moved ?? 0} members moved up.`) }} /></div>}
//     <div className="tiers">{(data?.tiers ?? []).map((t: any) => <div className="tier-card" key={t.id}>
//       <header style={{ background: t.colorHex }}><b>{t.nameEn}</b><span>×{t.earnMultiplier} points</span></header>
//       <div className="body">
//         <span>{t.rank === 1 ? 'Every new member starts here' : <>Needs {t.minQualifyingSpend > 0 ? `KWD ${num(t.minQualifyingSpend)}` : ''}{t.minQualifyingSpend > 0 && t.minTransactions > 0 ? ' and ' : ''}{t.minTransactions > 0 ? `${t.minTransactions} purchases` : ''}</>}</span>
//         {t.rank > 1 && <small>{t.qualificationMonths > 0 ? `Counted over the last ${t.qualificationMonths} months` : 'Counted since joining'}</small>}
//         <span>Pay up to +{t.redeemBonusPercent}% more of the bill with points</span>
//         <span>Welcome bonus: {num(t.upgradeBonusPoints)} points</span>
//         {t.benefitsEn && <pre>{t.benefitsEn}</pre>}
//         {!t.isActive && <Badge value={false} />}
//       </div>
//       {manage && <footer><button className="small" onClick={() => setM(t)}>Edit</button></footer>}</div>)}</div>
//     {m && <Modal title={`${m.nameEn} level`} onClose={() => setM(null)}><Form fields={fields(m.rank)} initial={m} submit="Save" onSubmit={async v => { await api(`/admin/loyalty/tiers/${m.id}`, { method: 'PUT', body: { ...v, minQualifyingSpend: v.minQualifyingSpend ?? 0, minTransactions: v.minTransactions ?? 0, qualificationMonths: v.qualificationMonths ?? 0, redeemBonusPercent: v.redeemBonusPercent ?? 0, upgradeBonusPoints: v.upgradeBonusPoints ?? 0 } }); setM(null); qc.invalidateQueries() }} /></Modal>}
//   </>
// }

// // ---------------------------------------------------------------- point value and redeem rules
// function PointsAndRedeem({ data, manage }: { data: any; manage: boolean }) {
//   const qc = useQueryClient(); const b = useBusinesses(); const [m, setM] = useState<'setting' | 'redeem' | null>(null)
//   const s = data?.pointSetting
//   const common: Field[] = [{ name: 'businessId', label: 'Business (empty = all)', type: 'select', options: b.options }, { name: 'effectiveFrom', label: 'Effective from', type: 'date', required: true }, { name: 'effectiveTo', label: 'Effective to', type: 'date' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
//   const forms = { setting: ['/admin/loyalty/point-settings', 'PUT', [{ name: 'pointValue', label: 'Value of 1 point (KWD)', type: 'number', required: true }, { name: 'pendingDays', label: 'Pending days (0 = usable at once)', type: 'number', required: true }, { name: 'expiryMonths', label: 'Expiry (months)', type: 'number', required: true }, { name: 'effectiveFrom', label: 'Effective from', type: 'date', required: true }]],
//     redeem: ['/admin/loyalty/redeem-rules', 'POST', [{ name: 'minPoints', label: 'Minimum points', type: 'number', required: true }, { name: 'maxPercentOfBill', label: 'Max % of bill (before the level bonus)', type: 'number', required: true }, ...common]] } as const
//   return <>
//     {s && <div className="grid"><Stat label="Value of 1 point" value={`KWD ${s.pointValue}`} /><Stat label="Pending period" value={`${s.pendingDays} days`} /><Stat label="Expiry" value={`${s.expiryMonths} months`} /></div>}
//     {manage && <div className="actions gap"><button onClick={() => setM('setting')}>Edit point settings</button><button onClick={() => setM('redeem')}>Add redeem rule</button></div>}
//     <div className="card pad"><h3>Redeem rules</h3><Table rows={data?.redeemRules ?? []} columns={[{ key: 'businessId', label: 'Business', render: r => r.businessId ? b.name(r.businessId) : 'All' }, { key: 'minPoints', label: 'Min points', render: r => num(r.minPoints) }, { key: 'maxPercentOfBill', label: 'Max % of bill' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
//       actions={manage ? r => <Action label={r.isActive ? 'Deactivate' : 'Activate'} danger={r.isActive} done={() => qc.invalidateQueries()} run={() => api(`/admin/loyalty/redeem-rules/${r.id}`, { method: 'PUT', body: { businessId: r.businessId, minPoints: r.minPoints, maxPercentOfBill: r.maxPercentOfBill, effectiveFrom: r.effectiveFrom, effectiveTo: r.effectiveTo, isActive: !r.isActive } })} /> : undefined} /></div>
//     {m && <Modal title="Loyalty rule" onClose={() => setM(null)}><Form submit="Save" initial={m === 'setting' ? s : { effectiveFrom: new Date().toISOString() }} fields={forms[m][2] as unknown as Field[]} onSubmit={async v => { await api(forms[m][0], { method: forms[m][1], body: v }); setM(null); qc.invalidateQueries() }} /></Modal>}
//   </>
// }

// // ---------------------------------------------------------------- Odoo and Shopify
// function Integrations() {
//   const qc = useQueryClient(); const b = useBusinesses(); const q = useData<any[]>('/admin/integrations'); const manage = can('integrations.manage')
//   const [m, setM] = useState<{ provider?: 'Odoo' | 'Shopify'; row?: any } | null>(null); const [reveal, setReveal] = useState<any>(null); const [note, setNote] = useState(''); const [shops, setShops] = useState<any>(null)
//   const provider = m?.row?.provider ?? m?.provider
//   const fields: Field[] = [{ name: 'name', label: 'Name', required: true }, { name: 'businessId', label: 'Business', type: 'select', required: true, options: b.options },
//     { name: 'baseUrl', label: provider === 'Odoo' ? 'Odoo address (https://company.odoo.com)' : 'Shop address (your-shop.myshopify.com)', required: true },
//     ...(provider === 'Odoo' ? [{ name: 'database', label: 'Odoo database name', required: true }, { name: 'username', label: 'Integration user login', required: true }] : []),
//     { name: 'credential', label: provider === 'Odoo' ? 'Odoo API key (empty keeps the saved one)' : 'Admin API access token (empty keeps the saved one)', type: 'password' },
//     { name: 'webhookSecret', label: provider === 'Odoo' ? 'Shared secret for the webhook (you choose it)' : 'App client secret (signs the webhooks)', type: 'password' },
//     { name: 'defaultBranchId', label: 'Default branch ID (empty = first active branch)' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
//   return <div className="card pad">
//     <div className="actions gap"><h3>Billing systems</h3>{manage && <><button className="primary" onClick={() => setM({ provider: 'Odoo' })}><Plus size={16} />Connect Odoo</button><button className="primary" onClick={() => setM({ provider: 'Shopify' })}><Plus size={16} />Connect Shopify</button></>}</div>
//     <p className="points-note">Paid orders reach Maskhur by webhook, points are awarded from the product codes, and the member's card level is checked straight away. The POS can also call the API to scan a card and redeem.</p>
//     {note && <div className="alert good" role="status">{note}</div>}
//     {reveal && <div className="alert good"><b>{reveal.name}</b>: copy the API key now, it is not shown again.<code className="secret">{reveal.apiKey}</code>Webhook address: <code className="secret">{reveal.webhookUrl}</code><button className="small" onClick={() => setReveal(null)}>Close</button></div>}
//     <ErrorBox error={q.error} />
//     <Table rows={q.data ?? []} columns={[{ key: 'name', label: 'Name' }, { key: 'provider', label: 'System' }, { key: 'businessId', label: 'Business', render: r => b.name(r.businessId) }, { key: 'baseUrl', label: 'Address' }, { key: 'apiKeyPrefix', label: 'API key', render: r => <code>{r.apiKeyPrefix}…</code> }, { key: 'lastSyncAt', label: 'Last product sync', render: r => r.lastSyncAt ? `${date(r.lastSyncAt)} · ${r.lastSyncMessage ?? ''}` : '—' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
//       actions={manage ? r => <>
//         <button className="small" onClick={() => setM({ row: r })}>Edit</button>
//         <Action label="Test connection" done={() => { }} run={async () => { const t: any = await api(`/admin/integrations/${r.id}/test`, { method: 'POST' }); setNote(`${r.name}: ${t.message}`) }} />
//         <Action label="Import products" done={() => qc.invalidateQueries()} run={async () => { const s: any = await api(`/admin/integrations/${r.id}/sync-products`, { method: 'POST' }); setNote(`${r.name}: ${s.message}`) }} />
//         {r.provider === 'Odoo' && <button className="small" onClick={() => setShops(r)}>Shops</button>}
//         <Action label="New API key" danger done={() => { }} run={async () => setReveal(await api(`/admin/integrations/${r.id}/rotate-key`, { method: 'POST' }))} />
//         <button className="small" onClick={() => setNote(`Webhook address for ${r.name}: ${r.webhookUrl}`)}>Webhook address</button></> : undefined} />
//     {shops && <ShopsModal integration={shops} businesses={b} onClose={() => setShops(null)} />}
//     {m && <Modal title={`${provider} connection`} onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? {}} submit="Save" onSubmit={async v => {
//       const body = { ...v, provider }
//       const r: any = await api(m.row ? `/admin/integrations/${m.row.id}` : '/admin/integrations', { method: m.row ? 'PUT' : 'POST', body })
//       if (!m.row) setReveal(r); setM(null); qc.invalidateQueries() }} /></Modal>}
//   </div>
// }

// /** One Odoo for several businesses: each Odoo shop is mapped to the Maskhur business and branch it belongs to. */
// function ShopsModal({ integration, businesses, onClose }: { integration: any; businesses: { options: { value: string; label: string }[] }; onClose: () => void }) {
//   const [rows, setRows] = useState<any[] | null>(null); const [branches, setBranches] = useState<Record<string, any[]>>({})
//   const [err, setErr] = useState(''); const [ok, setOk] = useState(''); const [busy, setBusy] = useState(false)
//   const loadBranches = async (businessId: string) => {
//     if (!businessId) return
//     try {
//       const r: any = await api(`/businesses/${businessId}/branches`)
//       const list = Array.isArray(r) ? r : r?.items ?? []
//       setBranches(p => ({ ...p, [businessId]: list }))
//     } catch (e) { setErr((e as Error).message) }
//   }
//   const pull = async () => {
//     setBusy(true); setErr(''); setOk('')
//     try {
//       const r: any[] = await api(`/admin/integrations/${integration.id}/shops/fetch`, { method: 'POST' })
//       setRows(r)
//       await Promise.all(Array.from(new Set(r.map(x => x.businessId).filter(Boolean))).map(x => loadBranches(x as string)))
//     } catch (e) { setErr((e as Error).message) } finally { setBusy(false) }
//   }
//   useEffect(() => { pull() }, [])
//   const set = (i: number, patch: any) => setRows(rs => (rs ?? []).map((x, k) => k === i ? { ...x, ...patch } : x))
//   const save = async () => {
//     setBusy(true); setErr(''); setOk('')
//     try { await api(`/admin/integrations/${integration.id}/shops`, { method: 'PUT', body: { shops: rows } }); setOk('Saved. Sales from these shops now go to the chosen business and branch. Run "Import products" again to fill each business with its own products.') }
//     catch (e) { setErr((e as Error).message) } finally { setBusy(false) }
//   }
//   const mapped = (rows ?? []).filter(r => r.businessId && r.branchId).length
//   return <Modal title={`Shops of ${integration.name}`} onClose={onClose}>
//     <p className="points-note">Use this when one Odoo serves several businesses and branches. Choose, for each Odoo shop, its Maskhur business and branch. A shop that is not chosen is skipped: its sales earn no points until it is mapped.</p>
//     {err && <div className="alert bad" role="alert">{err}</div>}
//     {ok && <div className="alert good" role="status">{ok}</div>}
//     {rows === null && !err && <p>Reading the shops from Odoo...</p>}
//     {rows !== null && rows.length === 0 && <p>Odoo has no POS shops for this user.</p>}
//     {rows !== null && rows.length > 0 && <div className="table-wrap"><table><thead><tr><th>Odoo shop</th><th>Odoo company</th><th>Business</th><th>Branch</th></tr></thead><tbody>
//       {rows.map((r, i) => <tr key={r.externalId}>
//         <td>{r.externalName}</td><td>{r.externalCompanyName ?? '-'}</td>
//         <td><select value={r.businessId ?? ''} onChange={e => { const v = e.target.value; set(i, { businessId: v || null, branchId: null }); if (v) loadBranches(v) }}>
//           <option value="">Not mapped</option>{businesses.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select></td>
//         <td><select value={r.branchId ?? ''} disabled={!r.businessId} onChange={e => set(i, { branchId: e.target.value || null })}>
//           <option value="">{r.businessId ? 'Choose branch' : '-'}</option>{(branches[r.businessId] ?? []).map((x: any) => <option key={x.id} value={x.id}>{x.name}</option>)}</select></td>
//       </tr>)}</tbody></table></div>}
//     <div className="actions gap" style={{ marginTop: 12 }}>
//       <button className="primary" disabled={busy || !rows} onClick={save}>Save ({mapped} of {rows?.length ?? 0} mapped)</button>
//       <button disabled={busy} onClick={pull}>Read shops from Odoo again</button><button onClick={onClose}>Close</button></div>
//   </Modal>
// }

import { useEffect, useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { Plus } from 'lucide-react'
import { api } from '../lib/api'
import { Action, Badge, DataList, ErrorBox, Field, Form, Modal, Page, Stat, Table, date, num, useData } from '../lib/ui'
import { can, useBusinesses } from './resources'
import { ProductList } from './products'

type Tab = 'categories' | 'earn' | 'tiers' | 'products' | 'integrations' | 'points' | 'rewards'

/** One card level with its conditions and benefits. Also used on the member page for "where they stand". */
export function TierCard({ t }: { t: any }) {
  const cur = t.current, next = t.next
  return <div className="card pad">
    <h3>Card level <span className="tier-chip" style={{ background: cur.colorHex }}>{cur.nameEn}</span></h3>
    {next ? <>
      <p className="points-note">Next: <b>{next.nameEn}</b> — needs {next.minQualifyingSpend > 0 && <>KWD {num(next.minQualifyingSpend)} spend</>}{next.minQualifyingSpend > 0 && next.minTransactions > 0 && ' and '}{next.minTransactions > 0 && <>{next.minTransactions} purchases</>}{next.qualificationMonths > 0 ? ` within ${next.qualificationMonths} months` : ''}.</p>
      <div className="progress"><i style={{ width: `${t.progressPercent}%`, background: next.colorHex }} /></div>
      <p className="points-note">Now: KWD {num(t.qualifyingSpend)} · {t.qualifyingTransactions} purchases ({t.progressPercent}%). Left: KWD {num(t.spendRemaining)} / {t.transactionsRemaining} purchases.</p></>
      : <p className="points-note">Highest level reached.</p>}
    {t.history?.length > 0 && <Table columns={[{ key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'fromTier', label: 'From' }, { key: 'toTier', label: 'To' }, { key: 'reason', label: 'Reason' }]} rows={t.history} />}
  </div>
}

export function Loyalty() {
  const [tab, setTab] = useState<Tab>('categories')
  const q = useData('/admin/loyalty/rules')
  const manage = can('loyalty.manage')
  const tabs: [Tab, string][] = [['categories', 'Categories'], ['earn', 'Earn rules'], ['tiers', 'Card levels'], ['products', 'Products'], ['points', 'Points and redeeming'], ['rewards', 'Rewards and coupons']]
  if (can('integrations.view')) tabs.push(['integrations', 'Odoo and Shopify'])
  return <Page title="Loyalty rules" hint={manage ? 'Only a Super Admin can change these. Values must be approved by Finance before production use.' : 'View only. A Super Admin changes loyalty rules.'}>
    <ErrorBox error={q.error} />
    <div className="sub-tabs">{tabs.map(([k, label]) => <button key={k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}>{label}</button>)}</div>
    {tab === 'categories' && <Categories data={q.data} manage={manage} />}
    {tab === 'earn' && <EarnRules data={q.data} manage={manage} />}
    {tab === 'tiers' && <Tiers data={q.data} manage={manage} />}
    {tab === 'products' && <ProductList categories={q.data?.categories ?? []} embedded />}
    {tab === 'points' && <PointsAndRedeem data={q.data} manage={manage} />}
    {tab === 'integrations' && <Integrations />}
    {tab === 'rewards' && <RewardsAndCoupons manage={manage} />}
  </Page>
}

// ---------------------------------------------------------------- categories
function Categories({ data, manage }: { data: any; manage: boolean }) {
  const qc = useQueryClient(); const [m, setM] = useState<{ row?: any } | null>(null)
  const fields: Field[] = [{ name: 'code', label: 'Code (e.g. ACCESSORIES)', required: true }, { name: 'nameEn', label: 'Name (English)', required: true }, { name: 'nameAr', label: 'Name (Arabic)', required: true }, { name: 'codePrefixes', label: 'Product codes that start with (one per line or comma separated, e.g. ACC-)', type: 'textarea' }, { name: 'nameKeywords', label: 'Words in the product name (optional, English or Arabic, e.g. case, charger, كفر)', type: 'textarea' }, { name: 'sortOrder', label: 'Order', type: 'number' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
  return <div className="card pad"><div className="actions gap"><h3>Product categories</h3>{manage && <button className="primary" onClick={() => setM({})}><Plus size={16} />Create</button>}</div>
    <p className="points-note">Earn rules are written per category. A product joins a category by its code prefix (for example every code starting ACC- is Accessories), by a word in its name, or by being set by hand in the Products tab. The longest matching prefix wins.</p>
    <Table rows={data?.categories ?? []} columns={[{ key: 'code', label: 'Code' }, { key: 'nameEn', label: 'Name' }, { key: 'nameAr', label: 'Name (Arabic)' }, { key: 'codePrefixes', label: 'Code starts with', render: r => r.codePrefixes ? <code>{String(r.codePrefixes).split('\n').join(', ')}</code> : '—' }, { key: 'productCount', label: 'Products' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
      actions={manage ? r => <button className="small" onClick={() => setM({ row: r })}>Edit</button> : undefined} />
    {m && <Modal title="Category" onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? { sortOrder: 10 }} submit="Save" onSubmit={async v => { await api(m.row ? `/admin/loyalty/categories/${m.row.id}` : '/admin/loyalty/categories', { method: m.row ? 'PUT' : 'POST', body: { ...v, sortOrder: v.sortOrder ?? 0 } }); setM(null); qc.invalidateQueries() }} /></Modal>}
  </div>
}

// ---------------------------------------------------------------- earn rules
function EarnRules({ data, manage }: { data: any; manage: boolean }) {
  const qc = useQueryClient(); const b = useBusinesses(); const [m, setM] = useState<{ row?: any } | null>(null)
  const cats = (data?.categories ?? []).map((c: any) => ({ value: c.id, label: c.nameEn }))
  const fields: Field[] = [{ name: 'loyaltyCategoryId', label: 'Category (empty = any product without a category)', type: 'select', options: cats }, { name: 'businessId', label: 'Business (empty = all)', type: 'select', options: b.options }, { name: 'pointsPerCurrencyUnit', label: 'Points per KWD', type: 'number', required: true }, { name: 'effectiveFrom', label: 'Effective from', type: 'date', required: true }, { name: 'effectiveTo', label: 'Effective to', type: 'date' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
  return <div className="card pad"><div className="actions gap"><h3>Earn rules</h3>{manage && <button className="primary" onClick={() => setM({})}><Plus size={16} />Add earn rule</button>}</div>
    <p className="points-note">A business rule beats an all-business rule, and a category rule beats the fallback. The member's card level multiplier is added on top.</p>
    <Table rows={data?.earnRules ?? []} columns={[{ key: 'category', label: 'Category', render: r => r.category ?? 'Any (fallback)' }, { key: 'businessId', label: 'Business', render: r => r.businessId ? b.name(r.businessId) : 'All' }, { key: 'pointsPerCurrencyUnit', label: 'Points per KWD' }, { key: 'effectiveFrom', label: 'From', render: r => date(r.effectiveFrom) }, { key: 'effectiveTo', label: 'To', render: r => date(r.effectiveTo) }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
      actions={manage ? r => <button className="small" onClick={() => setM({ row: r })}>Edit</button> : undefined} />
    {m && <Modal title="Earn rule" onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? { effectiveFrom: new Date().toISOString() }} submit="Save" onSubmit={async v => { await api(m.row ? `/admin/loyalty/earn-rules/${m.row.id}` : '/admin/loyalty/earn-rules', { method: m.row ? 'PUT' : 'POST', body: v }); setM(null); qc.invalidateQueries() }} /></Modal>}
  </div>
}

// ---------------------------------------------------------------- card levels
function Tiers({ data, manage }: { data: any; manage: boolean }) {
  const qc = useQueryClient(); const [m, setM] = useState<any>(null); const [note, setNote] = useState('')
  const fields = (rank: number): Field[] => [{ name: 'nameEn', label: 'Name (English)', required: true }, { name: 'nameAr', label: 'Name (Arabic)', required: true }, { name: 'colorHex', label: 'Card colour (#RRGGBB)', required: true },
    ...(rank > 1 ? [{ name: 'minQualifyingSpend', label: 'Spend needed (KWD)', type: 'number' as const }, { name: 'minTransactions', label: 'Purchases needed', type: 'number' as const }, { name: 'qualificationMonths', label: 'Counted over (months, 0 = since joining)', type: 'number' as const }] : []),
    { name: 'earnMultiplier', label: 'Points multiplier (1.25 = 25% more)', type: 'number', required: true }, { name: 'redeemBonusPercent', label: 'Extra % of bill payable with points', type: 'number' }, { name: 'upgradeBonusPoints', label: 'Bonus points on reaching this level', type: 'number' },
    { name: 'benefitsEn', label: 'Benefits shown to members (English, one per line)', type: 'textarea' }, { name: 'benefitsAr', label: 'Benefits (Arabic)', type: 'textarea' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
  return <>
    {note && <div className="alert good" role="status">{note}</div>}
    <p className="points-note">Members start on Blue and move up automatically, one level at a time, as soon as a purchase makes them meet the next level's condition. They are never moved down.</p>
    {manage && <div className="actions gap"><Action label="Apply to existing members" done={() => qc.invalidateQueries()} run={async () => { const r: any = await api('/admin/loyalty/tiers/reevaluate', { method: 'POST' }); setNote(`${r?.moved ?? 0} members moved up.`) }} /></div>}
    <div className="tiers">{(data?.tiers ?? []).map((t: any) => <div className="tier-card" key={t.id}>
      <header style={{ background: t.colorHex }}><b>{t.nameEn}</b><span>×{t.earnMultiplier} points</span></header>
      <div className="body">
        <span>{t.rank === 1 ? 'Every new member starts here' : <>Needs {t.minQualifyingSpend > 0 ? `KWD ${num(t.minQualifyingSpend)}` : ''}{t.minQualifyingSpend > 0 && t.minTransactions > 0 ? ' and ' : ''}{t.minTransactions > 0 ? `${t.minTransactions} purchases` : ''}</>}</span>
        {t.rank > 1 && <small>{t.qualificationMonths > 0 ? `Counted over the last ${t.qualificationMonths} months` : 'Counted since joining'}</small>}
        <span>Pay up to +{t.redeemBonusPercent}% more of the bill with points</span>
        <span>Welcome bonus: {num(t.upgradeBonusPoints)} points</span>
        {t.benefitsEn && <pre>{t.benefitsEn}</pre>}
        {!t.isActive && <Badge value={false} />}
      </div>
      {manage && <footer><button className="small" onClick={() => setM(t)}>Edit</button></footer>}</div>)}</div>
    {m && <Modal title={`${m.nameEn} level`} onClose={() => setM(null)}><Form fields={fields(m.rank)} initial={m} submit="Save" onSubmit={async v => { await api(`/admin/loyalty/tiers/${m.id}`, { method: 'PUT', body: { ...v, minQualifyingSpend: v.minQualifyingSpend ?? 0, minTransactions: v.minTransactions ?? 0, qualificationMonths: v.qualificationMonths ?? 0, redeemBonusPercent: v.redeemBonusPercent ?? 0, upgradeBonusPoints: v.upgradeBonusPoints ?? 0 } }); setM(null); qc.invalidateQueries() }} /></Modal>}
  </>
}

// ---------------------------------------------------------------- point value and redeem rules
function PointsAndRedeem({ data, manage }: { data: any; manage: boolean }) {
  const qc = useQueryClient(); const b = useBusinesses(); const [m, setM] = useState<'setting' | 'redeem' | null>(null)
  const s = data?.pointSetting
  const common: Field[] = [{ name: 'businessId', label: 'Business (empty = all)', type: 'select', options: b.options }, { name: 'effectiveFrom', label: 'Effective from', type: 'date', required: true }, { name: 'effectiveTo', label: 'Effective to', type: 'date' }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
  const forms = { setting: ['/admin/loyalty/point-settings', 'PUT', [{ name: 'pointValue', label: 'Value of 1 point (KWD)', type: 'number', required: true }, { name: 'pendingDays', label: 'Pending days (0 = usable at once)', type: 'number', required: true }, { name: 'expiryMonths', label: 'Expiry (months)', type: 'number', required: true }, { name: 'effectiveFrom', label: 'Effective from', type: 'date', required: true }]],
    redeem: ['/admin/loyalty/redeem-rules', 'POST', [{ name: 'minPoints', label: 'Minimum points', type: 'number', required: true }, { name: 'maxPercentOfBill', label: 'Max % of bill (before the level bonus)', type: 'number', required: true }, ...common]] } as const
  return <>
    {s && <div className="grid"><Stat label="Value of 1 point" value={`KWD ${s.pointValue}`} /><Stat label="Pending period" value={`${s.pendingDays} days`} /><Stat label="Expiry" value={`${s.expiryMonths} months`} /></div>}
    {manage && <div className="actions gap"><button onClick={() => setM('setting')}>Edit point settings</button><button onClick={() => setM('redeem')}>Add redeem rule</button></div>}
    <div className="card pad"><h3>Redeem rules</h3><Table rows={data?.redeemRules ?? []} columns={[{ key: 'businessId', label: 'Business', render: r => r.businessId ? b.name(r.businessId) : 'All' }, { key: 'minPoints', label: 'Min points', render: r => num(r.minPoints) }, { key: 'maxPercentOfBill', label: 'Max % of bill' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
      actions={manage ? r => <Action label={r.isActive ? 'Deactivate' : 'Activate'} danger={r.isActive} done={() => qc.invalidateQueries()} run={() => api(`/admin/loyalty/redeem-rules/${r.id}`, { method: 'PUT', body: { businessId: r.businessId, minPoints: r.minPoints, maxPercentOfBill: r.maxPercentOfBill, effectiveFrom: r.effectiveFrom, effectiveTo: r.effectiveTo, isActive: !r.isActive } })} /> : undefined} /></div>
    {m && <Modal title="Loyalty rule" onClose={() => setM(null)}><Form submit="Save" initial={m === 'setting' ? s : { effectiveFrom: new Date().toISOString() }} fields={forms[m][2] as unknown as Field[]} onSubmit={async v => { await api(forms[m][0], { method: forms[m][1], body: v }); setM(null); qc.invalidateQueries() }} /></Modal>}
  </>
}

// ---------------------------------------------------------------- Odoo and Shopify
function Integrations() {
  const qc = useQueryClient(); const b = useBusinesses(); const q = useData<any[]>('/admin/integrations'); const manage = can('integrations.manage')
  const [m, setM] = useState<{ provider?: 'Odoo' | 'Shopify'; row?: any } | null>(null); const [reveal, setReveal] = useState<any>(null); const [note, setNote] = useState(''); const [shops, setShops] = useState<any>(null)
  const provider = m?.row?.provider ?? m?.provider
  const fields: Field[] = [{ name: 'name', label: 'Name', required: true }, { name: 'businessId', label: 'Business', type: 'select', required: true, options: b.options },
    { name: 'baseUrl', label: provider === 'Odoo' ? 'Odoo address (https://company.odoo.com)' : 'Shop address (your-shop.myshopify.com)', required: true },
    ...(provider === 'Odoo' ? [{ name: 'database', label: 'Odoo database name', required: true }, { name: 'username', label: 'Integration user login', required: true }] : []),
    { name: 'credential', label: provider === 'Odoo' ? 'Odoo API key (empty keeps the saved one)' : 'Admin API access token (empty keeps the saved one)', type: 'password' },
    { name: 'webhookSecret', label: provider === 'Odoo' ? 'Shared secret for the webhook (you choose it)' : 'App client secret (signs the webhooks)', type: 'password' },
    { name: 'defaultBranchId', label: 'Default branch ID (empty = first active branch)' }, { name: 'isActive', label: 'Active', type: 'checkbox' }, { name: 'autoSyncDisabled', label: 'Stop the automatic product import for this connection', type: 'checkbox' }]
  return <div className="card pad">
    <div className="actions gap"><h3>Billing systems</h3>{manage && <><button className="primary" onClick={() => setM({ provider: 'Odoo' })}><Plus size={16} />Connect Odoo</button><button className="primary" onClick={() => setM({ provider: 'Shopify' })}><Plus size={16} />Connect Shopify</button></>}</div>
    <p className="points-note">Paid orders reach Maskhur by webhook, points are awarded from the product codes, and the member's card level is checked straight away. The POS can also call the API to scan a card and redeem.</p>
    {note && <div className="alert good" role="status">{note}</div>}
    {reveal && <div className="alert good"><b>{reveal.name}</b>: copy the API key now, it is not shown again.<code className="secret">{reveal.apiKey}</code>Webhook address: <code className="secret">{reveal.webhookUrl}</code><button className="small" onClick={() => setReveal(null)}>Close</button></div>}
    <ErrorBox error={q.error} />
    <Table rows={q.data ?? []} columns={[{ key: 'name', label: 'Name' }, { key: 'provider', label: 'System' }, { key: 'businessId', label: 'Business', render: r => b.name(r.businessId) }, { key: 'baseUrl', label: 'Address' }, { key: 'apiKeyPrefix', label: 'API key', render: r => <code>{r.apiKeyPrefix}…</code> }, { key: 'lastSyncAt', label: 'Last product sync', render: r => r.lastSyncAt ? `${date(r.lastSyncAt)} · ${r.lastSyncMessage ?? ''}` : '—' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
      actions={manage ? r => <>
        <button className="small" onClick={() => setM({ row: r })}>Edit</button>
        <Action label="Test connection" done={() => { }} run={async () => { const t: any = await api(`/admin/integrations/${r.id}/test`, { method: 'POST' }); setNote(`${r.name}: ${t.message}`) }} />
        <Action label="Import products" done={() => qc.invalidateQueries()} run={async () => { const s: any = await api(`/admin/integrations/${r.id}/sync-products`, { method: 'POST' }); setNote(`${r.name}: ${s.message}`) }} />
        {r.provider === 'Odoo' && <button className="small" onClick={() => setShops(r)}>Shops</button>}
        <Action label="New API key" danger done={() => { }} run={async () => setReveal(await api(`/admin/integrations/${r.id}/rotate-key`, { method: 'POST' }))} />
        <button className="small" onClick={() => setNote(`Webhook address for ${r.name}: ${r.webhookUrl}`)}>Webhook address</button></> : undefined} />
    {shops && <ShopsModal integration={shops} businesses={b} onClose={() => setShops(null)} />}
    {m && <Modal title={`${provider} connection`} onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? {}} submit="Save" onSubmit={async v => {
      const body = { ...v, provider }
      const r: any = await api(m.row ? `/admin/integrations/${m.row.id}` : '/admin/integrations', { method: m.row ? 'PUT' : 'POST', body })
      if (!m.row) setReveal(r); setM(null); qc.invalidateQueries() }} /></Modal>}
  </div>
}

/** One Odoo for several businesses: each Odoo shop is mapped to the Maskhur business and branch it belongs to. */
function ShopsModal({ integration, businesses, onClose }: { integration: any; businesses: { options: { value: string; label: string }[] }; onClose: () => void }) {
  const [rows, setRows] = useState<any[] | null>(null); const [branches, setBranches] = useState<Record<string, any[]>>({})
  const [err, setErr] = useState(''); const [ok, setOk] = useState(''); const [busy, setBusy] = useState(false)
  const loadBranches = async (businessId: string) => {
    if (!businessId) return
    try {
      const r: any = await api(`/businesses/${businessId}/branches`)
      const list = Array.isArray(r) ? r : r?.items ?? []
      setBranches(p => ({ ...p, [businessId]: list }))
    } catch (e) { setErr((e as Error).message) }
  }
  const pull = async () => {
    setBusy(true); setErr(''); setOk('')
    try {
      const r: any[] = await api(`/admin/integrations/${integration.id}/shops/fetch`, { method: 'POST' })
      setRows(r)
      await Promise.all(Array.from(new Set(r.map(x => x.businessId).filter(Boolean))).map(x => loadBranches(x as string)))
    } catch (e) { setErr((e as Error).message) } finally { setBusy(false) }
  }
  useEffect(() => { pull() }, [])
  const set = (i: number, patch: any) => setRows(rs => (rs ?? []).map((x, k) => k === i ? { ...x, ...patch } : x))
  const save = async () => {
    setBusy(true); setErr(''); setOk('')
    try { await api(`/admin/integrations/${integration.id}/shops`, { method: 'PUT', body: { shops: rows } }); setOk('Saved. Sales from these shops now go to the chosen business and branch. Run "Import products" again to fill each business with its own products.') }
    catch (e) { setErr((e as Error).message) } finally { setBusy(false) }
  }
  const mapped = (rows ?? []).filter(r => r.businessId && r.branchId).length
  return <Modal title={`Shops of ${integration.name}`} onClose={onClose}>
    <p className="points-note">Use this when one Odoo serves several businesses and branches. Choose, for each Odoo shop, its Maskhur business and branch. A shop that is not chosen is skipped: its sales earn no points until it is mapped.</p>
    {err && <div className="alert bad" role="alert">{err}</div>}
    {ok && <div className="alert good" role="status">{ok}</div>}
    {rows === null && !err && <p>Reading the shops from Odoo...</p>}
    {rows !== null && rows.length === 0 && <p>Odoo has no POS shops for this user.</p>}
    {rows !== null && rows.length > 0 && <div className="table-wrap"><table><thead><tr><th>Odoo shop</th><th>Odoo company</th><th>Business</th><th>Branch</th></tr></thead><tbody>
      {rows.map((r, i) => <tr key={r.externalId}>
        <td>{r.externalName}</td><td>{r.externalCompanyName ?? '-'}</td>
        <td><select value={r.businessId ?? ''} onChange={e => { const v = e.target.value; set(i, { businessId: v || null, branchId: null }); if (v) loadBranches(v) }}>
          <option value="">Not mapped</option>{businesses.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select></td>
        <td><select value={r.branchId ?? ''} disabled={!r.businessId} onChange={e => set(i, { branchId: e.target.value || null })}>
          <option value="">{r.businessId ? 'Choose branch' : '-'}</option>{(branches[r.businessId] ?? []).map((x: any) => <option key={x.id} value={x.id}>{x.name}</option>)}</select></td>
      </tr>)}</tbody></table></div>}
    <div className="actions gap" style={{ marginTop: 12 }}>
      <button className="primary" disabled={busy || !rows} onClick={save}>Save ({mapped} of {rows?.length ?? 0} mapped)</button>
      <button disabled={busy} onClick={pull}>Read shops from Odoo again</button><button onClick={onClose}>Close</button></div>
  </Modal>
}

// ---------------------------------------------------------------- rewards and coupons
/** What members can buy with points (set here), and the coupon codes that were made from them. */
function RewardsAndCoupons({ manage }: { manage: boolean }) {
  const qc = useQueryClient(); const b = useBusinesses(); const q = useData<any[]>('/admin/rewards'); const [m, setM] = useState<{ row?: any } | null>(null); const [note, setNote] = useState('')
  const fields: Field[] = [
    { name: 'businessId', label: 'Business', type: 'select', required: true, options: b.options },
    { name: 'name', label: 'Name shown to the customer (for example: 1 KWD off)', required: true },
    { name: 'description', label: 'Short description (optional)' },
    { name: 'pointsCost', label: 'Points it costs', type: 'number', required: true },
    { name: 'type', label: 'Discount type', type: 'select', required: true, options: [{ value: 'Amount', label: 'Fixed amount off (KWD)' }, { value: 'Percent', label: 'Percentage off (%)' }] },
    { name: 'value', label: 'Discount value (KWD amount, or percent such as 10)', type: 'number', required: true },
    { name: 'minPurchase', label: 'Minimum bill in KWD (empty = any bill)', type: 'number' },
    { name: 'validDays', label: 'Days the code can be used', type: 'number', required: true },
    { name: 'isActive', label: 'Active (shown in the shops)', type: 'checkbox' }]
  return <div className="card pad">
    <div className="actions gap"><h3>Rewards</h3>{manage && <button className="primary" onClick={() => setM({})}><Plus size={16} />Add reward</button>}</div>
    <p className="points-note">A reward is what a customer can buy with points, for example "10 points = 1 KWD off" or "50 points = 10% off". In the Shopify website or the Odoo till the customer presses Apply and gets one code. The points are taken at that moment and come back if the code expires unused or is cancelled.</p>
    {note && <div className="alert good" role="status">{note}</div>}
    <ErrorBox error={q.error} />
    <Table rows={q.data ?? []} columns={[{ key: 'name', label: 'Reward' }, { key: 'businessId', label: 'Business', render: r => b.name(r.businessId) }, { key: 'pointsCost', label: 'Points', render: r => num(r.pointsCost) },
      { key: 'summary', label: 'Gives' }, { key: 'minPurchase', label: 'Minimum bill', render: r => r.minPurchase ? `${r.minPurchase} KWD` : 'Any' }, { key: 'validDays', label: 'Valid days' },
      { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }]}
      actions={manage ? r => <button className="small" onClick={() => setM({ row: r })}>Edit</button> : undefined} />
    <h3 style={{ marginTop: 24 }}>Coupon codes</h3>
    <DataList path="/admin/coupons" columns={[{ key: 'createdAt', label: 'Made', render: r => date(r.createdAt) }, { key: 'code', label: 'Code', render: r => <code>{r.code}</code> },
      { key: 'memberName', label: 'Member', render: r => `${r.memberName ?? ''} ${r.membershipNumber ?? ''}` }, { key: 'rewardName', label: 'Reward' }, { key: 'pointsSpent', label: 'Points', render: r => num(r.pointsSpent) },
      { key: 'expiresAt', label: 'Valid until', render: r => date(r.expiresAt) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> },
      { key: 'externalOrderId', label: 'Used on order', render: r => r.externalOrderId ?? '-' }]}
      actions={manage ? (r, reload) => r.status === 'Active' ? <Action label="Cancel and return points" danger done={reload} run={async () => { await api(`/admin/coupons/${r.id}/cancel`, { method: 'POST' }); setNote(`Code ${r.code} cancelled, points returned.`) }} /> : null : undefined} />
    {m && <Modal title="Reward" onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? { type: 'Amount', validDays: 7, isActive: true }} submit="Save" onSubmit={async v => {
      await api(m.row ? `/admin/rewards/${m.row.id}` : '/admin/rewards', { method: m.row ? 'PUT' : 'POST', body: v }); setM(null); qc.invalidateQueries() }} /></Modal>}
  </div>
}