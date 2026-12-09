import { useState } from 'react'
import { A } from '../router.jsx'
import { useLang } from '../lang.jsx'
import { FAQ, PROGRAMME } from '../data.js'
import { Api, apiEnabled } from '../api.js'
import Icon from '../components/Icon.jsx'
import { PageHero, Notice, SectionHead } from '../components/bits.jsx'

export function Help() {
  const { t, lang } = useLang(); const ar = lang === 'ar'
  const [open, setOpen] = useState(0)
  const [q, setQ] = useState('')
  const [sent, setSent] = useState(null)
  const [f, setF] = useState({ name: '', contact: '', topic: 'points', msg: '' })
  const [track, setTrack] = useState('')
  const list = FAQ.filter((x) => !q || (t(x.q) + t(x.a)).toLowerCase().includes(q.toLowerCase()))
  const topics = [['points', ar ? 'النقاط والرصيد' : 'Points & balance'], ['card', ar ? 'البطاقة والحساب' : 'Card & account'], ['offers', ar ? 'العروض' : 'Offers'], ['biz', ar ? 'للشركات' : 'For businesses'], ['other', ar ? 'أخرى' : 'Other']]
  const [busy, setBusy] = useState(false)
  const [tcontact, setTcontact] = useState('')
  const [tres, setTres] = useState(null)   // { status, createdAt } | { err }
  const submit = async (e) => {
    e.preventDefault()
    if (!f.name.trim() || !f.contact.trim() || f.msg.trim().length < 5) return setSent({ err: true })
    if (!apiEnabled) return setSent({ ref: 'MSK-T-' + Math.floor(100000 + Math.random() * 900000) })
    setBusy(true)
    try { const r = await Api.contact({ name: f.name.trim(), contact: f.contact.trim(), topic: f.topic, message: f.msg.trim() }); setSent({ ref: r.reference, real: true, contact: f.contact.trim() }); setTrack(r.reference); setTcontact(f.contact.trim()) }
    catch (x) { setSent({ err: true, msg: x.message }) }
    setBusy(false)
  }
  const doTrack = async () => {
    if (!track.trim()) return
    if (!apiEnabled) return setSent({ track })
    if (!tcontact.trim()) return setTres({ err: ar ? 'أدخل البريد أو الهاتف الذي استخدمته.' : 'Enter the email or phone you used.' })
    setBusy(true)
    try { setTres(await Api.track(track.trim(), tcontact.trim())) } catch (x) { setTres({ err: x.message }) }
    setBusy(false)
  }
  const statusText = { Open: ar ? 'مفتوح' : 'Open', InProgress: ar ? 'قيد المعالجة' : 'In progress', Resolved: ar ? 'تم الحل' : 'Resolved', Closed: ar ? 'مغلق' : 'Closed' }
  return <>
    <PageHero eyebrow={ar ? 'المساعدة' : 'Help'} title={ar ? 'كيف يمكننا مساعدتك؟' : 'How can we help?'} sub={ar ? 'ابحث في الأسئلة الشائعة أو أرسل لنا رسالة.' : 'Search the questions below or send us a message.'}>
      <label className="search hero-search"><Icon n="search" s={18} /><input value={q} onChange={(e) => setQ(e.target.value)} placeholder={ar ? 'ابحث في الأسئلة…' : 'Search the FAQ…'} aria-label="Search FAQ" /></label>
    </PageHero>
    <section className="sec tight">
      <div className="wrap narrow">
        {list.length ? list.map((x, i) => (
          <div key={i} className={`qa ${open === i ? 'open' : ''}`}>
            <button onClick={() => setOpen(open === i ? -1 : i)} aria-expanded={open === i}>{t(x.q)}<i /></button>
            <div className="ans"><p>{t(x.a)}</p></div>
          </div>
        )) : <div className="empty"><Icon n="help" s={34} /><p>{ar ? 'لا توجد نتائج. جرّب إرسال رسالة.' : 'No results. Try sending us a message.'}</p></div>}
      </div>
    </section>
    <section className="sec mist" id="contact">
      <div className="wrap contactgrid">
        <div>
          <SectionHead eyebrow={ar ? 'اتصل بنا' : 'Contact'} title={ar ? 'أرسل لنا رسالة' : 'Send us a message'} sub={ar ? 'سنرد عليك ويمكنك تتبّع طلبك برقم المرجع.' : 'We will get back to you, and you can track your request with its reference number.'} />
          <div className="panel trackbox">
            <h3>{ar ? 'تتبّع طلب' : 'Track a request'}</h3>
            <div className="trackrow"><input value={track} onChange={(e) => setTrack(e.target.value)} placeholder="MSK-T-1A2B3C4D" dir="ltr" aria-label="Reference" /><button type="button" className="btn sm" disabled={busy} onClick={doTrack}>{ar ? 'تتبّع' : 'Track'}</button></div>
            {apiEnabled && <label className="fld" style={{ marginTop: 8 }}><span>{ar ? 'البريد أو الهاتف المستخدم' : 'Email or phone you used'}</span><input value={tcontact} onChange={(e) => setTcontact(e.target.value)} dir="ltr" /></label>}
            {tres?.err && <p className="err" role="alert">{tres.err}</p>}
            {tres?.status && <p className="notice info" role="status"><Icon n="check" s={16} /><span>{ar ? 'الحالة: ' : 'Status: '}<b>{statusText[tres.status] || tres.status}</b></span></p>}
            {!apiEnabled && sent?.track && <p className="demo"><Icon n="sparkle" s={14} /> {ar ? 'سيُربط تتبّع الطلبات بنظام الدعم.' : 'Ticket tracking will connect to the support system.'}</p>}
          </div>
        </div>
        <form className="panel" onSubmit={submit} noValidate>
          {sent?.ref ? (
            <div className="success"><span className="okring"><Icon n="check" s={28} w={2.6} /></span><h3>{ar ? 'تم استلام رسالتك' : 'Message received'}</h3>
              <p className="muted">{ar ? 'رقم المرجع:' : 'Your reference:'} <b dir="ltr">{sent.ref}</b></p>
              {!sent.real && <div className="demo"><Icon n="sparkle" s={14} /> {ar ? 'عرض تجريبي: لم تُرسل الرسالة فعلياً.' : 'Demo: the message was not actually sent.'}</div>}
              <button type="button" className="btn outline sm" onClick={() => { setSent(null); setF({ name: '', contact: '', topic: 'points', msg: '' }) }}>{ar ? 'رسالة جديدة' : 'New message'}</button></div>
          ) : <>
            <div className="two">
              <label className="fld"><span>{ar ? 'الاسم' : 'Name'}</span><input value={f.name} onChange={(e) => setF({ ...f, name: e.target.value })} /></label>
              <label className="fld"><span>{ar ? 'الهاتف أو البريد' : 'Phone or email'}</span><input value={f.contact} onChange={(e) => setF({ ...f, contact: e.target.value })} dir="ltr" /></label>
            </div>
            <label className="fld"><span>{ar ? 'الموضوع' : 'Topic'}</span><select value={f.topic} onChange={(e) => setF({ ...f, topic: e.target.value })}>{topics.map(([k, l]) => <option key={k} value={k}>{l}</option>)}</select></label>
            <label className="fld"><span>{ar ? 'الرسالة' : 'Message'}</span><textarea rows="5" value={f.msg} onChange={(e) => setF({ ...f, msg: e.target.value })} /></label>
            {sent?.err && <p className="err" role="alert">{sent.msg || (ar ? 'يرجى تعبئة جميع الحقول.' : 'Please fill in every field.')}</p>}
            <button className="btn lg full" disabled={busy}>{ar ? 'إرسال' : 'Send message'} <Icon n="arrow" s={18} className="flip-rtl" /></button>
          </>}
        </form>
      </div>
    </section>
  </>
}

export function Terms() {
  const { lang } = useLang(); const ar = lang === 'ar'
  const rows = [
    [ar ? 'قيمة النقطة' : 'Point value', `${PROGRAMME.pointsPerKwd.toLocaleString('en')} ${ar ? 'نقطة = 1 دينار' : 'points = KWD 1'}`, 'proposed'],
    [ar ? 'معدل الكسب' : 'Earn rate', ar ? 'يُحدد لكل شركة وفئة. مثال: 10 نقاط لكل 1 دينار (1%)' : 'Set per business and category. Example: 10 points per KWD 1 (1%)', 'config'],
    [ar ? 'المبلغ المؤهل' : 'Qualifying amount', ar ? 'المبلغ المدفوع، دون الجزء المدفوع بالنقاط أو القسائم' : 'Money paid, excluding the part paid with points or vouchers', 'proposed'],
    [ar ? 'فترة التعليق' : 'Pending period', ar ? 'بعد فترة الاسترجاع لدى الشركة، أو بعد الإقامة للحجوزات' : 'After the business’s return window, or after the stay for bookings', 'tbc'],
    [ar ? 'الحد الأدنى للاستبدال' : 'Minimum redemption', `${PROGRAMME.minRedeem.toLocaleString('en')} ${ar ? 'نقطة' : 'points'}`, 'proposed'],
    [ar ? 'الصلاحية' : 'Expiry', ar ? `${PROGRAMME.expiryMonths} شهراً من الكسب، الأقدم أولاً` : `${PROGRAMME.expiryMonths} months after earning, oldest first`, 'proposed'],
    [ar ? 'المرتجعات' : 'Refunds', ar ? 'عكس النقاط المكتسبة وإعادة المستخدمة بالتناسب' : 'Earned points reversed and redeemed points returned proportionally', 'tbc'],
  ]
  const tag = { proposed: ar ? 'مقترح' : 'Proposed', config: ar ? 'قابل للضبط' : 'Configurable', tbc: ar ? 'قيد التأكيد' : 'To be confirmed' }
  return <>
    <PageHero eyebrow={ar ? 'قانوني' : 'Legal'} title={ar ? 'شروط البرنامج والخصوصية' : 'Programme terms & privacy'} sub={ar ? 'مسودة للمراجعة. ستُنشر الشروط النهائية بعد اعتماد المالية والإدارة والمراجعة القانونية.' : 'A draft for review. Final terms will be published after Finance, management and legal approval.'} />
    <section className="sec tight">
      <div className="wrap narrow prose">
        <Notice tone="warn">{ar ? 'القيم التالية مقترحات من وثيقة المتطلبات وليست سياسة معتمدة.' : 'The values below are proposals from the requirements document, not approved policy.'}</Notice>
        <h2 className="h3">{ar ? 'قواعد النقاط' : 'Points rules'}</h2>
        <div className="rtable">{rows.map(([k, v, s]) => <div key={k}><b>{k}</b><span>{v}</span><em className={`st ${s}`}>{tag[s]}</em></div>)}</div>
        <h2 className="h3">{ar ? 'كيف تُسجَّل النقاط' : 'How points are recorded'}</h2>
        <p>{ar ? 'كل تغيير في رصيدك يُسجَّل بقيد دائم. لا تُعدَّل القيود ولا تُحذف، وتُصحَّح الأخطاء بقيود عكسية أو تعديلية. التعديل اليدوي يتطلب سبباً وموافقة شخص ثانٍ.' : 'Every balance change creates a permanent ledger entry. Entries are never edited or deleted, and mistakes are fixed with reversing or adjusting entries. A manual correction needs a reason and a second person’s approval.'}</p>
        <h2 className="h3" id="privacy">{ar ? 'الخصوصية' : 'Privacy'}</h2>
        <ul>
          {(ar ? ['نجمع المعلومات التي يحتاجها البرنامج فقط.', 'نسجل موافقتك (القناة والوقت ونسخة الشروط) ونحترم تفضيلاتك التسويقية.', 'يمكنك طلب حذف حسابك في أي وقت.', 'تخضع استضافة البيانات ومشاركتها بين الشركاء لمراجعة قانونية محلية قبل الإطلاق.']
            : ['We collect only the information the programme needs.', 'We record your consent (channel, time and terms version) and respect your marketing choices.', 'You can request account deletion at any time.', 'Data hosting and sharing between partners are subject to local legal review before launch.']).map((x) => <li key={x}>{x}</li>)}
        </ul>
        <div className="center-row"><A to="/help#contact" className="btn outline">{ar ? 'أسئلة؟ تواصل معنا' : 'Questions? Contact us'} <Icon n="arrow" s={16} /></A></div>
      </div>
    </section>
  </>
}
