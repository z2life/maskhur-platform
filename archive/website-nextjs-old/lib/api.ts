const API = process.env.API_URL ?? 'http://localhost:5001/api/v1'
export const DEMO = process.env.DEMO === 'true'
export type Business = { id: string; nameEn: string; nameAr: string; category: string; description?: string; logoUrl?: string }
export type Branch = { id: string; name: string; address: string; city: string; phone?: string; latitude?: number; longitude?: number; isActive: boolean }
export type Offer = { id: string; businessId: string; title: string; description?: string; endsAt: string; terms?: string }

const names = ['Mobile2000', 'Xmartmobiles', 'IHM Electronics', 'Lzel Technologies', 'Kingline', '2000 Smarthome', 'Aslitech', '90 Percent', 'UPtickmark', 'LAROSA', 'Homoud Towers', 'GrandeBeach', 'GrandeSuperior']
const cats = ['Mobiles and electronics', 'Mobile retail', 'Electronics', 'Technology and accessories', 'B2B distribution', 'Smart home', 'Technology and accessories', 'Mobile accessories', 'Software and digital', 'Resort and chalet', 'Accommodation', 'Financial services', 'Financial services']
const demoBusinesses: Business[] = names.map((n, i) => ({ id: `b${i + 1}`, nameEn: n, nameAr: n, category: cats[i] }))
const demoOffers: Offer[] = [{ id: 'o1', businessId: 'b1', title: 'Sample offer: double points weekend', description: 'Demo content only.', endsAt: '2026-12-31' }, { id: 'o2', businessId: 'b10', title: 'Sample offer: midweek chalet stay', description: 'Demo content only.', endsAt: '2027-01-31' }]

/** null means "could not load", so pages can say so instead of showing an empty programme. */
async function get<T>(path: string): Promise<T | null> {
  try {
    const r = await fetch(API + path, { next: { revalidate: 60 }, signal: AbortSignal.timeout(8000) })
    return r.ok ? (await r.json()).data as T : null
  } catch { return null }
}
export const getBusinesses = async () => DEMO ? demoBusinesses : (await get<{ items: Business[] }>('/businesses?pageSize=100'))?.items ?? null
export const getBusiness = async (id: string) => DEMO ? demoBusinesses.find(b => b.id === id) ?? null : get<Business>(`/businesses/${encodeURIComponent(id)}`)
export const getBranches = async (id: string) => DEMO ? [] as Branch[] : get<Branch[]>(`/businesses/${encodeURIComponent(id)}/branches`)
export const getOffers = async () => DEMO ? demoOffers : (await get<{ items: Offer[] }>('/offers?pageSize=50'))?.items ?? null
