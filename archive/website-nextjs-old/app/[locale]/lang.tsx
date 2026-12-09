'use client'
import { usePathname } from 'next/navigation'
export default function LangSwitch({ locale }: { locale: string }) {
  const path = usePathname(), other = locale === 'en' ? 'ar' : 'en'
  // A full navigation so <html dir> is rebuilt for the new language.
  return <a className="lang" href={path.replace(/^\/(en|ar)/, `/${other}`)}>{other === 'ar' ? 'العربية' : 'English'}</a>
}
