import { LangProvider } from './lang.jsx'
import { LiveProvider, useLive } from './live.jsx'
import { useRoute } from './router.jsx'
import { Nav, Footer } from './components/Layout.jsx'
import Home from './pages/Home.jsx'
import Businesses, { BusinessDetail } from './pages/Businesses.jsx'
import Offers from './pages/Offers.jsx'
import Calculator from './pages/Calculator.jsx'
import Join from './pages/Join.jsx'
import CardPage from './pages/CardPage.jsx'
import { Help, Terms } from './pages/Help.jsx'

function Routes() {
  const { path, q } = useRoute()
  let page
  if (path === '/') page = <Home />
  else if (path === '/businesses') page = <Businesses />
  else if (path.startsWith('/business/')) page = <BusinessDetail id={path.split('/')[2]} />
  else if (path === '/offers') page = <Offers />
  else if (path === '/calculator') page = <Calculator key={q.toString()} q={q} />
  else if (path === '/card') page = <CardPage />
  else if (path === '/join') page = <Join />
  else if (path === '/help') page = <Help />
  else if (path === '/terms') page = <Terms />
  else page = <Home />
  return <>
    <Nav path={path} />
    <main key={path} className="page">{page}</main>
    <Footer />
  </>
}

function Gate() {
  const { ready, version, error } = useLive()
  if (!ready) return <div className="page" style={{ minHeight: '60vh', display: 'grid', placeItems: 'center' }}><span className="muted">Loading…</span></div>
  return <>
    {error && <div className="notice warn" style={{ margin: '0', borderRadius: 0, justifyContent: 'center' }} role="status">The server could not be reached, so sample content is shown.</div>}
    <Routes key={version} />
  </>
}

export default function App() {
  return <LangProvider><LiveProvider><Gate /></LiveProvider></LangProvider>
}
