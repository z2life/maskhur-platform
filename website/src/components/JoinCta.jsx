import { A } from '../router.jsx'
import { useLang } from '../lang.jsx'
import Icon from './Icon.jsx'

export default function JoinCta() {
  const { lang } = useLang(); const ar = lang === 'ar'
  return (
    <section className="cta">
      <div className="aurora soft" />
      <div className="wrap">
        <h2>{ar ? 'مشترياتك القادمة تبدأ بكسب النقاط.' : 'Your next purchase can start earning.'}</h2>
        <p>{ar ? 'انضم مجاناً في أقل من دقيقة. التطبيق قريباً على App Store وGoogle Play.' : 'Join free in under a minute. The app is coming soon to the App Store and Google Play.'}</p>
        <div className="row c"><A to="/join" className="btn lg gold">{ar ? 'انضم إلى مسخّر' : 'Join Maskhur'} <Icon n="arrow" s={18} /></A><A to="/businesses" className="btn ghost lg">{ar ? 'تعرّف على الشركاء' : 'Meet the partners'}</A></div>
      </div>
    </section>
  )
}
