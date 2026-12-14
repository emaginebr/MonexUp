# Tasks: Atualizar o Vite 5 → 6

**Input**: Design documents from `/specs/020-vite-6-upgrade/`
**Prerequisites**: plan.md, spec.md, research.md, quickstart.md

**Tests**: sem testes novos; a suíte Vitest existente (9 testes) é a prova de regressão.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [X] T001 Registrar baseline em `frontend/`: `npm ls vite vitest`, `npx tsc --noEmit`, `npx vitest run`, `npm run build` e tamanho JS+CSS (anotar em specs/020-vite-6-upgrade/quickstart.md)

## Phase 2: User Story 2 — Rotina de desenvolvimento igual (P1)

- [X] T002 [US2] Atualizar `frontend/package.json`: `vite` → `^6.4`, `vitest` → `^3.2`; `npm install` sem `--force`/`--legacy-peer-deps`, `package-lock.json` atualizado; `npm ls vite` com uma única versão 6.x
- [X] T003 [US2] Ajustar `frontend/vite.config.ts` só se o build/teste/tsc acusar opção ou tipo obsoleto (manter porta 3000, `outDir: build`, `base`, plugins)
- [X] T004 [US2] `npx tsc --noEmit`, `npx vitest run` (9/9), `npm run build` sem erros; `npm start` responde em http://localhost:3000

## Phase 3: User Story 1 — Site igual ao de antes (P1)

- [X] T005 [US1] Rebuild do container `monexup-app` (Docker local) e verificação no navegador: home, login, painel, equipes, pedidos, extrato, cobranças, página da rede/vendedor, recarga em rota interna; sem erros no console; tamanho do pacote ≤ +5%

## Phase 4: User Story 3 — Documentação (P2)

- [X] T006 [US3] Constitution v2.2.2 via `/speckit.constitution`: remover `TODO(vite)` (lista e Deferred TODOs)

## Phase 5: Polish

- [X] T007 Registrar resultado em specs/020-vite-6-upgrade/quickstart.md e marcar tarefas

## Dependencies

T001 → T002 → T003 → T004 → T005 → T007; T006 independente (após T004).

## Implementation Strategy

T002–T004 com `react-developer` (model sonnet); T005–T007 pelo orquestrador (verificação, constitution).
