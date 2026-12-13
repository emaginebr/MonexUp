# Research — 013 Autenticação própria no lugar do NAuth

Levantamento feito no código em 2026-12-13 (branch `013-replace-nauth-auth`).

## Inventário do NAuth hoje

| Onde | Uso |
|---|---|
| `backend/MonexUp.Application/Initializer.cs` | `services.Configure<NAuthSetting>`, `AddNAuth()`, esquema `"NAuth"` com `NAuthHandler` |
| Controllers (Billing, Image, Network, Order, ProductLink, Profile) | `IUserClient.GetUserInSession(HttpContext)` (~50 usos) → só lê `UserId`; `GetBySlugAsync` (vendedor) em Network e Order |
| Domain (Billing, Network, Order, Profile, Subscription, ProxyPay services) | `IUserClient.GetByIdAsync(id, token)` (15), `GetByEmailAsync` (convite), `UpdateAsync` (grava telefone/CPF no checkout); lê `Name`, `Email`, `Phones`, `IdDocument`, `IsAdmin` |
| DTOs | `NAuth.DTO.User.UserInfo` dentro de `UserNetworkInfo.User`, `OrderInfo.User/Seller`, `PixPaymentRequest` |
| Testes | `Mock<IUserClient>` em 8 suítes unitárias; ApiTests autenticam no NAuth |
| Config/infra | seção `NAuth` nos appsettings; `NAuth__*` no compose; `nauth_db` criado por `docker/init-databases.sh` |
| Frontend | `nauth-react` 0.7.1: `NAuthProvider`, `useAuth`, `useNAuth`, `LoginForm`, `UserEditForm`, `ChangePasswordForm`, `ForgotPasswordForm`, `ResetPasswordForm`; `src/styles/nauth-overrides.scss`; token em `localStorage` (`nauth_token` / `nauth.token`) |

O token do usuário também é repassado ao **Lofn** (frontend direto + `LofnStoreClient`) e ao
**ProxyPay** (`InsertStoreAsync`, `GetMyStoreAsync`, `SetAbacatePayApiKeyAsync`,
`GetHasAbacatePayApiKeyAsync`). Ambos validam com NAuth. Cobrança PIX/faturas usam `clientId` da
rede, não o token do usuário → continuam funcionando.

## Decisões

### R1 — Padrão de autenticação
- **Decision**: skill `dotnet-auth` integral: JWT HS256, `Jwt:Secret` ≥ 32 bytes (fail-fast),
  expiração 90 dias, `MapInboundClaims = false`, claims `sub`/`email`/`name`/`jti` + `role=admin`
  quando administrador, `PasswordHasher` (PBKDF2) com rehash, sem refresh token.
- **Rationale**: exigência da constitution (Skills Obrigatórias) e do usuário.
- **Alternatives**: ASP.NET Core Identity completo (tabelas e UI demais para o escopo); manter NAuth
  (proibido).

### R2 — Rotas
- **Decision**: seguir o padrão existente `[Route("[controller]")]`: `AuthController` em `/Auth/*`
  e `UserController` em `/User/*` (sem prefixo `api/`).
- **Rationale**: skill §0 "siga o que já existe"; o frontend já chama `/Network`, `/Order` etc.
- **Alternatives**: `api/auth` do exemplo da skill (inconsistente com o resto da API).

### R3 — Usuário logado nos controllers
- **Decision**: `ClaimsPrincipalExtensions.GetUserId()` (claim `sub`); `[Authorize]` mantido; o bloco
  `if (session == null) return Unauthorized()` sai. Verificações de administrador continuam lendo
  `IsAdmin` da conta no banco (fonte da verdade), e o token também leva `role=admin` para
  `[Authorize(Roles = "admin")]` onde fizer sentido.
- **Rationale**: elimina `IUserClient` sem mudar regras; userId nunca vem do body/query.

### R4 — Busca de usuários no Domain
- **Decision**: `IUserService` (Domain) com `GetById`, `GetByEmail`, `GetBySlug`, `Update`,
  `ChangePassword`, sobre `IUserRepository` (Infra). Substitui `IUserClient.GetByIdAsync(id, token)`
  e similares; o parâmetro `token` deixa de ser necessário para buscar usuário.
- **Rationale**: mesma responsabilidade, agora local; padrão Factory/Repository do projeto.

### R5 — DTO `UserInfo`
- **Decision**: `MonexUp.DTO/User/UserInfo.cs` próprio (`userId`, `name`, `slug`, `email`, `phone`,
  `idDocument`, `isAdmin`, `imageUrl` sempre `null`). Telefone vira campo único (`Phone`) no lugar
  da lista `Phones`; `ProxyPayService`/`SubscriptionService` ajustados.
- **Rationale**: o cadastro escolhido tem um telefone; manter `imageUrl` (nulo) evita quebrar
  componentes do frontend/template que já tratam ausência de foto.
- **Alternatives**: manter `Phones` como lista (complexidade sem uso).

### R6 — Bloqueio de tentativas (SC-005, FR-011)
- **Decision**: por conta — colunas `failed_login_count` e `lockout_until`; 5 falhas seguidas →
  bloqueio de 15 min; sucesso zera o contador. Durante o bloqueio o login responde com a **mesma
  mensagem genérica** (não revela existência da conta). Complemento por IP: rate limiter nativo do
  .NET 8 (`AddRateLimiter`, janela fixa 10 req/min por IP) só em `POST /Auth/login` e
  `POST /Auth/register`.
- **Rationale**: atende SC-005 sem dependência nova; o limite por IP impede varrer várias contas.
- **Alternatives**: só rate limit por IP (não atende "mesma conta"); CAPTCHA (fora do escopo).

### R7 — Slug do usuário (FR-010)
- **Decision**: gerado no cadastro com `SlugHelper.GerarSlug(nome)` e sufixo numérico até ficar
  único (mesmo algoritmo do `NetworkService.GenerateSlug`); editável em `/User/update`, validado
  contra `^[a-z0-9]+(-[a-z0-9]+)*$`, 3–60 caracteres e unicidade.
- **Rationale**: reaproveita o helper existente; atende a decisão "slug editável".

### R8 — Lofn/ProxyPay com token do usuário (FR-015)
- **Decision**: o código continua repassando o bearer do usuário (agora o JWT do MonexUp). Quando o
  serviço externo responder 401/403, os clients (`LofnStoreClient`, `ProxyPayClient`) lançam
  `ExternalAuthUnavailableException`; os controllers convertem em **503** com mensagem
  "Integração temporariamente indisponível". No frontend, a tela de produtos mostra o erro do
  `lofn-react` sem quebrar o resto.
- **Rationale**: menor mudança; quando a spec de integração vier (credencial de serviço ou token
  compatível), basta trocar a credencial no client.
- **Alternatives**: remover as chamadas (perde o ponto de reativação); desabilitar telas por flag
  (configuração extra sem ganho).

### R9 — Banco do zero
- **Decision**: apagar o volume local (`docker compose down -v` só do MonexUp, com confirmação) e o
  banco de produção recriado manualmente pelo usuário; schema aplicado com
  `dotnet ef database update` a partir de migrations. Nova migration `AddUsers`. **Antes**, validar
  que a cadeia de migrations existente reproduz o modelo atual num banco vazio
  (`dotnet ef migrations has-pending-model-changes`; se houver diferença, ela entra na mesma
  migration). `nauth_db` deixa de ser criado.
- **Rationale**: hoje `__EFMigrationsHistory` está vazio (schema veio de SQL manual); recriar é a
  chance de voltar a ter migrations como fonte da verdade.
- **Alternatives**: SQL manual em `backend/scripts/` (mantém o problema de histórico vazio).

### R10 — Chaves estrangeiras para usuários
- **Decision**: **não** adicionar FKs das colunas `user_id`/`seller_id` existentes para
  `monexup_users` nesta feature.
- **Rationale**: hoje não há FK (usuário era externo); adicionar muda comportamento de exclusão e
  amplia o risco. Pode virar spec própria.

### R11 — Foto de perfil
- **Decision**: fora de escopo. `POST /Image/uploadImageUser` é removido (só servia para o NAuth);
  `uploadImageNetwork` permanece.

### R12 — Frontend
- **Decision**: remover `nauth-react` e `nauth-overrides.scss`; reescrever `UserService`/
  `UserBusiness`/`AuthBusiness`/`AuthProvider`/`UserProvider` sobre `/Auth` e `/User` (skill
  `react-architecture`); páginas Login, Nova conta, Editar conta e Trocar senha **em Tailwind**
  (constitution: tela nova não usa Bootstrap/MUI), textos via i18next em pt/en/es/fr, alertas com
  `sonner`. Sessão em `localStorage` (`mnx.auth` = `{ token, expiresAt }`); 401 limpa a sessão e
  leva a `/login`. Rotas `recovery-password` e `reset-password` mostram aviso de indisponível;
  links "esqueci minha senha" saem.
- **Rationale**: FR-012/013/014 e constitution.

### R13 — Configuração e ambiente
- **Decision**: seção `Jwt` em todos os `appsettings*.json` (secret só em Development);
  `Jwt__Secret: ${JWT_SECRET}` no compose e no prod; `JWT_SECRET` em `.env.example`,
  `.env.prod.example` e no `deploy-prod.yml` (GitHub Secret). Removidos `NAuth__*`,
  `NAUTH_*`, `REACT_APP_NAUTH_API_URL` e a criação do `nauth_db`.

### R14 — Testes
- **Decision**: trocar `Mock<IUserClient>` por `Mock<IUserService>` nas suítes existentes; novos
  testes de `JwtTokenAppService`, `PasswordHashAppService`, `AuthService` (mensagem genérica,
  bloqueio, email duplicado, slug único) e `UserService` (slug inválido/duplicado, troca de senha);
  ApiTests passam a se registrar/logar via `/Auth`. Meta: contagem ≥ 193 aprovados.

## R9a — Migrations colapsadas (desvio na implementação)

- **Fato**: `dotnet ef database update` em banco vazio falhou na `20260504172626_LofnProductsMigration`
  (`SqlState 2BP01: cannot drop sequence invoice_commission_commission_id_seq because other objects depend on it`):
  a migration derruba sequences antes de trocar o default das colunas que as usam.
- **Decisão** (confirmada pelo usuário): apagar as 6 migrations + snapshot e gerar uma única
  `InitialCreate` a partir do modelo atual (inclui `monexup_users`). Como o banco é recriado do zero
  (FR-017), não há histórico a preservar.
- **Validação**: aplicada em banco temporário vazio — 10 tabelas `monexup_*` + índices
  `ux_monexup_users_email` / `ux_monexup_users_slug`.
- **Impacto**: produção também precisa de banco novo (já previsto no spec).
