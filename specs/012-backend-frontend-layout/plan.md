# Implementation Plan: Layout do repositório em `backend/` + `frontend/`

**Branch**: `012-backend-frontend-layout` | **Date**: 2026-12-12 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `/specs/012-backend-frontend-layout/spec.md`

## Summary

Mover os 9 projetos .NET + `MonexUp.sln` para `backend/` e `monexup-app/` para `frontend/` com
`git mv` (commit só de renomeações, histórico preservado), depois ajustar as referências que
dependem da posição dos arquivos: contexto de build nos dois compose (`./backend` em vez de `.`),
`.dockerignore`, `.gitignore`, pasta de solução quebrada `Docker` da `.sln`, e documentação/instruções
de agentes. Dockerfiles, `ProjectReference` e workflows **não mudam** — são relativos à pasta da
solution ou ao compose. Sem mudança de comportamento; fecha `TODO(estrutura)` da constitution.

## Technical Context

**Language/Version**: C# / .NET 8.0 (backend); TypeScript + React 18, Vite 5 (frontend)
**Primary Dependencies**: EF Core 9 + Npgsql, NAuth, zTools (backend); Vite, Bootstrap/MUI/Tailwind (frontend) — nenhuma alterada
**Storage**: PostgreSQL 17 (volume `monexup_postgres_data`, deve ser preservado)
**Testing**: xUnit (`MonexUp.UnitTests`, `MonexUp.ApiTests`); Jest/Vitest do frontend se existirem; smoke via Docker local
**Target Platform**: Linux containers (Docker local via WSL2; produção via SSH + compose)
**Project Type**: web application (backend API + worker + frontend SPA)
**Performance Goals**: N/A (sem mudança de runtime)
**Constraints**: histórico git preservado; zero mudança de comportamento; mesmas portas (5000/3000/5432); sem recriar volume do banco; deploy de produção sem mudança de procedimento
**Scale/Scope**: 9 projetos .NET, 1 SPA, ~30 arquivos com referências a caminhos fora do código

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Regra (constitution v2.1.0) | Status | Observação |
|---|---|---|
| III. Estrutura: backend em `backend/`, frontend em `frontend/`, nada de código na raiz | ✅ | É o objetivo da feature (fecha `TODO(estrutura)`) |
| III. Dockerfile por projeto, compose na raiz | ✅ | Dockerfiles ficam dentro dos projetos; compose permanece na raiz |
| IV. Responsabilidades dos agentes | ✅ | Moves/compose/`.dockerignore` → `devops-engineer`; docs → `analyst`; `.sln`/csproj → `dotnet-developer`; constitution via `/speckit.constitution` |
| II. Regras gerais — commits sempre `fix:` | ✅ | Três commits `fix(repo): ...` |
| II. Nenhum `catch` vazio / regras de código | ✅ N/A | Sem mudança de código |
| Backend/Frontend stack (dotnet-auth, Tailwind, VITE_) | ⚠ fora de escopo | Outros TODOs da constitution; esta feature **não** amplia a divergência |
| Infra: deploy k8s | ⚠ fora de escopo | `TODO(deploy)`; `deploy-prod.yml` SSH permanece como está |

**Resultado**: PASS — nenhuma violação introduzida; itens ⚠ são legado registrado e fora do escopo.

**Re-check pós-design**: PASS — design (research R1–R11) não adiciona dependências, código ou
divergências novas.

## Project Structure

### Documentation (this feature)

```text
specs/012-backend-frontend-layout/
├── plan.md              # Este arquivo
├── research.md          # Phase 0 — decisões R1–R11
├── data-model.md        # Phase 1 — mapa de caminhos antigo → novo
├── quickstart.md        # Phase 1 — verificação + migração de clones existentes
├── checklists/requirements.md
└── tasks.md             # Phase 2 (/speckit.tasks)
```

`contracts/` não gerado: a feature não altera nenhuma interface exposta (endpoints, portas e
variáveis permanecem idênticos).

### Source Code (repository root) — estado final

```text
MonexUp/
├── backend/
│   ├── MonexUp.sln
│   ├── .dockerignore              # movido da raiz
│   ├── MonexUp.API/               # Dockerfile, Dockerfile.dev, appsettings.*.json
│   ├── MonexUp.Application/
│   ├── MonexUp.Domain/
│   ├── MonexUp.DTO/
│   ├── MonexUp.Infra/
│   ├── MonexUp.Infra.Interfaces/
│   ├── MonexUp.BackgroundService/ # Dockerfile, appsettings.*.json
│   ├── MonexUp.UnitTests/
│   ├── MonexUp.ApiTests/
│   ├── scripts/                   # SQLs manuais + README
│   ├── bruno/                     # coleção de requisições
│   └── monexup.sql
├── frontend/                      # ex-monexup-app/ (Dockerfile*, nginx*.conf, .dockerignore, src/, public/)
├── docker/init-databases.sh
├── docker-compose.yml             # context: ./backend e ./frontend
├── docker-compose-prod.yml        # context: ./backend
├── .env / .env.example / .env.prod / .env.prod.example
├── .github/workflows/             # sem mudança
├── docs/  specs/  .specify/  .claude/
├── CLAUDE.md  README.md  GitVersion.yml  LICENSE  .gitignore  .gitmodules
```

**Structure Decision**: Option 2 (web application) da constitution — `backend/` + `frontend/`.
Os projetos .NET mantêm nome e organização interna (Clean Architecture por projeto), só mudam de
pasta-mãe.

## Implementation Phases (resumo para `/speckit.tasks`)

1. **Pré-condição**: árvore limpa — alterações pendentes de `main` (constitution, GitVersion,
   compose do frontend, imports) commitadas antes; containers locais parados (`docker compose stop`).
2. **Commit A — moves puros** (`git mv`, sem editar conteúdo).
3. **Commit B — referências de build**: `docker-compose.yml` e `docker-compose-prod.yml`
   (`context: ./backend`, `context: ./frontend`, comentário do BackgroundService), `.gitignore`
   (`frontend/build/`), `backend/MonexUp.sln` (remover pasta `Docker` quebrada).
4. **Verificação técnica**: build/test do backend, build do frontend, `docker compose up -d --build`
   com smoke (5000/swagger, 3000), volume reaproveitado.
5. **Commit C — documentação**: `CLAUDE.md`, `README.md`, `.github/copilot-instructions.md`,
   `docs/**` (exceto `docs/superpowers/plans/`), `backend/scripts/README.md`, referências em
   `.claude/agents|skills` deste repo; constitution 2.1.1 removendo `TODO(estrutura)`.
6. **Varredura final**: `grep` por `monexup-app` / `MonexUp.API/` etc. fora de `specs/001`–`011` e
   `docs/superpowers/plans/` → zero ocorrências.

## Complexity Tracking

Nenhuma violação a justificar.
