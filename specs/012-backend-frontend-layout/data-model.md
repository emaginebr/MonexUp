# Data Model: Mapa de caminhos

**Feature**: 012-backend-frontend-layout

Não há entidades de domínio nem mudança de banco. O "modelo" desta feature é o mapa de caminhos
antigo → novo, que é a fonte para os `git mv` e para a varredura de referências.

## Movimentações (`git mv`)

| Antigo | Novo |
|---|---|
| `MonexUp.sln` | `backend/MonexUp.sln` |
| `MonexUp.API/` | `backend/MonexUp.API/` |
| `MonexUp.Application/` | `backend/MonexUp.Application/` |
| `MonexUp.Domain/` | `backend/MonexUp.Domain/` |
| `MonexUp.DTO/` | `backend/MonexUp.DTO/` |
| `MonexUp.Infra/` | `backend/MonexUp.Infra/` |
| `MonexUp.Infra.Interfaces/` | `backend/MonexUp.Infra.Interfaces/` |
| `MonexUp.BackgroundService/` | `backend/MonexUp.BackgroundService/` |
| `MonexUp.UnitTests/` | `backend/MonexUp.UnitTests/` |
| `MonexUp.ApiTests/` | `backend/MonexUp.ApiTests/` |
| `monexup.sql` | `backend/monexup.sql` |
| `scripts/` | `backend/scripts/` |
| `bruno/` | `backend/bruno/` |
| `.dockerignore` | `backend/.dockerignore` |
| `monexup-app/` | `frontend/` |

## Permanecem na raiz

`docker-compose.yml`, `docker-compose-prod.yml`, `docker/`, `.env*`, `.github/`, `.gitignore`,
`.gitmodules`, `GitVersion.yml`, `LICENSE`, `README.md`, `CLAUDE.md`, `docs/`, `specs/`,
`.specify/`, `.claude/`, `.qwen/`.

## Referências que mudam

| Arquivo | Antes | Depois |
|---|---|---|
| `docker-compose.yml` (api) | `context: .` / `dockerfile: MonexUp.API/Dockerfile.dev` | `context: ./backend` / `dockerfile: MonexUp.API/Dockerfile.dev` |
| `docker-compose.yml` (app) | `context: ./monexup-app` | `context: ./frontend` |
| `docker-compose.yml` (worker, comentado) | `context: .` | `context: ./backend` |
| `docker-compose-prod.yml` (api, worker) | `context: .` | `context: ./backend` |
| `.gitignore` | `monexup-app/build/` | `frontend/build/` |
| `backend/MonexUp.sln` | pasta de solução `Docker` com 8 itens inexistentes | removida |
| Docs/instruções | `MonexUp.API/…`, `monexup-app/…`, `--project MonexUp.Infra` | `backend/MonexUp.API/…`, `frontend/…`, `--project backend/MonexUp.Infra` |

## Referências que **não** mudam (verificadas)

- `ProjectReference` (`..\MonexUp.X\…`) — relativos entre irmãos.
- Caminhos de projeto dentro da `.sln` — relativos à `.sln`.
- `COPY`/`WORKDIR` dos Dockerfiles — relativos ao contexto, que passa a ser `backend/`.
- `.github/workflows/*.yml` — operam na raiz via compose.
- Volume `monexup_postgres_data` — nome do projeto compose (diretório raiz) inalterado.
- Specs `001`–`011` e `docs/superpowers/plans/` — histórico, não reescrito.
