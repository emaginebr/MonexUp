# Research: Layout do repositório em `backend/` + `frontend/`

**Feature**: 012-backend-frontend-layout | **Date**: 2026-12-12

Sem `NEEDS CLARIFICATION` no Technical Context. As decisões abaixo resolvem as escolhas técnicas da
movimentação.

## R1. Mecanismo de movimentação

- **Decision**: `git mv` diretório a diretório (`git mv MonexUp.API backend/MonexUp.API`, …,
  `git mv monexup-app frontend`), num commit **só de moves** (sem editar conteúdo), seguido de
  commits de ajuste de referências.
- **Rationale**: commit só de renomeações garante 100% de similaridade → `git log --follow` e
  `git blame` seguem os arquivos sem depender de heurística. Misturar move + edição no mesmo commit
  pode cair abaixo do limiar de 50% em arquivos pequenos (ex.: Dockerfiles).
- **Alternatives**: copiar/apagar (perde histórico); `git filter-repo` (reescreve histórico — proibido,
  já há tags e clones).

## R2. Solution `.sln`

- **Decision**: mover `MonexUp.sln` para `backend/MonexUp.sln` **sem editar caminhos de projeto**
  (eles são relativos à pasta da `.sln`, e os projetos ficam irmãos dela). Remover a pasta de solução
  `Docker` (SolutionItems), que aponta para 8 arquivos inexistentes (`default.conf`,
  `deployPodsAz.yml`, `docker-compose-acr.yml`, `Dockerfile-nginx`, `sql_server_compose.yml` etc.).
- **Rationale**: `ProjectReference` usa `..\MonexUp.X\...` — continua válido porque todos os projetos
  movem juntos. A pasta `Docker` já está quebrada hoje e passaria a apontar para caminhos ainda mais
  errados.
- **Alternatives**: manter `.sln` na raiz com caminhos `backend\...` — viola "raiz sem código"
  (FR-001).

## R3. Contexto de build Docker do backend

- **Decision**: `context: ./backend` e `dockerfile: MonexUp.API/Dockerfile.dev` (relativo ao
  contexto) no `docker-compose.yml`; idem `MonexUp.API/Dockerfile` no `docker-compose-prod.yml`
  e o BackgroundService comentado. Conteúdo dos Dockerfiles (`COPY ["MonexUp.API/..."]`,
  `WORKDIR /src/MonexUp.API`) **não muda**.
- **Rationale**: os Dockerfiles já são escritos relativos à "pasta da solution"; trocar o contexto
  para `backend/` preserva isso sem edição. Mantém a regra da constitution de Dockerfile por projeto.
- **Alternatives**: contexto na raiz com `COPY backend/...` — exige reescrever todos os `COPY`
  e envia o frontend inteiro como contexto de build da API.

## R4. `.dockerignore`

- **Decision**: mover o `.dockerignore` da raiz para `backend/.dockerignore` (é o contexto da API);
  `frontend/.dockerignore` já existe (veio de `monexup-app/`). Remover da raiz.
- **Rationale**: Docker só lê o `.dockerignore` da raiz do contexto. Na raiz do repo ele deixa de
  ser usado.

## R5. Deploy de produção (SSH)

- **Decision**: o `deploy-prod.yml` não muda — ele faz `cd $DEPLOY_DIR` (raiz do clone) e
  `docker compose -f docker-compose-prod.yml`; quem muda são os caminhos dentro do compose (R3).
  O `.env.prod` gerado continua na raiz.
- **Rationale**: compose resolve `context` relativo ao arquivo compose, que fica na raiz.
- **Risk**: primeiro deploy após o merge reconstrói as imagens com novo contexto — sem impacto de
  dados (volumes por nome).

## R6. Volumes e nome do projeto compose

- **Decision**: `docker-compose.yml` permanece na raiz → nome de projeto compose continua `monexup`
  (diretório) → volume `monexup_postgres_data` reaproveitado.
- **Rationale**: atende FR-008/SC-003 (sem recriar o banco). Nenhuma mudança em `name:`/volumes.

## R7. Arquivos auxiliares

| Item | Destino | Motivo |
|---|---|---|
| `monexup.sql` | `backend/monexup.sql` | Dump/schema do banco do backend |
| `scripts/` (SQLs manuais + README) | `backend/scripts/` | Só SQL do banco do backend |
| `bruno/` | `backend/bruno/` | Coleção de requisições da API |
| `docker/init-databases.sh` | fica em `docker/` | Montado pelo compose (raiz) |
| `.env`, `.env.example`, `.env.prod*` | ficam na raiz | Lidos pelo compose |
| `GitVersion.yml`, `.github/`, `.specify/`, `.claude/`, `specs/`, `docs/` | ficam na raiz | Repositório/infra/docs |
| `.qwen/`, `.vs/` | sem mudança | Locais de ferramenta (`.vs` não versionado) |

## R8. `.gitignore`

- **Decision**: trocar `monexup-app/build/` por `frontend/build/`; padrões genéricos (`bin/`,
  `obj/`, `node_modules/`, `.env`) já cobrem as novas pastas — conferir com `git status` limpo
  após `dotnet build` e `npm run build`.

## R9. Documentação e instruções de agentes

- **Decision**: atualizar caminhos em `CLAUDE.md`, `README.md`, `.github/copilot-instructions.md`,
  `docs/**` (exceto `docs/superpowers/plans/`, histórico), `backend/scripts/README.md`,
  `.claude/agents/*.md` e `.claude/skills/*` **somente** onde citarem caminhos deste repo
  (`MonexUp.API/`, `monexup-app/`). Remover `TODO(estrutura)` da constitution e atualizar a seção
  "Estado Atual e Migração" (emenda PATCH 2.1.1 via `/speckit.constitution`).
- **Rationale**: FR-010/FR-011. Specs `001`–`011` e planos antigos são registro histórico.

## R10. Clones existentes (arquivos não versionados)

- **Decision**: `quickstart.md` traz o passo de migração: depois do `git pull`, mover
  `monexup-app/.env` (e `node_modules`, se quiser evitar reinstalar) para `frontend/`, apagar a pasta
  vazia `monexup-app/` e `bin/obj` órfãos na raiz.
- **Rationale**: `git` não move arquivos ignorados; sem o passo, o frontend local perde o `.env`.

## R11. Ordem e verificação

1. Commit A — moves puros (`git mv`).
2. Commit B — `.sln` (pasta Docker), compose(s), `.dockerignore`, `.gitignore`.
3. Commit C — docs/CLAUDE.md/copilot/agents/skills + constitution.
4. Verificação: `dotnet build backend/MonexUp.sln`, `dotnet test backend/MonexUp.sln`
   (`MonexUp.UnitTests`; `ApiTests` exige API no ar), `npm ci && npm run build` em `frontend/`,
   `docker compose up -d --build` + checagem de `localhost:5000/swagger` e `localhost:3000`,
   `grep` por caminhos antigos fora de `specs/0(0[1-9]|1[01])` e `docs/superpowers/plans/`.

Todos os commits com prefixo `fix:` (constitution, Regras Gerais).
