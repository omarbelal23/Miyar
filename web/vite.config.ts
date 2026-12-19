import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// The app is served from https://miyar.runasp.net/app/ as static files, so every asset URL
// carries that prefix. Routing is hash-based: the API host serves the files, it does not
// rewrite unknown paths to index.html, and a hash keeps deep links working without one.
export default defineConfig({
  base: '/app/',
  plugins: [react()],
  build: {
    outDir: 'dist',
    assetsDir: 'assets',
    sourcemap: false
  }
});
