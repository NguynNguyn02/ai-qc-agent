import { defineConfig } from 'vite';
import vue from '@vitejs/plugin-vue';

export default defineConfig({
  plugins: [vue()],
  server: {
    port: 5173,
    // Dev local: chuyển /api sang Control Plane (dotnet run mặc định cổng 5080).
    proxy: { '/api': process.env.API_URL ?? 'http://localhost:5080' },
  },
});
