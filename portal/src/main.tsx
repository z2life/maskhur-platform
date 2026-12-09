import React, { StrictMode, useState, useSyncExternalStore } from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter, NavLink, Navigate, Route, Routes, useLocation } from 'react-router-dom'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { LayoutDashboard, ScanLine, Users, Building2, MapPin, Tag, Image, UserCog, ShieldCheck, KeyRound, Sliders, Scale, Wallet, Receipt, BarChart3, LifeBuoy, ScrollText, LogOut, Menu, Languages, Package } from 'lucide-react'
import '@fontsource/ibm-plex-sans-arabic/400.css'
import '@fontsource/ibm-plex-sans-arabic/600.css'
import '@fontsource/ibm-plex-sans-arabic/700.css'
import './styles.css'
import { DEMO, getSession, signOut, subscribe } from './lib/api'
import { I18n, useI18n } from './lib/i18n'
import * as R from './pages/resources'
import * as C from './pages/custom'
import { Loyalty } from './pages/loyalty'
import { ProductsPage } from './pages/products'
import { Counter } from './pages/counter'

// [path, label, icon, element, permission(any of), group]
const NAV: [string, string, any, React.ReactElement, string[], string][] = [
  ['/', 'Overview', LayoutDashboard, <C.Overview />, [], 'Home'],
  ['/counter', 'Counter', ScanLine, <Counter />, ['pos.lookup'], 'Operations'],
  ['/transactions', 'Transactions', Receipt, <R.Transactions />, ['business.transactions.view'], 'Operations'],
  ['/branches', 'Branches', MapPin, <C.Branches />, ['branches.create', 'business.staff.view'], 'Operations'],
  ['/staff', 'Staff', UserCog, <R.Staff />, ['business.staff.view'], 'Operations'],
  ['/members', 'Members', Users, <R.Members />, ['members.view'], 'Programme'],
  ['/businesses', 'Businesses', Building2, <R.Businesses />, ['businesses.view'], 'Programme'],
  ['/offers', 'Offers', Tag, <R.Offers />, ['offers.create', 'offers.approve', 'business.reports.view'], 'Programme'],
  ['/banners', 'Banners', Image, <R.Banners />, ['banners.manage'], 'Programme'],
  ['/loyalty', 'Loyalty rules', Sliders, <Loyalty />, ['loyalty.view'], 'Programme'],
  ['/products', 'Products', Package, <ProductsPage />, ['loyalty.view'], 'Programme'],
  ['/support', 'Support', LifeBuoy, <C.Support />, ['support.manage'], 'Programme'],
  ['/adjustments', 'Adjustments', Scale, <R.Adjustments />, ['points.adjust'], 'Finance'],
  ['/settlements', 'Settlements', Wallet, <R.Settlements />, ['settlements.view'], 'Finance'],
  ['/reports', 'Reports', BarChart3, <C.Reports />, ['business.reports.view', 'reports.members', 'reports.points', 'reports.settlements'], 'Finance'],
  ['/users', 'Users', ShieldCheck, <R.Users />, ['users.view'], 'Security'],
  ['/roles', 'Roles', KeyRound, <R.Roles />, ['roles.view'], 'Security'],
  ['/audit', 'Audit log', ScrollText, <R.Audit />, ['audit.view'], 'Security'],
]
function Shell() {
  const session = useSyncExternalStore(subscribe, getSession); const { t, toggle, lang } = useI18n(); const loc = useLocation()
  const [menu, setMenu] = useState(false)
  if (!session) return <C.Login />
  const items = NAV.filter(n => !n[4].length || n[4].some(R.can))
  return <div className="shell">
    <aside className={menu ? 'open' : ''} onClick={() => setMenu(false)}>
      <div className="brand"><div className="logo">م</div><b>Maskhur</b></div>
      <nav>{items.map(([to, label, Icon, , , group], i) => <div key={to}>{items[i - 1]?.[5] !== group && group !== 'Home' && <h6>{t(group)}</h6>}<NavLink to={to} end={to === '/'}><Icon size={18} />{t(label)}</NavLink></div>)}</nav>
    </aside>
    <div className="main">
      <div className="topbar"><button className="icon menu" aria-label="Menu" onClick={() => setMenu(!menu)}><Menu size={20} /></button>{DEMO && <span className="badge warn">Demo data</span>}<span className="grow" />
        <button onClick={toggle}><Languages size={16} />{lang === 'en' ? 'العربية' : 'English'}</button><button onClick={() => signOut().then(() => qc.clear())}><LogOut size={16} />{t('Sign out')}</button></div>
      <main key={loc.pathname}><Routes>{items.map(n => <Route key={n[0]} path={n[0]} element={n[3]} />)}{R.can('members.view') && <Route path="/members/:id" element={<C.MemberDetail />} />}<Route path="*" element={<Navigate to="/" replace />} /></Routes></main>
    </div></div>
}
const qc = new QueryClient({ defaultOptions: { queries: { retry: false, refetchOnWindowFocus: false } } })
createRoot(document.getElementById('root')!).render(<StrictMode><QueryClientProvider client={qc}><I18n><BrowserRouter><Shell /></BrowserRouter></I18n></QueryClientProvider></StrictMode>)
