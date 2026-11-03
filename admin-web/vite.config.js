import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Vite serves /index.html correctly in this project, but some Windows
// launches return 404 for the bare / URL. Normalize the browser entry point
// so the one-click startup script can reliably open the console.
function rootIndexPlugin() {
  return {
    name: 'smart-support-root-index',
    configureServer(server) {
      server.middlewares.use((req, res, next) => {
        if (req.url === '/' || req.url === '') {
          req.url = '/index.html';
        }
        next();
      });
    },
  };
}

export default defineConfig({
  plugins: [react(), rootIndexPlugin()],
  // Relative asset URLs allow the same management console to be served both
  // at the site root and inside the Yudao /smart-support/ integration route.
  base: './',
  appType: 'spa',
  server: {
    host: '127.0.0.1',
    port: 5173,
  },
});
