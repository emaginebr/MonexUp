# Feature Specification: Logomarca no menu lateral do admin

**Feature Branch**: `023-admin-sidebar-logo`
**Created**: 2026-12-17
**Status**: Draft
**Input**: User description: "Na logomarca do admin deve ficar alinhada a esquerda, e quando o menu lateral for recolhido, deve mostrar apenas a parte laranja da logo. Pode se basear no projeto Viralt"

## Contexto

Hoje a área administrativa (`/admin/**`) usa a mesma barra superior das páginas públicas.

- A logomarca MonexUp fica nessa barra, dentro de uma faixa de largura máxima centralizada. Em telas largas, ela fica longe da borda esquerda e não se alinha ao menu lateral.
- O menu lateral pode ser expandido ou recolhido (só ícones), mas a logomarca não acompanha esse estado.

A logomarca completa tem duas partes:

- **Escrita**: "monex", em branco, com o slogan "VENCA. GANHE EVOLUA.".
- **Símbolo**: o quadrado laranja com "up".

Referência: no painel do projeto Viralt, a logomarca fica no topo do menu lateral, alinhada à esquerda. Com o menu recolhido, aparece só o símbolo, centralizado na largura do menu. No desktop, a barra superior do painel não repete a logomarca.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Logomarca alinhada à esquerda no admin (Priority: P1)

Um membro logado entra em qualquer página do admin com o menu lateral expandido. A logomarca completa aparece no topo do menu lateral, alinhada à esquerda, na mesma coluna dos itens do menu. Ela não fica deslocada para o centro da tela.

**Why this priority**: É o pedido principal. A identidade visual do painel fica coerente com o menu lateral.

**Independent Test**: Abrir `/admin/dashboard` com o menu expandido, em larguras de tela de 1024 px a 2560 px. A logomarca deve estar sempre encostada à esquerda, no topo do menu lateral.

**Acceptance Scenarios**:

1. **Given** um membro logado com o menu lateral expandido, **When** abre qualquer página `/admin/**`, **Then** a logomarca completa aparece no topo do menu lateral, alinhada à esquerda com o mesmo recuo dos itens do menu.
2. **Given** uma tela larga (ex.: 1920 px ou mais), **When** o admin é exibido, **Then** a logomarca continua junto à borda esquerda, e não no início de uma faixa centralizada.
3. **Given** a logomarca no topo do menu lateral, **When** o membro clica nela, **Then** vai para a página inicial, como acontece hoje.
4. **Given** uma página do admin no desktop, **When** ela é exibida, **Then** a logomarca aparece uma única vez na tela, sem cópia na barra superior.

---

### User Story 2 - Só o símbolo laranja com o menu recolhido (Priority: P1)

O membro recolhe o menu lateral. A logomarca passa a mostrar só o símbolo (quadrado laranja com "up"), centralizado na largura do menu recolhido. Ao expandir o menu, a logomarca completa volta.

**Why this priority**: Faz parte do pedido. Sem isso, a logomarca completa não cabe no menu recolhido.

**Independent Test**: No admin, recolher e expandir o menu pelo botão de alternância e conferir a logomarca nos dois estados. Depois recarregar a página com o menu recolhido.

**Acceptance Scenarios**:

1. **Given** o menu lateral expandido, **When** o membro recolhe o menu, **Then** a logomarca mostra só o símbolo laranja, centralizado, sem a escrita "monex" e sem o slogan.
2. **Given** o menu lateral recolhido, **When** o membro expande o menu, **Then** a logomarca completa volta, alinhada à esquerda.
3. **Given** o menu recolhido e a escolha já salva, **When** o membro recarrega a página ou navega para outra página do admin, **Then** o símbolo sozinho continua aparecendo, sem mostrar a logomarca completa por um instante.
4. **Given** o menu recolhido, **When** o membro clica no símbolo, **Then** vai para a página inicial.

---

### Edge Cases

- **Tela estreita (menos de 1024 px)**: o menu já começa recolhido por padrão. A logomarca segue o estado do menu: só o símbolo quando recolhido, logomarca completa quando o membro expande.
- **Imagem que não carrega**: o link continua com o nome acessível "MonexUp" e o menu continua utilizável.
- **Páginas fora do admin** (home, login, `/pay/{code}`, páginas da rede): continuam iguais, com a logomarca completa na barra superior.
- **Rolagem da página**: a logomarca acompanha o menu lateral e continua visível no topo dele, como o restante do menu.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Em toda página `/admin/**` com o menu expandido, o sistema DEVE exibir a logomarca completa no topo do menu lateral, alinhada à esquerda com o mesmo recuo dos itens do menu.
- **FR-002**: Com o menu recolhido, o sistema DEVE exibir só o símbolo laranja ("up"), centralizado na largura do menu, sem a escrita "monex" e sem o slogan.
- **FR-003**: A troca entre logomarca completa e símbolo DEVE acontecer no mesmo instante da troca de estado do menu. Isso vale para o clique no botão, o recarregamento da página e a navegação entre páginas, que respeitam o estado salvo.
- **FR-004**: Nas páginas do admin em que o menu lateral está visível, a barra superior NÃO DEVE repetir a logomarca. Ela aparece uma única vez na tela.
- **FR-005**: A logomarca e o símbolo DEVEM levar à página inicial quando clicados e DEVEM ter o nome acessível "MonexUp".
- **FR-006**: O símbolo DEVE manter as proporções e as cores da logomarca original, sem distorção nem recorte de partes da escrita.
- **FR-007**: Páginas fora de `/admin/**` NÃO DEVEM mudar.
- **FR-008**: Os demais elementos da barra superior do admin (seletor de rede, idioma, menu do usuário) DEVEM continuar disponíveis e funcionando como hoje.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Em 100% das páginas `/admin/**`, com telas de 1024 px a 2560 px e o menu expandido, a borda esquerda da logomarca fica a até 24 px da borda esquerda do menu lateral.
- **SC-002**: Em 100% das alternâncias do menu, a logomarca exibida corresponde ao estado: completa quando expandido, só o símbolo quando recolhido.
- **SC-003**: Ao recarregar qualquer página do admin com o menu recolhido, nenhum quadro mostra a logomarca completa.
- **SC-004**: Em cada página do admin, a logomarca aparece uma única vez.
- **SC-005**: A aparência das páginas fora do admin não muda (comparação visual antes/depois sem diferença na barra superior).

## Assumptions

- O símbolo é a parte laranja já existente na logomarca atual (quadrado com "up"). Ele será extraído dessa arte, sem redesenho.
- O fundo do menu lateral é escuro, então a logomarca completa usa a mesma versão de escrita branca usada hoje na barra superior.
- Como no Viralt, a logomarca sai da barra superior do admin e passa para o topo do menu lateral. A barra superior do admin mantém os demais controles.
- A preferência de menu recolhido/expandido continua salva no navegador, como hoje. Esta feature não muda essa regra, só faz a logomarca seguir o estado.
- Não há mudança de backend, dados ou permissões. A mudança é só na interface do admin.
