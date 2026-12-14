# Implementation Plan: Frontend com um só sistema visual e variáveis de ambiente padronizadas

**Branch**: `018-tailwind-vite-env` | **Date**: 2026-12-13 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/018-tailwind-vite-env/spec.md`

## Summary

Remover Bootstrap 5 (SCSS compilado em `monexup-theme.scss`), React-Bootstrap (26 arquivos) e MUI 6
(só dependência, sem import) do frontend; migrar Tailwind 3 → 4 (plugin `@tailwindcss/vite`,
configuração CSS-first, preflight ligado); substituir componentes React-Bootstrap por componentes
shadcn/ui em `src/Components/ui/` (Radix + cva) e reescrever classes Bootstrap em ~84 arquivos para
utilitários Tailwind (mapa em `contracts/class-map.md`). Renomear `REACT_APP_*` → `VITE_*`
(`import.meta.env`) e apagar o mapeamento `define` do `vite.config.ts`, propagando para `.env*`,
Dockerfiles, compose, pipeline e docs.

## Technical Context

**Language/Version**: TypeScript 5.x, React 18
**Primary Dependencies**: Vite 5.4 (mantido), Tailwind CSS 4 + `@tailwindcss/vite`, Radix UI
(dialog, slot, dropdown-menu), class-variance-authority, clsx, lucide-react, sonner, i18next
**Storage**: N/A
**Testing**: Vitest (jsdom) + `npm run build`; verificação manual tela a tela (quickstart)
**Target Platform**: navegadores modernos (desktop e celular ≥ 360 px), Capacitor Android
**Project Type**: web (frontend SPA de monorepo backend/ + frontend/)
**Performance Goals**: total de JS+CSS do build menor que o atual (SC-003)
**Constraints**: sem redesenho; tokens de `src/styles/tokens.css`; textos via i18next (pt, en, es, fr);
sem alterar `lofn-react`/`proxypay-react`
**Scale/Scope**: 31 páginas + painel admin; 26 arquivos com React-Bootstrap; ~84 com classes Bootstrap;
38 leituras de `REACT_APP_*` em 10 arquivos

## Constitution Check

| Regra (constitution v2.1.4, seção Frontend) | Status |
|---|---|
| Tailwind CSS 4.x obrigatório; NÃO usar Bootstrap/React-Bootstrap/MUI | ✅ objetivo da feature (`TODO(frontend-ui)`) |
| Prefixo `VITE_`, `import.meta.env`, NÃO usar `REACT_APP_` | ✅ objetivo da feature (`TODO(frontend-env)`) |
| Vite 6.x | ⚠ fora do escopo (`TODO(vite)` permanece); `@tailwindcss/vite` suporta Vite 5.2+ |
| Casing de diretórios (`Contexts/`, `Services/`, `hooks/`, `types/`) | ✅ nada renomeado |
| Strings traduzidas (pt, en, es, fr) | ✅ textos mantidos via `t()` |
| Frontend nunca chama ProxyPay direto | ✅ sem mudança de fluxo (só renomeia variáveis) |
| Agente responsável: `react-developer` → `frontend/`; `devops-engineer` → Dockerfiles/compose/pipeline | ✅ seguido em tasks |
| Commits `fix:` | ✅ |

Sem violações. Pós-design: idem.

## Project Structure

### Documentation (this feature)

```text
specs/018-tailwind-vite-env/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/class-map.md
└── tasks.md
```

### Source Code (repository root)

```text
frontend/
├── vite.config.ts                 # + @tailwindcss/vite; − define/loadEnv REACT_APP
├── package.json                   # − bootstrap, react-bootstrap, @mui/*, @emotion/*, sass, postcss, autoprefixer; + tailwindcss@4, @tailwindcss/vite, sonner, @radix-ui/react-dropdown-menu
├── tailwind.config.js / postcss.config.js   # removidos (config CSS-first)
├── .env / .env.production / .env.example    # VITE_*
├── Dockerfile.prod / Dockerfile.dev          # ARG VITE_*; Dockerfile.bak removido
└── src/
    ├── vite-env.d.ts              # ImportMetaEnv tipado
    ├── index.tsx                  # só globals.css (sem scss)
    ├── styles/globals.css         # @import "tailwindcss"; @theme; @custom-variant dark; @layer components (ex-monexup-styles)
    ├── styles/tokens.css          # mantido
    ├── monexup-theme.scss / monexup-styles.scss / bootstrap-bwhale.css(.map)  # removidos
    ├── Components/ui/             # + dialog, dropdown-menu, input, label, select, checkbox, textarea, input-group, table, pagination, alert, navbar
    ├── Components/*.tsx           # Menu, MenuUser, MenuNetwork, modais, toast → ui/
    ├── Pages/**                   # classes → Tailwind
    └── packages/template/**       # WebParts/EditMode → Tailwind
docker-compose.yml                 # build args VITE_*
.github/workflows/deploy-prod.yml  # build args VITE_*
```

**Structure Decision**: monorepo existente; só `frontend/` + arquivos de build/deploy que passam variáveis do frontend.

## Complexity Tracking

Sem violações a justificar.
