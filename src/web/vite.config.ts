import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// In development /api is forwarded to the local API, so CORS is not needed.
export default defineConfig({
  plugins: [react()],
  build: {
    rolldownOptions: {
      output: {
        // Each screen is its own file (App.tsx loads it when opened). Without these groups the bundler puts the code
        // shared by many screens in the file of one of them (with the map inside), so opening the CRM downloaded the
        // map. The map (Leaflet) and the realtime client (SignalR) stay apart: only the screens that use them load them.
        codeSplitting: {
          groups: [
            { name: 'leaflet', test: /node_modules[\\/]leaflet/ },
            { name: 'signalr', test: /node_modules[\\/]@microsoft[\\/]signalr/ },
            { name: 'shared', test: /src[\\/]shared[\\/](?!components[\\/](LocationMap|RoutesMap)|api[\\/]realtime)/ },
          ],
        },
      },
    },
  },
  server: {
    port: 5173,
    proxy: {
      '/api': {
        target: 'http://localhost:5111',
        changeOrigin: true,
        rewrite: (ruta) => ruta.replace(/^\/api/, ''),
        // SignalR (/api/hubs/...) uses WebSockets.
        ws: true,
      },
      // The dashboard of Usuarios › Procesos: its link goes through /api and redirects to /hangfire, without prefix.
      '/hangfire': {
        target: 'http://localhost:5111',
        changeOrigin: true,
      },
    },
  },
});
