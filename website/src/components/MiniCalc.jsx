import { useState } from 'react'
import { BUSINESSES, PROGRAMME } from '../data.js'
import { useLang, num, kwd } from '../lang.jsx'
import { A } from '../router.jsx'
import Icon from './Icon.jsx'

// Compact "what will I earn" widget used on Home and business pages.
export default function MiniCalc({ bizId, dark = false }) {
  const { t, lang } = useLang()
  const [amount, setAmount] = useState(40)
  const [biz, setBiz] = useState(bizId || BUSINESSES[0]?.id)
  const pts = Math.floor(amount * PROGRAMME.exampleRate)
  return (
    <div className={`minicalc ${dark ? 'dark' : ''}`}>
      {!bizId && (
        <label className="fld">
          <span>{lang === 'ar' ? 'الشريك' : 'Partner'}</span>
          <select value={biz} onChange={(e) => setBiz(e.target.value)}>
            {BUSINESSES.map((b) => <option key={b.id} value={b.id}>{b.name}</option>)}
          </select>
        </label>
      )}
      <label className="fld">
        <span>{lang === 'ar' ? 'قيمة الشراء' : 'Purchase'} <b>{kwd(amount)}</b></span>
        <input type="range" min="5" max="500" step="5" value={amount} onChange={(e) => setAmount(+e.target.value)} />
      </label>
      <div className="mc-out">
        <div><small>{lang === 'ar' ? 'تكسب' : 'You earn'}</small><strong>{num(pts)}</strong><span>{lang === 'ar' ? 'نقطة' : 'points'}</span></div>
        <div className="eq"><Icon n="arrow" s={18} /></div>
        <div><small>{lang === 'ar' ? 'تعادل' : 'Worth'}</small><strong>{kwd(pts / PROGRAMME.pointsPerKwd)}</strong></div>
      </div>
      <small className="mc-note">{lang === 'ar'
        ? `مثال بمعدل ${PROGRAMME.exampleRate} نقاط لكل 1 دينار. المعدلات النهائية تحددها كل شركة.`
        : `Example rate: ${PROGRAMME.exampleRate} points per KWD 1. Final rates are set by each business.`}</small>
      <A to={`/calculator?b=${biz}&a=${amount}`} className="btn ghost-dark sm">{lang === 'ar' ? 'افتح الحاسبة الكاملة' : 'Open full calculator'} <Icon n="arrow" s={16} /></A>
    </div>
  )
}
