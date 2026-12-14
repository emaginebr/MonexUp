/// <reference types="vitest" />
import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import path from "path";

/**
 * MonexUp — Vite configuration
 *
 * Variáveis públicas: `import.meta.env.VITE_*` (tipos em src/vite-env.d.ts).
 * Dev server fixado na porta 3000.
 */
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    port: 3000,
    open: false,
  },
  preview: {
    port: 3000,
  },
  resolve: {
    alias: {
      "@": path.resolve(__dirname, "./src"),
      // lofn-react@0.2.x still imports `useAuth` from the removed legacy
      // auth package; serve it from the MonexUp session instead.
      // See src/Infra/Compat/lofnAuthCompat.ts.
      "nauth-react": path.resolve(__dirname, "./src/Infra/Compat/lofnAuthCompat.ts"),
    },
  },
  build: {
    outDir: "build",
    sourcemap: false,
  },
  optimizeDeps: {
    include: ["moment"],
  },
  test: {
    environment: "jsdom",
    globals: false,
    include: ["src/**/*.{test,spec}.{ts,tsx,js,jsx}"],
    setupFiles: [],
  },
});
