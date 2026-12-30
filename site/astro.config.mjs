import { defineConfig } from 'astro/config';
import tailwindcss from '@tailwindcss/vite';

export default defineConfig({
  site: 'https://jellyfin-browse-modes.github.io',
  base: '/browse-modes',
  output: 'static',
  vite: {
    plugins: [tailwindcss()],
  },
});
