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
