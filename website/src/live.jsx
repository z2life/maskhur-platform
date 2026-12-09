import { createContext, useContext, useEffect, useState } from 'react'
import { Api, apiEnabled } from './api.js'
import { applyLive } from './data.js'

const Ctx = createContext({ ready: true, version: 0, live: false })
export const useLive = () => useContext(Ctx)

// Loads the public data once. Pages read the data.js arrays, which applyLive fills in place;
// `version` changes so the page below re-renders with the new content.
export function LiveProvider({ children }) {
  const [state, setState] = useState({ ready: !apiEnabled, version: 0, live: false, error: false })
  useEffect(() => {
    if (!apiEnabled) return
    let off = false
    Promise.allSettled([Api.businesses(), Api.offers(), Api.tiers(), Api.programme()]).then((r) => {
      if (off) return
      const v = (i) => (r[i].status === 'fulfilled' ? r[i].value : null)
      applyLive({ businesses: v(0), offers: v(1), tiers: v(2), programme: v(3) })
      setState({ ready: true, version: 1, live: r.some((x) => x.status === 'fulfilled'), error: r.every((x) => x.status === 'rejected') })
    })
    return () => { off = true }
  }, [])
  return <Ctx.Provider value={state}>{children}</Ctx.Provider>
}
