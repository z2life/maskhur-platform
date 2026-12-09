import Link from 'next/link'
import type { Business, Offer } from './api'
import { dict, Locale } from './i18n'

export const bizName = (b: Business, l: Locale) => (l === 'ar' ? b.nameAr : b.nameEn)
export function Businesses({ items, locale }: { items: Business[] | null; locale: Locale }) {
  const t = dict(locale)
  if (!items) return <p className="notice">{t.failed}</p>
  if (!items.length) return <p className="notice">{t.empty}</p>
  return <div className="grid">{items.map(b => <Link className="tile" key={b.id} href={`/${locale}/businesses/${b.id}`}>
    <span className="avatar">{b.logoUrl ? <img src={b.logoUrl} alt="" /> : bizName(b, locale).slice(0, 1)}</span><h3>{bizName(b, locale)}</h3><p>{b.category}</p></Link>)}</div>
}
export function Offers({ items, locale }: { items: Offer[] | null; locale: Locale }) {
  const t = dict(locale)
  if (!items) return <p className="notice">{t.failed}</p>
  if (!items.length) return <p className="notice">{t.empty}</p>
  return <div className="grid offers">{items.map(o => <article className="offer" key={o.id}><h3>{o.title}</h3><p>{o.description}</p>
    {o.terms && <details><summary>{t.terms}</summary><p>{o.terms}</p></details>}
    <small>{t.until} {new Date(o.endsAt).toLocaleDateString(locale === 'ar' ? 'ar-KW' : 'en-GB')}</small></article>)}</div>
}
export function Sections({ title, items, note }: { title: string; items: string[][]; note?: string }) {
  return <section className="wrap narrow"><h1>{title}</h1>{note && <p className="notice">{note}</p>}{items.map(([h, b]) => <div className="block" key={h}><h2>{h}</h2><p>{b}</p></div>)}</section>
}
