import { defineConfig } from 'astro/config';
import tailwindcss from '@tailwindcss/vite';

export default defineConfig({
  site: 'https://avonwilliams.github.io',
  base: '/jellyfin-browse-modes',
  output: 'static',
  vite: {
    plugins: [tailwindcss()],
  },
});
