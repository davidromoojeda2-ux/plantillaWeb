import { defineConfig } from 'vitest/config';

export default defineConfig({
  // Las pruebas de la calculadora usan el HTML que vigila Web.IntegrationTests, fuera de esta carpeta.
  server: { fs: { allow: ['.', '../tests/Web.IntegrationTests/Instantaneas'] } },
  test: {
    include: ['Scripts/**/*.test.ts'],
    environment: 'happy-dom'
  }
});
