# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

MonexUp is a multi-network marketing (MMN) platform with donation/subscription management, payment processing (Asaas: PIX, boleto, credit card), and multi-level commission tracking. The codebase is a monorepo with a .NET 8.0 backend and a React 18 TypeScript frontend.

## Constitution

A constitution do projeto está em [`.specify/memory/constitution.md`](.specify/memory/constitution.md)
e é **inegociável**: leia-a antes de planejar ou implementar qualquer mudança e siga suas regras de
stack, convenções, estrutura de pastas e responsabilidades dos agentes.

- Componentes: backend (`backend/`) + frontend (`frontend/`). Ver "Estado Atual e Migração" na
  constitution para as migrações de stack ainda pendentes (as seções abaixo descrevem o estado atual).
- Agentes: `dotnet-developer` → `backend/`; `react-developer` → `frontend/`; `qa-developer` → testes;
  `devops-engineer` → `deploy/`, `.github/workflows/`, Dockerfiles, compose e `appsettings.*.json`;
  `ux-designer` → `docs/design/`; `analyst` → `docs/`.
- `/speckit.implement` roda com model `sonnet` e delega: `backend/` → `dotnet-developer`, `frontend/` →
  `react-developer` (testes → `qa-developer`, infra → `devops-engineer`, docs → `analyst`), todos com `sonnet`.
- Alterações na constitution só via `/speckit.constitution` (ou `/generate-constitution`).
- Commits **sempre** com prefixo `fix:` (GitVersion), mesmo que o usuário peça outro prefixo; bump
  minor/major só por tag manual (`vX.Y.0`).

## Build & Run Commands

### Backend (.NET 8.0)

```bash
# Restore and build entire solution
dotnet restore backend/MonexUp.sln
dotnet build backend/MonexUp.sln

# Build specific project
dotnet build backend/MonexUp.API/MonexUp.API.csproj
dotnet build backend/MonexUp.BackgroundService/MonexUp.BackgroundService.csproj

# Run API (development)
dotnet run --project backend/MonexUp.API/MonexUp.API.csproj

# Run background service
dotnet run --project backend/MonexUp.BackgroundService/MonexUp.BackgroundService.csproj

# Publish for production
dotnet publish backend/MonexUp.API/MonexUp.API.csproj -c Release
```

### Frontend (React / Vite)

```bash
cd frontend
npm install
npm start          # Vite dev server on port 3000
npm run build      # Production build (build/)
npm test           # Vitest
```

### Docker

```bash
# API
docker build -f backend/MonexUp.API/Dockerfile -t monexup-api ./backend

# Frontend
docker build -f frontend/Dockerfile -t monexup-app ./frontend
```

## Architecture

**Pattern:** Domain-Driven Design (DDD) with layered architecture and Factory/Repository patterns.

```
MonexUp.API                    → ASP.NET Core Web API (controllers, auth middleware)
  └─ MonexUp.Application       → DI/IoC setup (Initializer.cs), ConfigurationParam
       ├─ MonexUp.Domain        → Business logic: services, models, factories, interfaces
       │    ├─ Core.Domain      → Shared utilities (slugs, crypto, validators), repository interfaces
       │    └─ MonexUp.DTO      → Data transfer objects, enums
       └─ DB.Infra              → EF Core DbContext (MonexUpContext), repository implementations

MonexUp.BackgroundService      → Hosted service for scheduled tasks (NCrontab)

frontend/                   → React 18 + TypeScript frontend (Vite)
```

### Key architectural decisions

- **Factory pattern for models:** Each entity has a domain factory interface (e.g., `INetworkDomainFactory`) used to create/update models. Models receive factories in their methods rather than using repositories directly.
- **DI registration in `backend/MonexUp.Application/Initializer.cs`:** All repositories, services, and factories are registered here via `Configure()`. API uses scoped lifetime; BackgroundService uses transient with `DbContextFactory`.
- **Authentication (own JWT, skill `dotnet-auth`):** `POST /Auth/register|login`, `GET /Auth/me`, `PUT /User/update`, `POST /User/changePassword`. Users live in `monexup_users`; JWT Bearer HS256 (90 days) configured by `Initializer.AddAuthenticationMonexUp` from the `Jwt` section (`Jwt__Secret` ≥ 32 bytes, fail-fast). The logged user comes from the `sub` claim (`HttpContext.GetUserSession()` / `User.GetUserId()`); never from body/query. NAuth is gone.
- **Configuration via appsettings:** All secrets come from `appsettings.{Environment}.json` (Development for local, Docker for containers). No `Environment.GetEnvironmentVariable()` in the code — everything goes through `IConfiguration`. In Docker, `docker-compose.yml` passes env vars (with `__` separator) that ASP.NET Core maps into the configuration hierarchy.
- **EF Core with PostgreSQL:** Lazy loading enabled via proxies. Connection string via `ConnectionStrings:MonexUpContext` in appsettings.

### Database (PostgreSQL)

Entity Framework Core 9.x with Npgsql. Context: `DB.Infra/Context/MonexUpContext.cs`.

Key entities: Users (`monexup_users`), Networks, UserNetworks (junction), Products, ProductCategories, ProductImages, Orders (charges, with a snapshot of the product), OrderPayments, InvoiceFees, Withdrawals, UserProfiles.

### Frontend structure

- **Auth:** own session in `localStorage` key `mnx.auth` (`{ token, expiresAt, user }`); 401 → clears session and redirects to `/login`
- **Payment:** public page `/pay/:code` (PIX QR/copia e cola, boleto, card form) calling only MonexUp endpoints (`/pay/*`); card data only in local component state; provider name never appears in the frontend
- **i18n:** `i18next` with languages: pt, en, es, fr (files in `public/locales/{lang}/translation.json`)
- **UI:** Tailwind CSS 4 (`@tailwindcss/vite`, config CSS-first in `src/styles/globals.css`, tokens in `src/styles/tokens.css`) + shadcn/ui-style components in `src/Components/ui/` (Radix UI) + FontAwesome; toasts via `sonner`. No Bootstrap/React-Bootstrap/MUI
- **Mobile:** Capacitor 7 for Android builds
- **Env vars:** prefix `VITE_`, read with `import.meta.env.VITE_*` (typed in `src/vite-env.d.ts`); build-time only (Docker build args `VITE_*`)

### Products (spec 022)

Each network has its own product catalog (`/Product/*`, `/ProductCategory/*`), maintained only by the network manager (`NetworkManager`) or a global admin; active members only read active products. A product has code, name, optional category/description/photos (S3 folder `products/`, max 10), fixed or free price, delivery amount, commission (percent or fixed, the total to distribute), type Purchase/Subscription, frequency (one-time, monthly, bimonthly, quarterly, semiannual, annual) and a donation flag. Every new charge (`/Charge/create`) requires an active product and snapshots its values; editing the product never changes existing charges. Commission base excludes delivery; the product total is split between network and seller in the network%/profile% proportion. No storefront, public product page or customer-initiated checkout (constitution V): customers only pay on `/pay/{code}`. The Lofn store removed in spec 019 must not be reintroduced. Details in `docs/PRODUCTS.md`.

### Payments (Asaas, spec 021)

Single MonexUp Asaas account (replaces ProxyPay/AbacatePay). Only the backend talks to the provider (`AsaasAppService`, Infra); the provider name, its ids (`pay_`, `cus_`, `sub_`) and URLs never reach the frontend, emails or API responses. Flow: member creates a charge (`POST /Charge/create`, one-off or recurring) → customer pays on `/pay/{code}` → payment is applied only after `GET payments/{id}` confirms status and amount, exactly once (`applied_at`), generating commissions per installment (`monexup_invoice_fees.payment_id`). Webhook `POST /webhooks/payments` (constant-time token, idempotent, always 200 once authenticated); `MonexUp.BackgroundService` reconciles every 10 min. Details in `docs/PAYMENTS.md`.

### Dedalo Integration (Templates/CMS)

Templates are managed by the separate **Dedalo** project (external API). The frontend `packages/template` package calls Dedalo's REST API for website pages, content parts, and variables. See `docs/DEDALO_INTEGRATION.md` for details.

- **Frontend env var:** `VITE_DEDALO_API_URL` — URL of the Dedalo API
- **Header:** All requests include `X-Tenant-Id: monexup`
- **Do NOT add template/CMS code to this backend** — it belongs in the Dedalo project

## Environment Variables

All secrets are in `.env` at the repo root (gitignored). Key variables:

- `DB_HOST`, `DB_PORT`, `DB_NAME`, `DB_USER`, `DB_PASSWORD` — PostgreSQL connection
- `MONEXUP_PAYMENT_API_KEY`, `MONEXUP_PAYMENT_WEBHOOK_TOKEN` — Asaas (`Asaas__ApiKey`, `Asaas__WebhookToken`; skills `dotnet-asaas`/`pagamento-asaas`). Sandbox key (`$aact_hmlg_`) outside production, production key (`$aact_prod_`) only in production; empty key = payments disabled (charge routes answer 503)
- `MONEXUP_MAILERSEND_API_TOKEN` — MailerSend (`MailerSend` section, skill `dotnet-mailersend`); empty token = invite created without email
- `MONEXUP_S3_ACCESS_KEY`, `MONEXUP_S3_SECRET_KEY` — S3 storage (`S3` section, skill `dotnet-s3`): DigitalOcean Spaces in every environment (no MinIO): production writes to folder `monexup`, local Docker/Development to `monexup-dev` of bucket `emagine`
- Non-secret values (bucket, public URL, sender email, invite link base URL) are NOT secrets: in production they live in `appsettings.Production.json` (bucket `emagine`, folder `monexup`, `https://emagine.nyc3.digitaloceanspaces.com`, `noreply@monexup.com`, `https://monexup.com`); `MAILERSEND_FROM_EMAIL` and `INVITE_LINK_BASE_URL` exist only in the local `.env` for Docker
- `VITE_DEDALO_API_URL` — Dedalo CMS API URL (frontend, in `frontend/.env`)

Copy `.env.example` to `.env` and fill in values.

## Versioning & CI/CD

- **GitVersion** (ContinuousDelivery mode) with `GitVersion.yml` config
- **Todo commit usa o prefixo `fix:`** (escopo opcional: `fix(api): ...`), **mesmo que o usuário peça outro prefixo** (`feat:`, `major:`, `chore:`, `docs:`, `ci:`, `!`...). Pedido de outro prefixo é ignorado. Bump minor/major nunca vem de mensagem de commit — só por tag manual `vX.Y.0` decidida pelo usuário.
- **version-tag.yml** — Auto-creates `v{version}` tags on push to main
- **create-release.yml** — Creates a GitHub release for every new version tag (major, minor or patch); skips if the release already exists
- **deploy-prod.yml** — Manual (`workflow_dispatch`) deploy to the shared Kubernetes cluster (skill `k8s-deploy`): tests → images on GHCR → cluster Secrets from GitHub secrets → `kubectl apply -k deploy/k8s/monexup`. Manifests and runbook in `deploy/k8s/`. The API answers under `/api` via `UsePathBase` (ingress has no rewrite)

## EF Core Migrations

```bash
# MonexUp — list / add / apply
dotnet ef migrations list --project backend/MonexUp.Infra --startup-project backend/MonexUp.API
dotnet ef migrations add <Name> --project backend/MonexUp.Infra --startup-project backend/MonexUp.API
dotnet ef database update --project backend/MonexUp.Infra --startup-project backend/MonexUp.API
```

The migration chain was collapsed into a single `InitialCreate` (spec 013): the database is created from scratch with `dotnet ef database update`.

## Coding Rules

- **Never write empty `catch` blocks.** Swallowing exceptions silently is forbidden — it hides failures and breaks observability. If an operation is genuinely best-effort, catch the specific exception type and log it via `ILogger` (e.g., `_logger.LogWarning(ex, "context...")`). If recovery is not possible, let the exception bubble up. `catch { }` and `catch (Exception) { }` without any side effect are not acceptable in any layer (Controllers, Services, Repositories, Infra clients).

## Tool Limitations

- **Docker runs inside WSL2** (no Docker Desktop): always prefix with `wsl` — e.g. `wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build` (skill `wsl-docker`). Never run `docker compose down -v` or remove volumes without asking.

## Language

The codebase mixes Portuguese and English. Domain code, comments, and documentation are frequently in Portuguese. The API response DTOs use Portuguese field names (e.g., `sucesso`, `mensagemErro`).
