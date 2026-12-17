// import { useState } from 'react'
// import { Link } from 'react-router-dom'
// import { Plus } from 'lucide-react'
// import { api, getSession } from '../lib/api'
// import { useI18n } from '../lib/i18n'
// import { Action, Badge, Column, DataList, ErrorBox, Field, Form, Modal, Page, Thumb, date, kwd, num, useData } from '../lib/ui'

// export const can = (p: string) => !!getSession()?.permissions.includes(p)
// export const useBusinesses = () => {
//   const q = useData<any>('/businesses?pageSize=100')
//   const items: any[] = q.data?.items ?? []
//   return { items, name: (id: string) => items.find(b => b.id === id)?.nameEn ?? id?.slice(0, 8), options: items.map(b => ({ value: b.id, label: b.nameEn })) }
// }

// type Cfg = {
//   title: string; hint: string; path: string; columns: Column[]; searchable?: boolean
//   create?: { perm: string; path?: string; fields: Field[]; map?: (v: any) => any }
//   edit?: { perm: string; path: (r: any) => string; fields: Field[] }
//   actions?: (r: any, reload: () => void) => React.ReactNode
// }
// function Resource({ cfg }: { cfg: Cfg }) {
//   const { t } = useI18n(); const [modal, setModal] = useState<{ row?: any } | null>(null); const [version, setVersion] = useState(0)
//   const [secret, setSecret] = useState('')
//   const editing = modal?.row; const spec = editing ? cfg.edit : cfg.create
//   return <Page title={cfg.title} hint={cfg.hint} actions={cfg.create && can(cfg.create.perm) && <button className="primary" onClick={() => setModal({})}><Plus size={16} />{t('Create')}</button>}>
//     {secret && <div className="alert good">Temporary password (shown once): <code>{secret}</code> <button className="small" onClick={() => setSecret('')}>{t('Close')}</button></div>}
//     <DataList key={version} path={cfg.path} columns={cfg.columns} searchable={cfg.searchable}
//       actions={(r, reload) => <>{cfg.edit && can(cfg.edit.perm) && <button className="small" onClick={() => setModal({ row: r })}>{t('Edit')}</button>}{cfg.actions?.(r, reload)}</>} />
//     {modal && spec && <Modal title={`${t(editing ? 'Edit' : 'Create')} · ${t(cfg.title)}`} onClose={() => setModal(null)}>
//       <Form fields={spec.fields} initial={editing} submit="Save" onSubmit={async v => {
//         const res: any = editing ? await api(cfg.edit!.path(editing), { method: 'PUT', body: v }) : await api(cfg.create!.path ?? cfg.path, { method: 'POST', body: cfg.create!.map ? cfg.create!.map(v) : v })
//         if (res?.temporaryPassword) setSecret(res.temporaryPassword)
//         setModal(null); setVersion(version + 1)
//       }} /></Modal>}
//   </Page>
// }

// const toggle = (perm: string, url: string, r: any, reload: () => void) => can(perm) &&
//   <Action label={r.isActive ? 'Deactivate' : 'Activate'} danger={r.isActive} done={reload} run={() => api(url, { method: 'PATCH', body: { isActive: !r.isActive } })} />
// const post = (label: string, url: string, reload: () => void, danger = false, body: unknown = {}) =>
//   <Action label={label} danger={danger} done={reload} run={() => api(url, { method: 'POST', body })} />

// const businessFields: Field[] = [
//   { name: 'nameEn', label: 'Name (English)', required: true }, { name: 'nameAr', label: 'Name (Arabic)', required: true },
//   { name: 'category', label: 'Category', required: true }, { name: 'contactPhone', label: 'Phone', type: 'tel' },
//   { name: 'contactEmail', label: 'Email', type: 'email' }, { name: 'logoUrl', label: 'Logo', type: 'image' }, { name: 'description', label: 'Description', type: 'textarea' }]

// export function Businesses() {
//   return <Resource cfg={{ title: 'Businesses', hint: 'Participating companies in the programme.', path: '/admin/businesses',
//     columns: [{ key: 'logoUrl', label: '', render: r => <Thumb src={r.logoUrl} /> }, { key: 'nameEn', label: 'Name', render: r => <Link to={`/branches?business=${r.id}`}><b>{r.nameEn}</b></Link> }, { key: 'category', label: 'Category' }, { key: 'contactPhone', label: 'Phone' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }],
//     create: { perm: 'businesses.create', fields: businessFields }, edit: { perm: 'businesses.update', path: r => `/admin/businesses/${r.id}`, fields: businessFields },
//     actions: (r, reload) => toggle('businesses.status', `/admin/businesses/${r.id}/status`, r, reload) }} />
// }
// export function Members() {
//   return <Resource cfg={{ title: 'Members', hint: 'Search by name, phone or membership number.', path: '/members',
//     columns: [{ key: 'fullName', label: 'Name', render: r => <Link to={`/members/${r.id}`}><b>{r.fullName}</b></Link> }, { key: 'membershipNumber', label: 'Member no.' }, { key: 'tierName', label: 'Card', render: r => r.tierName ? <span className="tier-chip" style={{ background: r.tierColor }}>{r.tierName}</span> : '—' }, { key: 'phoneNumber', label: 'Phone', render: r => <bdi>{r.phoneNumber}</bdi> }, { key: 'createdAt', label: 'Joined', render: r => date(r.createdAt) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }],
//     actions: (r, reload) => can('members.status') && <Action label={r.status === 'Active' ? 'Suspend' : 'Activate'} danger={r.status === 'Active'} done={reload} run={() => api(`/admin/members/${r.id}/status`, { method: 'PATCH', body: { status: r.status === 'Active' ? 'Suspended' : 'Active' } })} /> }} />
// }
// export function Offers() {
//   const b = useBusinesses()
//   const fields: Field[] = [{ name: 'businessId', label: 'Business', type: 'select', required: true, options: b.options }, { name: 'title', label: 'Title', required: true },
//     { name: 'startsAt', label: 'Starts', type: 'date', required: true }, { name: 'endsAt', label: 'Ends', type: 'date', required: true }, { name: 'imageUrl', label: 'Offer picture', type: 'image' },
//     { name: 'description', label: 'Description', type: 'textarea' }, { name: 'terms', label: 'Terms', type: 'textarea' }]
//   return <Resource cfg={{ title: 'Offers', hint: 'Create, submit and approve offers. Members see an offer once it is approved and running.', path: '/admin/offers',
//     columns: [{ key: 'imageUrl', label: '', render: r => <Thumb src={r.imageUrl} /> }, { key: 'title', label: 'Title' }, { key: 'businessId', label: 'Business', render: r => b.name(r.businessId) }, { key: 'endsAt', label: 'Ends', render: r => date(r.endsAt) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }],
//     create: { perm: 'offers.create', path: '/admin/offers', fields }, edit: { perm: 'offers.update', path: r => `/admin/offers/${r.id}`, fields },
//     actions: (r, reload) => <>{(r.status === 'Draft' || r.status === 'Rejected') && can('offers.update') && post('Submit', `/admin/offers/${r.id}/submit`, reload)}
//       {r.status === 'PendingApproval' && can('offers.approve') && <>{post('Approve', `/admin/offers/${r.id}/approve`, reload)}{post('Reject', `/admin/offers/${r.id}/reject`, reload, true)}</>}</> }} />
// }
// const bannerFields: Field[] = [{ name: 'title', label: 'Title', required: true }, { name: 'imageUrl', label: 'Banner picture', type: 'image', required: true }, { name: 'linkUrl', label: 'Link URL' }, { name: 'sortOrder', label: 'Order', type: 'number', required: true }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
// export function Banners() {
//   return <Resource cfg={{ title: 'Banners', hint: 'Promotional banners shown to members.', path: '/admin/banners', searchable: false,
//     columns: [{ key: 'imageUrl', label: '', render: r => <Thumb src={r.imageUrl} wide /> }, { key: 'title', label: 'Title' }, { key: 'sortOrder', label: 'Order' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }],
//     create: { perm: 'banners.manage', fields: bannerFields }, edit: { perm: 'banners.manage', path: r => `/admin/banners/${r.id}`, fields: bannerFields } }} />
// }
// export function Staff() {
//   const base: Field[] = [{ name: 'fullName', label: 'Name', required: true }, { name: 'phoneNumber', label: 'Phone', type: 'tel' }]
//   const me = getSession(); const branches = useData<any[]>(me?.businessId ? `/businesses/${me.businessId}/branches` : null)
//   const list: any[] = branches.data ?? []; const bName = (id: string) => list.find(x => x.id === id)?.name ?? id.slice(0, 8)
//   const roles = ['Cashier', 'Branch Manager', ...(me?.branchIds.length ? [] : ['Business Manager'])]
//   return <Resource cfg={{ title: 'Staff', hint: 'Cashiers and managers for your business. A temporary password is shown once after you create someone.', path: '/business/staff',
//     columns: [{ key: 'fullName', label: 'Name' }, { key: 'email', label: 'Email' }, { key: 'roleName', label: 'Role' }, { key: 'branchIds', label: 'Branches', render: r => (r.branchIds ?? []).map(bName).join(', ') || '—' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }],
//     create: { perm: 'business.staff.create', map: v => ({ fullName: v.fullName, phoneNumber: v.phoneNumber, email: v.email, role: v.role, branchIds: v.branchId ? [v.branchId] : [] }),
//       fields: [...base, { name: 'email', label: 'Email', type: 'email', required: true }, { name: 'role', label: 'Role', type: 'select', required: true, options: roles.map(v => ({ value: v, label: v })) },
//         { name: 'branchId', label: 'Branch (needed for cashiers and branch managers)', type: 'select', options: list.filter(x => x.isActive).map(x => ({ value: x.id, label: x.name })) }] },
//     edit: { perm: 'business.staff.update', path: r => `/business/staff/${r.id}`, fields: base },
//     actions: (r, reload) => toggle('business.staff.update', `/business/staff/${r.id}/status`, r, reload) }} />
// }
// export function Users() {
//   const roles = useData<any>('/admin/roles?pageSize=50'); const b = useBusinesses()
//   const base: Field[] = [{ name: 'fullName', label: 'Name', required: true }, { name: 'phoneNumber', label: 'Phone', type: 'tel' }]
//   return <Resource cfg={{ title: 'Users', hint: 'Internal and business staff accounts.', path: '/admin/users',
//     columns: [{ key: 'fullName', label: 'Name' }, { key: 'email', label: 'Email' }, { key: 'mfaEnabled', label: 'MFA', render: r => r.mfaEnabled ? 'On' : 'Off' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }],
//     create: { perm: 'users.create', fields: [...base, { name: 'email', label: 'Email', type: 'email', required: true }, { name: 'roleId', label: 'Role', type: 'select', required: true, options: (roles.data?.items ?? []).map((r: any) => ({ value: r.id, label: r.name })) }, { name: 'businessId', label: 'Business', type: 'select', options: b.options }, { name: 'branchId', label: 'Branch ID' }, { name: 'password', label: 'Password (blank = generate)', type: 'password' }] },
//     edit: { perm: 'users.update', path: r => `/admin/users/${r.id}`, fields: base },
//     actions: (r, reload) => toggle('users.status', `/admin/users/${r.id}/status`, r, reload) }} />
// }
// export function Roles() {
//   const fields: Field[] = [{ name: 'name', label: 'Name', required: true }, { name: 'description', label: 'Description', type: 'textarea' }]
//   const [role, setRole] = useState<any>(null)
//   return <><Resource cfg={{ title: 'Roles', hint: 'Role-based access control.', path: '/admin/roles',
//     columns: [{ key: 'name', label: 'Name' }, { key: 'description', label: 'Description' }, { key: 'isSystem', label: 'Type', render: r => r.isSystem ? 'System' : 'Custom' }],
//     create: { perm: 'roles.create', fields }, edit: { perm: 'roles.update', path: r => `/admin/roles/${r.id}`, fields },
//     actions: r => can('roles.assign') && <button className="small" onClick={() => setRole(r)}>Permissions</button> }} />
//     {role && <Permissions role={role} close={() => setRole(null)} />}</>
// }
// function Permissions({ role, close }: { role: any; close: () => void }) {
//   const all = useData<any[]>('/admin/permissions'), mine = useData<any[]>(`/admin/roles/${role.id}/permissions`)
//   return <Modal title={`Permissions · ${role.name}`} onClose={close}><ErrorBox error={all.error || mine.error} />
//     {all.data && mine.data && <Form submit="Save" fields={all.data.map(p => ({ name: p.id, label: p.code, type: 'checkbox' as const }))}
//       initial={Object.fromEntries(all.data.map(p => [p.id, mine.data!.some(m => m.id === p.id)]))}
//       onSubmit={async v => { await api(`/admin/roles/${role.id}/permissions`, { method: 'POST', body: { permissionIds: Object.keys(v).filter(k => v[k]) } }); close() }} />}</Modal>
// }
// export function Adjustments() {
//   return <Resource cfg={{ title: 'Adjustments', hint: 'Manual corrections need a reason and a second approver.', path: '/admin/points/adjustments', searchable: false,
//     columns: [{ key: 'memberId', label: 'Member', render: r => <Link to={`/members/${r.memberId}`}>{r.memberId.slice(0, 8)}</Link> }, { key: 'points', label: 'Points', render: r => num(r.points) }, { key: 'reason', label: 'Reason' }, { key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }],
//     create: { perm: 'points.adjust', fields: [{ name: 'memberId', label: 'Member ID', required: true }, { name: 'points', label: 'Points (negative to debit)', type: 'number', required: true }, { name: 'reason', label: 'Reason', type: 'textarea', required: true }] },
//     actions: (r, reload) => r.status === 'Pending' && can('points.adjust.approve') && <>{post('Approve', `/admin/points/adjustments/${r.id}/approve`, reload)}{post('Reject', `/admin/points/adjustments/${r.id}/reject`, reload, true)}</> }} />
// }
// export function Settlements() {
//   const b = useBusinesses(); const [pay, setPay] = useState<{ row: any; reload: () => void } | null>(null); const [gen, setGen] = useState(false); const [v, setV] = useState(0)
//   return <Page title="Settlements" hint="Monthly issued vs redeemed value per business." actions={can('settlements.generate') && <button className="primary" onClick={() => setGen(true)}>Generate statements</button>}>
//     <DataList key={v} path="/admin/settlements" searchable={false} columns={[{ key: 'businessId', label: 'Business', render: r => b.name(r.businessId) }, { key: 'periodStart', label: 'Period', render: r => `${date(r.periodStart)} – ${date(r.periodEnd)}` }, { key: 'totalSales', label: 'Total sales', render: r => kwd(r.totalSales) }, { key: 'pointsEarned', label: 'Points earned', render: r => num(r.pointsEarned) }, { key: 'pointsRedeemed', label: 'Points redeemed', render: r => num(r.pointsRedeemed) }, { key: 'netPayable', label: 'Net payable', render: r => <b>{kwd(r.netPayable)}</b> }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }]}
//       actions={(r, reload) => <>
//         {r.status === 'Generated' && can('settlements.approve') && <>{post('Approve', `/admin/settlements/${r.id}/approve`, reload)}{post('Reject', `/admin/settlements/${r.id}/reject`, reload, true)}</>}
//         {r.status === 'Approved' && can('settlements.pay') && <button className="small" onClick={() => setPay({ row: r, reload })}>Record payment</button>}
//         <Action label="Export" done={() => {}} run={async () => { const blob = await api<Blob>(`/admin/settlements/${r.id}/export`, { blob: true }); const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = `settlement-${r.id}.${blob.type.includes('pdf') ? 'pdf' : blob.type.includes('sheet') ? 'xlsx' : 'csv'}`; a.click(); URL.revokeObjectURL(a.href) }} /></>} />
//     {gen && <Modal title="Generate statements" onClose={() => setGen(false)}><Form submit="Create" initial={{ year: new Date().getFullYear() }} fields={[{ name: 'year', label: 'Year', type: 'number', required: true }, { name: 'month', label: 'Month (1-12)', type: 'number', required: true }, { name: 'businessId', label: 'Business', type: 'select', options: b.options }]} onSubmit={async x => { await api('/admin/settlements/generate', { method: 'POST', body: x }); setGen(false); setV(v + 1) }} /></Modal>}
//     {pay && <Modal title="Record payment" onClose={() => setPay(null)}><Form submit="Save" initial={{ amount: pay.row.netPayable }} fields={[{ name: 'amount', label: 'Amount', type: 'number', required: true }, { name: 'paidAt', label: 'Date', type: 'date', required: true }, { name: 'reference', label: 'Payment reference', required: true }]} onSubmit={async x => { await api(`/admin/settlements/${pay.row.id}/payment`, { method: 'POST', body: x }); pay.reload(); setPay(null) }} /></Modal>}
//   </Page>
// }
// export function Transactions() {
//   return <Page title="Transactions" hint="Sales recorded for your business."><DataList path="/business/transactions" columns={[{ key: 'receiptNumber', label: 'Receipt' }, { key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'grossAmount', label: 'Amount', render: r => kwd(r.grossAmount) }, { key: 'pointsAwarded', label: 'Points', render: r => num(r.pointsAwarded) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }]} /></Page>
// }
// export function Audit() {
//   return <Page title="Audit log" hint="Who changed what, and when."><DataList path="/admin/audit-logs" columns={[{ key: 'createdAt', label: 'Date', render: r => new Date(r.createdAt).toLocaleString('en-GB') }, { key: 'action', label: 'Action' }, { key: 'entityType', label: 'Record' }, { key: 'ipAddress', label: 'IP' }, { key: 'newValues', label: 'New values', render: r => <code className="clip">{r.newValues ?? '—'}</code> }]} /></Page>
// }


import { useState } from 'react'
import { Link } from 'react-router-dom'
import { Plus } from 'lucide-react'
import { api, getSession } from '../lib/api'
import { useI18n } from '../lib/i18n'
import { Action, Badge, Column, DataList, ErrorBox, Field, Form, Modal, Page, Thumb, date, kwd, num, useData } from '../lib/ui'

export const can = (p: string) => !!getSession()?.permissions.includes(p)
export const useBusinesses = () => {
  const q = useData<any>('/businesses?pageSize=100')
  const items: any[] = q.data?.items ?? []
  return { items, name: (id: string) => items.find(b => b.id === id)?.nameEn ?? id?.slice(0, 8), options: items.map(b => ({ value: b.id, label: b.nameEn })) }
}

type Cfg = {
  title: string; hint: string; path: string; columns: Column[]; searchable?: boolean
  create?: { perm: string; path?: string; fields: Field[]; map?: (v: any) => any }
  edit?: { perm: string; path: (r: any) => string; fields: Field[] }
  actions?: (r: any, reload: () => void) => React.ReactNode
  headerExtra?: (done: (secret?: string) => void) => React.ReactNode
}
function Resource({ cfg }: { cfg: Cfg }) {
  const { t } = useI18n(); const [modal, setModal] = useState<{ row?: any } | null>(null); const [version, setVersion] = useState(0)
  const [secret, setSecret] = useState('')
  const editing = modal?.row; const spec = editing ? cfg.edit : cfg.create
  return <Page title={cfg.title} hint={cfg.hint} actions={<>{cfg.headerExtra?.(secret => { if (secret) setSecret(secret); setVersion(v => v + 1) })}{cfg.create && can(cfg.create.perm) && <button className="primary" onClick={() => setModal({})}><Plus size={16} />{t('Create')}</button>}</>}>
    {secret && <div className="alert good">Temporary password (shown once): <code>{secret}</code> <button className="small" onClick={() => setSecret('')}>{t('Close')}</button></div>}
    <DataList key={version} path={cfg.path} columns={cfg.columns} searchable={cfg.searchable}
      actions={(r, reload) => <>{cfg.edit && can(cfg.edit.perm) && <button className="small" onClick={() => setModal({ row: r })}>{t('Edit')}</button>}{cfg.actions?.(r, reload)}</>} />
    {modal && spec && <Modal title={`${t(editing ? 'Edit' : 'Create')} · ${t(cfg.title)}`} onClose={() => setModal(null)}>
      <Form fields={spec.fields} initial={editing} submit="Save" onSubmit={async v => {
        const res: any = editing ? await api(cfg.edit!.path(editing), { method: 'PUT', body: v }) : await api(cfg.create!.path ?? cfg.path, { method: 'POST', body: cfg.create!.map ? cfg.create!.map(v) : v })
        if (res?.temporaryPassword) setSecret(res.temporaryPassword)
        setModal(null); setVersion(version + 1)
      }} /></Modal>}
  </Page>
}

const toggle = (perm: string, url: string, r: any, reload: () => void) => can(perm) &&
  <Action label={r.isActive ? 'Deactivate' : 'Activate'} danger={r.isActive} done={reload} run={() => api(url, { method: 'PATCH', body: { isActive: !r.isActive } })} />
const post = (label: string, url: string, reload: () => void, danger = false, body: unknown = {}) =>
  <Action label={label} danger={danger} done={reload} run={() => api(url, { method: 'POST', body })} />

const businessFields: Field[] = [
  { name: 'nameEn', label: 'Name (English)', required: true }, { name: 'nameAr', label: 'Name (Arabic)', required: true },
  { name: 'category', label: 'Category', required: true }, { name: 'contactPhone', label: 'Phone', type: 'tel' },
  { name: 'contactEmail', label: 'Email', type: 'email' }, { name: 'logoUrl', label: 'Logo', type: 'image' }, { name: 'description', label: 'Description', type: 'textarea' }]

export function Businesses() {
  return <Resource cfg={{ title: 'Businesses', hint: 'Participating companies in the programme.', path: '/admin/businesses',
    columns: [{ key: 'logoUrl', label: '', render: r => <Thumb src={r.logoUrl} /> }, { key: 'nameEn', label: 'Name', render: r => <Link to={`/branches?business=${r.id}`}><b>{r.nameEn}</b></Link> }, { key: 'category', label: 'Category' }, { key: 'contactPhone', label: 'Phone' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }],
    create: { perm: 'businesses.create', fields: businessFields }, edit: { perm: 'businesses.update', path: r => `/admin/businesses/${r.id}`, fields: businessFields },
    actions: (r, reload) => toggle('businesses.status', `/admin/businesses/${r.id}/status`, r, reload) }} />
}
export function Members() {
  return <Resource cfg={{ title: 'Members', hint: 'Search by name, phone or membership number.', path: '/members',
    columns: [{ key: 'fullName', label: 'Name', render: r => <Link to={`/members/${r.id}`}><b>{r.fullName}</b></Link> }, { key: 'membershipNumber', label: 'Member no.' }, { key: 'tierName', label: 'Card', render: r => r.tierName ? <span className="tier-chip" style={{ background: r.tierColor }}>{r.tierName}</span> : '—' }, { key: 'phoneNumber', label: 'Phone', render: r => <bdi>{r.phoneNumber}</bdi> }, { key: 'createdAt', label: 'Joined', render: r => date(r.createdAt) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }],
    actions: (r, reload) => can('members.status') && <Action label={r.status === 'Active' ? 'Suspend' : 'Activate'} danger={r.status === 'Active'} done={reload} run={() => api(`/admin/members/${r.id}/status`, { method: 'PATCH', body: { status: r.status === 'Active' ? 'Suspended' : 'Active' } })} /> }} />
}
export function Offers() {
  const b = useBusinesses()
  const fields: Field[] = [{ name: 'businessId', label: 'Business', type: 'select', required: true, options: b.options }, { name: 'title', label: 'Title', required: true },
    { name: 'startsAt', label: 'Starts', type: 'date', required: true }, { name: 'endsAt', label: 'Ends', type: 'date', required: true }, { name: 'imageUrl', label: 'Offer picture', type: 'image' },
    { name: 'description', label: 'Description', type: 'textarea' }, { name: 'terms', label: 'Terms', type: 'textarea' }]
  return <Resource cfg={{ title: 'Offers', hint: 'Create, submit and approve offers. Members see an offer once it is approved and running.', path: '/admin/offers',
    columns: [{ key: 'imageUrl', label: '', render: r => <Thumb src={r.imageUrl} /> }, { key: 'title', label: 'Title' }, { key: 'businessId', label: 'Business', render: r => b.name(r.businessId) }, { key: 'endsAt', label: 'Ends', render: r => date(r.endsAt) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }],
    create: { perm: 'offers.create', path: '/admin/offers', fields }, edit: { perm: 'offers.update', path: r => `/admin/offers/${r.id}`, fields },
    actions: (r, reload) => <>{(r.status === 'Draft' || r.status === 'Rejected') && can('offers.update') && post('Submit', `/admin/offers/${r.id}/submit`, reload)}
      {r.status === 'PendingApproval' && can('offers.approve') && <>{post('Approve', `/admin/offers/${r.id}/approve`, reload)}{post('Reject', `/admin/offers/${r.id}/reject`, reload, true)}</>}</> }} />
}
const bannerFields: Field[] = [{ name: 'title', label: 'Title', required: true }, { name: 'imageUrl', label: 'Banner picture', type: 'image', required: true }, { name: 'linkUrl', label: 'Link URL' }, { name: 'sortOrder', label: 'Order', type: 'number', required: true }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
export function Banners() {
  return <Resource cfg={{ title: 'Banners', hint: 'Promotional banners shown to members.', path: '/admin/banners', searchable: false,
    columns: [{ key: 'imageUrl', label: '', render: r => <Thumb src={r.imageUrl} wide /> }, { key: 'title', label: 'Title' }, { key: 'sortOrder', label: 'Order' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }],
    create: { perm: 'banners.manage', fields: bannerFields }, edit: { perm: 'banners.manage', path: r => `/admin/banners/${r.id}`, fields: bannerFields } }} />
}
export function Staff() {
  const base: Field[] = [{ name: 'fullName', label: 'Name', required: true }, { name: 'phoneNumber', label: 'Phone', type: 'tel' }]
  const me = getSession(); const branches = useData<any[]>(me?.businessId ? `/businesses/${me.businessId}/branches` : null)
  const list: any[] = branches.data ?? []; const bName = (id: string) => list.find(x => x.id === id)?.name ?? id.slice(0, 8)
  const roles = ['Cashier', 'Branch Manager', ...(me?.branchIds.length ? [] : ['Business Manager'])]
  return <Resource cfg={{ title: 'Staff', hint: 'Cashiers and managers for your business. A temporary password is shown once after you create someone.', path: '/business/staff',
    columns: [{ key: 'fullName', label: 'Name' }, { key: 'email', label: 'Email' }, { key: 'roleName', label: 'Role' }, { key: 'branchIds', label: 'Branches', render: r => (r.branchIds ?? []).map(bName).join(', ') || '—' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }],
    create: { perm: 'business.staff.create', map: v => ({ fullName: v.fullName, phoneNumber: v.phoneNumber, email: v.email, role: v.role, branchIds: v.branchId ? [v.branchId] : [] }),
      fields: [...base, { name: 'email', label: 'Email', type: 'email', required: true }, { name: 'role', label: 'Role', type: 'select', required: true, options: roles.map(v => ({ value: v, label: v })) },
        { name: 'branchId', label: 'Branch (needed for cashiers and branch managers)', type: 'select', options: list.filter(x => x.isActive).map(x => ({ value: x.id, label: x.name })) }] },
    edit: { perm: 'business.staff.update', path: r => `/business/staff/${r.id}`, fields: base },
    actions: (r, reload) => toggle('business.staff.update', `/business/staff/${r.id}/status`, r, reload) }} />
}

/** Only a Super Admin can add another Super Admin (the server enforces it too). */
function AddSuperAdmin({ roles, done }: { roles: any[]; done: (secret?: string) => void }) {
  const { t } = useI18n(); const [open, setOpen] = useState(false)
  const fields: Field[] = [{ name: 'fullName', label: 'Name', required: true }, { name: 'email', label: 'Email', type: 'email', required: true },
    { name: 'phoneNumber', label: 'Phone', type: 'tel' }, { name: 'password', label: 'Password (leave empty to create a temporary one)', type: 'password' }]
  return <>
    <button onClick={() => setOpen(true)}><Plus size={16} />{t('Add Super Admin')}</button>
    {open && <Modal title={t('Add Super Admin')} onClose={() => setOpen(false)}>
      <p style={{ color: "var(--muted)" }}>{t('A Super Admin can manage everything: businesses, loyalty rules, integrations and all users. Add only people you fully trust.')}</p>
      <Form fields={fields} submit="Create Super Admin" onSubmit={async v => {
        const role = roles.find(r => r.name === 'Super Admin')
        if (!role) throw new Error('The Super Admin role was not found. Check that the server was started with Seed__Enabled=true once.')
        const res: any = await api('/admin/users', { method: 'POST', body: { fullName: v.fullName, email: v.email, phoneNumber: v.phoneNumber, password: v.password, roleId: role.id } })
        setOpen(false); done(res?.temporaryPassword)
      }} /></Modal>}
  </>
}
export function Users() {
  const roles = useData<any>('/admin/roles?pageSize=50'); const b = useBusinesses()
  const base: Field[] = [{ name: 'fullName', label: 'Name', required: true }, { name: 'phoneNumber', label: 'Phone', type: 'tel' }]
  return <Resource cfg={{ title: 'Users', hint: 'Internal and business staff accounts.', path: '/admin/users',
    headerExtra: done => can('integrations.manage') && <AddSuperAdmin roles={roles.data?.items ?? []} done={done} />,
    columns: [{ key: 'fullName', label: 'Name' }, { key: 'email', label: 'Email' }, { key: 'mfaEnabled', label: 'MFA', render: r => r.mfaEnabled ? 'On' : 'Off' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }],
    create: { perm: 'users.create', fields: [...base, { name: 'email', label: 'Email', type: 'email', required: true }, { name: 'roleId', label: 'Role', type: 'select', required: true, options: (roles.data?.items ?? []).map((r: any) => ({ value: r.id, label: r.name })) }, { name: 'businessId', label: 'Business', type: 'select', options: b.options }, { name: 'branchId', label: 'Branch ID' }, { name: 'password', label: 'Password (blank = generate)', type: 'password' }] },
    edit: { perm: 'users.update', path: r => `/admin/users/${r.id}`, fields: base },
    actions: (r, reload) => toggle('users.status', `/admin/users/${r.id}/status`, r, reload) }} />
}
export function Roles() {
  const fields: Field[] = [{ name: 'name', label: 'Name', required: true }, { name: 'description', label: 'Description', type: 'textarea' }]
  const [role, setRole] = useState<any>(null)
  return <><Resource cfg={{ title: 'Roles', hint: 'Role-based access control.', path: '/admin/roles',
    columns: [{ key: 'name', label: 'Name' }, { key: 'description', label: 'Description' }, { key: 'isSystem', label: 'Type', render: r => r.isSystem ? 'System' : 'Custom' }],
    create: { perm: 'roles.create', fields }, edit: { perm: 'roles.update', path: r => `/admin/roles/${r.id}`, fields },
    actions: r => can('roles.assign') && <button className="small" onClick={() => setRole(r)}>Permissions</button> }} />
    {role && <Permissions role={role} close={() => setRole(null)} />}</>
}
function Permissions({ role, close }: { role: any; close: () => void }) {
  const all = useData<any[]>('/admin/permissions'), mine = useData<any[]>(`/admin/roles/${role.id}/permissions`)
  return <Modal title={`Permissions · ${role.name}`} onClose={close}><ErrorBox error={all.error || mine.error} />
    {all.data && mine.data && <Form submit="Save" fields={all.data.map(p => ({ name: p.id, label: p.code, type: 'checkbox' as const }))}
      initial={Object.fromEntries(all.data.map(p => [p.id, mine.data!.some(m => m.id === p.id)]))}
      onSubmit={async v => { await api(`/admin/roles/${role.id}/permissions`, { method: 'POST', body: { permissionIds: Object.keys(v).filter(k => v[k]) } }); close() }} />}</Modal>
}
export function Adjustments() {
  return <Resource cfg={{ title: 'Adjustments', hint: 'Manual corrections need a reason and a second approver.', path: '/admin/points/adjustments', searchable: false,
    columns: [{ key: 'memberId', label: 'Member', render: r => <Link to={`/members/${r.memberId}`}>{r.memberId.slice(0, 8)}</Link> }, { key: 'points', label: 'Points', render: r => num(r.points) }, { key: 'reason', label: 'Reason' }, { key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }],
    create: { perm: 'points.adjust', fields: [{ name: 'memberId', label: 'Member ID', required: true }, { name: 'points', label: 'Points (negative to debit)', type: 'number', required: true }, { name: 'reason', label: 'Reason', type: 'textarea', required: true }] },
    actions: (r, reload) => r.status === 'Pending' && can('points.adjust.approve') && <>{post('Approve', `/admin/points/adjustments/${r.id}/approve`, reload)}{post('Reject', `/admin/points/adjustments/${r.id}/reject`, reload, true)}</> }} />
}
export function Settlements() {
  const b = useBusinesses(); const [pay, setPay] = useState<{ row: any; reload: () => void } | null>(null); const [gen, setGen] = useState(false); const [v, setV] = useState(0)
  return <Page title="Settlements" hint="Monthly issued vs redeemed value per business." actions={can('settlements.generate') && <button className="primary" onClick={() => setGen(true)}>Generate statements</button>}>
    <DataList key={v} path="/admin/settlements" searchable={false} columns={[{ key: 'businessId', label: 'Business', render: r => b.name(r.businessId) }, { key: 'periodStart', label: 'Period', render: r => `${date(r.periodStart)} – ${date(r.periodEnd)}` }, { key: 'totalSales', label: 'Total sales', render: r => kwd(r.totalSales) }, { key: 'pointsEarned', label: 'Points earned', render: r => num(r.pointsEarned) }, { key: 'pointsRedeemed', label: 'Points redeemed', render: r => num(r.pointsRedeemed) }, { key: 'netPayable', label: 'Net payable', render: r => <b>{kwd(r.netPayable)}</b> }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }]}
      actions={(r, reload) => <>
        {r.status === 'Generated' && can('settlements.approve') && <>{post('Approve', `/admin/settlements/${r.id}/approve`, reload)}{post('Reject', `/admin/settlements/${r.id}/reject`, reload, true)}</>}
        {r.status === 'Approved' && can('settlements.pay') && <button className="small" onClick={() => setPay({ row: r, reload })}>Record payment</button>}
        <Action label="Export" done={() => {}} run={async () => { const blob = await api<Blob>(`/admin/settlements/${r.id}/export`, { blob: true }); const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = `settlement-${r.id}.${blob.type.includes('pdf') ? 'pdf' : blob.type.includes('sheet') ? 'xlsx' : 'csv'}`; a.click(); URL.revokeObjectURL(a.href) }} /></>} />
    {gen && <Modal title="Generate statements" onClose={() => setGen(false)}><Form submit="Create" initial={{ year: new Date().getFullYear() }} fields={[{ name: 'year', label: 'Year', type: 'number', required: true }, { name: 'month', label: 'Month (1-12)', type: 'number', required: true }, { name: 'businessId', label: 'Business', type: 'select', options: b.options }]} onSubmit={async x => { await api('/admin/settlements/generate', { method: 'POST', body: x }); setGen(false); setV(v + 1) }} /></Modal>}
    {pay && <Modal title="Record payment" onClose={() => setPay(null)}><Form submit="Save" initial={{ amount: pay.row.netPayable }} fields={[{ name: 'amount', label: 'Amount', type: 'number', required: true }, { name: 'paidAt', label: 'Date', type: 'date', required: true }, { name: 'reference', label: 'Payment reference', required: true }]} onSubmit={async x => { await api(`/admin/settlements/${pay.row.id}/payment`, { method: 'POST', body: x }); pay.reload(); setPay(null) }} /></Modal>}
  </Page>
}
export function Transactions() {
  return <Page title="Transactions" hint="Sales recorded for your business."><DataList path="/business/transactions" columns={[{ key: 'receiptNumber', label: 'Receipt' }, { key: 'createdAt', label: 'Date', render: r => date(r.createdAt) }, { key: 'grossAmount', label: 'Amount', render: r => kwd(r.grossAmount) }, { key: 'pointsAwarded', label: 'Points', render: r => num(r.pointsAwarded) }, { key: 'status', label: 'Status', render: r => <Badge value={r.status} /> }]} /></Page>
}
export function Audit() {
  return <Page title="Audit log" hint="Who changed what, and when."><DataList path="/admin/audit-logs" columns={[{ key: 'createdAt', label: 'Date', render: r => new Date(r.createdAt).toLocaleString('en-GB') }, { key: 'action', label: 'Action' }, { key: 'entityType', label: 'Record' }, { key: 'ipAddress', label: 'IP' }, { key: 'newValues', label: 'New values', render: r => <code className="clip">{r.newValues ?? '—'}</code> }]} /></Page>
}