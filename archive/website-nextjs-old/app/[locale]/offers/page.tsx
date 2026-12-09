import { getOffers } from '../../../lib/api'
import { check, dict } from '../../../lib/i18n'
import { Offers } from '../../../lib/ui'
export const dynamic = 'force-dynamic'
export default async function Page({ params }: { params: Promise<{ locale: string }> }) {
  const l = check((await params).locale)
  return <section className="wrap"><h1>{dict(l).offersTitle}</h1><Offers items={await getOffers()} locale={l} /></section>
}
