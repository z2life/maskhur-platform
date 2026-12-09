import { useEffect, useRef, useState } from 'react'
import { QR, Barcode, useCount } from './bits.jsx'
import Icon from './Icon.jsx'
import { TIERS } from '../data.js'
import { Api } from '../api.js'
import { useLang, num } from '../lang.jsx'

const Guilloche = () => (
  <svg className="guil" viewBox="0 0 400 252" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
    {Array.from({ length: 22 }, (_, i) => (
      <ellipse key={i} cx="290" cy="60" rx={150 + i * 4} ry={46 + i * 2.2} transform={`rotate(${i * 8.2} 290 60)`} />
    ))}
  </svg>
)

const Contactless = () => (
  <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" aria-hidden="true">
    <path d="M8 6c3 3.5 3 8.5 0 12M12 4c4.5 4.7 4.5 11.3 0 16M16 2c6 6 6 14 0 20" />
  </svg>
)

/**
 * Premium Maskhur member card. Front: tier, name, ID, balance, QR. Back: barcode + terms.
 * Pointer tilt + glare + click-to-flip. Layout is always LTR (like a physical card).
 */
export default function MemberCard({
  name = 'Mohamed Alijas', id = 'MSK 4821 7390', tier = 'classic', points = 12480,
  since = 'DEC 2026', qr, barcode, size = 'md', flipped, onFlip, tilt = true, animate = true,
}) {
  const { t, lang } = useLang()
  const T = TIERS[tier] || Object.values(TIERS)[0]
  const ref = useRef()
  const [selfFlip, setSelfFlip] = useState(false)
  const isFlipped = flipped ?? selfFlip
  const count = useCount(points, animate ? 1600 : 1)
  const shown = animate ? count : points

  const move = (e) => {
    if (!tilt || !ref.current) return
    const b = ref.current.getBoundingClientRect()
    const x = (e.clientX - b.left) / b.width, y = (e.clientY - b.top) / b.height
    ref.current.style.setProperty('--rx', `${(0.5 - y) * 14}deg`)
    ref.current.style.setProperty('--ry', `${(x - 0.5) * 18}deg`)
    ref.current.style.setProperty('--mx', `${x * 100}%`)
    ref.current.style.setProperty('--my', `${y * 100}%`)
  }
  const reset = () => ['--rx', '--ry'].forEach((k) => ref.current?.style.setProperty(k, '0deg'))
  const toggle = () => (onFlip ? onFlip(!isFlipped) : setSelfFlip(!isFlipped))
  const cleanId = id.replace(/\s/g, '')

  return (
    <div className={`mcard ${size} ${isFlipped ? 'flip' : ''} tier-${tier}`} ref={ref}
      onPointerMove={move} onPointerLeave={reset}
      style={{ '--bg': T.bg, '--fg': T.fg, '--accent': T.accent }}>
      <div className="mtilt">
        <div className="min" onClick={toggle} role="button" tabIndex={0} aria-label={isFlipped ? 'Show card front' : 'Show card back'}
          onKeyDown={(e) => (e.key === 'Enter' || e.key === ' ') && (e.preventDefault(), toggle())}>
          {/* FRONT */}
          <div className="face front">
            <Guilloche />
            <div className="shine" />
            <div className="row1">
              <span className="brand"><span className="mk">م</span><b>Maskhur</b></span>
              <span className="tierbadge"><Icon n="star" s={12} w={2} /> {t(T.n)}</span>
            </div>
            <div className="row2">
              <span className="chip"><i /><i /><i /><i /></span>
              <Contactless />
            </div>
            <div className="row3">
              <div className="bal"><small>{lang === 'ar' ? 'رصيد النقاط' : 'POINTS BALANCE'}</small><strong>{num(shown)}</strong></div>
              <div className="qrwrap"><QR value={qr || `maskhur:${cleanId}`} size="100%" dark="#06182A" /></div>
            </div>
            <div className="row4">
              <div><small>{lang === 'ar' ? 'العضو' : 'MEMBER'}</small><b dir="auto" className="nm">{name}</b></div>
              <div className="mid"><small>ID</small><b>{id}</b></div>
              <div className="since"><small>{lang === 'ar' ? 'منذ' : 'SINCE'}</small><b>{since}</b></div>
            </div>
          </div>
          {/* BACK */}
          <div className="face back">
            <div className="shine" />
            <div className="stripe" />
            <div className="bk">
              <div className="bcode"><Barcode value={barcode || cleanId} /><span>{id}</span></div>
              <p>{lang === 'ar'
                ? 'اعرض هذه البطاقة لدى أي من الشركاء. يتجدد رمز الاستبدال كل بضع ثوانٍ لحمايتك.'
                : 'Show this card at any partner in the family. Your redemption code refreshes every few seconds to keep you safe.'}</p>
              <div className="bfoot"><span className="brand"><span className="mk">م</span><b>Maskhur</b></span><small>A Mobile 2000 programme</small></div>
            </div>
          </div>
        </div>
      </div>
      <button type="button" className="flipbtn" onClick={toggle}>
        <Icon n="rotate" s={14} /> {isFlipped ? (lang === 'ar' ? 'الوجه الأمامي' : 'Front') : (lang === 'ar' ? 'اقلب البطاقة' : 'Flip card')}
      </button>
    </div>
  )
}

// Short-lived redemption code (FR-03). Signed in: a real token from POST /me/card-token, renewed before it expires.
// Not signed in (demo): a code made up in the browser.
export function LiveCode({ seed = 'maskhur', period = 30, live = false }) {
  const { lang } = useLang()
  const [now, setNow] = useState(() => Math.floor(Date.now() / 1000))
  const [tok, setTok] = useState(null)   // { token, exp }
  const [err, setErr] = useState('')
  useEffect(() => { const i = setInterval(() => setNow(Math.floor(Date.now() / 1000)), 250); return () => clearInterval(i) }, [])
  useEffect(() => {
    if (!live) return
    if (tok && tok.exp - now > 3) return
    let off = false
    Api.cardToken().then((r) => { if (!off) { setErr(''); setTok({ token: r.token, exp: Math.floor(new Date(r.expiresAt).getTime() / 1000), total: Math.max(5, Math.floor(new Date(r.expiresAt).getTime() / 1000) - Math.floor(Date.now() / 1000)) }) } })
      .catch((e) => { if (!off) setErr(e.message) })
    return () => { off = true }
  }, [live, now, tok])
  let code, left, pct
  if (live) {
    code = tok?.token || ''; left = tok ? Math.max(0, tok.exp - now) : 0; pct = tok ? (left / tok.total) * 100 : 0
  } else {
    const win = Math.floor(now / period)
    let h = 17
    for (const c of seed + win) h = (h * 33 + c.charCodeAt(0)) % 1000003
    code = String(h % 1000000).padStart(6, '0'); left = period - (now % period); pct = (left / period) * 100
  }
  const shown = code.length === 6 ? code.slice(0, 3) + ' ' + code.slice(3) : code
  return (
    <div className="livecode">
      <div className="lc-top"><span><Icon n="lock" s={14} /> {lang === 'ar' ? 'رمز الاستبدال' : 'Redemption code'}</span>{!live && <em>{lang === 'ar' ? 'تجريبي' : 'Demo'}</em>}</div>
      <div className="lc-code" style={code.length > 8 ? { fontSize: '1.1rem', wordBreak: 'break-all' } : undefined}>{err ? '—' : shown || '…'}</div>
      <div className="lc-bar"><i style={{ width: pct + '%' }} /></div>
      <small>{err || (lang === 'ar' ? `يتجدد خلال ${left} ث` : `Refreshes in ${left}s`)}</small>
    </div>
  )
}
