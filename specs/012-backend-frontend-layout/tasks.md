# Tasks: Layout do repositório em `backend/` + `frontend/`

**Input**: Design documents from `/specs/012-backend-frontend-layout/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, quickstart.md

**Tests**: não há testes novos — a verificação é por build/test existentes, smoke no Docker e varredura
`git grep` (quickstart.md).

**Convenções**:
- Todo commit: prefixo `fix:` (constitution, Regras Gerais) — escopo `repo`.
- Docker só via WSL: `wsl --cd /mnt/c/repos/MonexUp -e docker compose ...` (skill `wsl-docker`).
- Nomes de container/imagem/pacote `monexup-app` (compose `container_name`, `package.json` `name`)
  **permanecem** — não são caminhos.
- Specs `001`–`011` e `docs/superpowers/plans/` **não** são editados (FR-011).

## Format: `[ID] [P?] [Story] Description`

---

## Phase 1: Setup

**Purpose**: Árvore limpa e ambiente parado antes de mover pastas.

- [X] T001 Commitar as alterações pendentes herdadas de `main` em commits separados `fix:` (constitution v2.1.0 em `.specify/memory/constitution.md` + `CLAUDE.md`; GitVersion em `GitVersion.yml` e `.github/workflows/{version-tag,create-release}.yml`; serviço `monexup-app` em `docker-compose.yml` + `monexup-app/.dockerignore` + imports em `monexup-app/src/Pages/HomePage/{NetworkPart,UserPart}.tsx`; `.claude/`) — **pedir confirmação ao usuário antes de commitar**; confirmar `git status` limpo exceto `specs/012-backend-frontend-layout/`
- [X] T002 Registrar baseline: `dotnet build MonexUp.sln` e `dotnet test MonexUp.UnitTests` (anotar contagem de testes aprovados), `npm run build` em `monexup-app/`, contagem `select count(*) from monexup_networks` no container `monexup-postgres` — anotar em `specs/012-backend-frontend-layout/quickstart.md` seção "Baseline"
- [X] T003 Parar o ambiente local sem remover volumes: `wsl --cd /mnt/c/repos/MonexUp -e docker compose stop`; fechar Visual Studio/IDE com `MonexUp.sln` aberta (evita locks em `bin/obj` no Windows)

---

## Phase 2: Foundational (Blocking)

**Purpose**: Movimentação física com histórico preservado (R1). Bloqueia todas as histórias.

**⚠️ CRITICAL**: commit **só de renomeações** — não editar conteúdo de nenhum arquivo nesta fase.

- [X] T004 Apagar pastas `bin/` e `obj/` não versionadas de todos os `MonexUp.*/` na raiz (evita restos órfãos e locks)
- [X] T005 Criar `backend/` e executar `git mv` de `MonexUp.sln`, `MonexUp.API`, `MonexUp.Application`, `MonexUp.Domain`, `MonexUp.DTO`, `MonexUp.Infra`, `MonexUp.Infra.Interfaces`, `MonexUp.BackgroundService`, `MonexUp.UnitTests`, `MonexUp.ApiTests` para `backend/` (data-model.md › Movimentações)
- [X] T006 `git mv monexup.sql backend/monexup.sql`, `git mv scripts backend/scripts`, `git mv bruno backend/bruno`, `git mv .dockerignore backend/.dockerignore`
- [X] T007 `git mv monexup-app frontend`; depois mover os não versionados que sobraram (`monexup-app/.env`, `monexup-app/node_modules`) para `frontend/` e remover a pasta `monexup-app/` vazia
- [X] T008 Conferir `git status` (só `renamed:`, nenhum `modified:`) e commitar: `fix(repo): move projetos .NET para backend/ e app para frontend/`
- [X] T009 Verificar histórico: `git log --follow --oneline -- backend/MonexUp.API/Program.cs` e `-- frontend/src/App.tsx` mostram commits anteriores ao move (SC-006)

**Checkpoint**: estrutura física final; build ainda pode estar quebrado no Docker.

---

## Phase 3: User Story 1 — Backend a partir de `backend/` (Priority: P1) 🎯 MVP

**Goal**: solution, projetos, testes e migrations funcionam a partir de `backend/`.

**Independent Test**: `dotnet build backend/MonexUp.sln` sem erros; `dotnet test backend/MonexUp.UnitTests` com a mesma contagem do baseline (T002); `dotnet ef migrations list --project backend/MonexUp.Infra --startup-project backend/MonexUp.API` lista as 6 migrations.

- [X] T010 [US1] Remover de `backend/MonexUp.sln` a pasta de solução `Docker` (bloco `Project("{2150E333-...}") = "Docker"` com `ProjectSection(SolutionItems)` apontando para `default.conf`, `deployPodsAz.yml`, `docker-compose-acr.yml` etc.) e as entradas correspondentes em `NestedProjects`, se houver (R2)
- [X] T011 [US1] Rodar `dotnet restore backend/MonexUp.sln` e `dotnet build backend/MonexUp.sln`; confirmar que nenhum `ProjectReference` em `backend/*/*.csproj` precisou de ajuste (R2) — se algum falhar, corrigir o caminho no `.csproj` correspondente
- [X] T012 [US1] Rodar `dotnet test backend/MonexUp.UnitTests/MonexUp.UnitTests.csproj` e comparar com baseline T002
- [X] T013 [US1] Rodar `dotnet ef migrations list --project backend/MonexUp.Infra --startup-project backend/MonexUp.API` e confirmar 6 migrations
- [X] T014 [US1] Corrigir comentário de caminho em `backend/scripts/add_network_invites.sql` (`MonexUp.Infra/Migrations/...` → `backend/MonexUp.Infra/Migrations/...`) e caminhos em `backend/scripts/README.md`

**Checkpoint**: US1 verificável sozinha (sem Docker).

---

## Phase 4: User Story 2 — Frontend a partir de `frontend/` (Priority: P1)

**Goal**: instalar, rodar e buildar o app a partir de `frontend/`.

**Independent Test**: em `frontend/`: `npm ci` e `npm run build` sem erros; `npm start` sobe o dev server.

- [X] T015 [P] [US2] Atualizar `.gitignore`: `monexup-app/build/` → `frontend/build/`; confirmar que `git status` fica limpo após o build (R8)
- [X] T016 [US2] Em `frontend/`: `npm ci` e `npm run build`; confirmar que `frontend/build/` é ignorado
- [X] T017 [P] [US2] Atualizar `.claude/launch.json`: `"cwd": "monexup-app"` → `"cwd": "frontend"` (manter `"name"`)

**Checkpoint**: US2 verificável sozinha.

---

## Phase 5: User Story 3 — Docker local igual ao de antes (Priority: P2)

**Goal**: `docker compose up` sobe API, app e banco nas mesmas portas, reaproveitando o volume.

**Independent Test**: quickstart.md §3 — `localhost:5000/swagger/index.html` 200, `localhost:3000/` 200, contagem de `monexup_networks` igual ao baseline T002.

- [X] T018 [US3] Em `docker-compose.yml`: serviço `monexup-api` `context: .` → `context: ./backend` (manter `dockerfile: MonexUp.API/Dockerfile.dev`); serviço `monexup-app` `context: ./monexup-app` → `context: ./frontend`; comentário `monexup-app/.env.production` → `frontend/.env.production`; bloco comentado do BackgroundService `context: .` → `context: ./backend` (R3)
- [X] T019 [P] [US3] Em `docker-compose-prod.yml`: `monexup-api` e BackgroundService (comentado) `context: .` → `context: ./backend`; manter `dockerfile: MonexUp.API/Dockerfile` / `MonexUp.BackgroundService/Dockerfile` (R3, R5)
- [X] T020 [US3] Validar sintaxe: `wsl --cd /mnt/c/repos/MonexUp -e docker compose config -q` e `wsl --cd /mnt/c/repos/MonexUp -e docker compose --env-file .env.prod -f docker-compose-prod.yml config -q`
- [X] T021 [US3] Subir: `wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build`; checar `docker compose ps`, `localhost:5000/swagger/index.html`, `localhost:3000/`, contagem em `monexup_networks` = baseline; confirmar que o volume usado é `monexup_postgres_data` (`docker volume ls`) (R6, SC-004)
- [X] T022 [US3] Construir a imagem de produção da API para validar o Dockerfile de prod com o novo contexto: `wsl --cd /mnt/c/repos/MonexUp -e docker compose --env-file .env.prod -f docker-compose-prod.yml build monexup-api` (só build, sem `up`)
- [X] T023 [US3] Commitar T010–T022 (arquivos de build/ignore/sln/launch/scripts): `fix(repo): ajusta solution, compose e ignores para backend/ e frontend/`

**Checkpoint**: US1+US2+US3 entregues — ambiente funcional igual ao anterior.

---

## Phase 6: User Story 4 — Pipelines e documentação nos novos caminhos (Priority: P2)

**Goal**: nenhuma referência ativa aos caminhos antigos; constitution sem `TODO(estrutura)`.

**Independent Test**: varredura `git grep` do quickstart.md §4 sem ocorrências; `deploy-prod.yml` sem mudança necessária.

- [X] T024 [P] [US4] Atualizar `CLAUDE.md`: comandos de build/run/publish (`backend/MonexUp.sln`, `backend/MonexUp.API/...`), Docker (`-f backend/MonexUp.API/Dockerfile ... ./backend`, `./frontend`), `cd frontend`, migrations (`--project backend/MonexUp.Infra --startup-project backend/MonexUp.API`), diagrama de arquitetura, caminhos de `.env` do frontend (`frontend/.env`), `DB.Infra/Context/...` → `backend/MonexUp.Infra/Context/...`; na seção `## Constitution`, remover a frase "hoje ainda na raiz e em `monexup-app/`"
- [X] T025 [P] [US4] Atualizar caminhos em `README.md`
- [X] T026 [P] [US4] Atualizar caminhos em `.github/copilot-instructions.md`
- [X] T027 [P] [US4] Atualizar caminhos em `docs/COMMISSION_LEDGER.md`, `docs/HIERARCHY_TREE.md`, `docs/LOFN_INTEGRATION.md`, `docs/PROXYPAY_FIXES_NEEDED.md`, `docs/REFERRER_INVITE.md`, `docs/SDD_WORKFLOW_GUIDE.md`, `docs/superpowers/specs/2026-06-27-abacatepay-apikey-frontend-design.md`
- [X] T028 [P] [US4] Atualizar caminhos em `docs/design/**` (`component-spec.md`, `dashboard-spec.md`, `integration-guide.md`, `vendor-storefront-product.md`, `billing-page/`, `invoice-detail-page/`, `order-detail-page/`, `seller-add-page/` — README e `mockup.html`, `edit-account-redesign.html`, `login-redesign.html`, `network-redesign.html`)
- [X] T029 [P] [US4] Atualizar referências a caminhos deste repo em `.claude/settings.local.json` (permissões com `monexup-app`/`MonexUp.*` → novos caminhos) e `.claude/plans/groovy-moseying-cloud.md`; conferir `.claude/agents/*.md` e `.claude/skills/*/SKILL.md` só para caminhos **deste** repositório (`git grep -n 'monexup-app\|MonexUp\.API/' -- .claude`)
- [X] T030 [US4] Emendar a constitution via `/speckit.constitution` (PATCH 2.1.1): remover `TODO(estrutura)` da seção "Estado Atual e Migração" de `.specify/memory/constitution.md`, ajustar Sync Impact Report e data
- [X] T031 [US4] Confirmar que `.github/workflows/deploy-prod.yml`, `version-tag.yml` e `create-release.yml` não referenciam caminhos movidos (`git grep -n 'MonexUp\.\|monexup-app' -- .github/workflows`) — esperado: nada a mudar (R5)
- [X] T032 [US4] Commitar T024–T031: `fix(docs): atualiza caminhos para backend/ e frontend/`

**Checkpoint**: todas as histórias entregues.

---

## Phase 7: Polish & Cross-Cutting

- [X] T033 Rodar a varredura final do quickstart.md §4 (`git grep` excluindo `specs/001`–`011`, `specs/012-*`, `docs/superpowers/plans/`) — zero ocorrências de caminho antigo (nomes de container/pacote `monexup-app` são aceitos) (SC-005)
- [X] T034 Verificar raiz: `ls` mostra só itens permitidos por FR-004 (sem `MonexUp.*`, `monexup-app`, `scripts`, `bruno`, `monexup.sql`) (SC-001)
- [ ] T035 Simular clone limpo: `git clone` local num diretório temporário do scratchpad → `dotnet build backend/MonexUp.sln` + `cd frontend && npm ci && npm run build` (SC-002, SC-003) e apagar o clone — **PARCIAL**: backend OK (build + 193 testes); frontend FALHA no clone limpo por problema PRÉ-EXISTENTE: `frontend/src/packages/template` (23 arquivos) nunca foi versionado (regra `**/[Pp]ackages/*` do .gitignore); também falha a partir do `main`. Pendente decisão do usuário.
- [X] T036 Marcar tarefas concluídas neste `tasks.md`; registrar no PR a instrução de migração de clones (quickstart.md › Migração) e o aviso de que o primeiro deploy pós-merge reconstrói as imagens (SC-007, a validar pelo usuário)

---

## Dependencies & Execution Order

- **Setup (T001–T003)** → **Foundational (T004–T009)** → histórias.
- **US1 (T010–T014)** e **US2 (T015–T017)**: independentes entre si, ambas dependem só da Phase 2.
- **US3 (T018–T023)**: depende de US1 (imagem da API compila) e US2 (imagem do app compila); T023 fecha o commit de US1–US3.
- **US4 (T024–T032)**: depende da Phase 2 (caminhos finais conhecidos); pode rodar em paralelo a US3, mas commita depois de T023.
- **Polish (T033–T036)**: depois de tudo.

## Parallel Opportunities

- US1 ∥ US2 depois de T009.
- Em US3: T019 ∥ T018 (arquivos diferentes).
- Em US4: T024–T029 todos [P] (arquivos distintos) — bom candidato para o agente `analyst` (docs) enquanto o `devops-engineer` faz US3.

```text
# Exemplo após T009:
dotnet-developer: T010 → T011 → T012 → T013 → T014
react-developer:  T015 ∥ T017, depois T016
analyst:          T024 ∥ T025 ∥ T026 ∥ T027 ∥ T028 ∥ T029
```

## Implementation Strategy

- **MVP**: Phases 1–3 (moves + backend compilando/testando) — já entrega o layout exigido pela
  constitution para o backend.
- **Incremento 2**: US2 (frontend) + US3 (Docker) → ambiente local igual ao anterior; commit B.
- **Incremento 3**: US4 (docs + constitution) → commit C; varredura final.
- Os três commits podem ir num único PR; não fazer merge sem o usuário validar o deploy (SC-007).
