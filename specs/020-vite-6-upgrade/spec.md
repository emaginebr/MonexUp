# Feature Specification: Atualizar a ferramenta de build do frontend (Vite 5 → 6)

**Feature Branch**: `020-vite-6-upgrade`
**Created**: 2026-12-14
**Status**: Draft
**Input**: User description: "Atualizar o Vite 5.x para 6.x"

## Contexto

A constitution do projeto exige a ferramenta de build do frontend na versão 6.x, e o projeto ainda
usa a 5.x (`TODO(vite)`). A atualização é interna: nenhum usuário final deve perceber diferença no
site. O ganho é conformidade com a constitution, versão com suporte e base para as próximas
atualizações das ferramentas de teste e de estilo.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Site continua funcionando igual após a atualização (Priority: P1)

Visitantes, vendedores e gestores usam o site (home, login, painel, equipes, pedidos, extrato,
cobranças, páginas da rede e do vendedor) sem nenhuma diferença visível ou funcional depois da
atualização.

**Why this priority**: a atualização só vale se nada quebrar para quem usa o produto.

**Independent Test**: gerar a versão de produção, subir no ambiente local e percorrer as telas
principais comparando com a versão anterior.

**Acceptance Scenarios**:

1. **Given** a versão atualizada publicada no ambiente local, **When** o usuário abre home, login,
   painel, equipes, pedidos, extrato e cobranças, **Then** as telas aparecem e funcionam como antes,
   sem erros no console do navegador.
2. **Given** um endereço interno do site acessado diretamente (ex.: página do painel), **When** a
   página é recarregada, **Then** ela abre normalmente.
3. **Given** a versão atualizada, **When** o site busca dados da API, **Then** as chamadas usam os
   mesmos endereços configurados antes (variáveis públicas do build preservadas).

---

### User Story 2 - Desenvolvimento e testes seguem funcionando (Priority: P1)

O time de desenvolvimento continua rodando o servidor local, os testes automatizados e o build de
produção com os mesmos comandos de antes.

**Why this priority**: sem isso a atualização trava o trabalho do time.

**Independent Test**: executar os comandos documentados de desenvolvimento, teste e build.

**Acceptance Scenarios**:

1. **Given** o projeto atualizado, **When** o desenvolvedor roda o servidor local, **Then** o site
   abre na mesma porta de antes e recarrega ao editar arquivos.
2. **Given** o projeto atualizado, **When** os testes automatizados rodam, **Then** todos passam.
3. **Given** o projeto atualizado, **When** o build de produção roda (local, Docker e pipeline de
   deploy), **Then** termina sem erros.
4. **Given** o projeto atualizado, **When** o app Android é gerado a partir do build web, **Then**
   o processo continua funcionando como antes.

---

### User Story 3 - Documentação e constitution refletem a versão nova (Priority: P2)

Quem consulta a constitution, o guia do projeto e o README encontra a versão correta da ferramenta
de build e não há mais pendência registrada sobre ela.

**Why this priority**: mantém a documentação confiável; não afeta o funcionamento.

**Independent Test**: ler a constitution e os documentos e conferir versão e lista de pendências.

**Acceptance Scenarios**:

1. **Given** a atualização concluída, **When** alguém lê a lista de pendências da constitution,
   **Then** `TODO(vite)` não aparece mais como pendente.
2. **Given** a atualização concluída, **When** alguém lê o guia do projeto e o README, **Then** a
   versão citada da ferramenta de build é a 6.x.

### Edge Cases

- Ferramentas auxiliares (testes, plugins de estilo e de React, caminhos) que só funcionam com a
  versão antiga: devem ser atualizadas juntas para versões compatíveis.
- Dependências do projeto que declaram suporte só à versão antiga: a instalação deve terminar sem
  conflitos não resolvidos.
- Avisos novos de configuração obsoleta durante o build: devem ser corrigidos, não ignorados.
- Tamanho do pacote final: não deve crescer de forma relevante.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O frontend MUST usar a ferramenta de build na versão 6.x.
- **FR-002**: As ferramentas que dependem dela (testes automatizados e plugins) MUST estar em
  versões compatíveis com a 6.x.
- **FR-003**: Os comandos de desenvolvimento, teste e build MUST continuar os mesmos.
- **FR-004**: O servidor local MUST continuar na mesma porta e o build MUST continuar gerando os
  arquivos na mesma pasta de saída.
- **FR-005**: As variáveis públicas usadas no build MUST continuar sendo lidas da mesma forma.
- **FR-006**: O build MUST funcionar no ambiente local, na imagem Docker e na pipeline de deploy.
- **FR-007**: Todas as telas existentes MUST continuar funcionando sem regressões visuais ou
  funcionais.
- **FR-008**: A constitution MUST deixar de listar `TODO(vite)` como pendente, e a documentação
  MUST citar a versão 6.x.

### Key Entities

Não se aplica (sem dados novos ou alterados).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% dos testes automatizados do frontend passam após a atualização.
- **SC-002**: O build de produção termina sem erros em 100% dos ambientes (local, Docker e
  pipeline).
- **SC-003**: Nenhuma das telas principais (home, login, painel, equipes, pedidos, extrato,
  cobranças, páginas da rede e do vendedor) apresenta erro ou diferença visível na verificação
  manual.
- **SC-004**: O tamanho total do pacote final não cresce mais de 5% em relação ao atual.
- **SC-005**: A lista de pendências da constitution fica sem o item da ferramenta de build.

## Assumptions

- A atualização vai para a última versão estável da linha 6.x (não 7.x), conforme a constitution.
- O pacote de testes é atualizado para a linha compatível com a 6.x; os testes existentes não
  precisam ser reescritos além de ajustes de compatibilidade.
- O app Android (Capacitor) continua usando a pasta de saída do build web; nenhuma mudança no app
  nativo é necessária.
- O backend não é afetado.
- O ambiente de build (Node 22 nas imagens Docker e na pipeline) atende ao requisito da 6.x.
