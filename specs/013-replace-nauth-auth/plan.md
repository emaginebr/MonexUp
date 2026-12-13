# Implementation Plan: Autenticação própria no lugar do NAuth

**Branch**: `013-replace-nauth-auth` | **Date**: 2026-12-13 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `specs/013-replace-nauth-auth/spec.md`

## Summary

Substituir o NAuth (pacote NuGet `NAuth` 0.5.8 no backend e `nauth-react` 0.7.1 no frontend) por
autenticação própria no padrão da skill `dotnet-auth`: tabela `monexup_users`, JWT HS256 de 90 dias,
senha PBKDF2, bloqueio após 5 falhas, slug público editável. `IUserClient` some do Domain e dos
controllers (trocado por `IUserService` + claim `sub`). Frontend ganha telas próprias em Tailwind
(login, nova conta, editar conta, trocar senha). Banco recriado do zero via migrations. Lofn/ProxyPay
com token do usuário ficam indisponíveis com 503 controlado (decisão do usuário).

## Technical Context

**Language/Version**: C# / .NET 8.0 (backend); TypeScript + React 18, Vite 5 (frontend)
**Primary Dependencies**: novos — `System.IdentityModel.Tokens.Jwt` 8.x,
`Microsoft.Extensions.Identity.Core` 8.x (Infra), `Microsoft.AspNetCore.Authentication.JwtBearer`
8.x (Application); removidos — `NAuth`, `nauth-react`
**Storage**: PostgreSQL (EF Core 9 + Npgsql) — nova tabela `monexup_users`; banco recriado
**Testing**: xUnit + Moq (`MonexUp.UnitTests`), `MonexUp.ApiTests` (Flurl); frontend `npm run build`
**Target Platform**: API Linux container; SPA servida por nginx
**Project Type**: web (backend + frontend)
**Performance Goals**: login/cadastro < 1 s p95 local (hash PBKDF2 padrão)
**Constraints**: nenhum log de senha/token; secret ≥ 32 bytes só por env; userId só da claim `sub`
**Scale/Scope**: ~6 controllers, ~7 services e 8 suítes de teste tocados; 5 páginas frontend

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Princípio / regra | Status |
|---|---|
| I. Skills Obrigatórias — autenticação via `dotnet-auth`; entidades via `dotnet-architecture`; frontend via `react-architecture` | ✅ |
| II. Regras Gerais — sem `catch` vazio, secrets fora do git, commits `fix:` | ✅ |
| III. Estrutura `backend/` + `frontend/` | ✅ |
| IV. Agentes — `dotnet-developer` (backend), `react-developer` (frontend), `devops-engineer` (compose, `.env*`, `appsettings.*.json`, workflow), `qa-developer` (testes), `analyst` (docs) | ✅ |
| V. Integrações externas — sem código de produto/CMS; ProxyPay nunca chamado pelo frontend | ✅ (nada muda nisso) |
| Backend — EF Core único ORM, snake_case com prefixo `monexup_`, DTOs camelCase com `sucesso/mensagem/erros` | ✅ |
| Frontend — telas novas em Tailwind (sem Bootstrap/MUI), i18n pt/en/es/fr, token em `localStorage`, `Authorization: Bearer` | ✅ |
| Frontend — `VITE_` para variáveis novas | ✅ nenhuma variável nova; `REACT_APP_NAUTH_API_URL` removida |
| Legado não pode ampliar não-conformidade | ✅ reduz (remove NAuth) |

**Desvio justificado**: Lofn/ProxyPay ficam parcialmente indisponíveis (FR-015) — decisão explícita
do usuário; registrar `TODO(auth-integracoes)` na constitution no lugar de `TODO(auth)`.

Pós-design: ✅ sem novas violações.

## Project Structure

### Documentation (this feature)

```text
specs/013-replace-nauth-auth/
├── plan.md, research.md, data-model.md, quickstart.md
├── contracts/auth-api.md
└── tasks.md            # /speckit.tasks
```

### Source Code (repository root)

```text
backend/
├── MonexUp.DTO/          Auth/{RegisterInfo,LoginInfo,AuthResult}.cs, User/{UserInfo,UserUpdateInfo,ChangePasswordInfo}.cs, Settings/JwtSettings.cs
├── MonexUp.Domain/       Entities/{UserModel,IUserModel}, Factory/UserDomainFactory, Services/{AuthService,UserService}(+Interfaces), Exceptions/ExternalAuthUnavailableException
├── MonexUp.Infra.Interfaces/  Repository/IUserRepository, AppServices/{IJwtTokenAppService,IPasswordHashAppService}
├── MonexUp.Infra/        Context/{User entity + mapping}, Repository/UserRepository, AppServices/{JwtTokenAppService,PasswordHashAppService}, Migrations/*_AddUsers
├── MonexUp.Application/  Initializer.cs (remove NAuth; AddAuthenticationMonexUp; rate limiter)
├── MonexUp.API/          Controllers/{AuthController,UserController}, Extensions/ClaimsPrincipalExtensions, demais controllers sem IUserClient, appsettings*.json (seção Jwt)
├── MonexUp.BackgroundService/  appsettings (sem NAuth)
├── MonexUp.UnitTests/    mocks IUserService + novos testes de auth
└── MonexUp.ApiTests/     fixture registra/loga via /Auth

frontend/src/
├── Services/Impl/UserService.tsx, Business/Impl/{AuthBusiness,UserBusiness}.tsx
├── Contexts/Auth/*, Contexts/User/*, DTO/Domain/UserInfo.tsx
├── Pages/{LoginPage,NewAccountPage?,EditAccountPage,PasswordPage,RecoveryPage,ResetPasswordPage}
├── Infra/Impl/HttpClient.tsx (401 → limpa sessão → /login)
├── App.tsx (sem NAuthProvider; lofnConfig.getToken lê mnx.auth)
└── public/locales/{pt,en,es,fr}/translation.json

docker-compose.yml, docker-compose-prod.yml, .env.example, .env.prod.example,
docker/init-databases.sh, .github/workflows/deploy-prod.yml
```

**Structure Decision**: web app no layout `backend/` + `frontend/` da constitution; camadas do
`dotnet-architecture` com o padrão Factory/Repository existente.

## Execution Order

1. **Banco e domínio** — entidade `monexup_users`, repository, `UserService`, `AuthService`,
   AppServices JWT/hash, migration `AddUsers` (validar cadeia de migrations em banco vazio — R9).
2. **API** — `AuthController`, `UserController`, `ClaimsPrincipalExtensions`, troca de
   `IUserClient` em todos os controllers e services, `UserInfo` próprio, 503 para Lofn/ProxyPay,
   remoção de `uploadImageUser`, rate limiter, Swagger Bearer, remoção do pacote `NAuth`.
3. **Testes backend** — adaptar suítes e criar testes de auth; ApiTests via `/Auth`.
4. **Ambiente** — appsettings, compose dev/prod, `.env*.example`, `init-databases.sh`,
   `deploy-prod.yml` (`JWT_SECRET`), recriar banco local (com confirmação).
5. **Frontend** — remover `nauth-react`; serviços/contexts; páginas Tailwind; i18n; 401 → login.
6. **Docs** — CLAUDE.md, README, `docs/`, constitution (`TODO(auth)` → `TODO(auth-integracoes)`).

## Complexity Tracking

Sem violações que exijam justificativa além do desvio Lofn/ProxyPay registrado acima.
