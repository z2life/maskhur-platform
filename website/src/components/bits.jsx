// import { useEffect, useRef, useState } from 'react'
// import QRCode from 'qrcode'
// import Icon from './Icon.jsx'
// import { CATS } from '../data.js'

// export function useCount(to, ms = 1400) {
//   const [v, setV] = useState(0)
//   useEffect(() => {
//     let s, r
//     const f = (n) => {
//       s ??= n
//       const p = Math.min((n - s) / ms, 1)
//       setV(Math.round(to * (1 - Math.pow(1 - p, 3))))
//       if (p < 1) r = requestAnimationFrame(f)
//     }
//     r = requestAnimationFrame(f)
//     return () => cancelAnimationFrame(r)
//   }, [to, ms])
//   return v
// }

// export function Reveal({ children, className = '', as: Tag = 'div', delay = 0 }) {
//   const r = useRef()
//   const [on, setOn] = useState(false)
//   useEffect(() => {
//     if (!('IntersectionObserver' in window)) return setOn(true)
//     const o = new IntersectionObserver(([e]) => e.isIntersecting && (setOn(true), o.disconnect()), { threshold: 0.12 })
//     o.observe(r.current)
//     return () => o.disconnect()
//   }, [])
//   return <Tag ref={r} style={{ transitionDelay: `${delay}ms` }} className={`rv ${on ? 'in' : ''} ${className}`}>{children}</Tag>
// }

// export function QR({ value, size = 64, dark = '#06182A' }) {
//   const [svg, setSvg] = useState('')
//   useEffect(() => {
//     let live = true
//     QRCode.toString(value, { type: 'svg', margin: 0, errorCorrectionLevel: 'M', color: { dark, light: '#0000' } })
//       .then((s) => live && setSvg(s)).catch(() => {})
//     return () => { live = false }
//   }, [value, dark])
//   return <span className="qrsvg" style={{ width: size, height: size }} dangerouslySetInnerHTML={{ __html: svg }} aria-label="QR code" role="img" />
// }

// // Deterministic barcode-style bars from a string (visual only).
// export function Barcode({ value, h = 46 }) {
//   let seed = 7
//   for (const c of value) seed = (seed * 31 + c.charCodeAt(0)) % 9973
//   const bars = []
//   let x = 0
//   for (let i = 0; i < 46; i++) {
//     seed = (seed * 1103515245 + 12345) % 2147483647
//     const w = 1 + (seed % 3)
//     bars.push(<rect key={i} x={x} y="0" width={w} height={h} />)
//     x += w + 1 + ((seed >> 4) % 2)
//   }
//   return <svg className="barcode" viewBox={`0 0 ${x} ${h}`} preserveAspectRatio="none" height={h} fill="currentColor">{bars}</svg>
// }

// export function BizMark({ biz, size = 52 }) {
//   const c = CATS[biz.cat]
//   return (
//     <span className="bizmark" style={{ width: size, height: size, '--c1': c.c1, '--c2': c.c2, fontSize: size * 0.42 }}>
//       <span>{biz.logoUrl ? <img src={biz.logoUrl} alt="" style={{ width: '100%', height: '100%', objectFit: 'contain', borderRadius: 'inherit' }} /> : (biz.name.replace(/[^A-Za-z0-9]/g, '').slice(0, 1) || biz.name.slice(0, 1))}</span>
//       <Icon n={c.ic} s={size * 0.3} className="bm-ic" />
//     </span>
//   )
// }

// export function Eyebrow({ children }) { return <span className="eyebrow">{children}</span> }

// export function SectionHead({ eyebrow, title, sub, center, light }) {
//   return (
//     <Reveal className={`shead ${center ? 'center' : ''} ${light ? 'light' : ''}`}>
//       {eyebrow && <Eyebrow>{eyebrow}</Eyebrow>}
//       <h2>{title}</h2>
//       {sub && <p className="lead">{sub}</p>}
//     </Reveal>
//   )
// }

// export function PageHero({ eyebrow, title, sub, children }) {
//   return (
//     <section className="phero">
//       <div className="aurora" />
//       <div className="wrap">
//         {eyebrow && <Eyebrow>{eyebrow}</Eyebrow>}
//         <h1>{title}</h1>
//         {sub && <p>{sub}</p>}
//         {children}
//       </div>
//     </section>
//   )
// }

// export function Notice({ children, tone = 'info' }) {
//   return <div className={`notice ${tone}`}><Icon n="sparkle" s={16} /><span>{children}</span></div>
// }


import { useEffect, useRef, useState } from 'react'
import QRCode from 'qrcode'
import Icon from './Icon.jsx'
import { CATS } from '../data.js'

export function useCount(to, ms = 1400) {
  const [v, setV] = useState(0)
  useEffect(() => {
    let s, r
    const f = (n) => {
      s ??= n
      const p = Math.min((n - s) / ms, 1)
      setV(Math.round(to * (1 - Math.pow(1 - p, 3))))
      if (p < 1) r = requestAnimationFrame(f)
    }
    r = requestAnimationFrame(f)
    return () => cancelAnimationFrame(r)
  }, [to, ms])
  return v
}

export function Reveal({ children, className = '', as: Tag = 'div', delay = 0 }) {
  const r = useRef()
  const [on, setOn] = useState(false)
  useEffect(() => {
    if (!('IntersectionObserver' in window)) return setOn(true)
    const o = new IntersectionObserver(([e]) => e.isIntersecting && (setOn(true), o.disconnect()), { threshold: 0.12 })
    o.observe(r.current)
    return () => o.disconnect()
  }, [])
  return <Tag ref={r} style={{ transitionDelay: `${delay}ms` }} className={`rv ${on ? 'in' : ''} ${className}`}>{children}</Tag>
}

export function QR({ value, size = 64, dark = '#06182A' }) {
  const [svg, setSvg] = useState('')
  useEffect(() => {
    let live = true
    QRCode.toString(value, { type: 'svg', margin: 0, errorCorrectionLevel: 'M', color: { dark, light: '#0000' } })
      .then((s) => live && setSvg(s)).catch(() => {})
    return () => { live = false }
  }, [value, dark])
  return <span className="qrsvg" style={{ width: size, height: size }} dangerouslySetInnerHTML={{ __html: svg }} aria-label="QR code" role="img" />
}

// Deterministic barcode-style bars from a string (visual only).
export function Barcode({ value, h = 46 }) {
  let seed = 7
  for (const c of value) seed = (seed * 31 + c.charCodeAt(0)) % 9973
  const bars = []
  let x = 0
  for (let i = 0; i < 46; i++) {
    seed = (seed * 1103515245 + 12345) % 2147483647
    const w = 1 + (seed % 3)
    bars.push(<rect key={i} x={x} y="0" width={w} height={h} />)
    x += w + 1 + ((seed >> 4) % 2)
  }
  return <svg className="barcode" viewBox={`0 0 ${x} ${h}`} preserveAspectRatio="none" height={h} fill="currentColor">{bars}</svg>
}

export function BizMark({ biz, size = 52 }) {
  const c = CATS[biz.cat]
  return (
    <span className={'bizmark' + (biz.logoUrl ? ' has-logo' : '')} style={{ width: size, height: size, '--c1': c.c1, '--c2': c.c2, fontSize: size * 0.42 }}>
      <span>{biz.logoUrl ? <img src={biz.logoUrl} alt="" /> : (biz.name.replace(/[^A-Za-z0-9]/g, '').slice(0, 1) || biz.name.slice(0, 1))}</span>
      {!biz.logoUrl && <Icon n={c.ic} s={size * 0.3} className="bm-ic" />}
    </span>
  )
}

export function Eyebrow({ children }) { return <span className="eyebrow">{children}</span> }

export function SectionHead({ eyebrow, title, sub, center, light }) {
  return (
    <Reveal className={`shead ${center ? 'center' : ''} ${light ? 'light' : ''}`}>
      {eyebrow && <Eyebrow>{eyebrow}</Eyebrow>}
      <h2>{title}</h2>
      {sub && <p className="lead">{sub}</p>}
    </Reveal>
  )
}

export function PageHero({ eyebrow, title, sub, children }) {
  return (
    <section className="phero">
      <div className="aurora" />
      <div className="wrap">
        {eyebrow && <Eyebrow>{eyebrow}</Eyebrow>}
        <h1>{title}</h1>
        {sub && <p>{sub}</p>}
        {children}
      </div>
    </section>
  )
}

export function Notice({ children, tone = 'info' }) {
  return <div className={`notice ${tone}`}><Icon n="sparkle" s={16} /><span>{children}</span></div>
}