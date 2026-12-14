# MonexUp — Copilot Instructions

MonexUp is a multi-level marketing (MMN) platform: donation/subscription management, PIX/boleto/card payments through an external payment provider (not Stripe, despite older docs), and multi-level commission tracking. Monorepo: **.NET 8.0** backend + **React 18/TypeScript** frontend. Authentication is MonexUp's own (JWT Bearer, users in `monexup_users`); there are no git submodules.

## Build, test, run

```bash
# Backend
dotnet restore backend/MonexUp.sln
dotnet build backend/MonexUp.sln
dotnet run --project backend/MonexUp.API/MonexUp.API.csproj
dotnet run --project backend/MonexUp.BackgroundService/MonexUp.BackgroundService.csproj

# Unit tests (MonexUp.UnitTests) — filter to a single class/method with --filter
dotnet test backend/MonexUp.UnitTests/MonexUp.UnitTests.csproj
dotnet test backend/MonexUp.UnitTests/MonexUp.UnitTests.csproj --filter "FullyQualifiedName~OrderServiceTests"
dotnet test backend/MonexUp.UnitTests/MonexUp.UnitTests.csproj --filter "FullyQualifiedName~OrderServiceTests.SomeSpecificTest"

# API integration tests (MonexUp.ApiTests) — xUnit + Flurl.Http + FluentAssertions against a running API
dotnet test backend/MonexUp.ApiTests/MonexUp.ApiTests.csproj

# EF Core migrations (single database monexup_db; chain collapsed into one InitialCreate — DB is created from scratch)
dotnet ef migrations add <Name> --project backend/MonexUp.Infra --startup-project backend/MonexUp.API
dotnet ef database update --project backend/MonexUp.Infra --startup-project backend/MonexUp.API

# Frontend
cd frontend
npm install
npm start                 # dev server on :3000
npm run build              # production build
npm test -- --testPathPattern=<File>   # run a single Jest test file
```

Note: `dotnet` CLI commands may be blocked in some sandboxed shells ("Permission denied") — if so, state that and rely on code review/tests the user can run.

## Architecture

DDD layered architecture with Factory/Repository pattern:

```
MonexUp.API                  → ASP.NET Core Web API (controllers, JWT Bearer auth)
  └─ MonexUp.Application      → DI/IoC wiring (Initializer.cs), ConfigurationParam
       ├─ MonexUp.Domain       → business logic: Services, Entities, Factory (domain factories), Core
       │    └─ MonexUp.DTO     → DTOs, enums (referenced by Domain and API)
       └─ MonexUp.Infra        → EF Core DbContext + repositories (namespace is `DB.Infra`, NOT `MonexUp.Infra`)
            └─ MonexUp.Infra.Interfaces → infra-facing interfaces (repositories, app services)

MonexUp.BackgroundService     → hosted service for scheduled jobs (NCrontab)
MonexUp.UnitTests             → xUnit + Moq + EF Core InMemory, mirrors Domain/Infra structure (Services/, Factories/, Repository/, Utils/)
MonexUp.ApiTests              → xUnit + Flurl.Http + FluentAssertions, hits a running API end-to-end (Controllers/, Fixtures/, Helpers/)

frontend/                  → React 18 + TypeScript (Vite), see structure below
```

File storage uses S3 (`IS3AppService`, `S3` section; DigitalOcean Spaces in every environment; local Docker writes to folder `monexup-dev`) and email uses MailerSend (`IMailerSendAppService`, `MailerSend` section). Slugs and document validation are local helpers. zTools was removed (spec 014).

**Factory pattern:** every domain entity has an `I<Entity>DomainFactory` interface (`backend/MonexUp.Domain/Factory/`, e.g. `OrderDomainFactory`, `NetworkDomainFactory`). Models are created/updated by passing a factory into model methods rather than models calling repositories directly.

**DI registration:** all repositories, services, and factories are registered in `backend/MonexUp.Application/Initializer.cs::Configure()`. `MonexUp.API` uses scoped lifetimes (`AddDbContext`); `MonexUp.BackgroundService` uses transient lifetimes with `AddDbContextFactory` — keep this scoped/transient distinction in mind when adding new registrations.

**Auth:** MonexUp's own JWT (skill `dotnet-auth`). Endpoints: `POST /Auth/register` (201), `POST /Auth/login`, `GET /Auth/me`, `PUT /User/update`, `POST /User/changePassword` (204), `GET /User/getBySlug/{slug}` (public). JWT Bearer HS256 valid for 90 days, wired by `Initializer.AddAuthenticationMonexUp` from the `Jwt` section (`Secret` ≥ 32 bytes, fail-fast; `Issuer`/`Audience` = `monexup`; `ExpirationDays` = 90). Register/login are rate-limited (10 req/min per IP) and an account is locked for 15 min after 5 wrong passwords. No password-recovery-by-email in this version. The logged user always comes from the `sub` claim (`HttpContext.GetUserSession()` / `User.GetUserId()`), never from body/query.

**Payments:** one MonexUp account at an external payment provider (PIX, boleto, credit card; one-off or recurring). Customers pay on the public page `/pay/{code}` (`PayController`); members create charges via `ChargeController`; provider notices arrive at `POST /webhooks/payments` (`PaymentWebhookController`, header `asaas-access-token`) and are always verified at the provider before marking paid; a worker reconciles every 10 min. Secrets `MONEXUP_PAYMENT_API_KEY` → `Asaas__ApiKey` and `MONEXUP_PAYMENT_WEBHOOK_TOKEN` → `Asaas__WebhookToken`; without the key payments are off (503 `payments_unavailable`). The provider must never appear in the UI, emails, API responses or frontend bundle; the frontend never calls the provider directly. Details: `docs/PAYMENTS.md`.

**Configuration:** all secrets/config come through `IConfiguration` from `appsettings.{Environment}.json` (`Development` locally, `Docker` in containers) — never use `Environment.GetEnvironmentVariable()` directly in application code. In Docker, `docker-compose.yml` supplies env vars using `__` as the section separator, which ASP.NET Core maps into the configuration hierarchy.

**Database:** PostgreSQL via EF Core 9.x/Npgsql, lazy-loading proxies enabled. Context: `backend/MonexUp.Infra/Context/MonexUpContext.cs` (namespace `DB.Infra.Context`). Key entities: Users (`monexup_users`), Networks, UserNetworks (junction), Orders, OrderItems, Invoices, InvoiceFees, Withdrawals, UserProfiles.

### Products / store (removed)

There is no product store in MonexUp: product catalog, storefront, product pages and product checkout were removed. Orders, invoices and commissions history is kept (items shown by product code). Billing ("Cobranças") remains (see Payments). A future sales API will replace the store — do not add product CRUD or checkout code here.

### Dedalo integration (templates/CMS)

Templates/CMS are owned by the separate **Dedalo** project — do not add template/CMS code here. Frontend `packages/template` calls Dedalo's REST API directly (`VITE_DEDALO_API_URL`, header `X-Tenant-Id: monexup`). Details: `docs/DEDALO_INTEGRATION.md`.

### Frontend structure (`frontend/src/`)

- `Business/` domain logic, `Contexts/` React contexts, `Services/` API clients, `DTO/` TypeScript types, `Infra/` HTTP infra, `Pages/`, `Components/`.
- Auth: own session in `localStorage` key `mnx.auth` (`{ token, expiresAt, user }`); a 401 clears the session and redirects to `/login`. Payments use the public page `/pay/{code}` served by the MonexUp API (no provider library or direct provider calls).
- i18n via `i18next`, translations in `public/locales/{pt,en,es,fr}/translation.json`.
- UI: Tailwind CSS 4 + shadcn/ui-style components (`src/Components/ui/`, Radix UI) + FontAwesome. Mobile builds via Capacitor 7 (Android).
- Env vars must be prefixed `VITE_` and read via `import.meta.env` (e.g. `VITE_DEDALO_API_URL`).

## Conventions

- **No empty catch blocks.** `catch { }` / `catch (Exception) { }` with no side effect is forbidden in any layer. If best-effort, catch the specific exception type and log via `ILogger` (e.g. `_logger.LogWarning(ex, "context...")`); otherwise let it bubble up.
- **API response DTOs use Portuguese field names**, e.g. `sucesso` (bool success flag) and `mensagemErro` (error message) via `[JsonPropertyName(...)]` in the existing controllers (the new payment controllers return plain JSON and `{ code, message }` errors). Follow this naming for new API result DTOs. Domain code/comments frequently mix Portuguese and English.
- **External projects (Dedalo) are not edited from this repo.** If one needs a change, tell the user to make it upstream.
- **Every commit uses the `fix:` prefix** (optional scope, e.g. `fix(api): ...`), even if another prefix is requested (GitVersion, ContinuousDelivery mode). Minor/major bumps only come from a manual `vX.Y.0` tag. `version-tag.yml` tags `v{version}` on push to `main`; `create-release.yml` creates a GitHub Release for every new version tag.
- **Docker runs inside WSL2** (no Docker Desktop): prefix with `wsl`, e.g. `wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build`. Never run `docker compose down -v` or remove volumes without asking. Local containers: `monexup-postgres` (5432, `monexup_db` only), `monexup-api` (5000), `monexup-app` (3000).
