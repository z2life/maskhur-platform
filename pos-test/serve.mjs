// Tiny web server for the test POS.  Run:  node serve.mjs   then open http://localhost:5175
import http from 'node:http'; import fs from 'node:fs'; import path from 'node:path'; import { fileURLToPath } from 'node:url'
const dir = path.dirname(fileURLToPath(import.meta.url))
http.createServer((req, res) => {
  const f = path.join(dir, 'index.html')
  res.writeHead(200, { 'Content-Type': 'text/html; charset=utf-8' }); res.end(fs.readFileSync(f))
}).listen(5175, () => console.log('Test POS running: http://localhost:5175  (backend must run on http://localhost:5001)'))
