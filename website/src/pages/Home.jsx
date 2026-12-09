import { useState } from 'react'
import { A } from '../router.jsx'
import { useLang, num } from '../lang.jsx'
import { BUSINESSES, CATS, OFFERS, FAQ, TIERS, TX, bizById, PROGRAMME, isLive, countWord } from '../data.js'
import MemberCard from '../components/MemberCard.jsx'
import MiniCalc from '../components/MiniCalc.jsx'
import Icon from '../components/Icon.jsx'
import { Reveal, SectionHead, BizMark, QR } from '../components/bits.jsx'
import { OfferCard } from './Offers.jsx'
import JoinCta from '../components/JoinCta.jsx'

function Hero() {
  const { lang } = useLang()
  const ar = lang === 'ar'
  return (
    <section className="hero">
      <div className="aurora" /><div className="gridbg" />
      <div className="wrap hgrid">
        <div className="htxt">
          <span className="pill"><i className="dot" /> {ar ? 'برنامج مكافآت عائلة موبايل 2000' : 'The Mobile 2000 family rewards programme'}</span>
          <h1>{ar ? <>محفظة واحدة. <em>{BUSINESSES.length}</em> شركة. كل عملية شراء تعود عليك بمكافأة.</> : <>One wallet. <em>{countWord(BUSINESSES.length)}</em> businesses. Every purchase pays you back.</>}</h1>
          <p>{ar ? 'مسخّر هو برنامج المكافآت المشترك لعائلة موبايل 2000. اكسب النقاط من مشترياتك وأنفقها لدى أي شريك.'
            : 'Maskhur is the shared rewards programme of the Mobile 2000 family. Earn points where you shop and spend them at any partner.'}</p>
          <div className="row">
            <A to="/join" className="btn lg">{ar ? 'انضم مجاناً' : 'Join for free'} <Icon n="arrow" s={18} /></A>
            <A to="/calculator" className="btn ghost lg"><Icon n="calc" s={18} /> {ar ? 'احسب نقاطك' : 'Calculate your points'}</A>
          </div>
          <div className="stats">
            {[[String(BUSINESSES.length), ar ? 'شركة شريكة' : 'partner businesses'], ['1', ar ? 'محفظة نقاط مشتركة' : 'shared points wallet'], ['2', ar ? 'لغتان: العربية والإنجليزية' : 'languages: Arabic & English']].map(([n, l]) =>
              <div key={l}><b>{n}</b><span>{l}</span></div>)}
          </div>
        </div>
        <div className="stage">
          <div className="orbit o1" /><div className="orbit o2" />
          <div className="fchip c1"><Icon n="plus" s={14} w={2.4} /><b>+120</b> Mobile2000</div>
          <div className="fchip c2"><Icon n="tag" s={14} /> LAROSA <b>+20%</b></div>
          <div className="fchip c3"><Icon n="plus" s={14} w={2.4} /><b>+45</b> 2000 Smarthome</div>
          <MemberCard size="lg" />
        </div>
      </div>
    </section>
  )
}

function Marquee() {
  const list = [...BUSINESSES, ...BUSINESSES]
  return (
    <div className="marq" aria-hidden="true"><div className="track">
      {list.map((b, i) => <span key={i}><Icon n={CATS[b.cat].ic} s={16} /> {b.name}</span>)}
    </div></div>
  )
}

function How() {
  const { lang } = useLang(); const ar = lang === 'ar'
  const steps = ar
    ? [['qr', 'انضم برقم هاتفك', 'تحقق برمز لمرة واحدة. تستغرق أقل من دقيقة وتحصل على بطاقتك الرقمية فوراً.'], ['card', 'اعرض بطاقتك واكسب', 'امسح الرمز لدى أي شريك. تُضاف النقاط بعد انتهاء فترة الاسترجاع.'], ['gift', 'أنفق عبر العائلة', 'ادفع جزءاً أو كامل الفاتورة بالنقاط لدى أي شريك آخر، بعد تأكيدك في التطبيق.']]
    : [['phone', 'Join with your mobile number', 'Verify with a one-time code. It takes under a minute and your digital card is ready at once.'], ['card', 'Show your card and earn', 'Scan your QR at any partner counter. Points are added after the return window.'], ['gift', 'Spend across the family', 'Pay part or all of a bill with points at any other partner, after you confirm in the app.']]
  return (
    <section className="sec" id="how">
      <div className="wrap">
        <SectionHead eyebrow={ar ? 'كيف يعمل' : 'How it works'} title={ar ? 'اكسب من مكان وأنفق في مكان آخر' : 'Earn in one place, spend in another'} sub={ar ? 'ثلاث خطوات بسيطة. لا بطاقات ورقية ولا نقاط ضائعة.' : 'Three simple steps. No paper cards, no scattered points.'} />
        <div className="steps">
          {steps.map(([ic, h, p], i) => (
            <Reveal key={i} delay={i * 90} className="step">
              <div className="stepic"><Icon n={ic} s={26} /><span className="num">{i + 1}</span></div>
              <h3>{h}</h3><p>{p}</p>
            </Reveal>
          ))}
        </div>
      </div>
    </section>
  )
}

function Phone() {
  const { lang, t } = useLang(); const ar = lang === 'ar'
  return (
    <div className="phone" aria-hidden="true">
      <div className="notch" />
      <div className="screen">
        <div className="ph-top"><small>{ar ? 'مرحباً' : 'Welcome back'}</small><b>Mohamed Alijas</b></div>
        <div className="ph-bal"><small>{ar ? 'النقاط المتاحة' : 'Available points'}</small><strong>12,480</strong>
          <div className="ph-sub"><span><i className="d g" /> 450 {ar ? 'معلّقة' : 'pending'}</span><span><i className="d o" /> 150 {ar ? 'تنتهي قريباً' : 'expiring'}</span></div></div>
        <div className="ph-qr"><QR value="maskhur:MSK48217390" size={92} /><small>{ar ? 'اعرضه عند الدفع' : 'Show at the counter'}</small></div>
        <div className="ph-acts">{[['wallet', ar ? 'المحفظة' : 'Wallet'], ['gift', ar ? 'العروض' : 'Offers'], ['store', ar ? 'الشركاء' : 'Partners'], ['bell', ar ? 'التنبيهات' : 'Alerts']].map(([i, l]) => <span key={l}><Icon n={i} s={18} />{l}</span>)}</div>
        <div className="ph-list">{TX.slice(0, 3).map((x, i) => <div key={i}><span><b>{bizById(x.b)?.name ?? BUSINESSES[i]?.name ?? ''}</b><small>{x.d}</small></span><em className={x.pts > 0 ? 'p' : 'm'}>{x.pts > 0 ? '+' : ''}{num(x.pts)}</em></div>)}</div>
      </div>
    </div>
  )
}

function Features() {
  const { lang } = useLang(); const ar = lang === 'ar'
  const f = ar
    ? [['qr', 'بطاقة رقمية', 'رمز QR وباركود في جيبك. يتجدد رمز الاسترداد خلال ثوانٍ.'], ['wallet', 'محفظة واضحة', 'شاهد النقاط المتاحة والمعلّقة والتي ستنتهي مع كل العمليات.'], ['gift', 'عروض تناسبك', 'عروض حسب الشركة والتاريخ وفئتك.'], ['bell', 'إشعارات باختيارك', 'رسائل ونقاط وعروض فقط عند موافقتك.'], ['shield', 'خصوصية أولاً', 'نجمع ما يحتاجه البرنامج فقط، ويمكنك طلب حذف حسابك.'], ['globe', 'عربي وإنجليزي', 'تجربة كاملة بالعربية والإنجليزية مع دعم الاتجاه من اليمين لليسار.']]
    : [['qr', 'Digital card', 'A QR and barcode in your pocket. The redemption code refreshes in seconds.'], ['wallet', 'Clear wallet', 'See available, pending and expiring points, with every transaction listed.'], ['gift', 'Offers that fit you', 'Banners and deals filtered by business, date and your tier.'], ['bell', 'Notifications you choose', 'Push and SMS for points and offers, only when you opt in.'], ['shield', 'Privacy first', 'We collect only what the programme needs, and you can request account deletion.'], ['globe', 'Arabic & English', 'A full experience in both languages with proper right-to-left layout.']]
  return (
    <section className="sec dark">
      <div className="aurora soft" />
      <div className="wrap showgrid">
        <div>
          <SectionHead light eyebrow={ar ? 'التطبيق' : 'The app'} title={ar ? 'مصمم لطريقة تسوق الكويت' : 'Built for how Kuwait shops'} sub={ar ? 'بطاقتك ومحفظتك وعروضك في مكان واحد.' : 'Your card, wallet and offers, all in one place.'} />
          <div className="featlist">
            {f.map(([ic, h, p], i) => (
              <Reveal key={h} delay={i * 60} className="fi"><span className="fic"><Icon n={ic} s={20} /></span><div><h3>{h}</h3><p>{p}</p></div></Reveal>
            ))}
          </div>
          <div className="row" style={{ marginTop: 28 }}>
            <span className="store"><Icon n="phone" s={18} /> App Store · {ar ? 'قريباً' : 'Coming soon'}</span>
            <span className="store"><Icon n="phone" s={18} /> Google Play · {ar ? 'قريباً' : 'Coming soon'}</span>
          </div>
        </div>
        <Reveal className="phonewrap"><Phone /></Reveal>
      </div>
    </section>
  )
}

function Partners() {
  const { lang, t } = useLang(); const ar = lang === 'ar'
  const [cat, setCat] = useState('all')
  const list = BUSINESSES.filter((b) => cat === 'all' || b.cat === cat)
  return (
    <section className="sec" id="partners">
      <div className="wrap">
        <SectionHead eyebrow={ar ? 'الشركاء' : 'Partners'} title={ar ? `${BUSINESSES.length} شركة، بطاقة واحدة` : `${countWord(BUSINESSES.length)} businesses, one card`} sub={ar ? 'من الهواتف والمنازل الذكية إلى المنتجعات والخدمات المالية.' : 'From phones and smart homes to resorts and financial services.'} />
        <div className="chips" role="tablist">
          <button className={`chipb ${cat === 'all' ? 'on' : ''}`} onClick={() => setCat('all')}>{ar ? 'الكل' : 'All'} <i>{BUSINESSES.length}</i></button>
          {Object.entries(CATS).map(([k, c]) => <button key={k} className={`chipb ${cat === k ? 'on' : ''}`} onClick={() => setCat(k)}><Icon n={c.ic} s={15} /> {t(c.n)} <i>{BUSINESSES.filter((b) => b.cat === k).length}</i></button>)}
        </div>
        <div className="pgrid">
          {list.map((b, i) => (
            <A key={b.id} to={`/business/${b.id}`} className="pcard" style={{ '--i': i }}>
              <BizMark biz={b} /><b>{b.name}</b><small>{t(b.tag)}</small>
              <span className="go"><Icon n="arrow" s={16} /></span>
            </A>
          ))}
        </div>
        <div className="center-row"><A to="/businesses" className="btn outline">{ar ? 'عرض دليل الشركاء الكامل' : 'View the full directory'} <Icon n="arrow" s={16} /></A></div>
      </div>
    </section>
  )
}

function CalcBand() {
  const { lang } = useLang(); const ar = lang === 'ar'
  return (
    <section className="sec calcband">
      <div className="wrap cgrid">
        <div>
          <SectionHead light eyebrow={ar ? 'حاسبة النقاط' : 'Points calculator'} title={ar ? 'اكتشف ما يمكنك كسبه' : 'See what you could earn'} sub={ar ? 'جرّب عملية شراء، أو خطط لإنفاقك الشهري عبر الشركاء وشاهد نقاطك السنوية.' : 'Try a purchase, or plan your monthly spend across partners and see your yearly points.'} />
          <ul className="ticks">
            <li><Icon n="check" s={16} w={2.4} /> {ar ? 'اكسب: احسب نقاط أي عملية شراء' : 'Earn: points for any purchase'}</li>
            <li><Icon n="check" s={16} w={2.4} /> {ar ? 'استبدل: شاهد قيمة نقاطك والمبلغ المتبقي' : 'Redeem: see your points’ value and cash left to pay'}</li>
            <li><Icon n="check" s={16} w={2.4} /> {ar ? 'خطّط: توقّع نقاطك السنوية' : 'Plan: forecast your yearly points'}</li>
          </ul>
        </div>
        <Reveal><MiniCalc dark /></Reveal>
      </div>
    </section>
  )
}

function CardFan() {
  const { lang, t } = useLang(); const ar = lang === 'ar'
  return (
    <section className="sec">
      <div className="wrap">
        <SectionHead center eyebrow={ar ? 'عضويتك' : 'Your membership'} title={ar ? 'بطاقة تستحق أن تُعرض' : 'A card worth showing'} sub={ar ? 'معاينة لفئات العضوية. تُعتمد الفئات والمزايا النهائية في المرحلة الثانية.' : 'A preview of membership tiers. Final tiers and benefits are confirmed in Phase 2.'} />
        <div className="fan">
          {Object.keys(TIERS).slice(0, 3).map((k, i) => (
            <Reveal key={k} delay={i * 110} className={`fancard fc${i}`}>
              <MemberCard tier={k} name={['Sahul Hameed', 'Rejin', 'Mithun'][i]} id={['MSK 4821 7390', 'MSK 5530 1184', 'MSK 9902 6657'][i]} points={[12480, 48210, 126900][i]} animate={false} tilt />
              <ul className="perks">{TIERS[k].perks[lang].map((p) => <li key={p}><Icon n="check" s={14} w={2.4} /> {p}</li>)}</ul>
            </Reveal>
          ))}
        </div>
        <div className="center-row"><A to="/card" className="btn outline">{ar ? 'استكشف بطاقتك' : 'Explore your card'} <Icon n="arrow" s={16} /></A></div>
      </div>
    </section>
  )
}

function OffersBand() {
  const { lang } = useLang(); const ar = lang === 'ar'
  return (
    <section className="sec mist">
      <div className="wrap">
        <SectionHead eyebrow={ar ? 'العروض' : 'Offers'} title={ar ? 'عروض من كل الشركاء' : 'Deals from every partner'} sub={isLive('offers') ? '' : ar ? 'محتوى تجريبي. ستأتي العروض الفعلية من بوابة الشركات.' : 'Sample content. Live offers will come from the business portal.'} />
        {OFFERS.length === 0 && <p className="muted center">{ar ? 'لا توجد عروض حالياً.' : 'No offers right now. Check back soon.'}</p>}
        <div className="ogrid">{OFFERS.slice(0, 3).map((o) => <OfferCard key={o.id} o={o} />)}</div>
        <div className="center-row"><A to="/offers" className="btn outline">{ar ? 'كل العروض' : 'All offers'} <Icon n="arrow" s={16} /></A></div>
      </div>
    </section>
  )
}

function FaqBand() {
  const { lang, t } = useLang(); const ar = lang === 'ar'
  const [open, setOpen] = useState(0)
  return (
    <section className="sec">
      <div className="wrap narrow">
        <SectionHead center eyebrow={ar ? 'أسئلة' : 'FAQ'} title={ar ? 'أسئلة شائعة' : 'Quick answers'} />
        {FAQ.slice(0, 4).map((x, i) => (
          <div key={i} className={`qa ${open === i ? 'open' : ''}`}>
            <button onClick={() => setOpen(open === i ? -1 : i)} aria-expanded={open === i}>{t(x.q)}<i /></button>
            <div className="ans"><p>{t(x.a)}</p></div>
          </div>
        ))}
        <div className="center-row"><A to="/help" className="btn outline">{ar ? 'كل الأسئلة' : 'See all questions'} <Icon n="arrow" s={16} /></A></div>
      </div>
    </section>
  )
}

export default function Home() {
  return <>
    <Hero /><Marquee /><How /><Features /><Partners /><CalcBand /><CardFan /><OffersBand /><FaqBand /><JoinCta />
  </>
}
