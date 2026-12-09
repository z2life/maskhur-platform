import { check, dict } from '../../../lib/i18n'
export const dynamic = 'force-dynamic'
export default async function Page({ params }: { params: Promise<{ locale: string }> }) {
  const t = dict(check((await params).locale)), email = process.env.NEXT_PUBLIC_SUPPORT_EMAIL
  return <section className="wrap narrow"><h1>{t.contactTitle}</h1><p>{t.contactBody}</p>{email ? <a className="btn gold" href={`mailto:${email}`}>{t.emailUs}</a> : <p className="notice">{t.noEmail}</p>}</section>
}
