import { useEffect, useState } from 'react'
import { A } from '../router.jsx'
import { useLang } from '../lang.jsx'
import Icon from './Icon.jsx'
import logo from '../assets/mobile2000-logo.png'

export const NAV = [
  { to: '/businesses', l: { en: 'Businesses', ar: 'الشركاء' } },
  { to: '/offers', l: { en: 'Offers', ar: 'العروض' } },
  { to: '/calculator', l: { en: 'Points calculator', ar: 'حاسبة النقاط' } },
  { to: '/card', l: { en: 'My card', ar: 'بطاقتي' } },
  { to: '/help', l: { en: 'Help', ar: 'المساعدة' } },
]

export function Nav({ path }) {
  const { t, lang, setLang } = useLang()
  const [open, setOpen] = useState(false)
  const [solid, setSolid] = useState(false)
  useEffect(() => setOpen(false), [path])
  useEffect(() => {
    const f = () => setSolid(window.scrollY > 12)
    f(); window.addEventListener('scroll', f, { passive: true })
    return () => window.removeEventListener('scroll', f)
  }, [])
  const active = (to) => path === to || (to === '/businesses' && path.startsWith('/business'))
  return (
    <header className={`nav ${solid ? 'solid' : ''} ${open ? 'open' : ''}`}>
      <div className="navin">
        <A to="/" className="logo"><span className="mk">م</span><span>Maskhur</span></A>
        <nav className={open ? 'show' : ''} aria-label="Main">
          {NAV.map((n) => <A key={n.to} to={n.to} className={active(n.to) ? 'on' : ''}>{t(n.l)}</A>)}
          <A to="/join" className="btn sm mob-only">{lang === 'ar' ? 'انضم الآن' : 'Join now'}</A>
        </nav>
        <div className="navr">
          <button className="lang" onClick={() => setLang(lang === 'en' ? 'ar' : 'en')} aria-label="Switch language">
            <Icon n="globe" s={15} /> {lang === 'en' ? 'عربي' : 'EN'}
          </button>
          <A to="/join" className="btn sm desk-only">{lang === 'ar' ? 'انضم إلى مسخّر' : 'Join Maskhur'}</A>
          <button className="burger" aria-label="Menu" aria-expanded={open} onClick={() => setOpen(!open)}>
            <Icon n={open ? 'close' : 'menu'} s={24} />
          </button>
        </div>
      </div>
    </header>
  )
}

export function Footer() {
  const { t, lang } = useLang()
  return (
    <footer className="foot">
      <div className="wrap fgrid">
        <div className="fbrand">
          <A to="/" className="logo"><span className="mk">م</span><span>Maskhur</span></A>
          <p>{lang === 'ar'
            ? 'برنامج المكافآت المشترك لعائلة موبايل 2000. محفظة واحدة، ثلاث عشرة شركة.'
            : 'The shared rewards programme of the Mobile 2000 family. One wallet, thirteen businesses.'}</p>
          <div className="byline"><img src={logo} alt="Mobile 2000" /><span>{lang === 'ar' ? 'موبايل 2000 جزء من مجموعة حمود أبو عادل.' : 'Mobile 2000 is part of Homoud Aboadel Group.'}</span></div>
        </div>
        <div className="fcol"><h4>{lang === 'ar' ? 'استكشف' : 'Explore'}</h4>
          <A to="/businesses">{lang === 'ar' ? 'الشركاء' : 'Businesses'}</A>
          <A to="/offers">{lang === 'ar' ? 'العروض' : 'Offers'}</A>
          <A to="/calculator">{lang === 'ar' ? 'حاسبة النقاط' : 'Points calculator'}</A>
          <A to="/card">{lang === 'ar' ? 'بطاقتي' : 'My card'}</A></div>
        <div className="fcol"><h4>{lang === 'ar' ? 'العضوية' : 'Membership'}</h4>
          <A to="/join">{lang === 'ar' ? 'انضم الآن' : 'Join now'}</A>
          <A to="/help">{lang === 'ar' ? 'الأسئلة الشائعة' : 'FAQ'}</A>
          <A to="/help#contact">{lang === 'ar' ? 'اتصل بنا' : 'Contact'}</A></div>
        <div className="fcol"><h4>{lang === 'ar' ? 'قانوني' : 'Legal'}</h4>
          <A to="/terms">{lang === 'ar' ? 'شروط البرنامج' : 'Programme terms'}</A>
          <A to="/terms#privacy">{lang === 'ar' ? 'الخصوصية' : 'Privacy'}</A></div>
      </div>
      <div className="wrap copy">© 2026 Maskhur. {lang === 'ar' ? 'جميع الحقوق محفوظة.' : 'All rights reserved.'}</div>
    </footer>
  )
}
