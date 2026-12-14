# Tasks: Frontend com um só sistema visual e variáveis de ambiente padronizadas

**Input**: Design documents from `/specs/018-tailwind-vite-env/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/class-map.md, quickstart.md

**Tests**: sem testes novos pedidos; os testes existentes (Vitest) e o build de produção são o gate.

**Agentes**: `react-developer` → `frontend/src`, `frontend/*.config.*`, `frontend/package.json`;
`devops-engineer` → Dockerfiles, `docker-compose.yml`, `.github/workflows/deploy-prod.yml`.

## Phase 1: Setup

- [X] T001 Baseline: `npm run build` em `frontend/` e anotar o total de `build/assets/*.{js,css}` em `specs/018-tailwind-vite-env/quickstart.md` (seção 0)

## Phase 2: Foundational (bloqueia US1)

- [X] T002 Instalar `tailwindcss@4`, `@tailwindcss/vite@4`, `sonner`, `@radix-ui/react-dropdown-menu`; remover `autoprefixer`, `postcss`, `tailwindcss-animate` (trocar por `tw-animate-css` se usado) em `frontend/package.json`
- [X] T003 Registrar `@tailwindcss/vite` em `frontend/vite.config.ts`; apagar `frontend/tailwind.config.js` e `frontend/postcss.config.js`
- [X] T004 Migrar `frontend/src/styles/globals.css` para v4: `@import "tailwindcss"`, `@theme` com os tokens/fontes do antigo `tailwind.config.js`, `@custom-variant dark` (classe `.dark` e `[data-theme="dark"]`), preflight ligado, remover os resets escopados `.mnx-surface-*` que só existiam por causa do Bootstrap
- [X] T005 Mover para `globals.css` (`@layer components`/utilitários) as classes próprias ainda usadas de `frontend/src/monexup-theme.scss` e `frontend/src/monexup-styles.scss`; tirar os imports de `frontend/src/index.tsx`
- [X] T006 [P] Criar componentes em `frontend/src/Components/ui/`: `dialog.tsx`, `dropdown-menu.tsx`, `input.tsx`, `label.tsx`, `select.tsx`, `checkbox.tsx`, `textarea.tsx`, `input-group.tsx`, `table.tsx`, `pagination.tsx`, `alert.tsx`, `navbar.tsx` (contrato em `contracts/class-map.md`); revisar `button.tsx`/`card.tsx`/`badge.tsx` para variantes usadas
- [X] T007 [P] Adicionar `<Toaster />` (sonner) em `frontend/src/App.tsx` e reescrever `frontend/src/Components/MessageToast.tsx` sobre `sonner`

## Phase 3: User Story 1 - Site sem regressão sobre Tailwind (P1) 🎯 MVP

**Goal**: nenhuma tela usa React-Bootstrap nem classes Bootstrap; tudo com Tailwind 4 + `ui/`.
**Independent Test**: quickstart seção 2 (todas as telas, desktop e celular).

- [X] T008 [US1] Layout e navegação: `src/Components/Menu.tsx`, `MenuUser.tsx`, `MenuNetwork.tsx`, `Functions.tsx` (seletor de idioma), `AdminSidebar.tsx`, `SidebarGroup.tsx`, `MiniFooter.tsx`, `SkeletonPage.tsx`, `src/Components/Admin/*`
- [X] T009 [US1] Modais compartilhados: `src/Components/ConfirmModal.tsx`, `ImageModal.tsx`, `src/Pages/Admin/InviteModal/index.tsx`, `src/Pages/OrderDetailPage/StatusChangeModal.tsx`, `src/Pages/VendorProductPage/LoginPasswordModal.tsx`
- [X] T010 [P] [US1] Auth e conta: `src/Components/Auth/*`, `src/Pages/LoginPage`, `NewAccountPage`, `EditAccountPage`, `PasswordPage`, `RequestAccessPage`, `AcceptInvitePage`
- [X] T011 [P] [US1] Vitrine e compra: `src/Pages/HomePage/*`, `StorefrontPage/*`, `ProductPage/*`, `VendorProductPage/*`, `NetworkPage/*`, `CheckoutPage`, `CheckoutSuccessPage`, `BillingPaymentCompletedPage`, `Error404Page`
- [X] T012 [P] [US1] Painel: `src/Pages/DashboardPage/*`, `NetworkListPage`, `NetworkInsertPage`, `NetworkEditPage/*`, `SellerAddPage`, `UserSearchPage/*`, `ProfileListPage/*`, `ProfileEditPage`, `OrderSearchPage/*`, `OrderDetailPage`, `InvoiceDetailPage`, `BillingManagePage/*`
- [X] T013 [P] [US1] Admin: `src/Pages/Admin/**` (inclui `CategoryManagePage`, `HierarchyPage`)
- [X] T014 [P] [US1] Pacote de templates: `src/packages/template/Components/EditMode.tsx`, `WebParts/*` (Plan3Cols, Plan4Cols, Product01, ProductList, Team e demais com classes Bootstrap)
- [X] T015 [US1] Remover `bootstrap`, `react-bootstrap`, `@mui/*`, `@emotion/*`, `sass` de `frontend/package.json`; apagar `src/monexup-theme.scss`, `src/monexup-styles.scss`, `src/bootstrap-bwhale.css(.map)`; `npm install`
- [X] T016 [US1] Gate: `npm run build` + `npx vitest run` verdes; `grep -rnE "react-bootstrap|@mui/|@emotion/|bootstrap" frontend/src frontend/package.json` vazio; varredura de classes Bootstrap residuais (`row`, `col-*`, `btn`, `form-control`, `d-flex`, `m[tbsexy]-[0-5]`)

## Phase 4: User Story 2 - Variáveis VITE_ (P2)

**Goal**: `VITE_*` + `import.meta.env` em todo lugar, sem mapeamento.
**Independent Test**: quickstart seção 1 (greps) + build Docker com build args `VITE_*`.

- [X] T017 [US2] Criar `frontend/src/vite-env.d.ts` com `ImportMetaEnv` (data-model.md)
- [X] T018 [US2] Trocar as 38 leituras `process.env.REACT_APP_*` por `import.meta.env.VITE_*`, `process.env.PUBLIC_URL` → `import.meta.env.BASE_URL`, `process.env.NODE_ENV` → `import.meta.env.DEV`/`MODE` em `frontend/src/**`
- [X] T019 [US2] Remover `loadEnv`/`define`/comentários de migração CRA de `frontend/vite.config.ts`
- [X] T020 [P] [US2] Renomear chaves em `frontend/.env`, `frontend/.env.production`, `frontend/.env.example` (se existir); remover `REACT_APP_NAUTH_API_URL`, `NODE_PATH`
- [X] T021 [P] [US2] (devops) `ARG`/`ENV` `VITE_*` em `frontend/Dockerfile.prod` e `frontend/Dockerfile.dev`; apagar `frontend/Dockerfile.bak`; build args `VITE_*` em `docker-compose.yml` e `.github/workflows/deploy-prod.yml`
- [X] T022 [US2] Gate: `grep -rn "REACT_APP_\|process\.env" frontend/src frontend/vite.config.ts frontend/Dockerfile* frontend/.env* docker-compose.yml .github/workflows` vazio; `npm run build` ok

## Phase 5: User Story 3 - Build mais leve (P3)

- [X] T023 [US3] Medir `build/assets/*.{js,css}` e comparar com o baseline T001 (registrar no quickstart)

## Phase 6: Polish

- [X] T024 [P] Docs: `CLAUDE.md` (Frontend structure/env vars/UI), `README.md`, `.github/copilot-instructions.md`, `docs/*` sem Bootstrap/MUI/`REACT_APP_`
- [X] T025 Constitution PATCH via `/speckit.constitution`: resolver `TODO(frontend-ui)` e `TODO(frontend-env)`
- [X] T026 Docker local: `docker compose up -d --build monexup-app` e percorrer quickstart seção 2 (verificação manual registrada)

## Dependencies

- T002–T007 antes de US1. T008/T009 antes de T010–T014 (usam Menu/modais). T015 depois de T008–T014. T016 fecha US1.
- US2 (T017–T022) independe de US1 nos arquivos de build, mas T018 toca `src/**`: rodar depois de T016 para evitar conflito.
- US3 depois de US1+US2. Polish por último.

## Parallel Example

T010, T011, T012, T013, T014 em paralelo (pastas disjuntas) depois de T008/T009.

## Implementation Strategy

MVP = US1 (sem Bootstrap/MUI). Depois US2 (env), US3 (medição), Polish.
