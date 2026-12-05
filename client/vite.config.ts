import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    // En développement, les appels /api sont relayés vers l'API ASP.NET Core :
    // même origine pour le navigateur, donc pas besoin de configurer CORS.
    proxy: {
      '/api': 'http://localhost:5107',
    },
  },
})
