import type { Metadata } from 'next'
import Link from 'next/link'
import { DEMO } from '../../lib/api'
import { check, dict } from '../../lib/i18n'
import LangSwitch from './lang'
import '../globals.css'

type P = { params: Promise<{ locale: string }> }
export async function generateMetadata({ params }: P): Promise<Metadata> {
  const t = dict(check((await params).locale))
  return { title: { default: `Maskhur · ${t.hero.title}`, template: '%s · Maskhur' }, description: t.hero.body }
}
export default async function Layout({ children, params }: P & { children: React.ReactNode }) {
  const l = check((await params).locale), t = dict(l)
  const link = (p: string, label: string) => <Link href={`/${l}/${p}`}>{label}</Link>
  return <html lang={l} dir={l === 'ar' ? 'rtl' : 'ltr'}><body>
    {DEMO && <div className="demo">{t.demo}</div>}
    <header className="nav"><div className="wrap"><Link href={`/${l}`} className="brand"><span>م</span>Maskhur</Link>
      <nav>{link('how-it-works', t.nav.how)}{link('businesses', t.nav.businesses)}{link('offers', t.nav.offers)}{link('faq', t.nav.faq)}{link('contact', t.nav.contact)}</nav>
      <LangSwitch locale={l} /></div></header>
    <main>{children}</main>
    <footer><div className="wrap"><span>© {new Date().getFullYear()} {t.rights}</span><span>{link('terms', t.nav.terms)}{link('privacy', t.nav.privacy)}</span></div></footer>
  </body></html>
}
