# Implementation Plan: Logomarca no menu lateral do admin

**Branch**: `023-admin-sidebar-logo` | **Date**: 2026-12-17 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `specs/023-admin-sidebar-logo/spec.md`

## Summary

No admin, a logomarca sai da barra superior e vai para o topo do menu lateral, alinhada à esquerda. Com o menu recolhido, aparece só o símbolo laranja "up" (novo `public/logo-mark.png`, recortado da logo atual). O padrão segue o painel do Viralt. A mudança é só no frontend: `AdminSidebar.tsx`, `Pages/HomePage/Header.tsx` (prop `hideBrand`) e `App.tsx` (`LayoutAdmin`).

## Technical Context

**Language/Version**: TypeScript 5 / React 18
**Primary Dependencies**: Vite 6, Tailwind CSS 4, react-router-dom, i18next (sem dependência nova)
**Storage**: `localStorage` (`mnx.adminSidebar.collapsed`, já existe)
**Testing**: Vitest 3 (não há testes de componente; verificação manual pelo quickstart + `tsc` + build)
**Target Platform**: Navegadores modernos (web + Capacitor Android)
**Project Type**: webapp (só o frontend é afetado)
**Performance Goals**: sem flash da logomarca errada no primeiro render (SC-003)
**Constraints**: sem redesenho da marca; nada muda fora de `/admin/**`
**Scale/Scope**: 3 arquivos TSX + 1 PNG

## Constitution Check

| Regra | Status |
|---|---|
| Frontend React + Vite + Tailwind 4, sem Bootstrap/MUI | ✅ só classes Tailwind |
| Responsabilidade: `frontend/` → `react-developer` | ✅ |
| Sem lógica de pagamento ou provedor no frontend | ✅ não se aplica |
| Commits com `fix:` | ✅ será seguido |
| Sem `catch` vazio | ✅ nenhum `try`/`catch` novo |

Gate inicial: **PASS**. Reavaliação pós-design: **PASS** (nenhuma dependência, rota ou config nova).

## Project Structure

### Documentation (this feature)

```text
specs/023-admin-sidebar-logo/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/ui-admin-brand.md
└── tasks.md            # /speckit.tasks
```

### Source Code (repository root)

```text
frontend/
├── public/
│   ├── logo.png            # existente (logomarca completa)
│   └── logo-mark.png       # NOVO: só o quadrado laranja "up"
└── src/
    ├── App.tsx                         # LayoutAdmin → <HomeHeader hideBrand />
    ├── Pages/HomePage/Header.tsx       # prop hideBrand
    └── Components/AdminSidebar.tsx     # logomarca/símbolo na faixa do topo
```

**Structure Decision**: a logomarca fica no `AdminSidebar`, que já controla o estado `collapsed` (research R1). O header só ganha a opção de esconder a própria logomarca.

## Complexity Tracking

Nenhuma violação.
