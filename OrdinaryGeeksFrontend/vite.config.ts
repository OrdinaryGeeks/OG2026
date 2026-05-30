import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import { resolve } from 'path';

export default defineConfig({
  plugins: [react()],
  resolve: {
    alias: {
      '@arcade': resolve(__dirname, 'src/sections/arcade'),
      '@tlife': resolve(__dirname, 'src/sections/tlife'),
      '@atelier': resolve(__dirname, 'src/sections/atelier'),
      '@priceproof': resolve(__dirname, 'src/sections/priceproof'),
      '@canvasvoices': resolve(__dirname, 'src/sections/canvasvoices'),
      '@groupnotetake': resolve(__dirname, 'src/sections/groupnotetake'),
      '@casino': resolve(__dirname, 'src/sections/casino'),
      '@shuffleup': resolve(__dirname, 'src/sections/shuffleup'),
      '@goals': resolve(__dirname, 'src/sections/goals'),
      '@shared': resolve(__dirname, 'src/shared'),
      '@': resolve(__dirname, 'src'),
    },
  },
  server: {
    proxy: {
      '/api': 'http://localhost:5080',
      '/hubs': { target: 'http://localhost:5080', ws: true },
    },
  },
});
