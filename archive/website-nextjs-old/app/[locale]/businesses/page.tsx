import { getBusinesses } from '../../../lib/api'
import { check, dict } from '../../../lib/i18n'
import { Businesses } from '../../../lib/ui'
export const dynamic = 'force-dynamic'
export default async function Page({ params, searchParams }: { params: Promise<{ locale: string }>; searchParams: Promise<{ q?: string }> }) {
  const l = check((await params).locale), t = dict(l), q = String((await searchParams).q ?? '').toLowerCase()
  const all = await getBusinesses()
  return <section className="wrap"><h1>{t.businessesTitle}</h1><form className="search"><input name="q" defaultValue={q} placeholder={t.search} aria-label={t.search} /><button className="btn gold">{t.search}</button></form>
    <Businesses locale={l} items={all?.filter(b => `${b.nameEn} ${b.nameAr} ${b.category}`.toLowerCase().includes(q)) ?? null} /></section>
}
