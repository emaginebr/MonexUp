# Quickstart: verificar o novo layout

**Feature**: 012-backend-frontend-layout

## 1. Backend

```bash
dotnet restore backend/MonexUp.sln
dotnet build backend/MonexUp.sln          # 0 erros
dotnet test backend/MonexUp.UnitTests     # mesmo resultado de antes
dotnet ef migrations list --project backend/MonexUp.Infra --startup-project backend/MonexUp.API
```

## 2. Frontend

```bash
cd frontend
npm ci
npm run build                             # sem erros
npm start                                 # dev server sobe
```

## 3. Docker local (WSL)

```powershell
wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build
wsl --cd /mnt/c/repos/MonexUp -e docker compose ps
```

Esperado:
- `monexup-api` em `localhost:5000` (`/swagger/index.html` → 200)
- `monexup-app` em `localhost:3000` (`/` → 200)
- `monexup-postgres` healthy, **mesmos dados** de antes (volume `monexup_postgres_data` reaproveitado):
  ```powershell
  wsl -e docker exec monexup-postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB" -Atc "select count(*) from monexup_networks"'
  ```

## 4. Varredura de caminhos antigos

```bash
git grep -nE 'monexup-app|(^|[^/])MonexUp\.(API|Application|Domain|DTO|Infra|BackgroundService|UnitTests|ApiTests)/' \
  -- ':!specs/00*' ':!specs/010-*' ':!specs/011-*' ':!docs/superpowers/plans/' ':!specs/012-*'
```

Esperado: nenhuma ocorrência (exceto nomes de container/imagem `monexup-app`, que permanecem).

## 5. Histórico preservado

```bash
git log --follow --oneline -- backend/MonexUp.API/Program.cs | tail -3   # mostra commits antigos
git log --follow --oneline -- frontend/src/App.tsx | tail -3
```

## Migração de clones existentes

Depois de `git pull` com o novo layout:

```bash
# Arquivos não versionados não são movidos pelo git:
mv monexup-app/.env frontend/.env                     # obrigatório
mv monexup-app/node_modules frontend/node_modules     # opcional (evita reinstalar)
rm -rf monexup-app                                    # pasta que sobrou
rm -rf MonexUp.*/bin MonexUp.*/obj                    # restos de build na raiz, se existirem
```

No Visual Studio / Rider, abrir `backend/MonexUp.sln` (a `.sln` da raiz não existe mais).

## Baseline (antes da movimentação, 2026-12-12)

- `dotnet build MonexUp.sln`: 0 erros
- `dotnet test MonexUp.UnitTests`: 193 aprovados, 2 ignorados, 0 falhas (195 total)
- `npm run build` (monexup-app): sucesso
- `select count(*) from monexup_networks`: 218
