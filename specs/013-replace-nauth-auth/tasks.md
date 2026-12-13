# Tasks: Autenticação própria no lugar do NAuth

**Input**: `specs/013-replace-nauth-auth/` — plan.md, spec.md, research.md, data-model.md,
contracts/auth-api.md, quickstart.md
**Tests**: incluídos — FR-018/SC-006 exigem suíte adaptada e a skill `dotnet-auth` §11 lista testes
obrigatórios.
**Commits**: sempre `fix(<escopo>): ...` (constitution II). Só commitar quando o usuário pedir.
**Agentes**: `dotnet-developer` (backend/), `react-developer` (frontend/), `devops-engineer`
(compose, `.env*`, `appsettings.*.json`, workflows, `docker/`), `qa-developer` (testes),
`analyst` (docs/, README).

## Format: `[ID] [P?] [Story] Description`

---

## Phase 1: Setup

- [X] T001 Confirmar árvore limpa na branch `013-replace-nauth-auth` (`git status`); registrar baseline em `specs/013-replace-nauth-auth/quickstart.md` (`dotnet test backend/MonexUp.UnitTests`: aprovados/ignorados; `npm run build` em `frontend/`: OK)
- [X] T002 [P] Adicionar pacotes `System.IdentityModel.Tokens.Jwt` 8.x e `Microsoft.Extensions.Identity.Core` 8.x em `backend/MonexUp.Infra/MonexUp.Infra.csproj` e `Microsoft.AspNetCore.Authentication.JwtBearer` 8.x em `backend/MonexUp.Application/MonexUp.Application.csproj` (não remover `NAuth` ainda)
- [X] T003 [P] Validar a cadeia de migrations em banco vazio (research R9): criar banco temporário `monexup_mig_check` no Postgres local (`wsl -e docker exec monexup-postgres createdb ...`), rodar `dotnet ef database update --project backend/MonexUp.Infra --startup-project backend/MonexUp.API` com `ConnectionStrings__MonexUpContext` apontando para ele, comparar tabelas/colunas com o banco atual (`\d monexup_*`), dropar o banco temporário; anotar divergências em `specs/013-replace-nauth-auth/research.md` §R9

---

## Phase 2: Foundational (bloqueia todas as histórias)

**Objetivo**: conta própria (`monexup_users`), JWT e `IUserService` existindo lado a lado com o NAuth.

- [X] T004 [P] Criar `backend/MonexUp.DTO/Settings/JwtSettings.cs` (Secret, Issuer=`monexup`, Audience=`monexup`, ExpirationDays=90, constantes `DEFAULT_EXPIRATION_DAYS`/`MIN_SECRET_BYTES`=32) conforme skill `dotnet-auth` §2
- [X] T005 [P] Criar `backend/MonexUp.DTO/User/UserInfo.cs` (userId, name, slug, email, phone, idDocument, isAdmin, imageUrl=null; camelCase via `[JsonPropertyName]`; sem senha/hash) e `backend/MonexUp.DTO/User/UserPublicInfo.cs` (userId, name, slug, imageUrl)
- [X] T006 [P] Criar `backend/MonexUp.DTO/Auth/RegisterInfo.cs`, `LoginInfo.cs`, `AuthResult.cs` (token, expiresAt, user) e `backend/MonexUp.DTO/User/UserUpdateInfo.cs`, `ChangePasswordInfo.cs` conforme `contracts/auth-api.md`
- [X] T007 Criar entidade EF `backend/MonexUp.Infra/Context/User.cs` e mapear em `backend/MonexUp.Infra/Context/MonexUpContext.cs` como `monexup_users` (colunas snake_case de `data-model.md`; índices únicos `email` e `slug`; `password_hash varchar(260)`; `created_at`/`updated_at` UTC)
- [X] T008 Gerar migration `AddUsers` em `backend/MonexUp.Infra/Migrations/` (`dotnet ef migrations add AddUsers --project backend/MonexUp.Infra --startup-project backend/MonexUp.API`) e revisar o SQL gerado (só cria `monexup_users`) — **Desvio**: a cadeia antiga falhava em banco vazio (2BP01 na `LofnProductsMigration`); migrations colapsadas numa única `InitialCreate` (research R9a).
- [X] T009 [P] Criar `backend/MonexUp.Domain/Entities/Interfaces/IUserModel.cs` + `backend/MonexUp.Domain/Entities/UserModel.cs` (campos de `data-model.md`; métodos com factory no padrão de `NetworkModel`: `GetById`, `GetByEmail`, `GetBySlug`, `ExistEmail`, `ExistSlug`, `Insert`, `Update`) e `backend/MonexUp.Domain/Factory/Interfaces/IUserDomainFactory.cs` + `backend/MonexUp.Domain/Factory/UserDomainFactory.cs`
- [X] T010 [P] Criar `backend/MonexUp.Infra.Interfaces/Repository/IUserRepository.cs` e `backend/MonexUp.Infra/Repository/UserRepository.cs` (padrão de `NetworkRepository.cs`; busca por email normalizado)
- [X] T011 [P] Criar `backend/MonexUp.Infra.Interfaces/AppServices/IJwtTokenAppService.cs` e `IPasswordHashAppService.cs` + implementações `backend/MonexUp.Infra/AppServices/JwtTokenAppService.cs` e `PasswordHashAppService.cs` (código da skill `dotnet-auth` §3–4; roles `["admin"]` quando `IsAdmin`)
- [X] T012 Criar `backend/MonexUp.Domain/Services/Interfaces/IUserService.cs` + `backend/MonexUp.Domain/Services/UserService.cs`: `GetByIdAsync`, `GetByEmailAsync` (normalizado; `null` se não existir), `GetBySlugAsync`, `GenerateSlug(name)` (reusa `SlugHelper.GerarSlug` + sufixo numérico, como `NetworkService.GenerateSlug`), `ToInfo`/`ToPublicInfo`
- [X] T013 Criar `backend/MonexUp.Domain/Exceptions/ExternalAuthUnavailableException.cs` (operações Lofn/ProxyPay com token do usuário — FR-015)
- [X] T014 Registrar no `backend/MonexUp.Application/Initializer.cs`: `UserRepository`, `UserDomainFactory`, `UserService`, AppServices JWT/hash e método `AddAuthenticationMonexUp(configuration)` (validação fail-fast de secret ≥ 32 bytes e `ExpirationDays > 0`, `AddJwtBearer` com `MapInboundClaims=false`, `NameClaimType="name"`, `RoleClaimType="role"`, HS256, `ClockSkew` 1 min) — ainda **não** ligar como esquema padrão (NAuth segue ativo até T030)
- [X] T015 [P] Adicionar seção `"Jwt"` em `backend/MonexUp.API/appsettings.json`, `appsettings.Docker.json`, `appsettings.Production.json` (`Secret: ""`) e `appsettings.Development.json` (secret de dev ≥ 32 bytes) — mesma seção nos `appsettings*.json` de `backend/MonexUp.BackgroundService/`
- [X] T016 Criar `backend/MonexUp.API/Extensions/ClaimsPrincipalExtensions.cs` (`GetUserId()` via claim `sub` → `UnauthorizedException`; `IsAdmin()` via role `admin`) e garantir mapeamento de exceções → status (Unauthorized 401, Conflict 409, validação 400, `ExternalAuthUnavailableException` 503) no ponto de tratamento de erro da API (`backend/MonexUp.API/Program.cs` ou base de controller)
- [X] T017 `dotnet build backend/MonexUp.sln` — 0 erros

**Checkpoint**: domínio de usuário e JWT compilando; nada exposto ainda.

---

## Phase 3: User Story 1 — Visitante cria conta e entra (P1) 🎯 MVP

**Objetivo**: cadastro, login, logout e sessão expirada funcionando de ponta a ponta.
**Teste independente**: `quickstart.md` §2 (curl register/login/me/401) + §3 itens 1–2.

### Testes (US1)

- [X] T018 [P] [US1] Testes em `backend/MonexUp.UnitTests/Services/AuthServiceTests.cs`: cadastro ok; email duplicado (case/espaço) → conflito; senha fora da política → validação; login inválido → mesma mensagem para email inexistente/senha errada/bloqueado; 5 falhas → bloqueio 15 min; sucesso zera contador; slug gerado com sufixo em nome repetido
- [X] T019 [P] [US1] Testes em `backend/MonexUp.UnitTests/Infra/JwtTokenAppServiceTests.cs` e `PasswordHashAppServiceTests.cs` (claims `sub`/`email`/`name`/`role`, `exp == expiresAt`, 90 dias padrão; hash ≠ senha, verifica certa/errada, dois hashes diferem)

### Implementação (US1)

- [X] T020 [P] [US1] Criar validators FluentValidation `backend/MonexUp.Domain/Validators/RegisterInfoValidator.cs` e `LoginInfoValidator.cs` (nome obrigatório; email válido; telefone só dígitos 10–11; CPF/CNPJ com dígito verificador válido; senha ≥ 8 com letra e número) e registrar no `Initializer.cs`
- [X] T021 [US1] Criar `backend/MonexUp.Domain/Services/Interfaces/IAuthService.cs` + `backend/MonexUp.Domain/Services/AuthService.cs` (`RegisterAsync`, `LoginAsync` com bloqueio 5/15 min e rehash, `GetMeAsync`) conforme skill `dotnet-auth` §5 e research R4
- [X] T022 [US1] Criar `backend/MonexUp.API/Controllers/AuthController.cs` (`[Route("Auth")]`, `[Authorize]` na classe, `register`/`login` `[AllowAnonymous]` com rate limiter por IP, `me` autenticado) conforme `contracts/auth-api.md`
- [X] T023 [US1] Configurar rate limiter fixo por IP (10 req/min) para `/Auth/register` e `/Auth/login` em `backend/MonexUp.Application/Initializer.cs` + `app.UseRateLimiter()` em `backend/MonexUp.API/Program.cs`; Swagger com esquema Bearer
- [X] T024 [P] [US1] Frontend: reescrever `frontend/src/Services/Impl/UserService.tsx` + `frontend/src/Services/Interfaces/IUserService.tsx` para `/Auth/register`, `/Auth/login`, `/Auth/me` na API do MonexUp (sem `REACT_APP_NAUTH_API_URL`); `frontend/src/DTO/Domain/UserInfo.tsx` com os campos de `contracts/auth-api.md`
- [X] T025 [US1] Frontend: `frontend/src/Business/Impl/AuthBusiness.tsx` guarda sessão `{ token, expiresAt, user }` em `localStorage` chave `mnx.auth` (remove `nauth_token`/`nauth.token`); `frontend/src/Contexts/Auth/AuthProvider.tsx` e `frontend/src/Contexts/User/UserProvider.tsx` sem `nauth-react` (login, logout, cadastro, `me`)
- [X] T026 [US1] Frontend: `frontend/src/Infra/Impl/HttpClient.tsx` (e `Infra/Interface/IHttpClient.tsx`) envia `Authorization: Bearer` do `mnx.auth` e, em 401, limpa a sessão e redireciona para `/login`; sessão com `expiresAt` vencido é descartada ao abrir o app
- [X] T027 [P] [US1] Frontend: reescrever `frontend/src/Pages/LoginPage/index.tsx` e `frontend/src/Pages/NewAccountPage/index.tsx` em Tailwind (sem `LoginForm`/`nauth-react`), com validação no cliente espelhando T020 e mensagens via i18n
- [X] T028 [P] [US1] Adicionar chaves i18n de login/cadastro/erros em `frontend/public/locales/{pt,en,es,fr}/translation.json`
- [X] T029 [US1] `frontend/src/App.tsx`: remover `NAuthProvider` e `import 'nauth-react/styles'`; `lofnConfig.getToken` lê o token de `mnx.auth`
- [X] T030 [US1] Tornar JWT o esquema padrão: `AddAuthenticationMonexUp` como `DefaultScheme` em `backend/MonexUp.Application/Initializer.cs`, `UseAuthentication()` antes de `UseAuthorization()` em `backend/MonexUp.API/Program.cs`; remover `AddNAuth*`/`NAuthSetting` do Initializer
- [X] T031 [US1] Validar US1: `dotnet build`, `dotnet test --filter AuthService|JwtToken|PasswordHash`, `npm run build`; executar `quickstart.md` §2 contra API local (banco com a migration `AddUsers` aplicada)

**Checkpoint**: conta nova consegue entrar; restante do sistema ainda usa `IUserClient` (quebrado em runtime até US2).

---

## Phase 4: User Story 2 — Regras de negócio com o usuário logado (P1)

**Objetivo**: zero `IUserClient` no backend; redes, convites, hierarquia, pedidos, extrato, PIX e
admin funcionando com a conta própria; Lofn/ProxyPay com token → 503.
**Teste independente**: `quickstart.md` §4.

### Testes (US2)

- [X] T032 [P] [US2] Adaptar mocks `IUserClient` → `IUserService` (e `UserInfo` próprio) em `backend/MonexUp.UnitTests/Services/NetworkServiceTests.cs`, `NetworkServiceHierarchyTests.cs`, `NetworkServiceInviteTests.cs`, `NetworkServiceInviteListTests.cs`
- [X] T033 [P] [US2] Adaptar `backend/MonexUp.UnitTests/Services/BillingServiceTests.cs`, `BillingServiceCommissionTests.cs`, `OrderServiceTests.cs`, `ProfileServiceTests.cs`; adicionar teste: operação Lofn/ProxyPay com token recusado → `ExternalAuthUnavailableException`

### Implementação (US2)

- [X] T034 [US2] Trocar referências `NAuth.DTO.User.UserInfo` pelo `UserInfo` próprio em `backend/MonexUp.DTO/Network/UserNetworkInfo.cs`, `backend/MonexUp.DTO/Order/OrderInfo.cs`, `backend/MonexUp.DTO/Payment/PixPaymentRequest.cs`
- [X] T035 [US2] `backend/MonexUp.Domain/Services/NetworkService.cs`: `IUserClient` → `IUserService` (`GetByIdAsync`, `GetByEmailAsync` retorna `null` em vez de exceção para convite sem conta, `IsAdmin` da conta)
- [X] T036 [P] [US2] `backend/MonexUp.Domain/Services/OrderService.cs`, `BillingService.cs`, `ProfileService.cs`: `IUserClient` → `IUserService`
- [X] T037 [US2] `backend/MonexUp.Domain/Services/SubscriptionService.cs` e `ProxyPayService.cs`: dados do cliente PIX (nome, email, telefone, CPF/CNPJ) da conta própria; quando documento/telefone mudam, atualizar a conta via `IUserService` (substitui `_userClient.UpdateAsync`); assinatura `IProxyPayService` sem tipos NAuth (`backend/MonexUp.Domain/Services/Interfaces/IProxyPayService.cs`)
- [X] T038 [US2] FR-015: em `backend/MonexUp.Infra/AppServices/ProxyPayClient.cs` e `LofnStoreClient.cs`, resposta 401/403 nas chamadas com token do usuário → `ExternalAuthUnavailableException` (log `LogWarning` sem token); `backend/MonexUp.Infra.Interfaces/AppServices/IProxyPayClient.cs` sem tipos NAuth — **Implementado** como bloqueio explícito no Domain (`ProxyPayService.UserTokenIntegrationEnabled = false` → `ExternalAuthUnavailableException` antes da chamada) em vez de mapear 401/403 do cliente HTTP; criar/editar rede não provisiona loja enquanto desligado.
- [X] T039 [US2] Controllers `backend/MonexUp.API/Controllers/NetworkController.cs`, `OrderController.cs`, `BillingController.cs`, `ProfileController.cs`, `ProductLinkController.cs`: `_userClient.GetUserInSession(HttpContext)` → `User.GetUserId()` / `User.IsAdmin()`; `GetBySlugAsync` → `IUserService`; token repassado a Lofn/ProxyPay lido do header `Authorization`
- [X] T040 [US2] `backend/MonexUp.API/Controllers/ImageController.cs`: remover `uploadImageUser` (FR fora de escopo) e trocar `IUserClient` em `uploadImageNetwork` por `User.GetUserId()`
- [X] T041 [US2] Remover `PackageReference NAuth` de todos os `.csproj` em `backend/` e qualquer `using NAuth*`; `dotnet build backend/MonexUp.sln` 0 erros e `git grep -n "IUserClient\|NAuth" -- backend/` vazio
- [X] T042 [US2] Frontend: páginas que usavam `nauth-react` para dados de usuário — `frontend/src/Pages/HomePage/index.tsx`, `SellerAddPage/index.tsx`, `UserSearchPage/index.tsx`, `VendorProductPage/index.tsx`, `BillingPaymentCompletedPage/index.tsx` e `frontend/src/Services/Impl/NetworkService.tsx` — passam a usar `UserContext` próprio / `UserInfo` próprio; link público do vendedor via `GET /User/getBySlug/{slug}`
- [X] T043 [US2] Frontend: tela de administração de produtos (`/admin/products`) e ações de loja/chave AbacatePay mostram mensagem i18n "integração temporariamente indisponível" ao receber 503 (chaves em `frontend/public/locales/{pt,en,es,fr}/translation.json`)
- [X] T044 [US2] Validar US2: `dotnet test backend/MonexUp.UnitTests` (todos verdes, contagem ≥ baseline T001) + `quickstart.md` §4 contra ambiente local

**Checkpoint**: backend sem NAuth; fluxos de negócio funcionando.

---

## Phase 5: User Story 3 — Usuário gerencia a própria conta (P2)

**Objetivo**: editar nome/apelido/telefone/CPF-CNPJ, trocar senha; recuperação indisponível.
**Teste independente**: `quickstart.md` §3 itens 3–5.

### Testes (US3)

- [X] T045 [P] [US3] Testes em `backend/MonexUp.UnitTests/Services/UserServiceTests.cs`: update ok; slug em uso → conflito; slug inválido → validação; trocar senha com atual errada → erro; com certa → login com a nova

### Implementação (US3)

- [X] T046 [US3] `UserService.UpdateAsync(userId, UserUpdateInfo)` e `ChangePasswordAsync(userId, ChangePasswordInfo)` em `backend/MonexUp.Domain/Services/UserService.cs` + validators `UserUpdateInfoValidator.cs` (slug `^[a-z0-9-]{3,64}$`, único) e `ChangePasswordInfoValidator.cs` em `backend/MonexUp.Domain/Validators/`
- [X] T047 [US3] Criar `backend/MonexUp.API/Controllers/UserController.cs` (`[Authorize]`; `PUT update`, `POST changePassword` sempre com `User.GetUserId()`; `GET getBySlug/{slug}` `[AllowAnonymous]` retornando `UserPublicInfo`) conforme `contracts/auth-api.md`
- [X] T048 [P] [US3] Frontend: `frontend/src/Pages/EditAccountPage/index.tsx` em Tailwind (nome, apelido, telefone, CPF/CNPJ; email só leitura; erro de apelido em uso) e `frontend/src/Pages/PasswordPage/index.tsx` (senha atual + nova)
- [X] T049 [P] [US3] Frontend: `frontend/src/Pages/RecoveryPage/index.tsx` e `frontend/src/Pages/ResetPasswordPage/index.tsx` mostram aviso i18n de recurso indisponível com link para o login; remover `sendRecoveryEmail`/`changePasswordUsingHash` de `frontend/src/DTO/Contexts/IUserProvider.tsx`, `frontend/src/Business/Interfaces/IUserBusiness.tsx` e `frontend/src/Business/Impl/UserBusiness.tsx`
- [X] T050 [P] [US3] Chaves i18n de conta/senha/recuperação indisponível em `frontend/public/locales/{pt,en,es,fr}/translation.json`
- [X] T051 [US3] Validar US3: `dotnet test --filter UserService`, `npm run build`, `quickstart.md` §3 itens 3–5 e 7

---

## Phase 6: User Story 4 — Ambiente sobe sem o NAuth (P2)

**Objetivo**: nenhuma dependência/config/serviço/banco do NAuth; banco recriado do zero.
**Teste independente**: `quickstart.md` §1 e §5.

- [X] T052 [P] [US4] Remover `nauth-react` de `frontend/package.json` (`npm uninstall nauth-react`, atualiza `package-lock.json`), apagar `frontend/src/styles/nauth-overrides.scss` e seu import, remover `REACT_APP_NAUTH_API_URL` de `frontend/src/vite-env.d.ts` e dos `frontend/.env*` versionados — `lofn-react@0.2.x` ainda importa `useAuth` de `nauth-react`: alias no `vite.config.ts` → `src/Infra/Compat/lofnAuthCompat.ts` (token de `mnx.auth`) até o `lofn-react` remover a dependência.
- [X] T053 [P] [US4] `docker-compose.yml` e `docker-compose-prod.yml`: remover variáveis `NAuth__*`/`NAUTH_*` e build arg `REACT_APP_NAUTH_API_URL`; adicionar `Jwt__Secret: ${JWT_SECRET}` (e `Jwt__ExpirationDays` opcional) na API e BackgroundService
- [X] T054 [P] [US4] `.env.example` e `.env.prod.example`: remover `NAUTH_*`, adicionar `JWT_SECRET=` com instrução `openssl rand -base64 48`; atualizar `.env` e `.env.prod` locais (não versionados) com um secret gerado
- [X] T055 [P] [US4] `docker/init-databases.sh`: remover criação de `nauth_db` (fica só `monexup_db`) — arquivo removido (só criava `nauth_db`) e o mount saiu do `docker-compose.yml`.
- [X] T056 [P] [US4] `.github/workflows/deploy-prod.yml`: remover secrets `NAUTH_*` do `.env.prod` gerado e adicionar `JWT_SECRET=${{ secrets.JWT_SECRET }}` — já usava `MONEXUP_JWT_SECRET`; só o mapeamento no compose mudou para `Jwt__Secret`.
- [X] T057 [US4] ApiTests: `backend/MonexUp.ApiTests/Helpers/TestDataHelper.cs`, `Fixtures/*` e `Controllers/NetworkControllerTests.cs`, `OrderControllerTests.cs` passam a cadastrar/logar via `POST /Auth/register|login`; `backend/MonexUp.ApiTests/appsettings.Test.json` sem NAuth
- [X] T058 [US4] **Pedir confirmação ao usuário** e recriar o banco local: `wsl --cd /mnt/c/repos/MonexUp -e docker compose down -v`, `up -d postgres`, `dotnet ef database update --project backend/MonexUp.Infra --startup-project backend/MonexUp.API`; conferir todas as tabelas `monexup_*` + `__EFMigrationsHistory` e ausência de `nauth_db`
- [X] T059 [US4] `wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build`; executar `quickstart.md` §2–§4 completo; `docker compose --env-file .env.prod -f docker-compose-prod.yml config -q` e build da imagem de produção
- [ ] T060 [US4] Varredura: `git grep -niE "nauth" -- ':!specs/' ':!docs/superpowers/' ':!.claude/'` vazio (SC-003) — **Parcial**: restam menções históricas (constitution/CLAUDE.md), comentários dos ApiTests, scripts SQL legados em `backend/` (superados pela `InitialCreate`), `docs/design/*` (ux-designer) e o alias `nauth-react` do `lofn-react` em `vite.config.ts`/`package-lock.json`.

---

## Phase 7: Polish & Cross-Cutting

- [X] T061 [P] Docs: `CLAUDE.md` (seção NAuth → autenticação própria; remover seção Submodules e "Docker NOT accessible" desatualizados; env vars `JWT_SECRET`), `README.md`, `.github/copilot-instructions.md` e `docs/` que citam NAuth (via agente `analyst`)
- [X] T062 [P] Constitution `.specify/memory/constitution.md`: trocar `TODO(auth)` por `TODO(auth-integracoes)` (Lofn/ProxyPay com token próprio do MonexUp ou credencial de serviço), versão 2.1.2, Sync Impact Report
- [X] T063 Verificar SC-004: buscar a senha de teste em texto puro no banco (`select * from monexup_users`), nos logs da API (`docker compose logs monexup-api`) e nas respostas de `/Auth/*` — nenhuma ocorrência
- [X] T064 Rodar suíte completa `dotnet test backend/MonexUp.UnitTests` + `npm run build` final; marcar tarefas `[X]` neste arquivo; preparar nota de PR: banco recriado, novo secret `JWT_SECRET` obrigatório no GitHub e em produção, Lofn/ProxyPay parcialmente indisponíveis até spec própria

---

## Dependencies & Execution Order

- **Setup (T001–T003)** → **Foundational (T004–T017)** → histórias.
- **US1 (T018–T031)** depende da Foundational. T030 liga o JWT como padrão — a partir dele os
  endpoints antigos que usam `IUserClient` quebram em runtime até a US2.
- **US2 (T032–T044)** depende da US1 (precisa do JWT como esquema padrão e do `UserInfo` próprio).
  Recomendado fazer US1+US2 em sequência antes de qualquer deploy.
- **US3 (T045–T051)** depende da Foundational e da US1; independente da US2 (pode rodar em paralelo
  com ela, arquivos distintos exceto i18n — serializar T050 com T043).
- **US4 (T052–T060)** depende de US1–US3 (só remove o NAuth quando nada mais o usa).
- **Polish (T061–T064)** por último.

### Parallel Opportunities

- Setup: T002 ∥ T003.
- Foundational: T004 ∥ T005 ∥ T006; depois T009 ∥ T010 ∥ T011; T015 a qualquer momento.
- US1: T018 ∥ T019 ∥ T020; frontend T024 ∥ T027 ∥ T028 enquanto backend faz T021–T023.
- US2: T032 ∥ T033 (testes); T036 em paralelo com T035; T042/T043 (frontend) em paralelo com T035–T041.
- US3: T045 ∥ T048 ∥ T049 ∥ T050.
- US4: T052 ∥ T053 ∥ T054 ∥ T055 ∥ T056.
- Polish: T061 ∥ T062.

```text
# Exemplo US1 (dois agentes)
dotnet-developer: T020 → T021 → T022 → T023 → T030
react-developer:  T024 → T025 → T026 → T027 → T029   (T028 em paralelo)
qa-developer:     T018, T019
```

## Implementation Strategy

1. **MVP = Phases 1–4 (Setup + Foundational + US1 + US2)**: login próprio e regras de negócio sem
   NAuth. Não fazer deploy antes da US2 (T030 quebra endpoints até a US2 terminar).
2. **Incremento 2 = US3**: gestão da conta.
3. **Incremento 3 = US4 + Polish**: limpeza total do NAuth, banco recriado, docs e constitution.
4. Commits sugeridos (todos `fix:`): `fix(auth): adiciona conta e jwt proprios` (Phase 2+US1
   backend), `fix(auth): remove nauth das regras de negocio` (US2), `fix(app): telas de conta sem
   nauth-react` (frontend), `fix(infra): remove nauth do ambiente` (US4), `fix(docs): ...` (Polish).
