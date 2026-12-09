import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'
import { viteSingleFile } from 'vite-plugin-singlefile'

// `npm run build`        -> dist/        (normal multi-file build, host anywhere)
// `npm run build:single` -> standalone/  (one index.html you can double-click)
export default defineConfig(({ mode }) => ({
  base: './',
  plugins: [react(), ...(mode === 'single' ? [viteSingleFile()] : [])],
  build: mode === 'single' ? { outDir: 'standalone' } : {},
  server: { port: 5174 },
  preview: { port: 5174 },
}))
