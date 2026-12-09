import { useEffect, useState } from 'react'
import { A, go } from '../router.jsx'
import { useLang, num } from '../lang.jsx'
import { TIERS, TX, bizById, loadMember, PROGRAMME, firstTier, MEMBER_KEY, isLive } from '../data.js'
import { Api, apiEnabled, isSignedIn } from '../api.js'
import Icon from '../components/Icon.jsx'
import MemberCard, { LiveCode } from '../components/MemberCard.jsx'
import { PageHero, BizMark, Notice, Reveal, SectionHead } from '../components/bits.jsx'

const SAMPLE = { name: 'Mohamed Alijas', id: 'MSK 4821 7390', since: 'DEC 2026' }

const NEG = new Set(['Redeemed', 'RedemptionHold', 'EarnReversed', 'PendingReversed', 'Expired', 'AdjustmentDebit'])
const KIND = { Earned: 'earn', EarnedPending: 'earn', AdjustmentCredit: 'earn', RedemptionHoldReleased: 'earn', RedemptionReversed: 'earn', Redeemed: 'redeem', RedemptionHold: 'redeem', Expired: 'expire', EarnReversed: 'reversed', PendingReversed: 'reversed', AdjustmentDebit: 'reversed' }

export default function CardPage() {
  const { t, lang } = useLang(); const ar = lang === 'ar'
  const m = loadMember()
  const live = apiEnabled && isSignedIn() && !!m?.live
  const [tier, setTier] = useState(m?.tier || firstTier())
  const [flip, setFlip] = useState(false)
  const [L, setL] = useState({ loading: live, err: '', card: null, wallet: null, tx: [], tierInfo: null })

  useEffect(() => {
    if (!live) return
    let off = false
    Promise.allSettled([Api.card(), Api.wallet(), Api.transactions(), Api.tier()]).then((r) => {
      if (off) return
      const v = (i) => (r[i].status === 'fulfilled' ? r[i].value : null)
      const authFail = r.find((x) => x.status === 'rejected' && x.reason?.status === 401)
      if (authFail) { try { localStorage.removeItem(MEMBER_KEY) } catch { /* ignore */ } return setL({ loading: false, err: 'expired', card: null, wallet: null, tx: [], tierInfo: null }) }
      const card = v(0)
      if (card?.tierCode) setTier(card.tierCode.toLowerCase())
      setL({ loading: false, err: r.every((x) => x.status === 'rejected') ? 'down' : '', card, wallet: v(1), tx: v(2) || [], tierInfo: v(3) })
    })
    return () => { off = true }
  }, [live])

  const signOut = async () => { try { await Api.logout() } catch { /* ignore */ } try { localStorage.removeItem(MEMBER_KEY) } catch { /* ignore */ } go('/join') }
  const demoWho = { name: 'Mohamed Alijas', id: 'MSK 4821 7390', since: 'DEC 2026' }
  const who = live && L.card ? { name: L.card.fullName, id: L.card.membershipNumber, since: m.since } : m ? { name: m.name, id: m.id, since: m.since } : demoWho
  const w = live ? L.wallet : null
  const wallet = live ? { a: w?.availablePoints ?? 0, p: w?.pendingPoints ?? 0, e: w?.expiringPoints ?? 0 } : m ? { a: 0, p: 0, e: 0 } : { a: 12480, p: 450, e: 150 }
  const pts = wallet.a
  const fmtDate = (d) => new Date(d.length === 10 ? d + 'T00:00:00' : d).toLocaleDateString(ar ? 'ar-KW-u-nu-latn' : 'en-GB', { day: 'numeric', month: 'short' })
  const keys = Object.keys(TIERS)
  const ti = L.tierInfo
  const next = live ? (ti?.next ? ti.next.code.toLowerCase() : null) : keys[keys.indexOf(tier) + 1] || null
  const prog = live ? (ti ? (ti.next ? ti.progressPercent : 100) : 0) : keys.length ? Math.round(((keys.indexOf(tier) + 0.6) / keys.length) * 100) : 0
  const rows = live ? L.tx.filter((x) => x.entryType !== 'PendingReleased').map((x) => ({
    k: KIND[x.entryType] || 'earn', b: x.businessId, label: x.description, pts: NEG.has(x.entryType) ? -x.points : x.points, d: x.createdAt, st: x.entryType === 'EarnedPending' ? 'pending' : 'done',
  })) : TX

  return <>
    <PageHero eyebrow={ar ? 'بطاقتي' : 'My card'} title={ar ? 'بطاقتك الرقمية. محفظتك. عالمك.' : 'Your digital card. Your wallet. All in one.'} sub={ar ? 'اعرض بطاقتك عند الدفع، وتابع نقاطك المتاحة والمعلّقة والتي ستنتهي.' : 'Show your card at checkout and track available, pending and expiring points.'} />
    <section className="sec tight">
      <div className="wrap">
        {live && L.err === 'expired' && <Notice tone="warn">{ar ? 'انتهت جلستك. ' : 'Your session ended. '}<A to="/join">{ar ? 'سجّل الدخول مجدداً.' : 'Sign in again.'}</A></Notice>}
        {live && L.err === 'down' && <Notice tone="warn">{ar ? 'تعذر الوصول إلى الخادم.' : 'Could not reach the server. Please try again shortly.'}</Notice>}
        {!live && !m && <Notice>{ar ? 'هذه بيانات تجريبية. ' : 'This is sample data. '}<A to="/join">{ar ? 'انضم لإنشاء بطاقتك الحقيقية.' : 'Join to create your own card.'}</A></Notice>}
        <div className="cardgrid">
          <div className="cardcol">
            {!live && <div className="tierpick seg" role="group" aria-label="Tier preview">
              {Object.keys(TIERS).map((k) => <button key={k} className={tier === k ? 'on' : ''} onClick={() => setTier(k)}><Icon n="star" s={13} w={2} /> {t(TIERS[k].n)}</button>)}
            </div>}
            <MemberCard {...who} tier={tier} qr={live && L.card?.barcodeValue ? `maskhur:${L.card.barcodeValue}` : undefined} barcode={live ? L.card?.barcodeValue : undefined} points={wallet.a} size="xl" flipped={flip} onFlip={setFlip} animate={false} />
            <small className="muted center">{live ? (ar ? 'حرّك المؤشر فوق البطاقة أو اضغط لقلبها.' : 'Move over the card or tap to flip it.') : (ar ? 'حرّك المؤشر فوق البطاقة أو اضغط لقلبها. معاينة الفئات للعرض فقط.' : 'Move over the card or tap to flip it. Tier preview is for illustration.')}</small>
            <LiveCode seed={who.id} live={live && !!L.card} />
            {live && <button className="btn outline sm" onClick={signOut}>{ar ? 'تسجيل الخروج' : 'Sign out'}</button>}
          </div>

          <div className="walletcol">
            <div className="wtiles">
              <div className="wt a"><small>{ar ? 'متاحة' : 'Available'}</small><strong>{num(wallet.a)}</strong><span>{ar ? 'نقطة' : 'points'}</span></div>
              <div className="wt p"><small>{ar ? 'معلّقة' : 'Pending'}</small><strong>{num(wallet.p)}</strong><span>{ar ? 'بعد فترة الاسترجاع' : 'after return window'}</span></div>
              <div className="wt e"><small>{ar ? 'تنتهي قريباً' : 'Expiring'}</small><strong>{num(wallet.e)}</strong><span>{ar ? 'خلال 30 يوماً' : 'in 30 days'}</span></div>
            </div>
            <div className="panel tierprog">
              <div className="tp-h"><b>{t((TIERS[tier] || {}).n)}</b>{next ? <span>{ar ? 'الفئة التالية: ' : 'Next: '}<b>{t(TIERS[next]?.n)}</b></span> : <span>{ar ? 'أعلى فئة' : 'Top tier'}</span>}</div>
              <div className="meter"><i style={{ width: prog + '%' }} /></div>
              <small className="muted">{live ? (ti?.next ? (ar ? `المتبقي للفئة التالية: ${Math.ceil(ti.spendRemaining)} دينار و${ti.transactionsRemaining} عملية.` : `To reach ${ti.next.nameEn}: KWD ${Math.ceil(ti.spendRemaining)} more spend and ${ti.transactionsRemaining} more purchases.`) : (ar ? 'أنت في أعلى فئة.' : 'You are at the top level.')) : (ar ? 'هذا شريط توضيحي. الترقية الفعلية تعتمد على إنفاقك.' : 'This bar is illustrative. Real upgrades depend on your spend.')}</small>
            </div>
            <div className="panel">
              <div className="ph"><h3>{ar ? 'آخر العمليات' : 'Recent activity'}</h3>{!live && <em className="sample">{ar ? 'تجريبي' : 'Sample'}</em>}</div>
              <ul className="txlist">
                {live && !L.loading && rows.length === 0 && <li className="muted" style={{ padding: '1rem' }}>{ar ? 'لا توجد عمليات بعد.' : 'No activity yet. Show your card at a partner to start earning.'}</li>}
                {rows.map((x, i) => { const b = bizById(x.b) || { name: x.label || '—', cat: 'tech' }; const neg = x.pts < 0
                  return <li key={i}><BizMark biz={b} size={38} />
                    <div><b>{b.name}</b><small>{x.k === 'earn' ? (ar ? 'اكتساب' : 'Earned') : x.k === 'redeem' ? (ar ? 'استبدال' : 'Redeemed') : x.k === 'reversed' ? (ar ? 'تصحيح / استرجاع' : 'Reversed') : (ar ? 'انتهت الصلاحية' : 'Expired')} · {fmtDate(x.d)}</small></div>
                    <div className="amt"><em className={neg ? 'm' : 'p'}>{neg ? '' : '+'}{num(x.pts)}</em>{x.st === 'pending' && <span className="st pending">{ar ? 'معلّقة' : 'Pending'}</span>}</div></li> })}
              </ul>
            </div>
          </div>
        </div>
      </div>
    </section>

    <section className="sec mist">
      <div className="wrap">
        <SectionHead center eyebrow={ar ? 'على بطاقتك' : 'On your card'} title={ar ? 'كل ما تحتاجه في بطاقة واحدة' : 'Everything you need on one card'} />
        <div className="cardfeats">
          {(ar ? [['qr', 'QR وباركود', 'يمسحه الكاشير في ثوانٍ.'], ['lock', 'رمز استبدال قصير العمر', 'يتجدد باستمرار لحمايتك.'], ['wallet', 'رصيد حي', 'متاحة ومعلّقة وتنتهي قريباً.'], ['globe', 'ثنائية اللغة', 'عربي وإنجليزي بالكامل.'], ['bell', 'تنبيهات باختيارك', 'عند موافقتك فقط.'], ['shield', 'خصوصية وتحكم', 'يمكنك طلب حذف حسابك.']]
            : [['qr', 'QR and barcode', 'Scanned by the cashier in seconds.'], ['lock', 'Short-lived redemption code', 'Refreshes constantly to keep you safe.'], ['wallet', 'Live balance', 'Available, pending and expiring points.'], ['globe', 'Bilingual', 'Fully Arabic and English.'], ['bell', 'Alerts you choose', 'Only when you opt in.'], ['shield', 'Privacy and control', 'Request account deletion any time.']]
          ).map(([ic, h, p], i) => <Reveal key={h} delay={i * 50} className="cf"><span className="fic"><Icon n={ic} s={22} /></span><h3>{h}</h3><p>{p}</p></Reveal>)}
        </div>
      </div>
    </section>

    <section className="sec">
      <div className="wrap">
        <SectionHead center eyebrow={ar ? 'الفئات' : 'Tiers'} title={ar ? `${keys.length} فئات. بطاقة واحدة.` : `${keys.length} levels. One card.`} sub={isLive('tiers') ? (ar ? 'ترتفع فئتك تلقائياً مع إنفاقك.' : 'Your level rises automatically as you spend.') : (ar ? 'معاينة. تُعتمد الفئات والمزايا النهائية لاحقاً.' : 'A preview. Final levels and benefits will be confirmed.')} />
        <div className="tiergrid">
          {Object.entries(TIERS).map(([k, T], i) => (
            <Reveal key={k} delay={i * 90} className={`tcol tier-${k}`}>
              <div className="tc-top" style={{ background: T.bg, color: T.fg }}><Icon n="star" s={18} /><b>{t(T.n)}</b></div>
              <ul>{T.perks[lang].map((p) => <li key={p}><Icon n="check" s={15} w={2.4} /> {p}</li>)}</ul>
              <small className="muted">{k === keys[0] ? (ar ? 'متاحة عند الانضمام' : 'Yours when you join') : isLive('tiers') ? (ar ? 'تُكتسب بالإنفاق' : 'Earned by spending') : (ar ? 'المرحلة الثانية' : 'Phase 2')}</small>
            </Reveal>
          ))}
        </div>
        <div className="center-row">{!m && <A to="/join" className="btn lg">{ar ? 'احصل على بطاقتك' : 'Get your card'} <Icon n="arrow" s={18} /></A>}</div>
      </div>
    </section>
  </>
}
