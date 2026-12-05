import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// Збірка (npm run build) — у wwwroot сервера: PhoneCallsApi віддає клієнт і API з однієї адреси.
// Розробка (npm run dev) — Vite на :5173 з гарячим перезавантаженням, а /api проксіюється на сервер :5080.
export default defineConfig({
  plugins: [react()],
  build: {
    outDir: '../PhoneCallsApi/wwwroot',
    emptyOutDir: true,
  },
  server: {
    port: 5173,
    proxy: {
      '/api': 'http://localhost:5080',
      '/scalar': 'http://localhost:5080',
      '/openapi': 'http://localhost:5080',
    },
  },
})
