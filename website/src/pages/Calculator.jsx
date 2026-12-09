import { useMemo, useState } from 'react'
import { A } from '../router.jsx'
import { useLang, num, kwd } from '../lang.jsx'
import { BUSINESSES, CATS, PROGRAMME, bizById } from '../data.js'
import Icon from '../components/Icon.jsx'
import { PageHero, Notice, BizMark, useCount } from '../components/bits.jsx'
import JoinCta from '../components/JoinCta.jsx'

const RATES = [5, 10, 15, 20]

function NumField({ label, value, onChange, min = 0, max, step = 1, suffix, hint }) {
  return (
    <label className="fld">
      <span>{label}</span>
      <div className="numin">
        <input type="number" inputMode="decimal" min={min} max={max} step={step} value={value}
          onChange={(e) => onChange(e.target.value === '' ? 0 : Math.max(min, Math.min(max ?? Infinity, +e.target.value)))} />
        {suffix && <em>{suffix}</em>}
      </div>
      <input type="range" min={min} max={max} step={step} value={value} onChange={(e) => onChange(+e.target.value)} aria-label={label} />
      {hint && <small>{hint}</small>}
    </label>
  )
}

function RatePick({ rate, setRate }) {
  const { lang } = useLang(); const ar = lang === 'ar'
  return (
    <div className="fld">
      <span>{ar ? 'معدل الكسب (نقطة لكل 1 دينار)' : 'Earn rate (points per KWD 1)'}</span>
      <div className="seg">{RATES.map((r) => <button key={r} className={rate === r ? 'on' : ''} onClick={() => setRate(r)}>{r}<small>{r / 10}%</small></button>)}</div>
      <small>{ar ? 'المعدل المثالي 10. المعدلات النهائية تحددها كل شركة وفئة.' : 'Example rate is 10. Final rates are set per business and category.'}</small>
    </div>
  )
}

function Result({ big, unit, sub, tone }) {
  return (
    <div className={`bigout ${tone || ''}`}>
      <strong>{big}</strong><span>{unit}</span>{sub && <small>{sub}</small>}
    </div>
  )
}

function Earn({ init }) {
  const { lang } = useLang(); const ar = lang === 'ar'
  const [biz, setBiz] = useState(init.b)
  const [bill, setBill] = useState(init.a)
  const [withPts, setWithPts] = useState(0)
  const [rate, setRate] = useState(PROGRAMME.exampleRate)
  const b = bizById(biz)
  const paidPts = Math.min(withPts, bill)
  const qualifying = Math.max(0, bill - paidPts)
  const pts = Math.floor(qualifying * rate)
  const shown = useCount(pts, 450)
  const exp = new Date(); exp.setMonth(exp.getMonth() + PROGRAMME.expiryMonths)
  const expTxt = exp.toLocaleDateString(ar ? 'ar-KW-u-nu-latn' : 'en-GB', { month: 'long', year: 'numeric' })
  const toMin = pts > 0 ? Math.ceil(PROGRAMME.minRedeem / pts) : null
  return (
    <div className="cgrid2">
      <div className="panel">
        <label className="fld"><span>{ar ? 'الشريك' : 'Partner'}</span>
          <div className="selbiz"><BizMark biz={b} size={36} />
            <select value={biz} onChange={(e) => setBiz(e.target.value)}>{BUSINESSES.map((x) => <option key={x.id} value={x.id}>{x.name}</option>)}</select></div></label>
        <NumField label={ar ? 'قيمة الفاتورة' : 'Bill total'} value={bill} onChange={setBill} min={1} max={1000} step={1} suffix="KWD" />
        <NumField label={ar ? 'جزء مدفوع بالنقاط/القسائم' : 'Part paid with points or vouchers'} value={paidPts} onChange={setWithPts} min={0} max={bill} step={1} suffix="KWD"
          hint={ar ? 'لا تُكسب نقاط على الجزء المدفوع بالنقاط.' : 'No points are earned on the part paid with points.'} />
        <RatePick rate={rate} setRate={setRate} />
      </div>
      <div className="panel result">
        <small className="lab">{ar ? 'تكسب' : 'You earn'}</small>
        <Result big={num(shown)} unit={ar ? 'نقطة' : 'points'} sub={`≈ ${kwd(pts / PROGRAMME.pointsPerKwd)} ${ar ? 'قيمة' : 'in value'}`} />
        <div className="breakdown">
          <div><span>{ar ? 'المبلغ المؤهل' : 'Qualifying amount'}</span><b>{kwd(qualifying)}</b></div>
          <div><span>{ar ? 'نسبة المكافأة' : 'Reward rate'}</span><b>{(rate / 10).toFixed(1)}%</b></div>
          <div><span>{ar ? 'الحالة' : 'Status'}</span><b><span className="st pending">{ar ? 'معلّقة' : 'Pending'}</span></b></div>
        </div>
        <ul className="notes">
          <li><Icon n="clock" s={16} /> {b.pending[lang]}</li>
          <li><Icon n="calendar" s={16} /> {ar ? `تنتهي صلاحيتها بعد ${PROGRAMME.expiryMonths} شهراً (حوالي ${expTxt}).` : `Expires ${PROGRAMME.expiryMonths} months after earning (around ${expTxt}).`}</li>
          {toMin && <li><Icon n="gift" s={16} /> {ar ? `تحتاج حوالي ${toMin} عملية مماثلة للوصول إلى الحد الأدنى للاستبدال (${num(PROGRAMME.minRedeem)} نقطة).` : `About ${toMin} similar purchase${toMin > 1 ? 's' : ''} to reach the ${num(PROGRAMME.minRedeem)}-point minimum to redeem.`}</li>}
        </ul>
      </div>
    </div>
  )
}

function Redeem() {
  const { lang } = useLang(); const ar = lang === 'ar'
  const [balance, setBalance] = useState(12480)
  const [bill, setBill] = useState(18)
  const [use, setUse] = useState(5000)
  const billPts = Math.round(bill * PROGRAMME.pointsPerKwd)
  const maxUse = Math.min(balance, billPts)
  const u = Math.min(use, maxUse)
  const valid = u >= PROGRAMME.minRedeem
  const applied = valid ? u : 0
  const cash = Math.max(0, bill - applied / PROGRAMME.pointsPerKwd)
  const left = balance - applied
  const tooLow = u > 0 && !valid
  return (
    <div className="cgrid2">
      <div className="panel">
        <NumField label={ar ? 'رصيدك المتاح' : 'Your available points'} value={balance} onChange={setBalance} min={0} max={200000} step={100} suffix={ar ? 'نقطة' : 'pts'} />
        <NumField label={ar ? 'قيمة الفاتورة' : 'Bill total'} value={bill} onChange={(v) => { setBill(v) }} min={1} max={1000} step={1} suffix="KWD" />
        <NumField label={ar ? 'النقاط التي تريد استخدامها' : 'Points you want to use'} value={u} onChange={setUse} min={0} max={Math.max(maxUse, 0)} step={100} suffix={ar ? 'نقطة' : 'pts'}
          hint={ar ? `الحد الأدنى ${num(PROGRAMME.minRedeem)} نقطة (مقترح). يمكنك دفع جزء أو كامل الفاتورة.` : `Minimum ${num(PROGRAMME.minRedeem)} points (proposed). You can pay part or all of the bill.`} />
        <div className="quick">{[0.25, 0.5, 1].map((f) => <button key={f} className="chipb" onClick={() => setUse(Math.floor((maxUse * f) / 100) * 100)}>{f === 1 ? (ar ? 'الحد الأقصى' : 'Max') : `${f * 100}%`}</button>)}</div>
      </div>
      <div className="panel result">
        <small className="lab">{ar ? 'تدفع نقداً' : 'You pay in cash'}</small>
        <Result big={kwd(cash)} unit="" tone={cash === 0 ? 'ok' : ''} sub={applied ? `${ar ? 'خُصم' : 'Saved'} ${kwd(applied / PROGRAMME.pointsPerKwd)} ${ar ? 'بالنقاط' : 'with points'}` : (ar ? 'لم تُستخدم نقاط' : 'No points used')} />
        {tooLow && <Notice tone="warn">{ar ? `استخدم ${num(PROGRAMME.minRedeem)} نقطة على الأقل.` : `Use at least ${num(PROGRAMME.minRedeem)} points to redeem.`}</Notice>}
        <div className="breakdown">
          <div><span>{ar ? 'نقاط مستخدمة' : 'Points used'}</span><b>{num(applied)}</b></div>
          <div><span>{ar ? 'قيمتها' : 'Value'}</span><b>{kwd(applied / PROGRAMME.pointsPerKwd)}</b></div>
          <div><span>{ar ? 'الرصيد المتبقي' : 'Balance after'}</span><b>{num(left)}</b></div>
        </div>
        <ul className="notes">
          <li><Icon n="percent" s={16} /> {ar ? `القيمة المقترحة: ${num(PROGRAMME.pointsPerKwd)} نقطة = 1 دينار.` : `Proposed value: ${num(PROGRAMME.pointsPerKwd)} points = KWD 1.`}</li>
          <li><Icon n="shield" s={16} /> {ar ? 'تؤكد كل عملية استبدال في التطبيق قبل إتمامها.' : 'You confirm every redemption in the app before it completes.'}</li>
          <li><Icon n="clock" s={16} /> {ar ? 'تُستخدم النقاط الأقدم أولاً.' : 'Oldest points are used first.'}</li>
        </ul>
      </div>
    </div>
  )
}

const PLAN_CATS = ['mobile', 'tech', 'home', 'stay', 'digital', 'finance']
function Plan() {
  const { t, lang } = useLang(); const ar = lang === 'ar'
  const [spend, setSpend] = useState({ mobile: 60, tech: 20, home: 25, stay: 80, digital: 0, finance: 0 })
  const [rate, setRate] = useState(PROGRAMME.exampleRate)
  const monthly = PLAN_CATS.reduce((s, k) => s + spend[k], 0)
  const mPts = Math.floor(monthly * rate)
  const yPts = mPts * 12
  const yearly = useCount(yPts, 500)
  const max = Math.max(1, ...PLAN_CATS.map((k) => spend[k]))
  return (
    <div className="cgrid2">
      <div className="panel">
        <RatePick rate={rate} setRate={setRate} />
        {PLAN_CATS.map((k) => (
          <label key={k} className="fld plan">
            <span><Icon n={CATS[k].ic} s={16} /> {t(CATS[k].n)} <b>{kwd(spend[k])}{ar ? ' / شهر' : ' / mo'}</b></span>
            <input type="range" min="0" max="500" step="5" value={spend[k]} onChange={(e) => setSpend({ ...spend, [k]: +e.target.value })} style={{ '--c': CATS[k].c1 }} />
          </label>
        ))}
      </div>
      <div className="panel result">
        <small className="lab">{ar ? 'نقاطك في السنة' : 'Your points per year'}</small>
        <Result big={num(yearly)} unit={ar ? 'نقطة' : 'points'} sub={`≈ ${kwd(yPts / PROGRAMME.pointsPerKwd)} ${ar ? 'قيمة سنوياً' : 'back every year'}`} />
        <div className="breakdown">
          <div><span>{ar ? 'إنفاق شهري' : 'Monthly spend'}</span><b>{kwd(monthly)}</b></div>
          <div><span>{ar ? 'نقاط شهرياً' : 'Points / month'}</span><b>{num(mPts)}</b></div>
          <div><span>{ar ? 'استبدالات سنوياً' : 'Redemptions / year'}</span><b>≈ {Math.floor(yPts / PROGRAMME.minRedeem)}</b></div>
        </div>
        <div className="bars">
          {PLAN_CATS.map((k) => (
            <div key={k} className="bar"><span>{t(CATS[k].n)}</span><div><i style={{ width: `${(spend[k] / max) * 100}%`, background: CATS[k].c1 }} /></div><b>{num(Math.floor(spend[k] * rate * 12))}</b></div>
          ))}
        </div>
        <small className="muted">{ar ? 'النقاط السنوية لكل قطاع' : 'Yearly points by sector'}</small>
      </div>
    </div>
  )
}

export default function Calculator({ q }) {
  const { lang } = useLang(); const ar = lang === 'ar'
  const [tab, setTab] = useState('earn')
  const init = useMemo(() => ({ b: bizById(q.get('b')) ? q.get('b') : BUSINESSES[0]?.id, a: Math.max(1, Math.min(1000, +q.get('a') || 40)) }), [q])
  const tabs = [['earn', ar ? 'اكسب' : 'Earn', 'trend'], ['redeem', ar ? 'استبدل' : 'Redeem', 'gift'], ['plan', ar ? 'خطّط' : 'Plan', 'calendar']]
  return <>
    <PageHero eyebrow={ar ? 'حاسبة النقاط' : 'Points calculator'} title={ar ? 'احسب نقاطك قبل أن تشتري' : 'Know your points before you buy'} sub={ar ? 'اكسب، استبدل، أو خطّط لسنة كاملة. كل الأرقام أمثلة حتى تُعتمد المعدلات النهائية.' : 'Earn, redeem or plan a whole year. All figures are examples until final rates are approved.'} />
    <section className="sec tight">
      <div className="wrap">
        <div className="tabs" role="tablist">
          {tabs.map(([k, l, ic]) => <button key={k} role="tab" aria-selected={tab === k} className={tab === k ? 'on' : ''} onClick={() => setTab(k)}><Icon n={ic} s={18} /> {l}</button>)}
        </div>
        {tab === 'earn' && <Earn init={init} />}
        {tab === 'redeem' && <Redeem />}
        {tab === 'plan' && <Plan />}
        <Notice>{ar ? 'قيمة النقطة (1,000 نقطة = 1 دينار) ومعدلات الكسب والحد الأدنى للاستبدال وانتهاء الصلاحية قيم مقترحة وقيد الاعتماد المالي. لن تتغير طريقة الحساب، فقط القيم.' : 'Point value (1,000 points = KWD 1), earn rates, minimum redemption and expiry are proposed values awaiting Finance approval. Only the numbers will change, not how the maths works.'}</Notice>
        <div className="center-row"><A to="/join" className="btn lg">{ar ? 'ابدأ بكسب النقاط' : 'Start earning points'} <Icon n="arrow" s={18} /></A></div>
      </div>
    </section>
  </>
}
