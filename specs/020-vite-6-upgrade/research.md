# Research: Vite 5 → 6

## Versão alvo
- **Decision**: `vite@^6.4` (última 6.x: 6.4.6).
- **Rationale**: constitution fixa 6.x; última patch traz correções de segurança.
- **Alternatives**: Vite 7/8 — fora da constitution.

## Vitest
- **Decision**: `vitest@^3.2` (3.2.7; depende de `vite ^5 || ^6 || ^7`).
- **Rationale**: Vitest 2.x prende `vite@5` como dependência própria; com 3.x um único Vite 6 é deduplicado.
- **Alternatives**: manter Vitest 2 — duas cópias de Vite (5 e 6) e configuração `test` tipada pela 5.

## Plugins
- **Decision**: manter `@vitejs/plugin-react` 4.7.x, `@tailwindcss/vite` 4.3.x, `vite-tsconfig-paths` 5.1.x.
- **Rationale**: peers já aceitam Vite 6; plugin-react 5+/6 exige Vite 7/8.

## Mudanças incompatíveis da 6 que afetam o projeto
- `resolve.conditions`/`ssr.resolve.conditions` padrão mudaram — projeto não define; sem impacto.
- `json.stringify` agora `'auto'`; Sass API moderna padrão (projeto sem Sass desde a spec 018).
- `/// <reference types="vitest" />` em `vite.config.ts` continua válido no Vitest 3
  (alternativa `vitest/config`); manter salvo erro de tipos.
- Node 18/20/22+ exigido — ambientes usam 22.

## Risco
- Bibliotecas com peer `vite@5` declarado: `npm install` deve terminar sem `ERESOLVE`; se houver,
  avaliar a lib (não usar `--force`).
