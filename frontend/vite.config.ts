import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// https://vite.dev/config/
export default defineConfig({
  base: './',
  plugins: [react()],
  // En desarrollo (npm run dev), /api se reenvía a la API local, igual que nginx en Docker.
  server: { proxy: { '/api': 'http://localhost:5080' } },
})
