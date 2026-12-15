<!--
Sync Impact Report
- Version change: 2.3.0 → 2.4.0 (MINOR — 2026-12-14)
- Modified: V. Integrações Externas — proibição de catálogo substituída pelo cadastro de produtos e
  categorias por rede (spec 022); vitrine/loja pública e checkout iniciado pelo cliente seguem proibidos.
- Resolved: TODO(api-vendas) — catálogo próprio por rede.
- Templates: nenhum template afetado ✅; CLAUDE.md ⚠ atualizar seção "Virtual store" na implementação.
- Deferred TODOs: nenhum.

- Version change: 2.2.2 → 2.3.0 (MINOR — 2026-12-14)
- Modified: V. Integrações Externas — ProxyPay/AbacatePay substituídos pelo Asaas (spec 021):
  conta única do MonexUp, só o backend fala com o provedor, provedor invisível ao usuário.
- Modified: Deploy — worker `monexup-worker` (conciliação de pagamentos) passa a ter deploy no cluster.
- Resolved: TODO(auth-integracoes) — o ProxyPay saiu do projeto.
- Templates: nenhum template afetado ✅.
- Deferred TODOs: TODO(api-vendas).

- Version change: 2.2.1 → 2.2.2 (PATCH — 2026-12-14)
- Resolved: TODO(vite) — frontend em Vite 6.x (Vitest 3.x) (spec 020).
- Templates: nenhum template afetado ✅.
- Deferred TODOs: TODO(auth-integracoes), TODO(api-vendas).

- Version change: 2.2.0 → 2.2.1 (PATCH — 2026-12-14)
- Modified: IV. Responsabilidades dos Agentes — regra explícita para o `/speckit.implement`: tarefas
  de `backend/` com o `dotnet-developer`, de `frontend/` com o `react-developer` (demais pastas com o
  agente dono), comando e agentes disparados por ele com o model `sonnet`.
- Templates: `.claude/commands/speckit.implement.md` ✅ (model sonnet + delegação por agente).
- Deferred TODOs: TODO(auth-integracoes), TODO(api-vendas), TODO(vite).

- Version change: 2.1.5 → 2.2.0 (MINOR — 2026-12-14)
- Modified: V. Integrações Externas — Lofn removido (spec 019); só Dedalo e ProxyPay. Nova regra:
  MonexUp não tem catálogo/loja de produtos (itens de pedido guardam só o código do produto).
- Modified: Variáveis de Ambiente (frontend) — `VITE_LOFN_API_URL` removida.
- Modified: TODO(auth-integracoes) passa a citar só o ProxyPay.
- Added: TODO(api-vendas) — venda de produtos via API futura, a definir.
- Templates: plan/spec/tasks-template sem referência ao Lofn ✅; CLAUDE.md ✅ atualizado.
- Deferred TODOs: TODO(auth-integracoes), TODO(api-vendas), TODO(vite).

- Version change: 2.1.4 → 2.1.5 (PATCH — 2026-12-13)
- Resolved: TODO(frontend-ui) — frontend só com Tailwind CSS 4 (sem Bootstrap/React-Bootstrap/MUI);
  TODO(frontend-env) — variáveis `VITE_*` via `import.meta.env`, sem mapeamento no `vite.config.ts`
  (spec 018)
- Templates: ✅ sem mudança
- Previous amendment:
- Version change: 2.1.3 → 2.1.4 (PATCH — 2026-12-13)
- Resolved: TODO(deploy) — deploy via SSH + docker compose removido; produção no cluster Kubernetes
  (skill `k8s-deploy`, `deploy/k8s/`, `.github/workflows/deploy-prod.yml`)
- Modified: seção de deploy — imagens publicadas hoje (`monexup-api`, `monexup-web`), worker sem
  deploy (observação), API sob `/api` via `UsePathBase`
- Templates: ✅ sem mudança
- Previous amendment:
- Version change: 2.1.2 → 2.1.3 (PATCH — 2026-12-13)
- Resolved: TODO(ztools) — zTools removido do backend (spec 014): storage pela skill `dotnet-s3`
  (DigitalOcean Spaces em produção, MinIO local), email pela skill `dotnet-mailersend`; slugs e
  validação de documento são helpers locais
- Modified: V. Integrações Externas — regra explícita de zTools legado/proibido
- Templates: ✅ sem mudança
- Previous amendment:
- Version change: 2.1.1 → 2.1.2 (PATCH — 2026-12-13)
- Resolved: TODO(auth) — NAuth substituído pela autenticação JWT própria (`dotnet-auth`, spec 013)
- Added: TODO(auth-integracoes) — Lofn/ProxyPay ainda dependem do token do NAuth
- Templates: ✅ sem mudança
- Previous amendment:
- Version change: 2.1.0 → 2.1.1 (PATCH — 2026-12-13)
- Resolved: TODO(estrutura) — backend em `backend/` e frontend em `frontend/` (spec 012)
- Templates: ✅ sem mudança
- Previous amendment:
- Version change: 2.0.0 → 2.1.0 (MINOR — regra de commits endurecida, 2026-12-12)
- Modified principles: II. Regras Gerais — commits SEMPRE com prefixo `fix:`, mesmo que o usuário
  peça outro; bump minor/major só por tag manual
- Templates: ✅ plan/spec/tasks sem mudança; ✅ CLAUDE.md atualizado
- Previous amendment:
- Version change: 1.0.0 → 2.0.0 (MAJOR — princípios redefinidos)
- Modified principles:
  - I. Arquitetura em Camadas (DDD) → I. Skills Obrigatórias (dotnet-architecture, dotnet-auth,
    react-architecture, k8s-deploy) + seção Backend
  - II. Frontend em Camadas (React) → seção Frontend (Vite 6 + Tailwind 4 + VITE_, sem Bootstrap/MUI/CRA)
  - III. Delegação a Projetos Externos → V. Integrações Externas (Lofn, Dedalo, ProxyPay);
    NAuth e zTools deixam de ser padrão (legado, migração obrigatória)
  - IV. Configuração e Secrets → II. Regras Gerais + Backend/Frontend › Variáveis de Ambiente
    (REACT_APP_ → VITE_)
  - V. Internacionalização → Frontend › Stack (pt, en, es, fr mantidos)
  - VI. Banco de Dados e Migrations → Backend › Banco de Dados (convenções snake_case/prefixo monexup_)
  - VII. Registro de Dependências → coberto pela skill dotnet-architecture / react-architecture
- Added sections: III. Estrutura do Repositório (backend/ + frontend/), IV. Responsabilidades dos
  Agentes, Backend, Frontend, Infraestrutura e Deploy (Kubernetes emagine), Estado Atual e Migração
- Removed sections: Stack Tecnológico, Convenções de Desenvolvimento (absorvidas em Backend/Frontend);
  regra "Docker NÃO acessível" substituída por "Docker só via WSL2 (wsl-docker)"
- Templates:
  - ✅ .specify/templates/plan-template.md — Constitution Check é preenchido por plano; sem mudança
  - ✅ .specify/templates/spec-template.md — sem referência a princípios; sem mudança
  - ✅ .specify/templates/tasks-template.md — já prevê layout backend/ + frontend/; sem mudança
  - ⚠ CLAUDE.md — referenciar a constitution e alinhar stack (via /generate-constitution)
- Deferred TODOs: estrutura, auth, vite
  (ver seção "Estado Atual e Migração")
-->
# MonexUp Constitution

> Padrões obrigatórios de stack tecnológica, convenções de código, arquitetura, estrutura de pastas e
> responsabilidades dos agentes que devem ser seguidos por todos os contribuidores (pessoas e agentes).

MonexUp é uma plataforma de marketing multinível (MMN) com gestão de redes, pedidos, comissões
multinível, saques e pagamentos (PIX, boleto e cartão via Asaas). Componentes: **backend** (API .NET + worker
em segundo plano) e **frontend** (aplicação web React, empacotada também para Android via Capacitor).

---

## Core Principles

### I. Skills Obrigatórias

Para implementação de novas entidades e funcionalidades, as seguintes skills **DEVEM** ser utilizadas:

| Skill | Quando usar | Invocação |
|---|---|---|
| **dotnet-architecture** | Criar/modificar entidades, services, repositories, DTOs, migrations, DI no backend | `/dotnet-architecture` |
| **dotnet-auth** | Criar/alterar autenticação de usuários (JWT Bearer, cadastro, login, `me`, hash de senha, roles) no backend | `/dotnet-auth` |
| **react-architecture** | Criar Types, Service, Context, Hook e registrar Provider no frontend | `/react-architecture` |
| **k8s-deploy** | Configurar e operar o deploy no cluster Kubernetes | `/k8s-deploy` |

**NÃO** reimplemente esses padrões manualmente — siga as skills.

### II. Regras Gerais

- **Docker** roda apenas dentro do WSL2 (skill `wsl-docker`) — **NÃO** existe `docker` no Windows;
  não tente executá-lo diretamente no PowerShell/Git Bash.
- **Secrets** (connection strings, tokens, chaves) **NUNCA** entram no Git, em logs ou no código
  cliente (frontend/mobile).
- **Versionamento** com GitVersion (`GitVersion.yml` + workflows `version-tag.yml` e
  `create-release.yml`, gerados pela skill `gitversion`).
- **Commits** usam **sempre** o prefixo **`fix:`** (patch), sem exceção — **mesmo que o usuário
  peça outro prefixo** (`feat:`, `major:`, `breaking:`, `chore:`, `docs:`, `ci:`, `!` etc.). Pedidos
  de outro prefixo são ignorados e o commit sai com `fix:`. Escopo opcional: `fix(api): ...`.
  Bump de minor/major não é feito por mensagem de commit: é decidido pelo usuário e feito à mão com
  a tag `vX.Y.0` correspondente. Só commitar/push quando solicitado.
- **Documentação** em `docs/` (pt-BR por padrão, sufixo `.pt-BR.md`), mantida pelo agente `analyst`.
- Cada agente só altera as pastas sob sua responsabilidade (seção **Responsabilidades dos Agentes**).

### III. Estrutura do Repositório

O projeto é dividido em componentes, **cada um na sua pasta**. Nenhum código de um componente pode
ficar fora da sua pasta, e a raiz contém só arquivos de repositório, documentação e infraestrutura.

```text
/
├── backend/              # API .NET + BackgroundService + testes (dotnet-developer / qa-developer)
├── frontend/             # aplicação web React + Capacitor Android (react-developer)
├── docs/                 # documentação (analyst)
├── deploy/k8s/           # manifestos Kubernetes (devops-engineer)
└── .github/workflows/    # pipelines (devops-engineer)
```

- Os contratos entre componentes (DTOs ↔ types TypeScript) DEVEM usar os mesmos nomes de
  propriedades em camelCase no JSON.
- Cada componente tem build, testes e Dockerfile próprios dentro da sua pasta.

### IV. Responsabilidades dos Agentes

Toda tarefa DEVE ser executada pelo agente responsável. Um agente que receber uma tarefa fora do seu
escopo DEVE declarar que ela está fora do escopo, indicar o agente responsável e parar.

| Agente | Responsabilidade | Pastas |
|---|---|---|
| `analyst` | Documentação, README, diagramas Mermaid; especificações e análise de requisitos | `docs/`, `README.md` |
| `ux-designer` | Direção visual, design tokens, mockups HTML/CSS, specs de componentes, ícones/banners — **nunca** código `.tsx` | `docs/design/` |
| `dotnet-developer` | API .NET: Clean Architecture, EF Core, migrations, validação, autenticação JWT (`dotnet-auth`), configuração | `backend/` |
| `react-developer` | Frontend React + TypeScript: types, services, contexts, hooks, páginas, i18n, implementação dos designs do `ux-designer` | `frontend/` |
| `qa-developer` | Testes unitários (`MonexUp.UnitTests`) e testes de API (`MonexUp.ApiTests`) — só testes | projetos de teste em `backend/` |
| `devops-engineer` | Infraestrutura: Dockerfiles, ambientes .NET (`dotnet-env`: `appsettings.{Ambiente}.json`, `docker-compose`, `.env`), deploy em produção no cluster Kubernetes (`k8s-deploy`), operação do cluster, DNS/Cloudflare | `deploy/`, `.github/workflows/`, `Dockerfile`s, `docker-compose*.yml`, `appsettings.*.json`, `.env.example`, `.env.prod.example` |

#### Regras de colaboração

- **Fluxo de uma funcionalidade**: `analyst` (especificação) → `ux-designer` (design, se houver UI)
  → desenvolvedor(es) do componente → `qa-developer` (testes) → `devops-engineer` (deploy).
- Mudança que atravessa componentes (ex.: novo endpoint + tela) é dividida por agente; nenhum agente
  implementa a parte do outro.
- Ajustes de aplicação exigidos pelo deploy (endpoint `/health`, forwarded headers, variáveis de
  ambiente) são feitos pelo desenvolvedor do componente, a pedido do `devops-engineer`.
- O `ux-designer` entrega especificações; quem converte em código é o `react-developer`.
- **`/speckit.implement`** roda com o model **`sonnet`** e **delega** cada tarefa ao agente dono da
  pasta: `backend/` → `dotnet-developer`; `frontend/` → `react-developer`; testes →
  `qa-developer`; `deploy/`, workflows, Dockerfiles, compose e `appsettings.*.json` →
  `devops-engineer`; `docs/` e `README.md` → `analyst`. Os agentes disparados também usam o model
  `sonnet`. O orquestrador não implementa código de backend ou frontend diretamente.

### V. Integrações Externas (Inegociável)

Domínios abaixo pertencem a projetos externos e **NUNCA** são implementados neste repositório:

| Projeto | Domínio | Integração no MonexUp |
|---|---|---|
| **Dedalo** | Templates e CMS | Só frontend, via API REST do Dedalo. **NÃO** criar código de template/CMS no backend. |
| **Asaas** | Pagamentos (PIX, boleto, cartão à vista; recorrência) | Conta única do MonexUp. Só o backend chama o Asaas (adaptador da skill `dotnet-asaas`, desenho da skill `pagamento-asaas`). O frontend **NUNCA** chama o provedor; o nome, ids e URLs do provedor **NUNCA** aparecem em telas, emails, rotas públicas ou respostas da API. Pagamento liberado só após conferência no provedor; webhook neutro e idempotente; conciliação no worker. Sem a chave, o pagamento fica desligado (503). |

- Todas as requisições para APIs externas enviam o header `X-Tenant-Id: monexup`.
- Detalhes em `docs/DEDALO_INTEGRATION.md`.
- O MonexUp tem **cadastro de produtos e categorias por rede** (spec 022), mantido só pelo dono
  da rede (`NetworkManager`) ou por administrador. Toda cobrança nova é criada a partir de um
  produto ativo da rede e guarda cópia dos valores (preço, entrega, comissão, tipo e frequência):
  alterar o produto depois não muda cobranças já criadas. Fotos de produto vão para o S3 (skill
  `dotnet-s3`). Continua **PROIBIDO** vitrine ou loja pública, página de produto aberta ou checkout
  iniciado pelo cliente: o cliente só paga em `/pay/{code}`.
- zTools é legado e **NÃO** pode ser usado: armazenamento de arquivos pela skill `dotnet-s3`
  (`IS3AppService`; DigitalOcean Spaces em todos os ambientes, pasta `monexup-dev` no local) e email pela skill
  `dotnet-mailersend` (`IMailerSendAppService`). Slugs e validação de documento são helpers locais.

## Backend (`backend/`)

Responsável: `dotnet-developer` (testes: `qa-developer`).

### Stack Tecnológica

| Tecnologia | Versão | Finalidade |
|---|---|---|
| .NET | 8.0 | Runtime e framework principal |
| Entity Framework Core | 9.x | ORM e migrações |
| PostgreSQL | Latest | Banco de dados relacional |
| Swashbuckle | 8.x | Swagger / OpenAPI |

- **NÃO** introduzir ORMs alternativos (Dapper, etc.) — EF Core é o único ORM permitido.
- Skills de apoio: `dotnet-env` (ambientes Development/Docker/Production — arquivos de ambiente
  pelo `devops-engineer`, classes `IOptions` pelo `dotnet-developer`),
  `dotnet-fluent-validation` (validação),
  `dotnet-test` / `dotnet-test-api` (testes, via `qa-developer`).
- Toda configuração vem de `IConfiguration`/`IOptions` — **NUNCA** `Environment.GetEnvironmentVariable()`.
- Trabalhos agendados rodam no projeto BackgroundService (NCrontab), com `DbContextFactory`.

### Convenções de Código (.NET)

| Elemento | Convenção | Exemplo |
|---|---|---|
| Namespaces | PascalCase, file-scoped | `namespace MonexUp.Domain.Services;` |
| Classes / Interfaces | PascalCase | `NetworkService`, `INetworkRepository` |
| Métodos | PascalCase | `GetById()`, `MapToDto()` |
| Propriedades | PascalCase | `NetworkId`, `CreatedAt` |
| Campos privados | _camelCase | `_repository`, `_context` |
| Constantes | UPPER_CASE | `BUCKET_NAME` |

- `[JsonPropertyName("camelCase")]` em todas as propriedades de DTOs.
- DTOs seguem `Info`, `InsertInfo`, `Result` e as chaves `sucesso`, `mensagem`, `erros`
  (detalhes na skill `dotnet-architecture`).

### Banco de Dados (PostgreSQL)

| Elemento | Convenção | Exemplo |
|---|---|---|
| Tabelas | snake_case plural, prefixo `monexup_` | `monexup_networks`, `monexup_order_items` |
| Colunas | snake_case | `network_id`, `created_at` |
| Primary Keys | `{entidade}_id`, bigint identity | `network_id bigint PK` |
| Constraint PK | `{tabela}_pkey` | `monexup_networks_pkey` |
| Foreign Keys | `fk_{pai}_{filho}` | `fk_order_item` |
| Delete behavior | `ClientSetNull` | Nunca Cascade |
| Timestamps | `timestamp without time zone` | Sem timezone |
| Strings | `varchar` com MaxLength | `varchar(260)` |
| Booleans | `boolean` com default | `DEFAULT true` |
| Status/Enums | `integer` | `DEFAULT 1` |

> DbContext, Fluent API e migrações (`dotnet ef`) são detalhados na skill `dotnet-architecture`.

### Autenticação e Segurança

Autenticação de usuários **sempre** pela skill `dotnet-auth` — **NÃO** criar esquemas próprios e
**NÃO** usar NAuth (legado).

| Aspecto | Padrão |
|---|---|
| Esquema | JWT Bearer (`JwtBearerDefaults.AuthenticationScheme`), HS256 |
| Header | `Authorization: Bearer {token}` |
| Expiração | **90 dias** por padrão (`Jwt:ExpirationDays`), configurável por ambiente |
| Secret | `Jwt:Secret` com ≥ 32 bytes; a API não sobe sem ele |
| Claims | `sub` (userId), `email`, `name`, `jti`, `role` |
| Senha | `PasswordHasher` do ASP.NET Core Identity (PBKDF2 com salt) |
| Endpoints | `POST api/auth/register`, `POST api/auth/login`, `GET api/auth/me` |
| Usuário logado | `User.GetUserId()` (claim `sub`) — nunca do body/query |
| Proteção de rotas | `[Authorize]` na classe do controller, `[AllowAnonymous]` explícito nos públicos |

- **NUNCA** logar senha, hash ou token, nem expor connection strings ou secrets em respostas da API.
- Login inválido devolve sempre a mesma mensagem genérica (não revelar se o email existe).
- Controllers com dados sensíveis DEVEM ter `[Authorize]`.
- CORS `AllowAnyOrigin` apenas em Development.
- A API confia em forwarded headers (`X-Forwarded-For`/`X-Forwarded-Proto`) e expõe `/health`.

### Variáveis de Ambiente

| Variável | Obrigatória | Descrição |
|---|---|---|
| `ConnectionStrings__MonexUpContext` | Sim | Connection string PostgreSQL do MonexUp |
| `ASPNETCORE_ENVIRONMENT` | Sim | Development, Docker, Production |
| `Jwt__Secret` | Sim | Secret de assinatura do JWT (≥ 32 bytes; só em secrets, nunca no Git) |
| `Jwt__Issuer` / `Jwt__Audience` | Não | Padrão: `monexup` |
| `Jwt__ExpirationDays` | Não | Expiração do token em dias (padrão `90`) |

### Tratamento de Erros

```csharp
try { /* lógica */ }
catch (Exception ex) { return StatusCode(500, ex.Message); }
```

- **NUNCA** escrever `catch` vazio (`catch { }` ou `catch (Exception) { }` sem efeito). Operação
  best-effort captura o tipo específico e registra via `ILogger` (ex.: `_logger.LogWarning(ex, "...")`);
  sem recuperação possível, a exceção sobe. Vale para todas as camadas.

### Checklist do Backend

- [ ] Utilizou a skill `dotnet-architecture` para novas entidades
- [ ] Tabelas e colunas seguem snake_case no PostgreSQL
- [ ] Autenticação feita com a skill `dotnet-auth` (sem NAuth)
- [ ] Controllers com dados sensíveis possuem `[Authorize]`
- [ ] Nenhum `catch` vazio
- [ ] Testes criados/atualizados pelo `qa-developer`

---

## Frontend (`frontend/`)

Responsável: `react-developer` (design: `ux-designer`).

### Stack Tecnológica

| Tecnologia | Versão | Finalidade |
|---|---|---|
| React | 18.x | Framework UI |
| TypeScript | 5.x | Tipagem estática |
| React Router | 6.x | Roteamento SPA |
| Vite | 6.x | Build toolchain |
| Tailwind CSS | 4.x | Estilização utility-first (layout, grid e componentes) |
| i18next | 25.x | Internacionalização |
| Fetch API | Nativo | HTTP client (novos serviços; Axios 1.x só em código legado) |
| Capacitor | 7.x | Empacotamento Android do mesmo app web |

- **Vite é o bundler obrigatório** — NÃO usar CRA, Webpack manual ou outros bundlers.
- **Tailwind CSS é obrigatório** — NÃO usar Bootstrap, React-Bootstrap, Material UI ou outros
  frameworks CSS de componentes.
- **NÃO** adicionar state management (Redux, Zustand, MobX) — Context API é o padrão.
- Skills de apoio: `add-react-i18n` (i18n), `react-modal`, `react-alert`, `frontend-design`.
- **Idiomas**: pt, en, es, fr via i18next; toda string visível ao usuário usa chave de tradução,
  nunca texto fixo no código.

### Case Sensitivity de Diretórios (Inviolável)

| Diretório | Casing | Motivo |
|---|---|---|
| `Contexts/` | Uppercase C | Compatibilidade Docker/Linux |
| `Services/` | Uppercase S | Compatibilidade Docker/Linux |
| `hooks/` | Lowercase h | Convenção React |
| `types/` | Lowercase t | Convenção TypeScript |

**Todos os imports DEVEM corresponder exatamente ao casing no disco.**

### Convenções de Código (TypeScript/React)

| Elemento | Convenção | Exemplo |
|---|---|---|
| Componentes | PascalCase | `LoginPage`, `NetworkCard` |
| Interfaces | PascalCase | `NetworkContextType` |
| Variáveis / Funções | camelCase | `getHeaders`, `loadNetworks` |
| Constantes | UPPER_CASE | `AUTH_STORAGE_KEY` |
| Tipos | `interface` (não `type`) | `interface NetworkInfo {}` |
| Funções | Arrow functions | `const fn = () => {}` |
| Variáveis | `const` por padrão | `const networks = []` |

### Autenticação e Segurança

- Header `Authorization: Bearer {token}` em toda chamada autenticada (JWT do backend, skill `dotnet-auth`).
- Guardar o `expiresAt` do login; ao receber **401**, limpar a sessão e redirecionar para o login.
- **NUNCA** armazenar tokens em cookies — usar localStorage.
- **NUNCA** expor connection strings ou secrets no frontend.
- **NUNCA** chamar o provedor de pagamento diretamente — pagamentos passam pelos endpoints do backend;
  dados de cartão só em estado local do componente, nunca persistidos.

### Variáveis de Ambiente

| Variável | Obrigatória | Descrição |
|---|---|---|
| `VITE_API_URL` | Sim | URL base da API (vazio = mesma origem, atrás do mesmo Ingress) |
| `VITE_SITE_BASENAME` | Não | Base path do React Router |
| `VITE_DEDALO_API_URL` | Sim | URL da API do Dedalo |

**Prefixo obrigatório `VITE_`** — acessar via `import.meta.env.VITE_*`. **NÃO** usar `REACT_APP_`.

### Checklist do Frontend

- [ ] Utilizou a skill `react-architecture` para novas entidades
- [ ] Imports respeitam o casing exato dos diretórios
- [ ] Variáveis de ambiente usam prefixo `VITE_`
- [ ] Strings visíveis traduzidas (pt, en, es, fr)
- [ ] Telas novas seguem a especificação do `ux-designer`

---

## Infraestrutura e Deploy

Responsável: `devops-engineer` (skill `k8s-deploy`).

- Produção roda no cluster Kubernetes compartilhado da emagine (`do-nyc2-emagine-k8s`), atrás do
  Cloudflare Tunnel `emagine-k8s` e do `ingress-nginx`. Namespace do projeto: `monexup`.
- Manifestos em `deploy/k8s/` (Kustomize), gerados a partir dos templates da skill `k8s-deploy`;
  pipeline em `.github/workflows/deploy-prod.yml` (imagens no GHCR + `kubectl apply -k`).
- Imagens: `monexup-api` (backend) e `monexup-web` (frontend). O BackgroundService (`monexup-worker`,
  conciliação de pagamentos) também roda no cluster, com os mesmos secrets da API.
- Ingress sem rewrite: `/api` → `monexup-api` (a API responde sob `/api` via `UsePathBase`),
  `/` → `monexup-web`.
- Secrets exclusivos do projeto no GitHub com prefixo `MONEXUP` em MAIÚSCULAS
  (ex.: `MONEXUP_CONNECTION_STRING` → `ConnectionStrings__MonexUpContext`, `MONEXUP_JWT_SECRET` →
  `Jwt__Secret`); a pipeline usa só o kubeconfig da ServiceAccount do projeto, **nunca** o kubeconfig
  de admin.
- Sem TLS no Ingress (HTTPS termina na Cloudflare); a aplicação confia em forwarded headers.
- Toda alteração no cluster ou nos secrets exige confirmação explícita do usuário.
- Ambiente local: `docker-compose.yml` (API, PostgreSQL e frontend) via WSL2, conforme `dotnet-env`.

---

## Estado Atual e Migração

Em 2026-12-12 o código **não está em conformidade** com as regras abaixo. Código novo DEVE seguir a
constitution; o legado é migrado nas tarefas listadas. Até a migração, alterações no legado não
podem **ampliar** a não-conformidade (ex.: nenhuma tela nova em Bootstrap/MUI, nenhum uso novo de NAuth).

- Nenhum TODO pendente.

---

## Governance

- Esta constitution prevalece sobre qualquer outra prática ou preferência individual.
- Emendas só via `/speckit.constitution` (ou `/generate-constitution`), com incremento de versão
  semântico: MAJOR (remoção/redefinição de princípio), MINOR (princípio ou seção nova), PATCH
  (clarificação/redação).
- Todo plano (`/speckit.plan`) e toda revisão de código DEVEM verificar conformidade com estes
  princípios; desvios precisam de justificativa explícita no plano.

**Version**: 2.4.0 | **Ratified**: 2026-04-02 | **Last Amended**: 2026-12-14
