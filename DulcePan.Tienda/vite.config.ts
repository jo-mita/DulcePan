import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

// Tienda web pública de DulcePan (el POS usa el puerto 5173)
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5174,
  },
});
