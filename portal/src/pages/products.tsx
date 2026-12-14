// // import { useMemo, useRef, useState } from 'react'
// // import { useQueryClient } from '@tanstack/react-query'
// // import { Download, FileSpreadsheet, Plus, Upload } from 'lucide-react'
// // import { api } from '../lib/api'
// // import { Badge, ErrorBox, Field, Form, Modal, Page, Stat, Table, num, useData } from '../lib/ui'
// // import { can, useBusinesses } from './resources'

// // type Row = { code: string; name: string; category: string; price: number | null }
// // const CHUNK = 1000

// // // -------- reading a sheet --------
// // const norm = (s: unknown) => String(s ?? '').replace(/ /g, ' ').replace(/\s+/g, ' ').trim()
// // const GUESS = {
// //   code: ['internal reference', 'product code', 'item code', 'sku', 'code', 'reference', 'barcode', 'default code', 'ref'],
// //   name: ['product name', 'item name', 'name', 'description', 'product', 'title'],
// //   price: ['sales price', 'sale price', 'selling price', 'unit price', 'list price', 'price'],
// //   category: ['product category', 'category', 'type', 'group', 'department'],
// // }
// // const guess = (headers: string[], keys: string[]) => {
// //   const h = headers.map(x => x.toLowerCase())
// //   for (const k of keys) { const i = h.findIndex(x => x === k); if (i >= 0) return String(i) }
// //   for (const k of keys) { const i = h.findIndex(x => x.includes(k)); if (i >= 0) return String(i) }
// //   return ''
// // }

// // /** Same idea as the server: longest code prefix wins, then the first category (by order) whose word is in the name. Only a preview; the server decides. */
// // function explain(r: Row, categories: any[]): { category: string | null; how: string } {
// //   if (r.category) return { category: r.category, how: 'Category column in the sheet' }
// //   const code = r.code.toUpperCase().replace(/\s+/g, '')
// //   let best: { len: number; name: string; p: string } | null = null
// //   for (const c of categories) for (const p of String(c.codePrefixes ?? '').split(/[,;\n|]/).map(x => x.trim().toUpperCase()).filter(Boolean)) {
// //     if (code.startsWith(p.replace(/\s+/g, '')) && (!best || p.length > best.len)) best = { len: p.length, name: c.nameEn, p }
// //   }
// //   if (best) return { category: best.name, how: `Code starts with "${best.p}"` }
// //   const name = r.name.toLowerCase()
// //   const ordered = [...categories].filter(c => c.isActive !== false).sort((x, y) => (x.sortOrder ?? 0) - (y.sortOrder ?? 0))
// //   for (const c of ordered) for (const w of String(c.nameKeywords ?? '').split(/[,;\n|]/).map(x => x.trim().toLowerCase()).filter(Boolean)) {
// //     if (name.includes(w)) return { category: c.nameEn, how: `Name has "${w}"` }
// //   }
// //   return { category: null, how: 'No rule matches' }
// // }
// // function likely(r: Row, categories: any[]): string | null { return explain(r, categories).category }

// // export async function downloadTemplate() {
// //   const XLSX = await import('xlsx')
// //   const ws = XLSX.utils.aoa_to_sheet([['Internal Reference', 'Name', 'Category (optional)'], ['ACC-1001', 'Phone case clear', 'Accessories'], ['DEV-2001', 'Smartphone X 128GB', 'Devices']])
// //   ws['!cols'] = [{ wch: 22 }, { wch: 44 }, { wch: 22 }]
// //   const wb = XLSX.utils.book_new(); XLSX.utils.book_append_sheet(wb, ws, 'Products'); XLSX.writeFile(wb, 'maskhur-products-template.xlsx')
// // }

// // function ImportModal({ categories, onClose, onDone }: { categories: any[]; onClose: () => void; onDone: () => void }) {
// //   const b = useBusinesses(); const input = useRef<HTMLInputElement>(null)
// //   const [file, setFile] = useState(''); const [sheets, setSheets] = useState<Record<string, unknown[][]>>({}); const [sheet, setSheet] = useState('')
// //   const [map, setMap] = useState({ code: '', name: '', category: '', price: '' }); const [business, setBusiness] = useState('')
// //   const [err, setErr] = useState(''); const [busy, setBusy] = useState(false); const [progress, setProgress] = useState(0)
// //   const [result, setResult] = useState<{ created: number; updated: number; mapped: number; unmapped: number; errors: string[] } | null>(null)

// //   const grid = sheets[sheet] ?? []
// //   const headers = (grid[0] ?? []).map((h, i) => norm(h) || `Column ${i + 1}`)

// //   async function pick(f: File | undefined) {
// //     if (!f) return
// //     setErr(''); setResult(null)
// //     try {
// //       if (f.size > 25 * 1024 * 1024) throw new Error('The file is larger than 25 MB.')
// //       const XLSX = await import('xlsx')
// //       const wb = XLSX.read(await f.arrayBuffer(), { type: 'array' })
// //       const all: Record<string, unknown[][]> = {}
// //       for (const n of wb.SheetNames) { const rows = XLSX.utils.sheet_to_json<unknown[]>(wb.Sheets[n], { header: 1, blankrows: false, defval: '' }); if (rows.length) all[n] = rows }
// //       const names = Object.keys(all)
// //       if (!names.length) throw new Error('No rows found in this file.')
// //       const first = names[0]; const h = (all[first][0] ?? []).map((x, i) => norm(x) || `Column ${i + 1}`)
// //       setFile(f.name); setSheets(all); setSheet(first)
// //       setMap({ code: guess(h, GUESS.code), name: guess(h, GUESS.name), category: guess(h, GUESS.category), price: guess(h, GUESS.price) })
// //     } catch (e) { setErr((e as Error).message || 'This file could not be read. Use .xlsx, .xls or .csv.'); setFile(''); setSheets({}); setSheet('') }
// //   }
// //   function changeSheet(n: string) {
// //     setSheet(n); const h = (sheets[n][0] ?? []).map((x, i) => norm(x) || `Column ${i + 1}`)
// //     setMap({ code: guess(h, GUESS.code), name: guess(h, GUESS.name), category: guess(h, GUESS.category), price: guess(h, GUESS.price) })
// //   }

// //   const parsed = useMemo(() => {
// //     const ok: Row[] = []; const skipped: string[] = []; const seen = new Set<string>(); let dup = 0
// //     if (map.code === '') return { ok, skipped, dup }
// //     grid.slice(1).forEach((r, i) => {
// //       const code = norm(r[Number(map.code)]).replace(/\s+/g, ' ')
// //       const name = map.name === '' ? '' : norm(r[Number(map.name)])
// //       const category = map.category === '' ? '' : norm(r[Number(map.category)])
// //       const pr = map.price === '' ? NaN : Number(String(r[Number(map.price)] ?? '').replace(/[^0-9.\-]/g, ''))
// //       if (!code) { skipped.push(`Row ${i + 2}: no product code.`); return }
// //       if (code.length > 100) { skipped.push(`Row ${i + 2}: code is longer than 100 characters.`); return }
// //       const key = code.toLowerCase(); if (seen.has(key)) { dup++; skipped.push(`Row ${i + 2} (${code}): the same code appears earlier in the file.`); return }
// //       seen.add(key); ok.push({ code, name: name.slice(0, 200), category: category.slice(0, 200), price: Number.isFinite(pr) && pr >= 0 ? pr : null })
// //     })
// //     return { ok, skipped, dup }
// //   }, [grid, map])

// //   const preview = parsed.ok.slice(0, 25)
// //   const byCategory = useMemo(() => { const m = new Map<string, number>(); parsed.ok.forEach(r => { const k = explain(r, categories).category ?? 'No category yet'; m.set(k, (m.get(k) ?? 0) + 1) }); return [...m.entries()].sort((x, y) => y[1] - x[1]) }, [parsed, categories])
// //   const guessed = useMemo(() => parsed.ok.slice(0, 2000).filter(r => r.category || likely(r, categories)).length, [parsed, categories])

// //   async function run() {
// //     setBusy(true); setErr(''); setProgress(0)
// //     const total = { created: 0, updated: 0, mapped: 0, unmapped: 0, errors: [...parsed.skipped] }
// //     try {
// //       for (let i = 0; i < parsed.ok.length; i += CHUNK) {
// //         const items = parsed.ok.slice(i, i + CHUNK).map(r => ({ productCode: r.code, name: r.name || null, categoryName: r.category || null, salePrice: r.price, businessId: business || null, isActive: true }))
// //         const r: any = await api('/admin/loyalty/products/bulk', { method: 'POST', body: { items } })
// //         total.created += r.created ?? 0; total.updated += r.updated ?? 0; total.mapped += r.mapped ?? 0; total.unmapped += r.unmapped ?? 0
// //         total.errors.push(...(r.errors ?? []).map((m: string) => m.replace(/^Row (\d+)/, (_: string, n: string) => `Row ${Number(n) + i}`)))
// //         setProgress(Math.min(100, Math.round(((i + items.length) / parsed.ok.length) * 100)))
// //       }
// //       setResult(total); onDone()
// //     } catch (e) { setErr(`${(e as Error).message} (${total.created + total.updated} products were saved before the problem; you can run the same file again, it only updates.)`); setResult(total); onDone() }
// //     setBusy(false)
// //   }
// //   function errorsCsv() {
// //     const blob = new Blob(['﻿' + 'Problem\n' + result!.errors.map(e => `"${e.replace(/"/g, '""')}"`).join('\n')], { type: 'text/csv' })
// //     const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = 'import-problems.csv'; a.click(); URL.revokeObjectURL(a.href)
// //   }

// //   return <Modal title="Upload product list" onClose={onClose}>
// //     {!result && <>
// //       <p className="points-note">Upload an Excel (.xlsx, .xls) or CSV file exported from Odoo, Shopify or your own list. It needs a product code column; name and category columns are optional. Codes already in the system are updated, new ones are added, and each product joins a category by its code prefix or name words (set in Loyalty rules, Categories) unless the sheet has a category column.</p>
// //       <div className="actions gap"><input ref={input} type="file" accept=".xlsx,.xls,.csv,text/csv" hidden onChange={e => { pick(e.target.files?.[0]); e.target.value = '' }} />
// //         <button className="primary" onClick={() => input.current?.click()}><Upload size={16} />{file ? 'Choose another file' : 'Choose file'}</button>
// //         <button onClick={() => downloadTemplate()}><Download size={16} />Download template</button>{file && <span className="muted"><FileSpreadsheet size={14} /> {file}</span>}</div>
// //       {err && <div className="alert bad" role="alert">{err}</div>}
// //       {file && <>
// //         {Object.keys(sheets).length > 1 && <label className="fld"><span>Sheet</span><select value={sheet} onChange={e => changeSheet(e.target.value)}>{Object.keys(sheets).map(n => <option key={n}>{n}</option>)}</select></label>}
// //         <div className="grid3">
// //           {(['code', 'name', 'price', 'category'] as const).map(k => <label className="fld" key={k}><span>{k === 'code' ? 'Product code column *' : k === 'name' ? 'Name column' : k === 'price' ? 'Price column (optional)' : 'Category column (optional)'}</span>
// //             <select value={map[k]} onChange={e => setMap({ ...map, [k]: e.target.value })}><option value="">{k === 'code' ? 'Choose…' : 'None'}</option>{headers.map((h, i) => <option key={i} value={i}>{h}</option>)}</select></label>)}
// //         </div>
// //         <label className="fld"><span>Business (leave empty if the codes are the same in every business)</span><select value={business} onChange={e => setBusiness(e.target.value)}><option value="">Every business</option>{b.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select></label>
// //         <div className="stats"><Stat label="Rows in file" value={num(Math.max(0, grid.length - 1))} /><Stat label="Ready to import" value={num(parsed.ok.length)} /><Stat label="Skipped" value={num(parsed.skipped.length)} /><Stat label="Likely to get a category" value={num(guessed)} /></div>
// //         {map.code === '' ? <div className="alert bad">Choose which column holds the product code.</div> : <>
// //           <>
// //             <div className="stats">{byCategory.map(([k, n]) => <Stat key={k} label={k} value={num(n)} />)}</div>
// //             <Table rows={preview.map((r, i) => ({ id: i, ...r, ...explain(r, categories) }))} columns={[{ key: 'code', label: 'Code', render: r => <code>{r.code}</code> }, { key: 'name', label: 'Name' }, { key: 'price', label: 'Price', render: r => r.price == null ? '-' : String(r.price) }, { key: 'category', label: 'Category it will get', render: r => r.category ?? <Badge value="Pending" /> }, { key: 'how', label: 'Because' }]} />
// //             <p className="muted">Showing the first {preview.length} rows. The totals above count every row in the file.</p></>
// //           {parsed.skipped.length > 0 && <details><summary>{parsed.skipped.length} rows will be skipped</summary><ul>{parsed.skipped.slice(0, 20).map((s, i) => <li key={i}>{s}</li>)}</ul></details>}</>}
// //         {busy && <div className="progress" role="progressbar" aria-valuenow={progress}><i style={{ width: progress + '%' }} /></div>}
// //         <div className="actions"><button className="primary" disabled={busy || !parsed.ok.length} onClick={run}>{busy ? `Importing… ${progress}%` : `Import ${num(parsed.ok.length)} products`}</button></div>
// //       </>}
// //     </>}
// //     {result && <>
// //       {err && <div className="alert bad" role="alert">{err}</div>}
// //       <div className="alert good" role="status">Done. {num(result.created)} added, {num(result.updated)} updated. {num(result.mapped)} have a category, {num(result.unmapped)} still need one.</div>
// //       {result.unmapped > 0 && <p className="points-note">Products without a category earn no points until they get one. Add code prefixes or name words to the category (Loyalty rules, Categories), then press "Apply category rules" on this page, or set them one by one.</p>}
// //       {result.errors.length > 0 && <><details><summary>{result.errors.length} problems</summary><ul>{result.errors.slice(0, 30).map((s, i) => <li key={i}>{s}</li>)}</ul></details><button onClick={errorsCsv}><Download size={16} />Download problem list</button></>}
// //       <div className="actions"><button className="primary" onClick={onClose}>Close</button></div>
// //     </>}
// //   </Modal>
// // }

// // export function ProductList({ categories, embedded }: { categories: any[]; embedded?: boolean }) {
// //   const qc = useQueryClient(); const b = useBusinesses(); const manage = can('loyalty.manage')
// //   const [search, setSearch] = useState(''); const [unmapped, setUnmapped] = useState(false); const [cat, setCat] = useState(''); const [biz, setBiz] = useState(''); const [page, setPage] = useState(1)
// //   const [m, setM] = useState<{ row?: any; upload?: boolean } | null>(null); const [note, setNote] = useState('')
// //   const qs = `page=${page}&pageSize=15${search ? `&search=${encodeURIComponent(search)}` : ''}${unmapped ? '&unmapped=true' : ''}${cat ? `&loyaltyCategoryId=${cat}` : ''}${biz ? `&businessId=${biz}` : ''}`
// //   const q = useData<any>(`/admin/loyalty/products?${qs}`); const sum = useData<any>('/admin/loyalty/products/summary')
// //   const cats = categories.map(c => ({ value: c.id, label: c.nameEn }))
// //   const fields: Field[] = [{ name: 'productCode', label: 'Product code (as in your billing system)', required: true }, { name: 'name', label: 'Name' }, { name: 'salePrice', label: 'Selling price (KWD)', type: 'number' }, { name: 'loyaltyCategoryId', label: 'Category', type: 'select', options: cats }, { name: 'businessId', label: 'Business (empty = every business)', type: 'select', options: b.options }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
// //   const refresh = () => qc.invalidateQueries()
// //   const body = <>
// //     <div className="stats"><Stat label="Products" value={num(sum.data?.total ?? 0)} /><Stat label="With a category" value={num(sum.data?.mapped ?? 0)} /><Stat label="Without a category" value={num(sum.data?.unmapped ?? 0)} />
// //       {(sum.data?.byCategory ?? []).slice(0, 4).map((c: any) => <Stat key={c.name} label={c.name} value={num(c.count)} />)}</div>
// //     {note && <div className="alert good" role="status">{note}</div>}
// //     <div className="card"><div className="toolbar"><div className="search"><input aria-label="Search" placeholder="Search code or name" value={search} onChange={e => { setSearch(e.target.value); setPage(1) }} /></div>
// //       <select aria-label="Category" value={cat} onChange={e => { setCat(e.target.value); setPage(1) }}><option value="">All categories</option>{cats.map(c => <option key={c.value} value={c.value}>{c.label}</option>)}</select>
// //       <select aria-label="Business" value={biz} onChange={e => { setBiz(e.target.value); setPage(1) }}><option value="">All businesses</option>{b.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select>
// //       <label className="check"><input type="checkbox" checked={unmapped} onChange={e => { setUnmapped(e.target.checked); setPage(1) }} /> <span>Only without a category</span></label></div>
// //       <ErrorBox error={q.error} />
// //       <Table rows={q.data?.items ?? []} columns={[{ key: 'productCode', label: 'Code', render: r => <code>{r.productCode}</code> }, { key: 'name', label: 'Name' }, { key: 'salePrice', label: 'Price', render: r => r.salePrice == null ? '-' : String(r.salePrice) }, { key: 'categoryName', label: 'Category', render: r => r.categoryName ?? <Badge value="Pending" /> }, { key: 'businessId', label: 'Business', render: r => r.businessId ? b.name(r.businessId) : 'All' }, { key: 'externalCategory', label: 'In the sheet / billing system' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }, { key: 'sold', label: 'Sale', render: r => r.sold ? <span title={'Sold on bill ' + r.soldOnReceipt} style={{ color: '#b45309', fontWeight: 600 }}>Sold ({r.soldOnReceipt})</span> : <span style={{ color: '#15803d' }}>Available</span> }]}
// //         actions={manage ? r => <button className="small" onClick={() => setM({ row: r })}>Edit</button> : undefined} />
// //       {q.data?.totalPages > 1 && <div className="pager"><button disabled={page <= 1} onClick={() => setPage(page - 1)}>Previous</button><span>{page} / {q.data.totalPages}</span><button disabled={page >= q.data.totalPages} onClick={() => setPage(page + 1)}>Next</button></div>}</div>
// //     {m?.upload && <ImportModal categories={categories} onClose={() => setM(null)} onDone={refresh} />}
// //     {m && !m.upload && <Modal title="Product" onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? { isActive: true }} submit="Save" onSubmit={async v => { await api(m.row ? `/admin/loyalty/products/${m.row.id}` : '/admin/loyalty/products', { method: m.row ? 'PUT' : 'POST', body: v }); setM(null); refresh() }} /></Modal>}
// //   </>
// //   const actions = manage && <>
// //     <button onClick={async () => { try { const r: any = await api('/admin/loyalty/products/apply-rules', { method: 'POST' }); setNote(`Checked ${r.checked} products without a category: ${r.assigned} assigned by the code and name rules, ${r.stillWithoutCategory} still without one.`); refresh() } catch (e) { setNote((e as Error).message) } }}>Apply category rules</button>
// //     <button onClick={() => downloadTemplate()}><Download size={16} />Template</button>
// //     <button className="primary" onClick={() => setM({ upload: true })}><Upload size={16} />Upload Excel / CSV</button>
// //     <button onClick={() => setM({})}><Plus size={16} />Add product</button></>
// //   return embedded ? <div className="card pad"><div className="actions gap"><h3>Products</h3>{actions}</div>{body}</div>
// //     : <Page title="Products" hint="Product codes and the loyalty category each one belongs to. Upload a list from Excel or CSV, or let Odoo and Shopify fill it." actions={actions}>{body}</Page>
// // }

// // export function ProductsPage() {
// //   const c = useData<any>('/admin/loyalty/rules')
// //   return <ProductList categories={c.data?.categories ?? []} />
// // }


// import { useMemo, useRef, useState } from 'react'
// import { useQueryClient } from '@tanstack/react-query'
// import { Download, FileSpreadsheet, Plus, Upload } from 'lucide-react'
// import { api } from '../lib/api'
// import { Badge, ErrorBox, Field, Form, Modal, Page, Stat, Table, num, useData } from '../lib/ui'
// import { can, useBusinesses } from './resources'

// type Row = { code: string; name: string; category: string; price: number | null }
// const CHUNK = 1000

// // -------- reading a sheet --------
// const norm = (s: unknown) => String(s ?? '').replace(/ /g, ' ').replace(/\s+/g, ' ').trim()
// const GUESS = {
//   code: ['internal reference', 'product code', 'item code', 'sku', 'code', 'reference', 'barcode', 'default code', 'ref'],
//   name: ['product name', 'item name', 'name', 'description', 'product', 'title'],
//   price: ['sales price', 'sale price', 'selling price', 'unit price', 'list price', 'price'],
//   category: ['product category', 'category', 'type', 'group', 'department'],
// }
// const guess = (headers: string[], keys: string[]) => {
//   const h = headers.map(x => x.toLowerCase())
//   for (const k of keys) { const i = h.findIndex(x => x === k); if (i >= 0) return String(i) }
//   for (const k of keys) { const i = h.findIndex(x => x.includes(k)); if (i >= 0) return String(i) }
//   return ''
// }

// /** Same idea as the server: longest code prefix wins, then the first category (by order) whose word is in the name. Only a preview; the server decides. */
// function explain(r: Row, categories: any[]): { category: string | null; how: string } {
//   if (r.category) return { category: r.category, how: 'Category column in the sheet' }
//   const code = r.code.toUpperCase().replace(/\s+/g, '')
//   let best: { len: number; name: string; p: string } | null = null
//   for (const c of categories) for (const p of String(c.codePrefixes ?? '').split(/[,;\n|]/).map(x => x.trim().toUpperCase()).filter(Boolean)) {
//     if (code.startsWith(p.replace(/\s+/g, '')) && (!best || p.length > best.len)) best = { len: p.length, name: c.nameEn, p }
//   }
//   if (best) return { category: best.name, how: `Code starts with "${best.p}"` }
//   const name = r.name.toLowerCase()
//   const ordered = [...categories].filter(c => c.isActive !== false).sort((x, y) => (x.sortOrder ?? 0) - (y.sortOrder ?? 0))
//   for (const c of ordered) for (const w of String(c.nameKeywords ?? '').split(/[,;\n|]/).map(x => x.trim().toLowerCase()).filter(Boolean)) {
//     if (name.includes(w)) return { category: c.nameEn, how: `Name has "${w}"` }
//   }
//   return { category: null, how: 'No rule matches' }
// }
// function likely(r: Row, categories: any[]): string | null { return explain(r, categories).category }

// export async function downloadTemplate() {
//   const XLSX = await import('xlsx')
//   const ws = XLSX.utils.aoa_to_sheet([['Internal Reference', 'Name', 'Category (optional)'], ['ACC-1001', 'Phone case clear', 'Accessories'], ['DEV-2001', 'Smartphone X 128GB', 'Devices']])
//   ws['!cols'] = [{ wch: 22 }, { wch: 44 }, { wch: 22 }]
//   const wb = XLSX.utils.book_new(); XLSX.utils.book_append_sheet(wb, ws, 'Products'); XLSX.writeFile(wb, 'maskhur-products-template.xlsx')
// }

// function ImportModal({ categories, onClose, onDone }: { categories: any[]; onClose: () => void; onDone: () => void }) {
//   const b = useBusinesses(); const input = useRef<HTMLInputElement>(null)
//   const [file, setFile] = useState(''); const [sheets, setSheets] = useState<Record<string, unknown[][]>>({}); const [sheet, setSheet] = useState('')
//   const [map, setMap] = useState({ code: '', name: '', category: '', price: '' }); const [business, setBusiness] = useState('')
//   const [err, setErr] = useState(''); const [busy, setBusy] = useState(false); const [progress, setProgress] = useState(0)
//   const [result, setResult] = useState<{ created: number; updated: number; mapped: number; unmapped: number; errors: string[] } | null>(null)

//   const grid = sheets[sheet] ?? []
//   const headers = (grid[0] ?? []).map((h, i) => norm(h) || `Column ${i + 1}`)

//   async function pick(f: File | undefined) {
//     if (!f) return
//     setErr(''); setResult(null)
//     try {
//       if (f.size > 25 * 1024 * 1024) throw new Error('The file is larger than 25 MB.')
//       const XLSX = await import('xlsx')
//       const wb = XLSX.read(await f.arrayBuffer(), { type: 'array' })
//       const all: Record<string, unknown[][]> = {}
//       for (const n of wb.SheetNames) { const rows = XLSX.utils.sheet_to_json<unknown[]>(wb.Sheets[n], { header: 1, blankrows: false, defval: '' }); if (rows.length) all[n] = rows }
//       const names = Object.keys(all)
//       if (!names.length) throw new Error('No rows found in this file.')
//       const first = names[0]; const h = (all[first][0] ?? []).map((x, i) => norm(x) || `Column ${i + 1}`)
//       setFile(f.name); setSheets(all); setSheet(first)
//       setMap({ code: guess(h, GUESS.code), name: guess(h, GUESS.name), category: guess(h, GUESS.category), price: guess(h, GUESS.price) })
//     } catch (e) { setErr((e as Error).message || 'This file could not be read. Use .xlsx, .xls or .csv.'); setFile(''); setSheets({}); setSheet('') }
//   }
//   function changeSheet(n: string) {
//     setSheet(n); const h = (sheets[n][0] ?? []).map((x, i) => norm(x) || `Column ${i + 1}`)
//     setMap({ code: guess(h, GUESS.code), name: guess(h, GUESS.name), category: guess(h, GUESS.category), price: guess(h, GUESS.price) })
//   }

//   const parsed = useMemo(() => {
//     const ok: Row[] = []; const skipped: string[] = []; const seen = new Set<string>(); let dup = 0
//     if (map.code === '') return { ok, skipped, dup }
//     grid.slice(1).forEach((r, i) => {
//       const code = norm(r[Number(map.code)]).replace(/\s+/g, ' ')
//       const name = map.name === '' ? '' : norm(r[Number(map.name)])
//       const category = map.category === '' ? '' : norm(r[Number(map.category)])
//       const pr = map.price === '' ? NaN : Number(String(r[Number(map.price)] ?? '').replace(/[^0-9.\-]/g, ''))
//       if (!code) { skipped.push(`Row ${i + 2}: no product code.`); return }
//       if (code.length > 100) { skipped.push(`Row ${i + 2}: code is longer than 100 characters.`); return }
//       const key = code.toLowerCase(); if (seen.has(key)) { dup++; skipped.push(`Row ${i + 2} (${code}): the same code appears earlier in the file.`); return }
//       seen.add(key); ok.push({ code, name: name.slice(0, 200), category: category.slice(0, 200), price: Number.isFinite(pr) && pr >= 0 ? pr : null })
//     })
//     return { ok, skipped, dup }
//   }, [grid, map])

//   const preview = parsed.ok.slice(0, 25)
//   const byCategory = useMemo(() => { const m = new Map<string, number>(); parsed.ok.forEach(r => { const k = explain(r, categories).category ?? 'No category yet'; m.set(k, (m.get(k) ?? 0) + 1) }); return [...m.entries()].sort((x, y) => y[1] - x[1]) }, [parsed, categories])
//   const guessed = useMemo(() => parsed.ok.slice(0, 2000).filter(r => r.category || likely(r, categories)).length, [parsed, categories])

//   async function run() {
//     setBusy(true); setErr(''); setProgress(0)
//     const total = { created: 0, updated: 0, mapped: 0, unmapped: 0, errors: [...parsed.skipped] }
//     try {
//       for (let i = 0; i < parsed.ok.length; i += CHUNK) {
//         const items = parsed.ok.slice(i, i + CHUNK).map(r => ({ productCode: r.code, name: r.name || null, categoryName: r.category || null, salePrice: r.price, businessId: business || null, isActive: true }))
//         const r: any = await api('/admin/loyalty/products/bulk', { method: 'POST', body: { items } })
//         total.created += r.created ?? 0; total.updated += r.updated ?? 0; total.mapped += r.mapped ?? 0; total.unmapped += r.unmapped ?? 0
//         total.errors.push(...(r.errors ?? []).map((m: string) => m.replace(/^Row (\d+)/, (_: string, n: string) => `Row ${Number(n) + i}`)))
//         setProgress(Math.min(100, Math.round(((i + items.length) / parsed.ok.length) * 100)))
//       }
//       setResult(total); onDone()
//     } catch (e) { setErr(`${(e as Error).message} (${total.created + total.updated} products were saved before the problem; you can run the same file again, it only updates.)`); setResult(total); onDone() }
//     setBusy(false)
//   }
//   function errorsCsv() {
//     const blob = new Blob(['﻿' + 'Problem\n' + result!.errors.map(e => `"${e.replace(/"/g, '""')}"`).join('\n')], { type: 'text/csv' })
//     const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = 'import-problems.csv'; a.click(); URL.revokeObjectURL(a.href)
//   }

//   return <Modal title="Upload product list" onClose={onClose}>
//     {!result && <>
//       <p className="points-note">Upload an Excel (.xlsx, .xls) or CSV file exported from Odoo, Shopify or your own list. It needs a product code column; name and category columns are optional. Codes already in the system are updated, new ones are added, and each product joins a category by its code prefix or name words (set in Loyalty rules, Categories) unless the sheet has a category column.</p>
//       <div className="actions gap"><input ref={input} type="file" accept=".xlsx,.xls,.csv,text/csv" hidden onChange={e => { pick(e.target.files?.[0]); e.target.value = '' }} />
//         <button className="primary" onClick={() => input.current?.click()}><Upload size={16} />{file ? 'Choose another file' : 'Choose file'}</button>
//         <button onClick={() => downloadTemplate()}><Download size={16} />Download template</button>{file && <span className="muted"><FileSpreadsheet size={14} /> {file}</span>}</div>
//       {err && <div className="alert bad" role="alert">{err}</div>}
//       {file && <>
//         {Object.keys(sheets).length > 1 && <label className="fld"><span>Sheet</span><select value={sheet} onChange={e => changeSheet(e.target.value)}>{Object.keys(sheets).map(n => <option key={n}>{n}</option>)}</select></label>}
//         <div className="grid3">
//           {(['code', 'name', 'price', 'category'] as const).map(k => <label className="fld" key={k}><span>{k === 'code' ? 'Product code column *' : k === 'name' ? 'Name column' : k === 'price' ? 'Price column (optional)' : 'Category column (optional)'}</span>
//             <select value={map[k]} onChange={e => setMap({ ...map, [k]: e.target.value })}><option value="">{k === 'code' ? 'Choose…' : 'None'}</option>{headers.map((h, i) => <option key={i} value={i}>{h}</option>)}</select></label>)}
//         </div>
//         <label className="fld"><span>Business (leave empty if the codes are the same in every business)</span><select value={business} onChange={e => setBusiness(e.target.value)}><option value="">Every business</option>{b.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select></label>
//         <div className="stats"><Stat label="Rows in file" value={num(Math.max(0, grid.length - 1))} /><Stat label="Ready to import" value={num(parsed.ok.length)} /><Stat label="Skipped" value={num(parsed.skipped.length)} /><Stat label="Likely to get a category" value={num(guessed)} /></div>
//         {map.code === '' ? <div className="alert bad">Choose which column holds the product code.</div> : <>
//           <>
//             <div className="stats">{byCategory.map(([k, n]) => <Stat key={k} label={k} value={num(n)} />)}</div>
//             <Table rows={preview.map((r, i) => ({ id: i, ...r, ...explain(r, categories) }))} columns={[{ key: 'code', label: 'Code', render: r => <code>{r.code}</code> }, { key: 'name', label: 'Name' }, { key: 'price', label: 'Price', render: r => r.price == null ? '-' : String(r.price) }, { key: 'category', label: 'Category it will get', render: r => r.category ?? <Badge value="Pending" /> }, { key: 'how', label: 'Because' }]} />
//             <p className="muted">Showing the first {preview.length} rows. The totals above count every row in the file.</p></>
//           {parsed.skipped.length > 0 && <details><summary>{parsed.skipped.length} rows will be skipped</summary><ul>{parsed.skipped.slice(0, 20).map((s, i) => <li key={i}>{s}</li>)}</ul></details>}</>}
//         {busy && <div className="progress" role="progressbar" aria-valuenow={progress}><i style={{ width: progress + '%' }} /></div>}
//         <div className="actions"><button className="primary" disabled={busy || !parsed.ok.length} onClick={run}>{busy ? `Importing… ${progress}%` : `Import ${num(parsed.ok.length)} products`}</button></div>
//       </>}
//     </>}
//     {result && <>
//       {err && <div className="alert bad" role="alert">{err}</div>}
//       <div className="alert good" role="status">Done. {num(result.created)} added, {num(result.updated)} updated. {num(result.mapped)} have a category, {num(result.unmapped)} still need one.</div>
//       {result.unmapped > 0 && <p className="points-note">Products without a category earn no points until they get one. Add code prefixes or name words to the category (Loyalty rules, Categories), then press "Apply category rules" on this page, or set them one by one.</p>}
//       {result.errors.length > 0 && <><details><summary>{result.errors.length} problems</summary><ul>{result.errors.slice(0, 30).map((s, i) => <li key={i}>{s}</li>)}</ul></details><button onClick={errorsCsv}><Download size={16} />Download problem list</button></>}
//       <div className="actions"><button className="primary" onClick={onClose}>Close</button></div>
//     </>}
//   </Modal>
// }

// export function ProductList({ categories, embedded }: { categories: any[]; embedded?: boolean }) {
//   const qc = useQueryClient(); const b = useBusinesses(); const manage = can('loyalty.manage')
//   const [search, setSearch] = useState(''); const [unmapped, setUnmapped] = useState(false); const [cat, setCat] = useState(''); const [biz, setBiz] = useState(''); const [page, setPage] = useState(1)
//   const [m, setM] = useState<{ row?: any; upload?: boolean } | null>(null); const [note, setNote] = useState('')
//   const qs = `page=${page}&pageSize=15${search ? `&search=${encodeURIComponent(search)}` : ''}${unmapped ? '&unmapped=true' : ''}${cat ? `&loyaltyCategoryId=${cat}` : ''}${biz ? `&businessId=${biz}` : ''}`
//   const q = useData<any>(`/admin/loyalty/products?${qs}`); const sum = useData<any>('/admin/loyalty/products/summary')
//   const cats = categories.map(c => ({ value: c.id, label: c.nameEn }))
//   const fields: Field[] = [{ name: 'productCode', label: 'Product code (as in your billing system)', required: true }, { name: 'name', label: 'Name' }, { name: 'salePrice', label: 'Selling price (KWD)', type: 'number' }, { name: 'loyaltyCategoryId', label: 'Category', type: 'select', options: cats }, { name: 'businessId', label: 'Business (empty = every business)', type: 'select', options: b.options }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
//   const refresh = () => qc.invalidateQueries()
//   const body = <>
//     <div className="stats"><Stat label="Products" value={num(sum.data?.total ?? 0)} /><Stat label="With a category" value={num(sum.data?.mapped ?? 0)} /><Stat label="Without a category" value={num(sum.data?.unmapped ?? 0)} />
//       {(sum.data?.byCategory ?? []).slice(0, 4).map((c: any) => <Stat key={c.name} label={c.name} value={num(c.count)} />)}</div>
//     {note && <div className="alert good" role="status">{note}</div>}
//     <div className="card"><div className="toolbar"><div className="search"><input aria-label="Search" placeholder="Search code or name" value={search} onChange={e => { setSearch(e.target.value); setPage(1) }} /></div>
//       <select aria-label="Category" value={cat} onChange={e => { setCat(e.target.value); setPage(1) }}><option value="">All categories</option>{cats.map(c => <option key={c.value} value={c.value}>{c.label}</option>)}</select>
//       <select aria-label="Business" value={biz} onChange={e => { setBiz(e.target.value); setPage(1) }}><option value="">All businesses</option>{b.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select>
//       <label className="check"><input type="checkbox" checked={unmapped} onChange={e => { setUnmapped(e.target.checked); setPage(1) }} /> <span>Only without a category</span></label></div>
//       <ErrorBox error={q.error} />
//       <Table rows={q.data?.items ?? []} columns={[{ key: 'productCode', label: 'Code', render: r => <code>{r.productCode}</code> }, { key: 'name', label: 'Name' }, { key: 'salePrice', label: 'Price', render: r => r.salePrice == null ? '-' : String(r.salePrice) }, { key: 'stock', label: 'Stock', render: r => r.stock == null ? '-' : num(r.stock) }, { key: 'categoryName', label: 'Category', render: r => r.categoryName ?? <Badge value="Pending" /> }, { key: 'businessId', label: 'Business', render: r => r.businessId ? b.name(r.businessId) : 'All' }, { key: 'externalCategory', label: 'In the sheet / billing system' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }, { key: 'sold', label: 'Availability', render: r => r.stock != null ? (r.stock === 0 ? <span style={{ color: '#b91c1c', fontWeight: 600 }}>Sold out</span> : <span style={{ color: '#15803d' }}>In stock</span>) : r.sold ? <span title={'Sold on bill ' + r.soldOnReceipt} style={{ color: '#b45309', fontWeight: 600 }}>Sold ({r.soldOnReceipt})</span> : <span style={{ color: '#15803d' }}>Available</span> }]}
//         actions={manage ? r => <button className="small" onClick={() => setM({ row: r })}>Edit</button> : undefined} />
//       {q.data?.totalPages > 1 && <div className="pager"><button disabled={page <= 1} onClick={() => setPage(page - 1)}>Previous</button><span>{page} / {q.data.totalPages}</span><button disabled={page >= q.data.totalPages} onClick={() => setPage(page + 1)}>Next</button></div>}</div>
//     {m?.upload && <ImportModal categories={categories} onClose={() => setM(null)} onDone={refresh} />}
//     {m && !m.upload && <Modal title="Product" onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? { isActive: true }} submit="Save" onSubmit={async v => { await api(m.row ? `/admin/loyalty/products/${m.row.id}` : '/admin/loyalty/products', { method: m.row ? 'PUT' : 'POST', body: v }); setM(null); refresh() }} /></Modal>}
//   </>
//   const actions = manage && <>
//     <button onClick={async () => { try { const r: any = await api('/admin/loyalty/products/apply-rules', { method: 'POST' }); setNote(`Checked ${r.checked} products without a category: ${r.assigned} assigned by the code and name rules, ${r.stillWithoutCategory} still without one.`); refresh() } catch (e) { setNote((e as Error).message) } }}>Apply category rules</button>
//     <button onClick={() => downloadTemplate()}><Download size={16} />Template</button>
//     <button className="primary" onClick={() => setM({ upload: true })}><Upload size={16} />Upload Excel / CSV</button>
//     <button onClick={() => setM({})}><Plus size={16} />Add product</button></>
//   return embedded ? <div className="card pad"><div className="actions gap"><h3>Products</h3>{actions}</div>{body}</div>
//     : <Page title="Products" hint="Product codes and the loyalty category each one belongs to. Upload a list from Excel or CSV, or let Odoo and Shopify fill it." actions={actions}>{body}</Page>
// }

// export function ProductsPage() {
//   const c = useData<any>('/admin/loyalty/rules')
//   return <ProductList categories={c.data?.categories ?? []} />
// }

import { useMemo, useRef, useState } from 'react'
import { useQueryClient } from '@tanstack/react-query'
import { Download, FileSpreadsheet, Plus, Upload } from 'lucide-react'
import { api } from '../lib/api'
import { Badge, ErrorBox, Field, Form, Modal, Page, Stat, Table, num, useData } from '../lib/ui'
import { can, useBusinesses } from './resources'

type Row = { code: string; name: string; category: string; price: number | null }
const CHUNK = 1000

// -------- reading a sheet --------
const norm = (s: unknown) => String(s ?? '').replace(/ /g, ' ').replace(/\s+/g, ' ').trim()
const GUESS = {
  code: ['internal reference', 'product code', 'item code', 'sku', 'code', 'reference', 'barcode', 'default code', 'ref'],
  name: ['product name', 'item name', 'name', 'description', 'product', 'title'],
  price: ['sales price', 'sale price', 'selling price', 'unit price', 'list price', 'price'],
  category: ['product category', 'category', 'type', 'group', 'department'],
}
const guess = (headers: string[], keys: string[]) => {
  const h = headers.map(x => x.toLowerCase())
  for (const k of keys) { const i = h.findIndex(x => x === k); if (i >= 0) return String(i) }
  for (const k of keys) { const i = h.findIndex(x => x.includes(k)); if (i >= 0) return String(i) }
  return ''
}

/** Same idea as the server: longest code prefix wins, then the first category (by order) whose word is in the name. Only a preview; the server decides. */
function explain(r: Row, categories: any[]): { category: string | null; how: string } {
  if (r.category) return { category: r.category, how: 'Category column in the sheet' }
  const code = r.code.toUpperCase().replace(/\s+/g, '')
  let best: { len: number; name: string; p: string } | null = null
  for (const c of categories) for (const p of String(c.codePrefixes ?? '').split(/[,;\n|]/).map(x => x.trim().toUpperCase()).filter(Boolean)) {
    if (code.startsWith(p.replace(/\s+/g, '')) && (!best || p.length > best.len)) best = { len: p.length, name: c.nameEn, p }
  }
  if (best) return { category: best.name, how: `Code starts with "${best.p}"` }
  const name = r.name.toLowerCase()
  const ordered = [...categories].filter(c => c.isActive !== false).sort((x, y) => (x.sortOrder ?? 0) - (y.sortOrder ?? 0))
  for (const c of ordered) for (const w of String(c.nameKeywords ?? '').split(/[,;\n|]/).map(x => x.trim().toLowerCase()).filter(Boolean)) {
    if (name.includes(w)) return { category: c.nameEn, how: `Name has "${w}"` }
  }
  return { category: null, how: 'No rule matches' }
}
function likely(r: Row, categories: any[]): string | null { return explain(r, categories).category }

export async function downloadTemplate() {
  const XLSX = await import('xlsx')
  const ws = XLSX.utils.aoa_to_sheet([['Internal Reference', 'Name', 'Category (optional)'], ['ACC-1001', 'Phone case clear', 'Accessories'], ['DEV-2001', 'Smartphone X 128GB', 'Devices']])
  ws['!cols'] = [{ wch: 22 }, { wch: 44 }, { wch: 22 }]
  const wb = XLSX.utils.book_new(); XLSX.utils.book_append_sheet(wb, ws, 'Products'); XLSX.writeFile(wb, 'maskhur-products-template.xlsx')
}

function ImportModal({ categories, onClose, onDone }: { categories: any[]; onClose: () => void; onDone: () => void }) {
  const b = useBusinesses(); const input = useRef<HTMLInputElement>(null)
  const [file, setFile] = useState(''); const [sheets, setSheets] = useState<Record<string, unknown[][]>>({}); const [sheet, setSheet] = useState('')
  const [map, setMap] = useState({ code: '', name: '', category: '', price: '' }); const [business, setBusiness] = useState('')
  const [err, setErr] = useState(''); const [busy, setBusy] = useState(false); const [progress, setProgress] = useState(0)
  const [result, setResult] = useState<{ created: number; updated: number; mapped: number; unmapped: number; errors: string[] } | null>(null)

  const grid = sheets[sheet] ?? []
  const headers = (grid[0] ?? []).map((h, i) => norm(h) || `Column ${i + 1}`)

  async function pick(f: File | undefined) {
    if (!f) return
    setErr(''); setResult(null)
    try {
      if (f.size > 25 * 1024 * 1024) throw new Error('The file is larger than 25 MB.')
      const XLSX = await import('xlsx')
      const wb = XLSX.read(await f.arrayBuffer(), { type: 'array' })
      const all: Record<string, unknown[][]> = {}
      for (const n of wb.SheetNames) { const rows = XLSX.utils.sheet_to_json<unknown[]>(wb.Sheets[n], { header: 1, blankrows: false, defval: '' }); if (rows.length) all[n] = rows }
      const names = Object.keys(all)
      if (!names.length) throw new Error('No rows found in this file.')
      const first = names[0]; const h = (all[first][0] ?? []).map((x, i) => norm(x) || `Column ${i + 1}`)
      setFile(f.name); setSheets(all); setSheet(first)
      setMap({ code: guess(h, GUESS.code), name: guess(h, GUESS.name), category: guess(h, GUESS.category), price: guess(h, GUESS.price) })
    } catch (e) { setErr((e as Error).message || 'This file could not be read. Use .xlsx, .xls or .csv.'); setFile(''); setSheets({}); setSheet('') }
  }
  function changeSheet(n: string) {
    setSheet(n); const h = (sheets[n][0] ?? []).map((x, i) => norm(x) || `Column ${i + 1}`)
    setMap({ code: guess(h, GUESS.code), name: guess(h, GUESS.name), category: guess(h, GUESS.category), price: guess(h, GUESS.price) })
  }

  const parsed = useMemo(() => {
    const ok: Row[] = []; const skipped: string[] = []; const seen = new Set<string>(); let dup = 0
    if (map.code === '') return { ok, skipped, dup }
    grid.slice(1).forEach((r, i) => {
      const code = norm(r[Number(map.code)]).replace(/\s+/g, ' ')
      const name = map.name === '' ? '' : norm(r[Number(map.name)])
      const category = map.category === '' ? '' : norm(r[Number(map.category)])
      const pr = map.price === '' ? NaN : Number(String(r[Number(map.price)] ?? '').replace(/[^0-9.\-]/g, ''))
      if (!code) { skipped.push(`Row ${i + 2}: no product code.`); return }
      if (code.length > 100) { skipped.push(`Row ${i + 2}: code is longer than 100 characters.`); return }
      const key = code.toLowerCase(); if (seen.has(key)) { dup++; skipped.push(`Row ${i + 2} (${code}): the same code appears earlier in the file.`); return }
      seen.add(key); ok.push({ code, name: name.slice(0, 200), category: category.slice(0, 200), price: Number.isFinite(pr) && pr >= 0 ? pr : null })
    })
    return { ok, skipped, dup }
  }, [grid, map])

  const preview = parsed.ok.slice(0, 25)
  const byCategory = useMemo(() => { const m = new Map<string, number>(); parsed.ok.forEach(r => { const k = explain(r, categories).category ?? 'No category yet'; m.set(k, (m.get(k) ?? 0) + 1) }); return [...m.entries()].sort((x, y) => y[1] - x[1]) }, [parsed, categories])
  const guessed = useMemo(() => parsed.ok.slice(0, 2000).filter(r => r.category || likely(r, categories)).length, [parsed, categories])

  async function run() {
    setBusy(true); setErr(''); setProgress(0)
    const total = { created: 0, updated: 0, mapped: 0, unmapped: 0, errors: [...parsed.skipped] }
    try {
      for (let i = 0; i < parsed.ok.length; i += CHUNK) {
        const items = parsed.ok.slice(i, i + CHUNK).map(r => ({ productCode: r.code, name: r.name || null, categoryName: r.category || null, salePrice: r.price, businessId: business || null, isActive: true }))
        const r: any = await api('/admin/loyalty/products/bulk', { method: 'POST', body: { items } })
        total.created += r.created ?? 0; total.updated += r.updated ?? 0; total.mapped += r.mapped ?? 0; total.unmapped += r.unmapped ?? 0
        total.errors.push(...(r.errors ?? []).map((m: string) => m.replace(/^Row (\d+)/, (_: string, n: string) => `Row ${Number(n) + i}`)))
        setProgress(Math.min(100, Math.round(((i + items.length) / parsed.ok.length) * 100)))
      }
      setResult(total); onDone()
    } catch (e) { setErr(`${(e as Error).message} (${total.created + total.updated} products were saved before the problem; you can run the same file again, it only updates.)`); setResult(total); onDone() }
    setBusy(false)
  }
  function errorsCsv() {
    const blob = new Blob(['﻿' + 'Problem\n' + result!.errors.map(e => `"${e.replace(/"/g, '""')}"`).join('\n')], { type: 'text/csv' })
    const a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = 'import-problems.csv'; a.click(); URL.revokeObjectURL(a.href)
  }

  return <Modal title="Upload product list" onClose={onClose}>
    {!result && <>
      <p className="points-note">Upload an Excel (.xlsx, .xls) or CSV file exported from Odoo, Shopify or your own list. It needs a product code column; name and category columns are optional. Codes already in the system are updated, new ones are added, and each product joins a category by its code prefix or name words (set in Loyalty rules, Categories) unless the sheet has a category column.</p>
      <div className="actions gap"><input ref={input} type="file" accept=".xlsx,.xls,.csv,text/csv" hidden onChange={e => { pick(e.target.files?.[0]); e.target.value = '' }} />
        <button className="primary" onClick={() => input.current?.click()}><Upload size={16} />{file ? 'Choose another file' : 'Choose file'}</button>
        <button onClick={() => downloadTemplate()}><Download size={16} />Download template</button>{file && <span className="muted"><FileSpreadsheet size={14} /> {file}</span>}</div>
      {err && <div className="alert bad" role="alert">{err}</div>}
      {file && <>
        {Object.keys(sheets).length > 1 && <label className="fld"><span>Sheet</span><select value={sheet} onChange={e => changeSheet(e.target.value)}>{Object.keys(sheets).map(n => <option key={n}>{n}</option>)}</select></label>}
        <div className="grid3">
          {(['code', 'name', 'price', 'category'] as const).map(k => <label className="fld" key={k}><span>{k === 'code' ? 'Product code column *' : k === 'name' ? 'Name column' : k === 'price' ? 'Price column (optional)' : 'Category column (optional)'}</span>
            <select value={map[k]} onChange={e => setMap({ ...map, [k]: e.target.value })}><option value="">{k === 'code' ? 'Choose…' : 'None'}</option>{headers.map((h, i) => <option key={i} value={i}>{h}</option>)}</select></label>)}
        </div>
        <label className="fld"><span>Business (leave empty if the codes are the same in every business)</span><select value={business} onChange={e => setBusiness(e.target.value)}><option value="">Every business</option>{b.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select></label>
        <div className="stats"><Stat label="Rows in file" value={num(Math.max(0, grid.length - 1))} /><Stat label="Ready to import" value={num(parsed.ok.length)} /><Stat label="Skipped" value={num(parsed.skipped.length)} /><Stat label="Likely to get a category" value={num(guessed)} /></div>
        {map.code === '' ? <div className="alert bad">Choose which column holds the product code.</div> : <>
          <>
            <div className="stats">{byCategory.map(([k, n]) => <Stat key={k} label={k} value={num(n)} />)}</div>
            <Table rows={preview.map((r, i) => ({ id: i, ...r, ...explain(r, categories) }))} columns={[{ key: 'code', label: 'Code', render: r => <code>{r.code}</code> }, { key: 'name', label: 'Name' }, { key: 'price', label: 'Price', render: r => r.price == null ? '-' : String(r.price) }, { key: 'category', label: 'Category it will get', render: r => r.category ?? <Badge value="Pending" /> }, { key: 'how', label: 'Because' }]} />
            <p className="muted">Showing the first {preview.length} rows. The totals above count every row in the file.</p></>
          {parsed.skipped.length > 0 && <details><summary>{parsed.skipped.length} rows will be skipped</summary><ul>{parsed.skipped.slice(0, 20).map((s, i) => <li key={i}>{s}</li>)}</ul></details>}</>}
        {busy && <div className="progress" role="progressbar" aria-valuenow={progress}><i style={{ width: progress + '%' }} /></div>}
        <div className="actions"><button className="primary" disabled={busy || !parsed.ok.length} onClick={run}>{busy ? `Importing… ${progress}%` : `Import ${num(parsed.ok.length)} products`}</button></div>
      </>}
    </>}
    {result && <>
      {err && <div className="alert bad" role="alert">{err}</div>}
      <div className="alert good" role="status">Done. {num(result.created)} added, {num(result.updated)} updated. {num(result.mapped)} have a category, {num(result.unmapped)} still need one.</div>
      {result.unmapped > 0 && <p className="points-note">Products without a category earn no points until they get one. Add code prefixes or name words to the category (Loyalty rules, Categories), then press "Apply category rules" on this page, or set them one by one.</p>}
      {result.errors.length > 0 && <><details><summary>{result.errors.length} problems</summary><ul>{result.errors.slice(0, 30).map((s, i) => <li key={i}>{s}</li>)}</ul></details><button onClick={errorsCsv}><Download size={16} />Download problem list</button></>}
      <div className="actions"><button className="primary" onClick={onClose}>Close</button></div>
    </>}
  </Modal>
}

export function ProductList({ categories, embedded }: { categories: any[]; embedded?: boolean }) {
  const qc = useQueryClient(); const b = useBusinesses(); const manage = can('loyalty.manage')
  const [search, setSearch] = useState(''); const [unmapped, setUnmapped] = useState(false); const [cat, setCat] = useState(''); const [biz, setBiz] = useState(''); const [page, setPage] = useState(1)
  const [m, setM] = useState<{ row?: any; upload?: boolean } | null>(null); const [note, setNote] = useState('')
  const qs = `page=${page}&pageSize=15${search ? `&search=${encodeURIComponent(search)}` : ''}${unmapped ? '&unmapped=true' : ''}${cat ? `&loyaltyCategoryId=${cat}` : ''}${biz ? `&businessId=${biz}` : ''}`
  const q = useData<any>(`/admin/loyalty/products?${qs}`); const sum = useData<any>('/admin/loyalty/products/summary')
  const cats = categories.map(c => ({ value: c.id, label: c.nameEn }))
  const fields: Field[] = [{ name: 'productCode', label: 'Product code (as in your billing system)', required: true }, { name: 'name', label: 'Name' }, { name: 'salePrice', label: 'Selling price (KWD)', type: 'number' }, { name: 'loyaltyCategoryId', label: 'Category', type: 'select', options: cats }, { name: 'businessId', label: 'Business (empty = every business)', type: 'select', options: b.options }, { name: 'isActive', label: 'Active', type: 'checkbox' }]
  const refresh = () => qc.invalidateQueries()
  const body = <>
    <div className="stats"><Stat label="Products" value={num(sum.data?.total ?? 0)} /><Stat label="With a category" value={num(sum.data?.mapped ?? 0)} /><Stat label="Without a category" value={num(sum.data?.unmapped ?? 0)} />
      {(sum.data?.byCategory ?? []).slice(0, 4).map((c: any) => <Stat key={c.name} label={c.name} value={num(c.count)} />)}</div>
    {note && <div className="alert good" role="status">{note}</div>}
    <div className="card"><div className="toolbar"><div className="search"><input aria-label="Search" placeholder="Search code or name" value={search} onChange={e => { setSearch(e.target.value); setPage(1) }} /></div>
      <select aria-label="Category" value={cat} onChange={e => { setCat(e.target.value); setPage(1) }}><option value="">All categories</option>{cats.map(c => <option key={c.value} value={c.value}>{c.label}</option>)}</select>
      <select aria-label="Business" value={biz} onChange={e => { setBiz(e.target.value); setPage(1) }}><option value="">All businesses</option>{b.options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}</select>
      <label className="check"><input type="checkbox" checked={unmapped} onChange={e => { setUnmapped(e.target.checked); setPage(1) }} /> <span>Only without a category</span></label></div>
      <ErrorBox error={q.error} />
      <Table rows={q.data?.items ?? []} columns={[{ key: 'productCode', label: 'Code', render: r => <code>{r.productCode}</code> }, { key: 'name', label: 'Name' }, { key: 'salePrice', label: 'Price', render: r => r.salePrice == null ? '-' : String(r.salePrice) }, { key: 'stock', label: 'Stock', render: r => r.stock == null ? '-' : num(r.stock) }, { key: 'categoryName', label: 'Category', render: r => r.categoryName ?? <Badge value="Pending" /> }, { key: 'businessId', label: 'Business', render: r => r.businessId ? b.name(r.businessId) : 'All' }, { key: 'externalCategory', label: 'In the sheet / billing system' }, { key: 'isActive', label: 'Status', render: r => <Badge value={r.isActive} /> }, { key: 'sold', label: 'Availability', render: r => r.stock != null ? (r.stock === 0 ? <span style={{ color: '#b91c1c', fontWeight: 600 }}>Sold out</span> : <span style={{ color: '#15803d' }}>In stock</span>) : r.sold ? <span title={'Sold on bill ' + r.soldOnReceipt} style={{ color: '#b45309', fontWeight: 600 }}>Sold ({r.soldOnReceipt})</span> : <span style={{ color: '#15803d' }}>Available</span> }]}
        actions={manage ? r => <button className="small" onClick={() => setM({ row: r })}>Edit</button> : undefined} />
      {q.data?.totalPages > 1 && <div className="pager"><button disabled={page <= 1} onClick={() => setPage(page - 1)}>Previous</button><span>{page} / {q.data.totalPages}</span><button disabled={page >= q.data.totalPages} onClick={() => setPage(page + 1)}>Next</button></div>}</div>
    {m?.upload && <ImportModal categories={categories} onClose={() => setM(null)} onDone={refresh} />}
    {m && !m.upload && <Modal title="Product" onClose={() => setM(null)}><Form fields={fields} initial={m.row ?? { isActive: true }} submit="Save" onSubmit={async v => { await api(m.row ? `/admin/loyalty/products/${m.row.id}` : '/admin/loyalty/products', { method: m.row ? 'PUT' : 'POST', body: v }); setM(null); refresh() }} /></Modal>}
  </>
  const actions = manage && <>
    <button onClick={async () => { try { const r: any = await api('/admin/loyalty/products/apply-rules', { method: 'POST' }); setNote(`Checked ${r.checked} products without a category: ${r.assigned} assigned by the code and name rules, ${r.stillWithoutCategory} still without one.`); refresh() } catch (e) { setNote((e as Error).message) } }}>Apply category rules</button>
    <button onClick={() => downloadTemplate()}><Download size={16} />Template</button>
    <button className="primary" onClick={() => setM({ upload: true })}><Upload size={16} />Upload Excel / CSV</button>
    <button onClick={() => setM({})}><Plus size={16} />Add product</button></>
  return embedded ? <div className="card pad"><div className="actions gap"><h3>Products</h3>{actions}</div>{body}</div>
    : <Page title="Products" hint="Product codes and the loyalty category each one belongs to. Upload a list from Excel or CSV, or let Odoo and Shopify fill it." actions={actions}>{body}</Page>
}

export function ProductsPage() {
  const c = useData<any>('/admin/loyalty/rules')
  return <ProductList categories={c.data?.categories ?? []} />
}