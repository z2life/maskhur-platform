import { getBranches, getBusiness, getOffers } from '../../../../lib/api'
import { check, dict } from '../../../../lib/i18n'
import { bizName, Offers } from '../../../../lib/ui'
export const dynamic = 'force-dynamic'
export default async function Page({ params }: { params: Promise<{ locale: string; id: string }> }) {
  const p = await params, l = check(p.locale), t = dict(l)
  const [b, branches, offers] = await Promise.all([getBusiness(p.id), getBranches(p.id), getOffers()])
  if (!b) return <section className="wrap"><p className="notice">{t.failed}</p></section>
  return <section className="wrap"><p className="eyebrow">{b.category}</p><h1>{bizName(b, l)}</h1><p>{b.description}</p>
    <h2>{t.branches}</h2>{!branches ? <p className="notice">{t.failed}</p> : !branches.length ? <p className="notice">{t.noBranches}</p> : <div className="grid offers">{branches.map(r => <article className="offer" key={r.id}><h3>{r.name}</h3><p>{r.address}, {r.city}</p>{r.phone && <p><a href={`tel:${r.phone}`} dir="ltr">{r.phone}</a></p>}{r.latitude != null && r.longitude != null && <a href={`https://www.google.com/maps?q=${r.latitude},${r.longitude}`} target="_blank" rel="noreferrer">{t.map}</a>}</article>)}</div>}
    <h2>{t.offersTitle}</h2><Offers locale={l} items={offers?.filter(o => o.businessId === b.id) ?? null} /></section>
}
