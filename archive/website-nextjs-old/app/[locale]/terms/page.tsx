import { check, dict } from '../../../lib/i18n'
import { Sections } from '../../../lib/ui'
export default async function Page({ params }: { params: Promise<{ locale: string }> }) {
  const t = dict(check((await params).locale))
  return <Sections title={t.termsTitle} items={t.termsBody} note={t.draft} />
}
