import Link from 'next/link'
import { getBusinesses, getOffers } from '../../lib/api'
import { check, dict } from '../../lib/i18n'
import { Businesses, Offers } from '../../lib/ui'

export const dynamic = 'force-dynamic'
export default async function Home({ params }: { params: Promise<{ locale: string }> }) {
  const l = check((await params).locale), t = dict(l)
  const [businesses, offers] = await Promise.all([getBusinesses(), getOffers()])
  return <>
    <section className="hero"><div className="wrap"><div><p className="eyebrow">{t.hero.eyebrow}</p><h1>{t.hero.title}</h1><p>{t.hero.body}</p>
      <div className="cta"><Link className="btn gold" href={`/${l}/businesses`}>{t.hero.cta}</Link><Link className="btn" href={`/${l}/how-it-works`}>{t.hero.alt}</Link></div></div>
      <div className="membercard" aria-hidden><div><b>Maskhur</b><span>{t.card.label}</span></div><i /><div><span>{t.card.name}</span><span dir="ltr">MSK •••• ••••</span></div></div></div></section>
    <section className="wrap"><h2>{t.stepsTitle}</h2><ol className="steps">{t.steps.map(([h, b]) => <li key={h}><h3>{h}</h3><p>{b}</p></li>)}</ol></section>
    <section className="wrap"><div className="head"><h2>{t.offersTitle}</h2><Link href={`/${l}/offers`}>{t.all}</Link></div><Offers items={offers?.slice(0, 3) ?? null} locale={l} /></section>
    <section className="wrap"><div className="head"><h2>{t.businessesTitle}</h2><Link href={`/${l}/businesses`}>{t.all}</Link></div><Businesses items={businesses?.slice(0, 8) ?? null} locale={l} /></section>
  </>
}
