// Sample data used only when VITE_DEMO=true. Nothing here reaches a server.
const id = () => crypto.randomUUID()
const day = (n: number) => new Date(Date.now() - n * 864e5).toISOString()
const names = ['Mobile2000', 'Xmartmobiles', 'IHM Electronics', 'Lzel Technologies', 'Kingline', '2000 Smarthome', 'Aslitech', '90 Percent', 'UPtickmark', 'LAROSA', 'Homoud Towers', 'GrandeBeach', 'GrandeSuperior']
const cats = ['Electronics', 'Mobile retail', 'Electronics', 'Technology', 'Distribution', 'Smart home', 'Technology', 'Accessories', 'Software', 'Resort', 'Accommodation', 'Financial services', 'Financial services']
const businesses = names.map((n, i) => ({ id: `b${i + 1}`, nameEn: n, nameAr: n, category: cats[i], isActive: true, contactPhone: '+965 2200 00' + String(i).padStart(2, '0'), createdAt: day(90 - i) }))
const people = ['Noura Al-Sabah', 'Fahad Al-Mutairi', 'Dalal Hassan', 'Yousef Karim', 'Maryam Ali', 'Bader Saleh']
const members = people.map((n, i) => ({ id: `m${i + 1}`, membershipNumber: `MSK-1000${i + 1}`, fullName: n, phoneNumber: `+9655000000${i + 1}`, email: `member${i + 1}@example.com`, status: i === 4 ? 'Suspended' : 'Active', tierCode: ['BLUE', 'SILVER', 'GOLD', 'PLATINUM'][i % 4], tierName: ['Blue', 'Silver', 'Gold', 'Platinum'][i % 4], tierColor: ['#2563eb', '#94a3b8', '#d4a017', '#475569'][i % 4], createdAt: day(i * 6) }))
const db: Record<string, any[]> = {
  '/admin/businesses': businesses, '/businesses': businesses, '/members': members,
  branches: [{ id: 'br1', businessId: 'b1', name: 'Salmiya', address: 'Salem Al Mubarak St', city: 'Salmiya', phone: '+965 2200 1111', isActive: true }],
  '/offers': [{ id: 'o1', businessId: 'b1', title: 'Double points weekend', description: 'Earn 2x on accessories', startsAt: day(2), endsAt: day(-20), status: 'Approved' }, { id: 'o2', businessId: 'b10', title: 'Chalet midweek stay', startsAt: day(5), endsAt: day(-30), status: 'Approved' }],
  '/admin/banners': [{ id: 'bn1', title: 'Welcome to Maskhur', imageUrl: 'https://example.com/banner.jpg', sortOrder: 1, isActive: true }],
  '/business/staff': [{ id: 's1', fullName: 'Ahmed Nasser', email: 'ahmed@example.com', isActive: true, branchIds: ['br1'] }],
  '/admin/users': [{ id: 'u1', fullName: 'Platform Admin', email: 'admin@example.com', isActive: true, mfaEnabled: true, createdAt: day(100) }],
  '/admin/roles': ['Super Admin', 'Programme Admin', 'Finance Specialist', 'Customer Support', 'Business Manager', 'Branch Manager', 'Cashier'].map((n, i) => ({ id: `r${i}`, name: n, isSystem: true })),
  '/admin/points/adjustments': [{ id: 'a1', memberId: 'm1', points: 500, reason: 'Missed receipt', status: 'Pending', createdAt: day(1) }],
  '/admin/settlements': [0, 1, 9].map((b, i) => ({ id: `st${i}`, businessId: `b${b + 1}`, periodStart: day(35), periodEnd: day(5), totalSales: 18250 - i * 3000, pointsEarned: 500000 - i * 90000, pointsRedeemed: 320000 - i * 40000, redemptionValue: 320 - i * 40, netPayable: 180 - i * 50, status: ['Generated', 'Approved', 'Paid'][i] })),
  '/business/transactions': [1, 2, 3, 4].map(i => ({ id: `t${i}`, receiptNumber: `INV-${2040 + i}`, grossAmount: 45.5 * i, eligibleAmount: 45.5 * i, pointsAwarded: 455 * i, status: 'Completed', createdAt: day(i) })),
  '/support/tickets': [{ id: 'k1', subject: 'Points missing', category: 'Points', status: 'Open', createdAt: day(2) }],
  '/admin/audit-logs': [{ id: 'l1', action: 'business.updated', entityType: 'Business', createdAt: day(1), ipAddress: '10.0.0.4' }],
  '/admin/loyalty/redeem-rules': [{ id: 'rr1', minPoints: 1000, maxPercentOfBill: 100, effectiveFrom: day(30), isActive: true }],
  '/admin/permissions': ['members.view', 'offers.approve', 'settlements.view'].map(c => ({ id: c, code: c })),
}
const categories: any[] = [['ACCESSORIES', 'Accessories', 'إكسسوارات', 'ACC-', 'case, charger, cable, كفر'], ['DEVICES', 'Devices', 'أجهزة', 'DEV-', 'phone, tablet'], ['SERVICES', 'Services', 'خدمات', 'SRV-', 'repair, setup'], ['GADGETS', 'Gadgets', 'أدوات ذكية', 'GDG-', 'watch, speaker']].map(([code, nameEn, nameAr, codePrefixes, nameKeywords], i) => ({ id: `c${i + 1}`, code, nameEn, nameAr, codePrefixes, nameKeywords, sortOrder: (i + 1) * 10, isActive: true, productCount: [42, 31, 8, 19][i] }))
let earnRules: any[] = categories.map((c, i) => ({ id: `e${i + 1}`, loyaltyCategoryId: c.id, category: c.nameEn, pointsPerCurrencyUnit: [15, 5, 10, 10][i], effectiveFrom: day(30), isActive: true }))
const tiers: any[] = [['BLUE', 'Blue', '#2563eb', 0, 0, 1, 0, 0, 0], ['SILVER', 'Silver', '#94a3b8', 300, 3, 1.25, 0, 250, 0], ['GOLD', 'Gold', '#d4a017', 1000, 10, 1.5, 10, 500, 0], ['PLATINUM', 'Platinum', '#475569', 2500, 20, 2, 20, 1000, 0]].map(([code, nameEn, colorHex, minQualifyingSpend, minTransactions, earnMultiplier, redeemBonusPercent, upgradeBonusPoints], i) => ({ id: `t${i + 1}`, code, rank: i + 1, nameEn, nameAr: nameEn, colorHex, minQualifyingSpend, minTransactions, qualificationMonths: 12, earnMultiplier, redeemBonusPercent, upgradeBonusPoints, benefitsEn: ['Welcome offers', 'Early sale access', 'Free delivery, birthday gift', 'Priority support, VIP events'][i], benefitsAr: '', isActive: true }))
const products: any[] = ([['ACC-1001', 'Phone case', 0], ['DEV-2001', 'Smartphone X', 1], ['SRV-3001', 'Screen repair', 2], ['GDG-4001', 'Smart watch', 3], ['ZZZ-0001', 'Unmapped item', -1]] as [string, string, number][]).map(([productCode, name, c], i) => ({ id: `p${i + 1}`, productCode, name, loyaltyCategoryId: c >= 0 ? categories[c].id : null, categoryName: c >= 0 ? categories[c].nameEn : null, businessId: null, source: 'Manual', salePrice: 5 + i, isActive: true }))
const integrations: any[] = [{ id: 'i1', provider: 'Odoo', businessId: 'b1', name: 'Salmiya Odoo POS', baseUrl: 'https://demo.odoo.com', database: 'demo', username: 'api@demo.com', apiKeyPrefix: 'mk_demo', isActive: true, lastSyncAt: day(1), lastSyncMessage: 'Imported 120 products.' }]
const tierOf = (points: number) => points >= 2500 ? 3 : points >= 1000 ? 2 : points >= 300 ? 1 : 0
const tierView = (i: number) => ({ tierCode: tiers[i].code, tierName: tiers[i].nameEn, tierColor: tiers[i].colorHex, earnMultiplier: tiers[i].earnMultiplier })
let setting = { pointValue: 0.001, pendingDays: 7, expiryMonths: 12, effectiveFrom: day(30) }
const messages = [{ id: 'g1', senderType: 'member', body: 'My purchase points are not showing.', createdAt: day(2) }]
const rows = (l: string[]) => l.map((label, i) => ({ label, value: [820, 640, 910, 760, 1080, 990][i] }))
const paged = (items: any[], q: URLSearchParams) => {
  const s = q.get('search')?.toLowerCase(), page = +(q.get('page') ?? 1), size = +(q.get('pageSize') ?? 20)
  const f = s ? items.filter(x => JSON.stringify(x).toLowerCase().includes(s)) : items
  return { items: f.slice((page - 1) * size, page * size), page, pageSize: size, totalCount: f.length, totalPages: Math.ceil(f.length / size) }
}
export async function demoRequest(full: string, method: string, body: any): Promise<any> {
  const [path, qs] = full.split('?'); const q = new URLSearchParams(qs); const p = path.split('/').filter(Boolean)
  await new Promise(r => setTimeout(r, 120))
  if (path === '/admin/reports/members') return { totalMembers: 4820, newMembers: 312, activeMembers: 2975, rows: rows(['Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']) }
  if (path.endsWith('/reports/points')) return { earned: 1250000, redeemed: 430000, expired: 12000, rows: rows(['Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']) }
  if (path.endsWith('/reports/sales')) return { totalSales: 52340.75, transactionCount: 1284, rows: rows(['Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']) }
  if (path.endsWith('/reports/settlements')) return { totalPayable: 4210.5, totalPaid: 3100, rows: rows(['Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']) }
  if (path === '/pos/members/lookup') {
    const max = body.billAmount ? Math.min(4350, Math.floor(body.billAmount * 1000 * 0.6)) : 0
    return { memberId: 'm1', fullName: members[0].fullName, membershipNumber: members[0].membershipNumber, barcode: 'MSK10001', availablePoints: 4350, pendingPoints: 620, redeemableValue: 4.35, canRedeem: true, ...tierView(2), minRedeemPoints: 1000, maxRedeemPercent: 60, maxRedeemablePoints: max, maxDiscountAmount: max * setting.pointValue }
  }
  if (path === '/pos/transactions') {
    const ls = (body.lines ?? []).map((l: any) => { const pr = products.find(x => x.productCode === l.productCode); const c = categories.find(x => x.id === pr?.loyaltyCategoryId); const rate = earnRules.find(r => r.loyaltyCategoryId === c?.id)?.pointsPerCurrencyUnit ?? 10; return { ...l, productName: pr?.name, category: c?.nameEn ?? l.category, pointsAwarded: Math.floor(l.lineAmount * rate * 1.5) } })
    return { id: id(), ...body, lines: ls, pointsAwarded: ls.reduce((s: number, l: any) => s + l.pointsAwarded, 0), pointsArePending: true, tierUpgradedTo: null, status: 'Completed' }
  }
  if (/^\/admin\/members\/[^/]+\/tier$/.test(path) || path === '/me/tier') { const i = tierOf(4350); return { current: tiers[i], next: tiers[i + 1] ?? null, qualifyingSpend: 1240, qualifyingTransactions: 12, spendRemaining: Math.max(0, (tiers[i + 1]?.minQualifyingSpend ?? 0) - 1240), transactionsRemaining: Math.max(0, (tiers[i + 1]?.minTransactions ?? 0) - 12), progressPercent: 50, upgradedAt: day(20), tiers, history: [{ id: 'h1', fromTier: 'Silver', toTier: 'Gold', qualifyingSpend: 1000, qualifyingTransactions: 10, reason: 'Reached the Gold conditions', createdAt: day(20) }] } }
  if (path === '/admin/loyalty/tiers/reevaluate') return { evaluated: members.length, upgraded: 2 }
  if (/^\/admin\/loyalty\/(categories|tiers|earn-rules|redeem-rules|products)\/(?!bulk$|apply-rules$|summary$)[^/]+$/.test(path) && method !== 'GET') { const list = p[2] === 'categories' ? categories : p[2] === 'tiers' ? tiers : p[2] === 'earn-rules' ? earnRules : p[2] === 'products' ? products : db['/admin/loyalty/redeem-rules']; const t = list.find(x => x.id === p[3]); if (t) Object.assign(t, body); return t ?? {} }
  if (path === '/admin/loyalty/categories' && method === 'POST') { const x = { id: id(), productCount: 0, isActive: true, ...body }; categories.push(x); return x }
  if (path === '/admin/loyalty/products/apply-rules') { let n = 0; for (const x of products) if (!x.loyaltyCategoryId) { const c = categories.find(c => c.codePrefixes && String(c.codePrefixes).split(',').some((pre: string) => x.productCode.toUpperCase().startsWith(pre.trim().toUpperCase()))); if (c) { x.loyaltyCategoryId = c.id; x.categoryName = c.nameEn; n++ } } return { checked: n + 1, assigned: n, stillWithoutCategory: 1, byCategory: {} } }
  if (path === '/admin/loyalty/products/summary') { const by = categories.map((c: any) => ({ loyaltyCategoryId: c.id, name: c.nameEn, count: products.filter(x => x.loyaltyCategoryId === c.id).length })).filter((x: any) => x.count); const un = products.filter(x => !x.loyaltyCategoryId).length; return { total: products.length, mapped: products.length - un, unmapped: un, byCategory: by } }
  if (path === '/admin/loyalty/products/bulk') { let created = 0, updated = 0, mapped = 0, unmapped = 0; for (const it of body.items ?? []) { const code = String(it.productCode); const up = code.toUpperCase(); const c = categories.find((c: any) => c.nameEn === it.categoryName || c.code === it.categoryName) ?? categories.find((c: any) => String(c.codePrefixes ?? '').split(',').map((s: string) => s.trim().toUpperCase()).filter(Boolean).some((p: string) => up.startsWith(p))); const ex = products.find(x => x.productCode.toLowerCase() === code.toLowerCase()); if (ex) { updated++; if (it.name) ex.name = it.name; if (!ex.loyaltyCategoryId && c) ex.loyaltyCategoryId = c.id; if (ex.loyaltyCategoryId) mapped++; else unmapped++ } else { created++; products.unshift({ id: id(), source: 'Manual', isActive: true, productCode: code, name: it.name || code, loyaltyCategoryId: c?.id ?? null, categoryName: c?.nameEn ?? null, externalCategory: it.categoryName ?? null, businessId: it.businessId ?? null }); if (c) mapped++; else unmapped++ } } return { created, updated, mapped, unmapped, errors: [] } }
  if (path === '/admin/loyalty/products') { if (method === 'POST') { const x = { id: id(), source: 'Manual', isActive: true, ...body }; products.unshift(x); return x } const un = q.get('unmapped') === 'true'; return paged(un ? products.filter(x => !x.loyaltyCategoryId) : products, q) }
  if (path === '/admin/integrations' && method === 'POST') { const x = { id: id(), apiKeyPrefix: 'mk_new', isActive: true, ...body }; integrations.push(x); return x }
  if (path === '/admin/integrations') return integrations
  if (p[1] === 'integrations' && p[3] === 'test') return { ok: true, message: 'Connection works (demo).' }
  if (p[1] === 'integrations' && p[3] === 'sync-products') return { imported: 120, mapped: 96, message: 'Imported 120 products, 96 matched a category (demo).' }
  if (p[1] === 'integrations' && p[3] === 'rotate-key') return { name: integrations[0].name, apiKey: 'mk_demo_' + id().replace(/-/g, ''), webhookUrl: 'https://api.example.com/api/v1/integrations/odoo/' + p[2] + '/webhook' }
  if (path === '/pos/redemptions') return { id: id(), ...body, discountAmount: body.points * setting.pointValue, status: 'Hold', holdExpiresAt: new Date(Date.now() + 3e5).toISOString() }
  if (p[1] === 'redemptions') return { id: p[2], status: p[3] === 'cancel' ? 'Cancelled' : 'Confirmed' }
  if (p[3] === 'refund') return { id: id(), amount: body.amount ?? 45.5, pointsReversed: 455 }
  if (path === '/admin/loyalty/rules') return { categories, earnRules, redeemRules: db['/admin/loyalty/redeem-rules'], pointSetting: setting, tiers }
  if (path === '/admin/loyalty/point-settings') { if (method === 'PUT') setting = body; return setting }
  if (path === '/admin/loyalty/earn-rules' && method === 'POST') { earnRules = [...earnRules, { id: id(), ...body }]; return body }
  if (p[2] === 'wallet' || p[3] === 'wallet') return { availablePoints: 4350, pendingPoints: 620, expiringPoints: 300, totalEarned: 9800, totalRedeemed: 5000 }
  if (p[3] === 'ledger') return paged([{ id: 'x1', entryType: 'Earned', points: 450, balanceAfter: 4350, createdAt: day(1) }, { id: 'x2', entryType: 'Redeemed', points: -1000, balanceAfter: 3900, createdAt: day(8) }], q)
  if (p[0] === 'support' && p[2]) { if (p[3] === 'messages') { messages.push({ id: id(), senderType: 'staff', body: body.body, createdAt: day(0) }); return {} } return { ...db['/support/tickets'][0], messages } }
  if (p[0] === 'businesses' && p[2] === 'branches') return db.branches.filter(b => b.businessId === p[1])
  if (p[0] === 'admin' && p[3] === 'branches') { db.branches.push({ id: id(), businessId: p[2], isActive: true, ...body }); return body }
  if (path === '/admin/settlements/generate') return []
  if (p[3] === 'permissions') return method === 'GET' ? db['/admin/permissions'].slice(0, 2) : null
  if (method === 'GET' && db[path]) return path === '/admin/banners' || path.includes('permissions') || path.includes('redeem-rules') ? db[path] : paged(db[path], q)
  if (method === 'GET') { const base = '/' + p.slice(0, -1).join('/'); const f = db[base]?.find(x => x.id === p.at(-1)); if (f) return f }
  if (method === 'POST' && db[path]) { const x = { id: id(), createdAt: day(0), isActive: true, status: path.includes('adjust') ? 'Pending' : path.includes('offers') ? 'Draft' : undefined, ...body }; db[path].unshift(x); return x }
  if (path === '/admin/offers' && method === 'GET') return paged(db['/offers'], q)
  if (path === '/admin/offers') { const x = { id: id(), status: 'Draft', ...body }; db['/offers'].unshift(x); return x }
  const all = Object.values(db).flat(); const target = all.find(x => p.includes(x.id))
  if (target) {
    const verb = p.at(-1)!
    if (verb === 'status') Object.assign(target, body)
    else if (['approve', 'reject', 'submit', 'payment'].includes(verb)) target.status = { approve: 'Approved', reject: 'Rejected', submit: 'PendingApproval', payment: 'Paid' }[verb]
    else if (body) Object.assign(target, body)
    return target
  }
  if (path.endsWith('/export')) return new Blob(['business,net\nMobile2000,180'], { type: 'text/csv' })
  return {}
}
