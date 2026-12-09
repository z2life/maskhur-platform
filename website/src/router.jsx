import { useEffect, useState } from 'react'

// Tiny hash router: works on any static host and when opened from a file.
// "#/help#contact" -> path "/help", anchor "contact"
const read = () => {
  const raw = (location.hash || '#/').slice(1)
  const [pq, anchor = ''] = raw.split('#')
  const [path, query = ''] = (pq.startsWith('/') ? pq : '/' + pq).split('?')
  return { path: path || '/', q: new URLSearchParams(query), anchor }
}

export function useRoute() {
  const [r, setR] = useState(read)
  useEffect(() => {
    const f = () => setR(read())
    window.addEventListener('hashchange', f)
    return () => window.removeEventListener('hashchange', f)
  }, [])
  // scroll to top, or to the anchor once the new page has rendered
  useEffect(() => {
    if (r.anchor) {
      const id = setTimeout(() => document.getElementById(r.anchor)?.scrollIntoView({ behavior: 'smooth', block: 'start' }), 60)
      return () => clearTimeout(id)
    }
    window.scrollTo(0, 0)
  }, [r.path, r.anchor])
  return r
}

export const A = ({ to, children, ...p }) => <a href={'#' + to} {...p}>{children}</a>
export const go = (to) => { location.hash = to }
