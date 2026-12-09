import { useEffect, useRef, useState } from 'react'
import { A, go } from '../router.jsx'
import { useLang } from '../lang.jsx'
import { PROGRAMME, loadMember, saveMember, CATS, BUSINESSES, firstTier } from '../data.js'
import { Api, apiEnabled, setAuth } from '../api.js'
import Icon from '../components/Icon.jsx'
import MemberCard from '../components/MemberCard.jsx'
import { PageHero } from '../components/bits.jsx'

const genId = () => {
  const r = () => String(Math.floor(Math.random() * 10000)).padStart(4, '0')
  return `MSK ${r()} ${r()}`
}
const SINCE = () => new Date().toLocaleDateString('en-GB', { month: 'short', year: 'numeric' }).toUpperCase()

function Stepper({ step }) {
  const { lang } = useLang(); const ar = lang === 'ar'
  const labels = ar ? ['الهاتف', 'التحقق', 'ملفك', 'بطاقتك'] : ['Mobile', 'Verify', 'Profile', 'Your card']
  return (
    <ol className="stepper">
      {labels.map((l, i) => (
        <li key={l} className={i < step ? 'done' : i === step ? 'now' : ''}>
          <span>{i < step ? <Icon n="check" s={14} w={3} /> : i + 1}</span><em>{l}</em>
        </li>
      ))}
    </ol>
  )
}

export default function Join() {
  const { lang } = useLang(); const ar = lang === 'ar'
  const existing = loadMember()
  const [step, setStep] = useState(0)
  const [phone, setPhone] = useState('')
  const [otp, setOtp] = useState(Array(PROGRAMME.otpDigits).fill(''))
  const [name, setName] = useState('')
  const [email, setEmail] = useState('')
  const [bday, setBday] = useState('')
  const [pref, setPref] = useState(lang)
  const [terms, setTerms] = useState(false)
  const [mkt, setMkt] = useState(false)
  const [err, setErr] = useState('')
  const [member, setMember] = useState(null)
  const [sec, setSec] = useState(30)
  const [busy, setBusy] = useState(false)
  const [regToken, setRegToken] = useState('')
  const [returning, setReturning] = useState(false)
  const refs = useRef([])

  useEffect(() => { if (step === 1) { setSec(30); const i = setInterval(() => setSec((s) => Math.max(0, s - 1)), 1000); return () => clearInterval(i) } }, [step])

  const fail = (e) => setErr(e?.message || (ar ? 'حدث خطأ. حاول مرة أخرى.' : 'Something went wrong. Please try again.'))
  const sendOtp = async (e) => {
    e.preventDefault()
    if (!/^\d{8}$/.test(phone)) return setErr(ar ? 'أدخل رقماً من 8 أرقام.' : 'Enter an 8-digit mobile number.')
    setErr('')
    if (apiEnabled) {
      setBusy(true)
      try { await Api.requestOtp(phone) } catch (x) { setBusy(false); return fail(x) }
      setBusy(false)
    }
    setStep(1); setTimeout(() => refs.current[0]?.focus(), 50)
  }
  const resend = async () => {
    setErr('')
    if (apiEnabled) { try { const r = await Api.resendOtp(phone); setSec(r?.resendAfterSeconds || 30) } catch (x) { return fail(x) } } else setSec(30)
  }
  const setDigit = (i, v) => {
    const d = v.replace(/\D/g, '').slice(-1)
    const n = [...otp]; n[i] = d; setOtp(n)
    if (d && i < otp.length - 1) refs.current[i + 1]?.focus()
  }
  const onKey = (i, e) => { if (e.key === 'Backspace' && !otp[i] && i > 0) refs.current[i - 1]?.focus() }
  const onPaste = (e) => {
    const t = e.clipboardData.getData('text').replace(/\D/g, '').slice(0, otp.length)
    if (t) { e.preventDefault(); setOtp(Array.from({ length: otp.length }, (_, i) => t[i] || '')); refs.current[Math.min(t.length, otp.length - 1)]?.focus() }
  }
  const toStored = (m, extra = {}) => ({
    name: m.fullName, id: m.membershipNumber, barcode: m.barcode, tier: (m.tierCode || firstTier() || 'classic').toLowerCase(),
    since: new Date(m.createdAt || Date.now()).toLocaleDateString('en-GB', { month: 'short', year: 'numeric' }).toUpperCase(), phone, live: true, ...extra,
  })
  const verify = async (e) => {
    e.preventDefault()
    if (otp.some((x) => !x)) return setErr(ar ? 'أدخل الرمز كاملاً.' : 'Enter the full code.')
    setErr('')
    if (!apiEnabled) return setStep(2)
    setBusy(true)
    try {
      const r = await Api.verifyOtp(phone, otp.join(''))
      if (r.isNewMember) { setRegToken(r.registrationToken || ''); setStep(2) }
      else {
        setAuth(r)
        const m = await Api.me(); const stored = toStored(m, { lang: pref }); saveMember(stored); setMember(stored); setReturning(true); setStep(3)
      }
    } catch (x) { fail(x) }
    setBusy(false)
  }
  const finish = async (e) => {
    e.preventDefault()
    if (name.trim().length < 2) return setErr(ar ? 'أدخل اسمك.' : 'Please enter your name.')
    if (email && !/^\S+@\S+\.\S+$/.test(email)) return setErr(ar ? 'البريد الإلكتروني غير صالح.' : 'That email looks invalid.')
    if (!terms) return setErr(ar ? 'يجب الموافقة على الشروط.' : 'Please accept the terms to continue.')
    setErr('')
    if (apiEnabled) {
      setBusy(true)
      try {
        const r = await Api.register({ registrationToken: regToken, fullName: name.trim(), email: email || null, dateOfBirth: bday || null, acceptTerms: true, acceptMarketing: mkt })
        setAuth(r.tokens)
        const stored = toStored(r.member, { lang: pref, marketing: mkt }); saveMember(stored); setMember(stored); setStep(3)
      } catch (x) { fail(x) }
      setBusy(false)
      return
    }
    const m = { name: name.trim(), id: genId(), tier: firstTier() || 'classic', since: SINCE(), phone, lang: pref, marketing: mkt }
    saveMember(m); setMember(m); setStep(3)
  }

  const preview = member || { name: name.trim() || (ar ? 'اسمك هنا' : 'Your name here'), id: 'MSK •••• ••••', tier: firstTier() || 'classic', since: SINCE() }

  return <>
    <PageHero eyebrow={ar ? 'انضم' : 'Join'} title={ar ? 'انضم إلى مسخّر في أقل من دقيقة' : 'Join Maskhur in under a minute'} sub={ar ? 'رقم هاتفك هو كل ما تحتاجه. الانضمام مجاني.' : 'Your mobile number is all you need. Joining is free.'} />
    <section className="sec tight">
      <div className="wrap joingrid">
        <div className="formcard">
          <Stepper step={step} />
          {existing && step < 3 && <div className="notice info"><Icon n="check" s={16} /><span>{ar ? `أنت عضو بالفعل: ${existing.name}.` : `You already have a card on this device: ${existing.name}.`} <A to="/card">{ar ? 'افتح بطاقتي' : 'Open my card'}</A></span></div>}

          {step === 0 && (
            <form onSubmit={sendOtp} noValidate>
              <h2 className="h3">{ar ? 'أدخل رقم هاتفك' : 'Enter your mobile number'}</h2>
              <p className="muted">{ar ? 'سنرسل لك رمزاً لمرة واحدة للتحقق.' : 'We will send you a one-time code to verify it.'}</p>
              <label className="fld"><span>{ar ? 'رقم الهاتف' : 'Mobile number'}</span>
                <div className="phonein"><span className="cc">🇰🇼 +965</span>
                  <input autoFocus inputMode="numeric" autoComplete="tel-national" maxLength={8} value={phone} placeholder="5xxx xxxx" onChange={(e) => setPhone(e.target.value.replace(/\D/g, ''))} dir="ltr" /></div></label>
              {err && <p className="err" role="alert">{err}</p>}
              <button className="btn lg full" disabled={busy}>{ar ? 'أرسل الرمز' : 'Send code'} <Icon n="arrow" s={18} className="flip-rtl" /></button>
              <small className="muted">{ar ? 'أرقام الكويت (+965) فقط في الوقت الحالي.' : 'Kuwait numbers (+965) only for now. Other country codes are to be confirmed.'}</small>
            </form>
          )}

          {step === 1 && (
            <form onSubmit={verify} noValidate>
              <h2 className="h3">{ar ? 'أدخل رمز التحقق' : 'Enter your code'}</h2>
              <p className="muted">{ar ? 'أرسلنا الرمز إلى' : 'We sent a code to'} <b dir="ltr">+965 {phone}</b>. <button type="button" className="linkbtn" onClick={() => setStep(0)}>{ar ? 'تعديل' : 'Change'}</button></p>
              <div className="otp" onPaste={onPaste} dir="ltr">
                {otp.map((d, i) => <input key={i} ref={(el) => (refs.current[i] = el)} inputMode="numeric" autoComplete="one-time-code" maxLength={1} value={d} aria-label={`Digit ${i + 1}`} onChange={(e) => setDigit(i, e.target.value)} onKeyDown={(e) => onKey(i, e)} />)}
              </div>
              {!apiEnabled && <div className="demo"><Icon n="sparkle" s={14} /> {ar ? 'وضع العرض: أي رمز يعمل. سيُربط التحقق الفعلي بـ POST /auth/otp/verify.' : 'Demo mode: any code works. Real verification will use POST /auth/otp/verify.'}</div>}
              {err && <p className="err" role="alert">{err}</p>}
              <button className="btn lg full" disabled={busy}>{ar ? 'تحقق' : 'Verify'} <Icon n="arrow" s={18} className="flip-rtl" /></button>
              <small className="muted">{sec > 0 ? (ar ? `إعادة الإرسال بعد ${sec} ث` : `Resend available in ${sec}s`) : <button type="button" className="linkbtn" onClick={resend}>{ar ? 'أعد إرسال الرمز' : 'Resend code'}</button>}</small>
            </form>
          )}

          {step === 2 && (
            <form onSubmit={finish} noValidate>
              <h2 className="h3">{ar ? 'أخبرنا عنك' : 'Tell us about you'}</h2>
              <p className="muted">{ar ? 'اسمك هو الحقل المطلوب الوحيد. شاهد بطاقتك تتغير مباشرة.' : 'Your name is the only required field. Watch your card update live.'}</p>
              <label className="fld"><span>{ar ? 'الاسم الكامل' : 'Full name'} *</span><input autoFocus value={name} onChange={(e) => setName(e.target.value)} maxLength={28} autoComplete="name" /></label>
              <div className="two">
                <label className="fld"><span>{ar ? 'البريد الإلكتروني (اختياري)' : 'Email (optional)'}</span><input type="email" value={email} onChange={(e) => setEmail(e.target.value)} autoComplete="email" dir="ltr" /></label>
                <label className="fld"><span>{ar ? 'تاريخ الميلاد (اختياري)' : 'Birthday (optional)'}</span><input type="date" value={bday} onChange={(e) => setBday(e.target.value)} max={new Date().toISOString().slice(0, 10)} /></label>
              </div>
              <div className="fld"><span>{ar ? 'اللغة المفضلة' : 'Preferred language'}</span>
                <div className="seg">{[['en', 'English'], ['ar', 'العربية']].map(([k, l]) => <button type="button" key={k} className={pref === k ? 'on' : ''} onClick={() => setPref(k)}>{l}</button>)}</div></div>
              <label className="check"><input type="checkbox" checked={terms} onChange={(e) => setTerms(e.target.checked)} /><span>{ar ? 'أوافق على ' : 'I accept the '}<A to="/terms">{ar ? 'شروط البرنامج' : 'programme terms'}</A>{ar ? ' و' : ' and '}<A to="/terms#privacy">{ar ? 'سياسة الخصوصية' : 'privacy notice'}</A> *</span></label>
              <label className="check"><input type="checkbox" checked={mkt} onChange={(e) => setMkt(e.target.checked)} /><span>{ar ? 'أرغب بتلقي العروض والتنبيهات عبر الرسائل والإشعارات (اختياري، يمكنك التغيير لاحقاً).' : 'Send me offers and updates by SMS and push (optional, change any time).'}</span></label>
              {err && <p className="err" role="alert">{err}</p>}
              <button className="btn lg full" disabled={busy}>{ar ? 'أنشئ بطاقتي' : 'Create my card'} <Icon n="arrow" s={18} className="flip-rtl" /></button>
            </form>
          )}

          {step === 3 && member && (
            <div className="success">
              <span className="okring"><Icon n="check" s={30} w={2.6} /></span>
              <h2 className="h3">{ar ? `${returning ? 'أهلاً بعودتك' : 'أهلاً بك'}، ${member.name.split(' ')[0]}!` : `${returning ? 'Welcome back' : 'Welcome'}, ${member.name.split(' ')[0]}!`}</h2>
              <p className="muted">{ar ? 'بطاقتك جاهزة. اعرضها لدى أي شريك لتبدأ بكسب النقاط.' : 'Your card is ready. Show it at any partner to start earning points.'}</p>
              <div className="row c">
                <A to="/card" className="btn">{ar ? 'افتح بطاقتي' : 'Open my card'} <Icon n="arrow" s={16} className="flip-rtl" /></A>
                <A to="/calculator" className="btn outline"><Icon n="calc" s={16} /> {ar ? 'احسب نقاطي' : 'Points calculator'}</A>
              </div>
              {!apiEnabled && <div className="demo"><Icon n="sparkle" s={14} /> {ar ? 'عرض تجريبي: البطاقة محفوظة على جهازك فقط. سيُنشئ التسجيل الفعلي حساباً عبر واجهة الـ API.' : 'Demo: this card is saved on your device only. Real sign-up will create the account through the API.'}</div>}
            </div>
          )}
        </div>

        <aside className="joinside">
          <div className="liveprev">
            <MemberCard {...preview} points={0} animate={false} size="lg" />
            <small className="muted">{ar ? 'معاينة مباشرة لبطاقتك' : 'Live preview of your card'}</small>
          </div>
          <ul className="why">
            {(ar ? ['مجاني بالكامل للأعضاء', `محفظة نقاط واحدة لدى ${BUSINESSES.length} شريكاً`, 'بطاقة رقمية برمز QR وباركود', 'تحكّم كامل بإشعاراتك وبياناتك'] : ['Free for members', `One points wallet across ${BUSINESSES.length} partners`, 'Digital card with QR and barcode', 'You control notifications and your data']).map((x) => <li key={x}><Icon n="check" s={16} w={2.4} /> {x}</li>)}
          </ul>
          <div className="mini-partners">{BUSINESSES.slice(0, 13).map((b) => <span key={b.id} style={{ background: `linear-gradient(135deg,${CATS[b.cat].c1},${CATS[b.cat].c2})` }} title={b.name}>{b.name[0]}</span>)}</div>
        </aside>
      </div>
    </section>
  </>
}
