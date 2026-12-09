import { createContext, useContext, useEffect, useState } from 'react'

const Ctx = createContext(null)

export function LangProvider({ children }) {
  const [lang, setLang] = useState(() => {
    try { return localStorage.getItem('mk-lang') || 'en' } catch { return 'en' }
  })
  useEffect(() => {
    document.documentElement.lang = lang
    document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr'
    try { localStorage.setItem('mk-lang', lang) } catch { /* storage blocked */ }
  }, [lang])
  // t({en, ar}) -> string for the current language. Plain strings pass through.
  const t = (o) => (o == null ? '' : typeof o === 'string' ? o : o[lang] ?? o.en)
  return <Ctx.Provider value={{ lang, setLang, t, isAr: lang === 'ar' }}>{children}</Ctx.Provider>
}

export const useLang = () => useContext(Ctx)

export const num = (n, d = 0) =>
  Number(n).toLocaleString('en', { minimumFractionDigits: d, maximumFractionDigits: d })
// Kuwaiti dinar uses 3 decimals
export const kwd = (n) => `KWD ${num(n, 3)}`
