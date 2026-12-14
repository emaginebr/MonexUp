# MonexUp - Plataforma de Marketing Multinível

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)
![React](https://img.shields.io/badge/React-18-61DAFB)
![TypeScript](https://img.shields.io/badge/TypeScript-5.3-3178C6)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-16-4169E1)
![License](https://img.shields.io/badge/License-MIT-green)

## Overview

**MonexUp** é uma plataforma de marketing multinível (MMN) com gerenciamento de doações/assinaturas, processamento de pagamentos PIX via ProxyPay e rastreamento de comissões multi-nível. Construída com **ASP.NET Core 8.0** no backend e **React 18 + TypeScript** no frontend, seguindo o padrão **Domain-Driven Design (DDD)** com arquitetura em camadas.

O projeto é um monorepo (`backend/` + `frontend/`) com **autenticação própria** (usuários na tabela `monexup_users`, JWT Bearer). Produtos ficam no **Lofn**, templates no **Dedalo**, pagamentos PIX no **ProxyPay** — serviços externos, sem submodules. Imagens ficam em storage S3 (DigitalOcean Spaces em produção, MinIO local) e emails saem pela MailerSend.

---

## 🚀 Features

- 🔐 **Autenticação própria** - Cadastro, login e conta do usuário no próprio MonexUp (JWT Bearer HS256 de 90 dias, rate limit em login/cadastro e bloqueio após senhas erradas)
- 💳 **Pagamentos PIX** - QR Code PIX via ProxyPay (sempre intermediado pelo backend do MonexUp)
- 🌐 **Multi-idioma** - Suporte a Português, Inglês, Espanhol e Francês (i18next)
- 📱 **Mobile-ready** - Build Android via Capacitor 7
- 🏗️ **Templates dinâmicos** - Sistema de templates customizáveis para redes
- 📊 **Gestão de redes** - Gerenciamento de redes, produtos, pedidos e faturas
- 💰 **Comissões multi-nível** - Rastreamento e cálculo de comissões em cascata
- 📧 **Envio de emails** - Convites de rede via MailerSend
- ☁️ **Upload de arquivos** - Armazenamento S3-compatible (DigitalOcean Spaces)
- ⏰ **Tarefas agendadas** - Background service com NCrontab

---

## 🛠️ Tecnologias Utilizadas

### Backend
- **ASP.NET Core 8.0** - Web API com controllers REST
- **Entity Framework Core 9.x** - ORM com PostgreSQL (Npgsql)
- **JWT Bearer (HS256)** - Autenticação própria (`/Auth`, `/User`), senhas com hash PBKDF2
- **ProxyPay** - Pagamentos PIX (API externa)
- **Swashbuckle** - Documentação Swagger/OpenAPI

### Frontend
- **React 18** - Biblioteca de UI
- **TypeScript 5.3** - Tipagem estática
- **Bootstrap 5 + Material-UI 6** - Framework CSS e componentes
- **React Router 6** - Roteamento SPA
- **i18next** - Internacionalização (pt, en, es, fr)
- **Axios** - Cliente HTTP
- **proxypay-react** - Componente de pagamento PIX
- **lofn-react** - Administração de produtos (Lofn)
- **Capacitor 7** - Build mobile (Android)
- **Quill** - Editor de texto rich

### Banco de Dados
- **PostgreSQL 16** - Banco de dados relacional

### DevOps
- **Docker + Docker Compose** - Containerização
- **GitHub Actions** - CI/CD (versionamento e releases automáticas)
- **GitVersion** - Versionamento semântico automático
- **Nginx** - Servidor web do frontend (produção)

---

## 📁 Estrutura do Projeto

```
MonexUp/
├── backend/                         # Backend .NET 8
│   ├── MonexUp.API/                 # ASP.NET Core Web API (controllers, auth)
│   ├── MonexUp.Application/         # DI/IoC setup, configurações
│   ├── MonexUp.Domain/              # Lógica de negócio: serviços, modelos, factories
│   ├── MonexUp.DTO/                 # Data Transfer Objects, enums
│   ├── MonexUp.Infra/               # EF Core DbContext, repositórios, migrations
│   ├── MonexUp.Infra.Interfaces/    # Interfaces de infraestrutura
│   ├── MonexUp.BackgroundService/   # Serviço de tarefas agendadas (NCrontab)
│   ├── MonexUp.UnitTests/           # Testes unitários (xUnit)
│   ├── MonexUp.ApiTests/            # Testes de API
│   ├── scripts/                     # SQLs aplicados manualmente
│   ├── bruno/                       # Coleção Bruno da API
│   └── MonexUp.sln                  # Solution .NET
├── frontend/                        # React 18 + TypeScript (Vite)
│   ├── src/
│   │   ├── Business/                # Lógica de negócio frontend
│   │   ├── Components/              # Componentes reutilizáveis
│   │   ├── Contexts/                # React Contexts
│   │   ├── DTO/                     # Tipos TypeScript
│   │   ├── Infra/                   # Infraestrutura (HTTP, etc.)
│   │   ├── Pages/                   # Páginas da aplicação
│   │   └── Services/                # Serviços de comunicação com API
│   └── public/locales/              # Arquivos de tradução (pt, en, es, fr)
├── docs/                            # Documentação
├── specs/                           # Especificações (Spec Kit)
├── .github/workflows/               # GitHub Actions (version-tag, create-release, deploy-prod)
├── docker-compose.yml               # Ambiente Docker local
├── deploy/k8s/                      # Produção: manifestos Kubernetes (Kustomize) + bootstrap
└── GitVersion.yml                   # Configuração de versionamento semântico
```

---

## 🐳 Docker Setup

### Quick Start com Docker Compose

Esta é a forma mais rápida de subir todo o ambiente (banco de dados, APIs e frontend).

#### 1. Pré-requisitos

- [Docker](https://docs.docker.com/get-docker/) instalado
- [Docker Compose](https://docs.docker.com/compose/install/) instalado
- [Git](https://git-scm.com/)

> Neste ambiente de desenvolvimento o Docker roda dentro do WSL2: prefixe os comandos com `wsl`, por exemplo `wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build`.

#### 2. Clonar o repositório

```bash
git clone https://github.com/emaginebr/MonexUp.git
cd MonexUp
```

#### 3. Configurar variáveis de ambiente

```bash
cp .env.example .env
```

Edite o arquivo `.env` e preencha as variáveis obrigatórias:

```bash
# --- Database (PostgreSQL) ---
DB_USER=monexup_user
DB_PASSWORD=sua_senha_segura_aqui
DB_NAME=monexup_db

# --- Auth (JWT próprio do MonexUp, mín. 32 bytes: openssl rand -base64 48) ---
JWT_SECRET=seu_jwt_secret_aqui

# --- ProxyPay ---
PROXYPAY_CLIENT_ID=...
PROXYPAY_WEBHOOK_CALLBACK_SECRET=...

# --- Invite (assinatura dos links de convite) ---
INVITE_SECRET=...
```

O `docker-compose.yml` mapeia `JWT_SECRET` para `Jwt__Secret` (seção `Jwt` do appsettings). Sem um segredo de pelo menos 32 bytes a API não sobe (fail-fast).

> Consulte o arquivo `.env.example` para a lista completa de variáveis.

#### 4. Build e start dos serviços

```bash
docker-compose up -d --build
```

Este comando irá criar e iniciar os seguintes containers:

| Container | Descrição | Porta |
|-----------|-----------|-------|
| `monexup-postgres` | PostgreSQL 16 (banco `monexup_db`) | 5432 |
| `monexup-api` | API principal MonexUp (inclui autenticação) | 5000 |
| `monexup-app` | Frontend React (Nginx) | 3000 |
| `monexup-minio` | Storage S3 local (MinIO; console em 9001) | 9000 |
| `monexup-minio-init` | Cria o bucket `monexup` com leitura pública (roda e sai) | — |

> O `monexup-bg` (BackgroundService) está comentado no `docker-compose.yml`. Lofn, Dedalo e ProxyPay são APIs externas, configuradas pelas variáveis `LOFN_API_URL`, `DEDALO_API_URL` e `PROXYPAY_API_URL`.

#### 5. Criar o schema do banco

O banco é criado do zero pela migration única `InitialCreate` (executada do host, usando a connection string `ConnectionStrings:MonexUpContext` de `appsettings.Development.json` apontando para `localhost:5432`):

```bash
dotnet ef database update --project backend/MonexUp.Infra --startup-project backend/MonexUp.API
```

Para promover um usuário a administrador:

```sql
UPDATE monexup_users SET is_admin = true WHERE email = 'usuario@exemplo.com';
```

#### 6. Verificar o deploy

```bash
# Ver status dos containers
docker-compose ps

# Acompanhar logs em tempo real
docker-compose logs -f

# Logs de um serviço específico
docker-compose logs -f monexup-api
```

### Acessando a Aplicação

| Serviço | URL |
|---------|-----|
| **Frontend** | http://localhost:3000 |
| **API Principal** | http://localhost:5000 |
| **Swagger da API** | http://localhost:5000/swagger |

### Comandos Docker Compose

| Ação | Comando |
|------|---------|
| Iniciar serviços | `docker-compose up -d` |
| Iniciar com rebuild | `docker-compose up -d --build` |
| Parar serviços | `docker-compose stop` |
| Ver status | `docker-compose ps` |
| Ver logs | `docker-compose logs -f` |
| Remover containers | `docker-compose down` |
| Remover containers e volumes (⚠️) | `docker-compose down -v` |

---

## 🔧 Setup Manual (Sem Docker)

### Pré-requisitos

- [.NET SDK 8.0](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 18+](https://nodejs.org/) e npm
- [PostgreSQL 16](https://www.postgresql.org/download/)

### 1. Configurar o banco de dados

Crie um único banco PostgreSQL: `monexup_db` (os usuários ficam na tabela `monexup_users` desse mesmo banco).

### 2. Configurar variáveis de ambiente

```bash
cp .env.example .env
# Edite o .env com suas credenciais
```

### 3. Backend - Restaurar dependências e aplicar migrations

```bash
# Restaurar e compilar
dotnet restore backend/MonexUp.sln
dotnet build backend/MonexUp.sln

# Criar o schema (migration única InitialCreate — o banco é criado do zero)
dotnet ef database update --project backend/MonexUp.Infra --startup-project backend/MonexUp.API
```

Para rodar sem Docker, preencha em `backend/MonexUp.API/appsettings.Development.json` a connection string `ConnectionStrings:MonexUpContext` e a seção `Jwt` (`Secret` com pelo menos 32 bytes; `Issuer`/`Audience` = `monexup`; `ExpirationDays` = 90).

### 4. Backend - Executar a API

```bash
dotnet run --project backend/MonexUp.API/MonexUp.API.csproj
```

### 5. Frontend - Instalar dependências e executar

```bash
cd frontend
npm install
npm start
```

---

## ⚙️ Variáveis de Ambiente

Copie `.env.example` para `.env` e preencha os valores:

```bash
cp .env.example .env
```

| Variável | Descrição | Obrigatória |
|----------|-----------|:-----------:|
| `DB_USER` | Usuário do PostgreSQL (padrão: `monexup_user`) | ✅ |
| `DB_PASSWORD` | Senha do PostgreSQL | ✅ |
| `DB_NAME` | Nome do banco (padrão: `monexup_db`) | — |
| `JWT_SECRET` | Segredo do JWT próprio do MonexUp (mín. 32 bytes) → `Jwt__Secret` | ✅ |
| `MONEXUP_S3_ACCESS_KEY` / `MONEXUP_S3_SECRET_KEY` | Credenciais do storage S3 (no Docker local também são usuário/senha do MinIO) → `S3__AccessKey` / `S3__SecretKey` | ✅ |
| `S3_BUCKET_NAME` | Bucket das imagens no Docker local (padrão: `monexup`; produção usa `emagine` no `appsettings.Production.json`) | — |
| `S3_PUBLIC_URL` | URL pública base das imagens no Docker local (padrão: `http://localhost:9000/monexup`) | — |
| `MONEXUP_MAILERSEND_API_TOKEN` | Token da MailerSend; vazio = convite criado sem email | — |
| `MAILERSEND_FROM_EMAIL` / `MAILERSEND_FROM_NAME` | Remetente dos emails no Docker local (produção: `noreply@monexup.com` no `appsettings.Production.json`) | — |
| `INVITE_LINK_BASE_URL` | URL do frontend usada nos links dos emails de convite | — |
| `PROXYPAY_API_URL` | URL da API do ProxyPay | — |
| `PROXYPAY_CLIENT_ID` | Client ID do ProxyPay | ✅ |
| `PROXYPAY_TENANT_ID` | Tenant do ProxyPay (padrão: `monexup`) | — |
| `PROXYPAY_WEBHOOK_CALLBACK_SECRET` | Segredo HMAC do `/Billing/payment-completed` | ✅ |
| `PROXYPAY_COMPLETION_URL_BASE` | URL pública após pagamento concluído | — |
| `PROXYPAY_RETURN_URL_BASE` | URL pública se o pagamento for cancelado | — |
| `LOFN_API_URL` | URL da API do Lofn (produtos) | — |
| `DEDALO_API_URL` | URL da API do Dedalo (templates) | — |
| `INVITE_SECRET` | Segredo HMAC dos links de convite | ✅ |

Em produção, o segredo do JWT vem do secret `MONEXUP_JWT_SECRET` do GitHub (mapeado para `Jwt__Secret`); veja `.env.prod.example` e `deploy/k8s/README.md`.

⚠️ **IMPORTANTE**: Nunca commite o arquivo `.env` com credenciais reais. Apenas o `.env.example` deve estar no controle de versão.

---

## 🧪 Testes

### Frontend

```bash
cd frontend
npm test
```

---

## 🔄 CI/CD

### GitHub Actions

O projeto utiliza dois workflows automatizados:

**Version and Tag** (`version-tag.yml`)
- **Trigger:** Push na branch `main`
- Calcula a versão semântica via GitVersion
- Cria e pusha tags `v{version}` automaticamente

**Create Release** (`create-release.yml`)
- **Trigger:** Após o workflow "Version and Tag" completar
- Cria uma GitHub Release para cada nova tag de versão (major, minor ou patch); pula se a release já existir

### Versionamento Semântico

Todo commit usa o prefixo `fix:` (escopo opcional, ex.: `fix(api): correção no cálculo de comissões`), o que gera bump de patch. Bump minor/major nunca vem da mensagem de commit — só por tag manual `vX.Y.0`.

---

## 📁 Ecossistema

| Projeto | Tipo | Descrição |
|---------|------|-----------|
| **[MonexUp](https://github.com/emaginebr/MonexUp)** | Monorepo | Aplicação principal (API + Frontend) |
| **Lofn** | API externa | Produtos / e-commerce |
| **Dedalo** | API externa | Templates / CMS |
| **ProxyPay** | API externa | Pagamentos PIX |

### Grafo de Dependências

```mermaid
flowchart LR
    app["monexup-app (React)"] --> api["monexup-api<br/>(inclui /Auth e /User)"]
    api --> db[("PostgreSQL<br/>monexup_db")]
    api --> lofn["Lofn API"]
    api --> proxypay["ProxyPay API"]
    api --> s3[("S3 / MinIO")]
    api --> mailersend["MailerSend"]
    app --> dedalo["Dedalo API"]
    app --> lofn
```

### Autenticação e integrações

A autenticação é própria do MonexUp: `POST /Auth/register` (201), `POST /Auth/login`, `GET /Auth/me`, `PUT /User/update`, `POST /User/changePassword` (204) e `GET /User/getBySlug/{slug}` (público). JWT Bearer HS256 com validade de 90 dias; cadastro e login têm rate limit de 10 req/min por IP e a conta é bloqueada por 15 min após 5 senhas erradas. Recuperação de senha por email não existe nesta versão. No frontend, a sessão fica no `localStorage` (chave `mnx.auth`); um 401 limpa a sessão e redireciona para `/login`.

Lofn e ProxyPay ainda não aceitam o token do MonexUp. Até a resolução do `TODO(auth-integracoes)` da constitution, as operações que repassavam o token do usuário (administração de produtos no Lofn, criação de loja no Lofn/ProxyPay e chave AbacatePay) respondem **503** "Integração temporariamente indisponível.". Leitura de produtos e geração de PIX com as credenciais do cliente continuam funcionando.

---

## 💾 Backup e Restore

### Backup do PostgreSQL

```bash
docker exec monexup-postgres pg_dumpall -U monexup_user > backup_$(date +%Y%m%d).sql
```

### Restore

```bash
cat backup.sql | docker exec -i monexup-postgres psql -U monexup_user -d monexup_db
```

---

## 🔍 Troubleshooting

### Container do PostgreSQL não inicia

**Verificar:**
```bash
docker-compose logs postgres
```

**Causas comuns:**
- `POSTGRES_PASSWORD` não definida no `.env`
- Porta 5432 já em uso por outra instância do PostgreSQL

**Solução:**
- Preencha a variável `POSTGRES_PASSWORD` no `.env`
- Pare outros serviços PostgreSQL: `sudo systemctl stop postgresql`

### API não conecta ao banco

**Verificar:**
```bash
docker-compose logs monexup-api
```

**Causas comuns:**
- Container do PostgreSQL ainda não está healthy
- Connection string incorreta

**Solução:**
- Aguarde o healthcheck do PostgreSQL completar
- Verifique se o `POSTGRES_PASSWORD` no `.env` está correto

### Frontend não conecta à API

**Causas comuns:**
- `REACT_APP_API_URL` incorreto
- API ainda não iniciou

**Solução:**
- Verifique se `REACT_APP_API_URL=http://localhost:5000` no `.env`
- Rebuild o frontend: `docker-compose up -d --build monexup-app`

---

## 🚀 Deploy

### Desenvolvimento (Docker)

```bash
docker-compose up -d --build
```

### Produção (Kubernetes)

Produção roda no cluster Kubernetes compartilhado da emagine (namespace `monexup`), atrás do
Cloudflare Tunnel e do ingress-nginx: `https://monexup.com/api` → `monexup-api`, `/` → `monexup-web`.
O deploy é manual pela pipeline **Deploy Production** (`.github/workflows/deploy-prod.yml`):

```bash
gh workflow run deploy-prod.yml -f ref=main
```

A pipeline roda os testes, publica as imagens no GHCR (`sha-<commit>`), cria os Secrets do cluster a
partir dos secrets do GitHub e aplica `deploy/k8s/monexup` com `kubectl apply -k`. Bootstrap, secrets
necessários, rollback e troca na Cloudflare: [`deploy/k8s/README.md`](deploy/k8s/README.md).

---

## 🤝 Contribuindo

Contribuições são bem-vindas! Sinta-se à vontade para abrir um Pull Request.

### Setup de Desenvolvimento

1. Fork o repositório
2. Clone o fork: `git clone <seu-fork>`
3. Crie uma branch de feature (`git checkout -b feature/MinhaFeature`)
4. Faça suas alterações
5. Commit suas mudanças (`git commit -m 'fix: minha alteração'`)
6. Push para a branch (`git push origin feature/MinhaFeature`)
7. Abra um Pull Request

### Padrões de Código

- **Backend:** DDD com Factory/Repository pattern
- **Frontend:** Componentes funcionais React com TypeScript
- **Commits:** sempre com prefixo `fix:` (escopo opcional, ex.: `fix(api): ...`); bump minor/major só por tag manual `vX.Y.0`

---

## 👨‍💻 Autor

Desenvolvido por **[Rodrigo Landim Carneiro](https://github.com/emaginebr)**

---

## 📄 Licença

Este projeto está licenciado sob a **MIT License** - veja o arquivo [LICENSE](LICENSE) para detalhes.

---

## 🙏 Agradecimentos

- [ASP.NET Core](https://dotnet.microsoft.com/apps/aspnet)
- [React](https://react.dev)
- [PostgreSQL](https://www.postgresql.org)
- [Bootstrap](https://getbootstrap.com)
- [Material-UI](https://mui.com)

---

## 📞 Suporte

- **Issues**: [GitHub Issues](https://github.com/emaginebr/MonexUp/issues)
- **Discussions**: [GitHub Discussions](https://github.com/emaginebr/MonexUp/discussions)

---

**⭐ Se este projeto foi útil para você, considere dar uma estrela!**
