import { useMemo, useState } from 'react'
import { A } from '../router.jsx'
import { useLang } from '../lang.jsx'
import { OFFERS, BUSINESSES, CATS, TIERS, bizById, isLive } from '../data.js'
import Icon from '../components/Icon.jsx'
import { PageHero, BizMark, Notice, Reveal } from '../components/bits.jsx'
import JoinCta from '../components/JoinCta.jsx'

const TODAY = new Date('2026-12-02T00:00:00')
const daysLeft = (end) => Math.ceil((new Date(end + 'T00:00:00') - TODAY) / 86400000)

export function OfferCard({ o }) {
  const { t, lang } = useLang(); const ar = lang === 'ar'
  const b = bizById(o.b), c = CATS[b.cat], left = daysLeft(o.end)
  const date = new Date(o.end + 'T00:00:00').toLocaleDateString(ar ? 'ar-KW-u-nu-latn' : 'en-GB', { day: 'numeric', month: 'short', year: 'numeric' })
  return (
    <article className="offer" style={{ '--c1': c.c1, '--c2': c.c2 }}>
      <div className="of-top">
        <span className="tag"><BizMark biz={b} size={22} /> {b.name}</span>
        <span className="badge">{o.badge || (ar ? 'عرض' : 'Offer')}</span>
      </div>
      <div className="of-body">
        <h3>{t(o.t)}</h3>
        <p>{t(o.d)}</p>
      </div>
      <div className="of-foot">
        <span><Icon n="calendar" s={14} /> {ar ? 'حتى' : 'Until'} {date}{left <= 21 && left >= 0 && <em className="soon"> · {ar ? `${left} يوم متبقٍ` : `${left} days left`}</em>}</span>
        {o.tier !== 'any' && TIERS[o.tier] && <span className="tiertag"><Icon n="star" s={12} w={2} /> {t(TIERS[o.tier].n)}</span>}
        {!isLive('offers') && <em className="sample">{ar ? 'تجريبي' : 'Sample'}</em>}
      </div>
    </article>
  )
}

export default function Offers() {
  const { t, lang } = useLang(); const ar = lang === 'ar'
  const [b, setB] = useState('all')
  const [tier, setTier] = useState('all')
  const [sort, setSort] = useState('end')
  const list = useMemo(() => {
    let l = OFFERS.filter((o) => (b === 'all' || o.b === b) && (tier === 'all' || o.tier === 'any' || o.tier === tier))
    l = [...l].sort((x, y) => sort === 'end' ? x.end.localeCompare(y.end) : bizById(x.b).name.localeCompare(bizById(y.b).name))
    return l
  }, [b, tier, sort])
  return <>
    <PageHero eyebrow={ar ? 'العروض' : 'Offers'} title={ar ? 'عروض من عائلة موبايل 2000' : 'Deals across the Mobile 2000 family'} sub={ar ? 'صفِّ العروض حسب الشركة والفئة وتاريخ الانتهاء.' : 'Filter offers by business, tier and end date.'} />
    <section className="sec tight">
      <div className="wrap">
        {!isLive('offers') && <Notice>{ar ? 'هذه عروض تجريبية لعرض التصميم. ستأتي العروض الفعلية من بوابة الشركات بعد موافقة الإدارة.' : 'These are sample offers to show the design. Live offers will come from the business portal after admin approval.'}</Notice>}
        <div className="toolbar">
          <label className="fld inl"><span>{ar ? 'الشركة' : 'Business'}</span>
            <select value={b} onChange={(e) => setB(e.target.value)}>
              <option value="all">{ar ? 'كل الشركات' : 'All businesses'}</option>
              {BUSINESSES.map((x) => <option key={x.id} value={x.id}>{x.name}</option>)}
            </select></label>
          {!isLive('offers') && <div className="seg" role="group" aria-label="Tier">
            {[['all', ar ? 'كل الفئات' : 'All tiers'], ...Object.entries(TIERS).map(([k, T]) => [k, t(T.n)])].map(([k, l]) =>
              <button key={k} className={tier === k ? 'on' : ''} onClick={() => setTier(k)}>{l}</button>)}
          </div>}
          <label className="fld inl"><span>{ar ? 'الترتيب' : 'Sort'}</span>
            <select value={sort} onChange={(e) => setSort(e.target.value)}>
              <option value="end">{ar ? 'ينتهي قريباً' : 'Ending soon'}</option>
              <option value="biz">{ar ? 'حسب الشركة' : 'By business'}</option>
            </select></label>
        </div>
        <p className="count">{list.length} {ar ? 'عرض' : list.length === 1 ? 'offer' : 'offers'}</p>
        {list.length ? <div className="ogrid">{list.map((o) => <Reveal key={o.id}><OfferCard o={o} /></Reveal>)}</div>
          : <div className="empty"><Icon n="gift" s={34} /><p>{ar ? 'لا توجد عروض مطابقة.' : 'No offers match these filters.'}</p><button className="btn outline sm" onClick={() => { setB('all'); setTier('all') }}>{ar ? 'إعادة ضبط' : 'Reset filters'}</button></div>}
      </div>
    </section>
    <JoinCta />
  </>
}
