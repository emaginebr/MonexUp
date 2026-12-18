# Tasks: Logomarca no menu lateral do admin

**Input**: Design documents from `specs/023-admin-sidebar-logo/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/ui-admin-brand.md, quickstart.md

**Tests**: não pedidos na spec. A verificação é manual (`quickstart.md`) mais `tsc` e build (research R3).

## Phase 1: Setup

- [X] T001 Gerar `frontend/public/logo-mark.png` recortando de `frontend/public/logo.png` a caixa do quadrado laranja (x 624–859, y 17–240, sem margem para não pegar o contorno branco; resultado 236×224; ver research R2). Conferir visualmente que a imagem tem só o "up" laranja, sem a escrita "monex" nem o slogan.

## Phase 2: Foundational

- [X] T002 [P] Adicionar a prop opcional `hideBrand?: boolean` (padrão `false`) ao componente `Header` em `frontend/src/Pages/HomePage/Header.tsx`. Com `true`, não renderiza o `<Link to="/" className="mnx-mark ...">` com a logomarca; o resto da barra fica igual (FR-008).

## Phase 3: User Story 1 — Logomarca alinhada à esquerda no admin (P1) 🎯 MVP

**Goal**: com o menu expandido, a logomarca completa aparece uma única vez, no topo do menu lateral, alinhada à esquerda.
**Independent Test**: quickstart passos 1–3.

- [X] T003 [US1] Em `frontend/src/App.tsx`, no `LayoutAdmin`, trocar `<HomeHeader />` por `<HomeHeader hideBrand />` (FR-004). Os outros layouts não mudam (FR-007).
- [X] T004 [US1] Em `frontend/src/Components/AdminSidebar.tsx`, na faixa do topo (onde hoje fica só o botão de recolher), com `collapsed === false`: renderizar à esquerda um `<Link to="/" aria-label="MonexUp — Home">` com `<img src="/logo.png" alt="MonexUp" width={877} height={257} className="h-9 w-auto">`, alinhado ao recuo dos itens do menu (`px-3`), e o botão de recolher à direita (`justify-between`). O link precisa de anel de foco visível (FR-001, FR-005).

## Phase 4: User Story 2 — Só o símbolo laranja com o menu recolhido (P1)

**Goal**: com o menu recolhido, aparece só o quadrado laranja "up", centralizado.
**Independent Test**: quickstart passos 4–7.

- [X] T005 [US2] Em `frontend/src/Components/AdminSidebar.tsx`, com `collapsed === true`: na faixa do topo, empilhar em coluna centralizada o mesmo `<Link>` com `<img src="/logo-mark.png" alt="MonexUp" width={236} height={224} className="h-8 w-auto">` e, abaixo dele, o botão de expandir. Usar o estado `collapsed` já existente, que já nasce do `localStorage`; nenhum efeito novo (FR-002, FR-003, FR-006).

## Phase 5: Polish

- [X] T006 Atualizar o comentário de cabeçalho do `AdminSidebar.tsx` e do `AdminLayout.tsx` em `frontend/src/Components/` para descrever a logomarca no topo do menu lateral e a barra superior sem logomarca no admin.
- [ ] T007 Rodar `npx tsc --noEmit` e `npm run build` em `frontend/` e seguir o `specs/023-admin-sidebar-logo/quickstart.md`. _(tsc e build OK em 2026-12-17; roteiro visual do quickstart pendente)_

## Dependencies

- T001 → T005 (o asset precisa existir).
- T002 → T003.
- T004 → T005 (mesma faixa do mesmo arquivo).
- US2 depende da faixa criada em US1.
- T006 e T007 vêm por último.

## Parallel Example

- T001 e T002 rodam em paralelo (arquivos diferentes).

## Implementation Strategy

MVP = US1 (T001–T004). US2 completa o pedido no mesmo arquivo. Entrega única: as duas histórias juntas.
