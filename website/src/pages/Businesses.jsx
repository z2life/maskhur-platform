import { useMemo, useState } from 'react'
import { A } from '../router.jsx'
import { useLang } from '../lang.jsx'
import { BUSINESSES, CATS, OFFERS, bizById, PROGRAMME, countWord } from '../data.js'
import Icon from '../components/Icon.jsx'
import MiniCalc from '../components/MiniCalc.jsx'
import { PageHero, BizMark, Reveal, Notice, SectionHead } from '../components/bits.jsx'
import { OfferCard } from './Offers.jsx'
import JoinCta from '../components/JoinCta.jsx'

export function BizCard({ b, view = 'grid', i = 0 }) {
  const { t, lang } = useLang(); const ar = lang === 'ar'
  const c = CATS[b.cat]
  return (
    <A to={`/business/${b.id}`} className={`bcard ${view}`} style={{ '--c1': c.c1, '--c2': c.c2, '--i': i }}>
      <div className="bc-head"><BizMark biz={b} size={56} />{b.featured && <span className="feat-tag"><Icon n="star" s={12} w={2} /> {ar ? 'مميز' : 'Featured'}</span>}</div>
      <div className="bc-body">
        <span className="catpill"><Icon n={c.ic} s={13} /> {t(c.n)}</span>
        <h3>{b.name}</h3>
        <p>{t(b.tag)}</p>
      </div>
      <div className="bc-foot">
        <span className="ep"><i /> {ar ? 'اكسب' : 'Earn'}</span><span className="ep"><i /> {ar ? 'استبدل' : 'Redeem'}</span>
        <span className="go">{ar ? 'التفاصيل' : 'Details'} <Icon n="arrow" s={15} /></span>
      </div>
    </A>
  )
}

export default function Businesses() {
  const { t, lang } = useLang(); const ar = lang === 'ar'
  const [q, setQ] = useState('')
  const [cat, setCat] = useState('all')
  const [view, setView] = useState('grid')
  const list = useMemo(() => BUSINESSES.filter((b) => (cat === 'all' || b.cat === cat) &&
    (!q || (b.name + ' ' + b.tag.en + ' ' + b.tag.ar + ' ' + CATS[b.cat].n.en + ' ' + CATS[b.cat].n.ar).toLowerCase().includes(q.toLowerCase()))), [q, cat])
  return <>
    <PageHero eyebrow={ar ? 'دليل الشركاء' : 'Business directory'} title={ar ? `${BUSINESSES.length} شركة. محفظة واحدة.` : `${countWord(BUSINESSES.length)} businesses. One wallet.`} sub={ar ? 'اكسب لدى أي شريك وأنفق لدى أي شريك آخر. ابحث وصفِّ وافتح صفحة أي شركة.' : 'Earn at any partner and spend at any other. Search, filter and open any business.'}>
      <div className="phero-stats">
        <div><b>{BUSINESSES.length}</b><span>{ar ? 'شركة' : 'businesses'}</span></div>
        <div><b>{Object.keys(CATS).length}</b><span>{ar ? 'قطاعات' : 'sectors'}</span></div>
        <div><b>1</b><span>{ar ? 'محفظة' : 'wallet'}</span></div>
      </div>
    </PageHero>
    <section className="sec tight">
      <div className="wrap">
        <div className="toolbar">
          <label className="search"><Icon n="search" s={18} /><input value={q} onChange={(e) => setQ(e.target.value)} placeholder={ar ? 'ابحث عن شركة أو قطاع…' : 'Search a business or sector…'} aria-label="Search" /></label>
          <div className="viewtog" role="group" aria-label="View">
            <button className={view === 'grid' ? 'on' : ''} onClick={() => setView('grid')} aria-label="Grid"><Icon n="grid" s={18} /></button>
            <button className={view === 'list' ? 'on' : ''} onClick={() => setView('list')} aria-label="List"><Icon n="list" s={18} /></button>
          </div>
        </div>
        <div className="chips">
          <button className={`chipb ${cat === 'all' ? 'on' : ''}`} onClick={() => setCat('all')}>{ar ? 'الكل' : 'All'} <i>{BUSINESSES.length}</i></button>
          {Object.entries(CATS).map(([k, c]) => <button key={k} className={`chipb ${cat === k ? 'on' : ''}`} onClick={() => setCat(k)}><Icon n={c.ic} s={15} /> {t(c.n)} <i>{BUSINESSES.filter((b) => b.cat === k).length}</i></button>)}
        </div>
        <p className="count">{list.length} {ar ? 'شركة' : list.length === 1 ? 'business' : 'businesses'}</p>
        {list.length
          ? <div className={`bgrid ${view}`}>{list.map((b, i) => <BizCard key={b.id} b={b} view={view} i={i} />)}</div>
          : <div className="empty"><Icon n="search" s={34} /><p>{ar ? 'لا توجد شركات مطابقة.' : 'No businesses match your search.'}</p><button className="btn outline sm" onClick={() => { setQ(''); setCat('all') }}>{ar ? 'إعادة ضبط' : 'Reset'}</button></div>}
        <Notice>{ar ? 'ستُعرض الفروع والخرائط وساعات العمل وبيانات الاتصال لكل شركة من دليل الشركات المباشر عند ربط الخلفية.' : 'Branches, maps, opening hours and contact details for each business will load from the live business directory once the backend is connected.'}</Notice>
      </div>
    </section>
    <JoinCta />
  </>
}

export function BusinessDetail({ id }) {
  const { t, lang } = useLang(); const ar = lang === 'ar'
  const b = bizById(id)
  if (!b) return <section className="sec"><div className="wrap center"><h2>{ar ? 'الشركة غير موجودة' : 'Business not found'}</h2><A to="/businesses" className="btn">{ar ? 'العودة إلى الدليل' : 'Back to directory'}</A></div></section>
  const c = CATS[b.cat]
  const offers = OFFERS.filter((o) => o.b === b.id)
  const similar = BUSINESSES.filter((x) => x.cat === b.cat && x.id !== b.id)
  const others = BUSINESSES.filter((x) => x.id !== b.id && x.cat !== b.cat).slice(0, 3)
  const rows = [
    ['wallet', ar ? 'اكسب النقاط' : 'Earn points', ar ? 'على المبلغ المدفوع فعلياً (باستثناء الجزء المدفوع بالنقاط).' : 'On the money you actually pay (excluding the part paid with points).'],
    ['gift', ar ? 'استبدل النقاط' : 'Redeem points', ar ? `ادفع جزءاً أو كل الفاتورة بالنقاط. الحد الأدنى المقترح ${PROGRAMME.minRedeem.toLocaleString('en')} نقطة.` : `Pay part or all of a bill with points. Proposed minimum ${PROGRAMME.minRedeem.toLocaleString('en')} points.`],
    ['clock', ar ? 'متى تصبح النقاط متاحة' : 'When points become available', t(b.pending)],
    ['calendar', ar ? 'الصلاحية' : 'Expiry', ar ? `مقترح: ${PROGRAMME.expiryMonths} شهراً من تاريخ الكسب.` : `Proposed: ${PROGRAMME.expiryMonths} months after earning.`],
  ]
  return <>
    <section className="bhero" style={{ '--c1': c.c1, '--c2': c.c2 }}>
      <div className="aurora" />
      <div className="wrap">
        <A to="/businesses" className="backlink"><Icon n="arrow" s={16} className="flip-rtl" /> {ar ? 'كل الشركاء' : 'All businesses'}</A>
        <div className="bh-main">
          <BizMark biz={b} size={92} />
          <div>
            <span className="catpill light"><Icon n={c.ic} s={14} /> {t(c.n)}</span>
            <h1>{b.name}</h1>
            <p>{t(b.desc)}</p>
            <div className="row">
              <A to="/join" className="btn gold">{ar ? 'انضم واكسب هنا' : 'Join and earn here'} <Icon n="arrow" s={16} /></A>
              {b.url && <a className="btn ghost" href={b.url} target="_blank" rel="noopener noreferrer"><Icon n="external" s={16} /> {ar ? 'زيارة الموقع' : 'Visit website'}</a>}
            </div>
          </div>
        </div>
      </div>
    </section>
    <section className="sec tight">
      <div className="wrap dgrid">
        <div>
          <h2 className="h3">{ar ? 'كيف تعمل النقاط هنا' : 'How points work here'}</h2>
          <div className="rules">{rows.map(([ic, h, p]) => <div key={h} className="rule"><span className="fic"><Icon n={ic} s={20} /></span><div><h3>{h}</h3><p>{p}</p></div></div>)}</div>
          <h2 className="h3" style={{ marginTop: 40 }}>{ar ? 'الفروع وساعات العمل' : 'Branches & opening hours'}</h2>
          <div className="branchbox">
            <Icon n="pin" s={26} />
            <div><b>{ar ? 'قريباً من الدليل المباشر' : 'Coming from the live directory'}</b>
              <p>{ar ? 'ستظهر هنا عناوين الفروع والخريطة وساعات العمل وبيانات الاتصال لشركة ' : 'Branch addresses, map, opening hours and contact details for '}{b.name}{ar ? '.' : ' will appear here.'}</p></div>
            <div className="skel"><i /><i /><i /></div>
          </div>
        </div>
        <aside>
          <div className="sidecard"><h3>{ar ? 'احسب نقاطك لدى' : 'Calculate your points at'} {b.name}</h3><MiniCalc bizId={b.id} /></div>
        </aside>
      </div>
    </section>
    {offers.length > 0 && <section className="sec tight mist"><div className="wrap"><h2 className="h3">{ar ? `عروض ${b.name}` : `Offers from ${b.name}`}</h2><div className="ogrid">{offers.map((o) => <OfferCard key={o.id} o={o} />)}</div></div></section>}
    <section className="sec tight">
      <div className="wrap">
        <h2 className="h3">{similar.length ? (ar ? 'شركاء من نفس القطاع' : 'More in this sector') : (ar ? 'اكتشف شركاء آخرين' : 'Discover other partners')}</h2>
        <div className="bgrid grid">{(similar.length ? similar : others).map((x, i) => <BizCard key={x.id} b={x} i={i} />)}</div>
      </div>
    </section>
    <JoinCta />
  </>
}
