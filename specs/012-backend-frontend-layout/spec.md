# Feature Specification: Layout do repositório em `backend/` + `frontend/`

**Feature Branch**: `012-backend-frontend-layout`
**Created**: 2026-12-12
**Status**: Draft
**Input**: User description: "Reestruturar o repositório MonexUp no layout exigido pela constitution v2.1.0 (TODO(estrutura)): mover os projetos .NET e a solution para `backend/` e o frontend `monexup-app/` para `frontend/`, mantendo todas as referências funcionando, preservando o histórico e sem mudança de comportamento."

## Contexto

A constitution v2.1.0 (princípio III — Estrutura do Repositório) exige que cada componente fique na
sua pasta: backend em `backend/`, frontend em `frontend/`, e a raiz só com arquivos de repositório,
documentação e infraestrutura. Hoje os 9 projetos .NET e a solution estão soltos na raiz e o
frontend está em `monexup-app/`. Esta feature fecha o `TODO(estrutura)` da constitution e é
pré-requisito para os TODOs de deploy (Kubernetes) e para a divisão de responsabilidades por pasta
entre os agentes (`dotnet-developer` → `backend/`, `react-developer` → `frontend/`).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Desenvolvedor backend compila, testa e roda a API a partir de `backend/` (Priority: P1)

Um desenvolvedor (ou o agente `dotnet-developer`/`qa-developer`) abre a solution em `backend/`,
compila, roda os testes e sobe a API e o BackgroundService exatamente como antes, só que a partir da
nova pasta.

**Why this priority**: o backend concentra a maioria das referências de caminho (solution, referências
entre projetos, Dockerfiles, migrations). Se ele quebrar, nada mais é entregável.

**Independent Test**: em um clone limpo do branch, compilar a solution em `backend/`, rodar os testes
unitários e iniciar a API localmente; a API responde no mesmo endereço de antes.

**Acceptance Scenarios**:

1. **Given** um clone limpo do branch, **When** o desenvolvedor compila a solution em `backend/`,
   **Then** todos os projetos compilam sem erro e sem novos warnings relacionados a caminhos.
2. **Given** a solution compilada, **When** os testes unitários são executados, **Then** o mesmo
   número de testes de antes passa.
3. **Given** os comandos de migrations documentados, **When** o desenvolvedor lista as migrations do
   banco, **Then** o comando documentado funciona sem ajustes manuais e lista as mesmas 6 migrations.
4. **Given** a raiz do repositório, **When** alguém lista seus itens, **Then** não há nenhum projeto
   .NET, solution ou código-fonte de aplicação na raiz.

---

### User Story 2 - Desenvolvedor frontend roda e builda o app a partir de `frontend/` (Priority: P1)

Um desenvolvedor (ou o agente `react-developer`) instala as dependências, roda o servidor de
desenvolvimento e gera o build de produção a partir de `frontend/`, com o mesmo resultado de antes.

**Why this priority**: o frontend é o outro componente obrigatório do layout; sem ele a reestruturação
fica pela metade e a constitution continua violada.

**Independent Test**: em um clone limpo, instalar dependências e gerar o build em `frontend/`; abrir o
servidor de desenvolvimento e carregar a página inicial.

**Acceptance Scenarios**:

1. **Given** um clone limpo, **When** o desenvolvedor instala as dependências e gera o build em
   `frontend/`, **Then** o build termina com sucesso.
2. **Given** o servidor de desenvolvimento iniciado em `frontend/`, **When** a página inicial é aberta,
   **Then** ela carrega e chama a API no mesmo endereço configurado antes.
3. **Given** os arquivos de ambiente locais do frontend (não versionados) que o desenvolvedor já tinha
   em `monexup-app/`, **When** ele segue a instrução de migração, **Then** o frontend volta a funcionar
   com as mesmas configurações.

---

### User Story 3 - Ambiente Docker local sobe igual ao de antes (Priority: P2)

O desenvolvedor ou o agente `devops-engineer` sobe o ambiente local completo (banco, API e frontend)
com o mesmo comando de antes, a partir da raiz.

**Why this priority**: é a verificação ponta a ponta de que nenhum caminho de build ficou para trás,
mas depende das histórias 1 e 2.

**Independent Test**: subir o ambiente local com rebuild a partir da raiz e acessar API e frontend nas
mesmas portas de antes.

**Acceptance Scenarios**:

1. **Given** o branch reestruturado, **When** o ambiente local é iniciado com rebuild, **Then** os
   serviços de banco, API e frontend sobem e ficam saudáveis.
2. **Given** o ambiente local de pé, **When** a documentação da API e a página inicial do frontend são
   acessadas nas portas de antes, **Then** ambas respondem com sucesso.
3. **Given** um volume de banco já existente de antes da mudança, **When** o ambiente sobe, **Then**
   os dados existentes continuam acessíveis (nenhum volume é recriado ou renomeado).

---

### User Story 4 - Pipelines e documentação apontam para os novos caminhos (Priority: P2)

Quem lê a documentação (CLAUDE.md, README, docs/, scripts) ou roda as pipelines de versão, release e
deploy encontra caminhos válidos, sem referências à estrutura antiga.

**Why this priority**: caminhos desatualizados na documentação levam pessoas e agentes a criar código
no lugar errado, recriando a violação da constitution.

**Independent Test**: buscar no repositório (fora de `specs/` históricas) por referências aos caminhos
antigos; nenhuma deve sobrar em arquivos ativos.

**Acceptance Scenarios**:

1. **Given** o branch reestruturado, **When** se busca por caminhos antigos (`monexup-app/`,
   `MonexUp.API/` etc. na raiz) em documentação, scripts, pipelines e configurações ativas, **Then**
   nenhuma ocorrência é encontrada, exceto em specs/planos históricos e no registro de mudanças.
2. **Given** a pipeline de deploy de produção, **When** ela é executada após o merge, **Then** a
   imagem da API é construída a partir do novo caminho e o deploy conclui como antes.
3. **Given** a constitution, **When** a feature é concluída, **Then** o `TODO(estrutura)` é removido
   da seção "Estado Atual e Migração".

---

### Edge Cases

- **Arquivos não versionados** que o desenvolvedor já tem na estrutura antiga (ex.: arquivos de
  ambiente locais do frontend e da API, `node_modules`, pastas de build): não são movidos pelo
  controle de versão; o desenvolvedor precisa de uma instrução clara de como migrá-los.
- **Caminhos sensíveis a maiúsculas/minúsculas**: os builds em Linux (Docker, CI) diferenciam casing;
  os novos caminhos devem bater exatamente com o disco.
- **Branches abertas e worktrees** baseadas na estrutura antiga: ao mesclar com `main` terão conflitos
  de rename; o merge desta feature deve acontecer com o mínimo de branches abertas.
- **Servidor de produção** com o repositório já clonado em `/opt/monexup`: a pipeline atualiza o
  clone e reconstrói; arquivos locais do servidor (ex.: `.env.prod`) ficam na raiz e não podem se perder.
- **Specs e planos históricos** (`specs/001`…`011`, `docs/superpowers/plans/`) citam caminhos antigos
  como registro do passado; não devem ser reescritos.
- **Caches de IDE** (`.vs/`) e pastas de build antigas na raiz podem confundir ferramentas até serem
  apagados localmente.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Todos os projetos .NET (`MonexUp.API`, `MonexUp.Application`, `MonexUp.Domain`,
  `MonexUp.DTO`, `MonexUp.Infra`, `MonexUp.Infra.Interfaces`, `MonexUp.BackgroundService`,
  `MonexUp.UnitTests`, `MonexUp.ApiTests`) e a solution `MonexUp.sln` DEVEM ficar em `backend/`.
- **FR-002**: Todo o conteúdo versionado de `monexup-app/` DEVE ficar em `frontend/`, e a pasta
  `monexup-app/` deixa de existir.
- **FR-003**: Os artefatos exclusivos do backend que hoje estão na raiz — o script de schema
  `monexup.sql`, os scripts SQL manuais de `scripts/` e as coleções de requisições de `bruno/` — DEVEM
  ir para dentro de `backend/`.
- **FR-004**: A raiz DEVE conter apenas: arquivos de repositório (`.gitignore`, `.dockerignore`,
  `.gitmodules`, `LICENSE`, `README.md`, `CLAUDE.md`, `GitVersion.yml`, `.env.example`,
  `.env.prod.example`), `docs/`, `specs/`, `.specify/`, `.claude/`, `.github/`, os arquivos de
  orquestração local/produção (`docker-compose*.yml`, `docker/`) e as pastas `backend/` e `frontend/`.
- **FR-005**: A movimentação DEVE preservar o histórico de cada arquivo (o histórico de um arquivo
  movido continua consultável a partir do novo caminho).
- **FR-006**: Todas as referências entre projetos e da solution DEVEM continuar resolvendo após a
  mudança, sem alterar nomes de projetos, assemblies, namespaces ou pacotes.
- **FR-007**: Os arquivos de build de contêiner (API, BackgroundService, frontend) e os arquivos de
  orquestração local e de produção DEVEM apontar para os novos caminhos e produzir imagens equivalentes.
- **FR-008**: As pipelines de CI/CD (versão/tag, release, deploy de produção) DEVEM funcionar com os
  novos caminhos; os arquivos de segredo do servidor de produção (`.env.prod`) continuam na raiz.
- **FR-009**: Os comandos documentados (build, execução, testes, migrations, Docker) em `CLAUDE.md`,
  `README.md`, `docs/` ativos, `scripts/README.md` e `.github/copilot-instructions.md` DEVEM refletir
  os novos caminhos.
- **FR-010**: As regras de exclusão (`.gitignore`, `.dockerignore`) DEVEM cobrir os novos caminhos com
  o mesmo efeito de antes (nenhum segredo, build ou dependência instalada passa a ser versionado).
- **FR-011**: Specs e planos históricos (`specs/001`–`011`, `docs/superpowers/plans/`) NÃO DEVEM ser
  reescritos.
- **FR-012**: A mudança NÃO DEVE alterar comportamento: mesmas portas, mesmas variáveis de ambiente,
  mesmos endpoints, mesmos nomes de contêiner, volume e rede no ambiente local.
- **FR-013**: A constitution DEVE ter o `TODO(estrutura)` removido da seção "Estado Atual e Migração",
  e o `CLAUDE.md` DEVE deixar de dizer que os componentes "ainda estão na raiz e em `monexup-app/`".
- **FR-014**: DEVE existir uma instrução de migração para quem já tem um clone local, cobrindo os
  arquivos não versionados (arquivos de ambiente locais da API e do frontend) e a limpeza de pastas
  antigas de build/dependências.
- **FR-015**: Fora de escopo: autenticação, frameworks de UI, nomes/prefixos de variáveis de ambiente,
  versão do bundler e estratégia de deploy (cobertos por outros TODOs da constitution).

### Key Entities

- **Componente backend**: solution, 9 projetos .NET e artefatos de banco/API (`monexup.sql`,
  `scripts/`, `bruno/`) — passa a viver em `backend/`.
- **Componente frontend**: aplicação web com seus arquivos de build, servidor web e ambiente — passa
  a viver em `frontend/`.
- **Referência de caminho**: qualquer arquivo versionado que cita a localização de um componente
  (solution, referências entre projetos, Dockerfiles, compose, pipelines, documentação, scripts,
  regras de exclusão).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% dos projetos .NET e da solution ficam em `backend/` e 100% do frontend versionado
  fica em `frontend/`; a raiz não contém nenhum código-fonte de aplicação.
- **SC-002**: Em um clone limpo, o backend compila e os testes unitários passam com a mesma contagem de
  testes de antes da mudança.
- **SC-003**: Em um clone limpo, o build de produção do frontend termina com sucesso.
- **SC-004**: O ambiente local completo sobe com o mesmo comando de antes e API e frontend respondem nas
  mesmas portas, com os dados do banco preservados.
- **SC-005**: Zero referências aos caminhos antigos em arquivos ativos (documentação, scripts,
  pipelines, configurações), excluídas specs/planos históricos.
- **SC-006**: Para 100% dos arquivos movidos, o histórico continua consultável a partir do novo caminho.
- **SC-007**: O primeiro deploy de produção após o merge conclui com sucesso, sem intervenção manual
  no servidor.

## Assumptions

- `monexup.sql`, `scripts/` (SQL manuais) e `bruno/` (coleções de requisições da API) são artefatos do
  backend e vão para `backend/`; `docker/` (script de inicialização do banco local) é orquestração e
  fica na raiz junto do `docker-compose.yml`.
- Os arquivos `.env`, `.env.prod`, `.env.example` e `.env.prod.example` da raiz continuam na raiz,
  pois servem ao compose; os arquivos de ambiente locais do frontend acompanham o frontend em
  `frontend/`.
- Os nomes de projetos, assemblies, namespaces, pacotes npm e imagens não mudam — só a localização.
- O `docker-compose-prod.yml` hoje só constrói a API (o frontend de produção não é orquestrado por ele);
  isso não muda nesta feature.
- Não há aplicativo Android/Capacitor versionado no repositório hoje (nenhuma pasta `android/` nem
  configuração do Capacitor rastreada); se aparecer, acompanha o frontend.
- `.vs/`, `bin/`, `obj/`, `node_modules/` e `build/` não são versionados; a limpeza deles é local e
  documentada na instrução de migração.
- O worktree antigo em `.claude/worktrees/` é descartável e não faz parte do escopo.
- As alterações ainda não commitadas no `main` (constitution v2.1.0, GitVersion, compose do frontend,
  correção de casing dos imports) vieram para este branch e entram junto, ou são commitadas antes do
  início da implementação.
