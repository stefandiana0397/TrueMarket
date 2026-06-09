import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    proxy: {
      '/api/orders': { target: 'http://localhost:5004', changeOrigin: true },
      '/api/products': { target: 'http://localhost:5002', changeOrigin: true },
      '/api/inventory': { target: 'http://localhost:5003', changeOrigin: true },
      '/api/payments': { target: 'http://localhost:5005', changeOrigin: true },
      '/api/reviews': { target: 'http://localhost:5008', changeOrigin: true },
      '/api/auth': { target: 'http://localhost:5001', changeOrigin: true },
      '/health-proxy/identity': { target: 'http://localhost:5001', changeOrigin: true, rewrite: () => '/health/live' },
      '/health-proxy/catalog': { target: 'http://localhost:5002', changeOrigin: true, rewrite: () => '/health/live' },
      '/health-proxy/inventory': { target: 'http://localhost:5003', changeOrigin: true, rewrite: () => '/health/live' },
      '/health-proxy/order': { target: 'http://localhost:5004', changeOrigin: true, rewrite: () => '/health/live' },
      '/health-proxy/payment': { target: 'http://localhost:5005', changeOrigin: true, rewrite: () => '/health/live' },
      '/health-proxy/notification': { target: 'http://localhost:5006', changeOrigin: true, rewrite: () => '/health/live' },
      '/health-proxy/review': { target: 'http://localhost:5008', changeOrigin: true, rewrite: () => '/health/live' },
      '/health-proxy/fulfillment': { target: 'http://localhost:5009', changeOrigin: true, rewrite: () => '/health/live' },
      '/kafka-ui': {
        target: 'http://localhost:8080',
        changeOrigin: true,
        rewrite: (path) => path.replace(/^\/kafka-ui/, ''),
      },
    },
  },
});
