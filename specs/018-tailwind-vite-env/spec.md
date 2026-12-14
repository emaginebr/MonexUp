# Feature Specification: Frontend com um só sistema visual e variáveis de ambiente padronizadas

**Feature Branch**: `018-tailwind-vite-env`
**Created**: 2026-12-13
**Status**: Draft
**Input**: User description: "Implemente as correções do TODO: frontend-ui: trocar Bootstrap 5, React-Bootstrap e MUI 6 por Tailwind 4; frontend-env: renomear REACT_APP_* para VITE_* e tirar o mapeamento do vite.config.ts"

Resolve os itens `TODO(frontend-ui)` e `TODO(frontend-env)` da constitution do projeto.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Usuário usa o site sem regressão visual nem funcional (Priority: P1)

Visitantes, vendedores, gestores de rede e administradores continuam usando todas as telas do
MonexUp (vitrine da rede, cadastro e login, painel, redes, vendedores, produtos, pedidos, faturas,
checkout PIX, perfil) com a mesma aparência de marca e os mesmos fluxos, agora construídos sobre um
único sistema visual em vez de três bibliotecas sobrepostas.

**Why this priority**: É o objetivo da mudança e o maior risco: trocar a base visual não pode
quebrar nenhum fluxo de quem usa o site (inclusive pagamentos).

**Independent Test**: Percorrer cada tela do site em desktop e celular e completar os fluxos
principais (cadastro, login, criar rede, convidar, cadastrar produto, comprar com PIX).

**Acceptance Scenarios**:

1. **Given** a nova versão publicada, **When** o usuário navega por qualquer tela em desktop ou
   celular, **Then** o layout, os menus, formulários, tabelas, botões, cartões e janelas de diálogo
   aparecem completos, legíveis e utilizáveis, com as cores e a identidade do MonexUp.
2. **Given** um menu de navegação, **When** a tela é estreita (celular), **Then** o menu recolhe e
   pode ser aberto e fechado.
3. **Given** uma janela de diálogo (confirmação, imagem, formulário), **When** o usuário a abre,
   **Then** ela pode ser fechada pelo botão, pela tecla Esc e pelo clique fora, e o foco do teclado
   fica dentro dela enquanto está aberta.
4. **Given** um fluxo de pagamento PIX, **When** o usuário compra um produto, **Then** o QR Code e o
   acompanhamento do pagamento funcionam como antes.

---

### User Story 2 - Equipe configura o frontend com nomes de variáveis padrão (Priority: P2)

Quem implanta ou desenvolve o frontend configura os endereços das APIs e demais parâmetros públicos
com o prefixo padrão da ferramenta de build atual, sem camada de tradução de nomes antigos.

**Why this priority**: Remove uma adaptação herdada que confunde a configuração e pode mascarar
variáveis faltando; não afeta o usuário final diretamente.

**Independent Test**: Gerar o frontend local e de produção só com as variáveis no novo padrão e
confirmar que todas as integrações (API do MonexUp, produtos, templates, pagamentos) apontam para os
endereços configurados.

**Acceptance Scenarios**:

1. **Given** a configuração só com variáveis no novo padrão, **When** o frontend é gerado (local,
   Docker e pipeline de produção), **Then** cada integração usa o endereço configurado.
2. **Given** uma variável no padrão antigo, **When** o frontend é gerado, **Then** ela não é mais
   lida (não há mapeamento de compatibilidade).
3. **Given** o código do frontend, **When** se procura o prefixo antigo, **Then** não há nenhuma
   ocorrência em código, configuração, Dockerfiles, compose ou pipeline.

---

### User Story 3 - Visitante baixa um site mais leve (Priority: P3)

Com uma só base visual, o navegador baixa menos estilos e scripts.

**Why this priority**: Ganho secundário que decorre naturalmente das histórias anteriores.

**Independent Test**: Comparar o tamanho total dos arquivos de estilo e script gerados antes e
depois da mudança.

**Acceptance Scenarios**:

1. **Given** o build de produção, **When** comparado ao build anterior, **Then** o total de estilos
   e scripts entregues é menor.

---

### Edge Cases

- Componentes de terceiros embutidos (gestão de produtos e pagamento PIX) que dependiam dos estilos
  antigos continuam legíveis e utilizáveis.
- Conteúdo de templates vindo do CMS externo que usa classes de estilo antigas continua com
  aparência aceitável.
- Telas com tabelas largas em celular rolam horizontalmente em vez de quebrar o layout.
- Tema claro/escuro existente continua funcionando nas telas que já o suportam.
- Variável obrigatória ausente no build: o problema aparece de forma clara, sem cair silenciosamente
  em um endereço errado.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O frontend MUST deixar de depender de Bootstrap 5, React-Bootstrap e Material UI 6
  (nenhuma dessas bibliotecas instalada nem importada, nem a folha de estilos do Bootstrap).
- **FR-002**: Toda a interface MUST usar um único sistema de estilos utilitários na versão 4 do
  Tailwind CSS, com os tokens de marca do MonexUp (cores, tipografia, espaçamentos) já definidos.
- **FR-003**: Cada tela existente MUST manter seus elementos, textos (nos 4 idiomas) e fluxos;
  nenhuma funcionalidade pode ser removida.
- **FR-004**: Componentes interativos (menus recolhíveis, menus suspensos, janelas de diálogo,
  abas, avisos) MUST continuar acessíveis por teclado e leitores de tela.
- **FR-005**: O layout MUST continuar responsivo do celular (≥ 360 px) ao desktop.
- **FR-006**: Variáveis públicas do frontend MUST usar o prefixo `VITE_` em todo lugar (código,
  arquivos de ambiente, Dockerfiles, compose local, pipeline de produção e documentação).
- **FR-007**: A configuração do build MUST deixar de traduzir variáveis `REACT_APP_*`/`process.env`
  (sem mapeamento de compatibilidade).
- **FR-008**: Os testes automatizados do frontend MUST continuar passando, e o build de produção
  MUST concluir sem erros.
- **FR-009**: A pipeline de produção MUST publicar o frontend com as variáveis no novo padrão, sem
  passo manual extra.

### Key Entities

- **Variável pública de configuração do frontend**: nome (prefixo `VITE_`), valor por ambiente
  (local, Docker, produção), integração que configura (API MonexUp, Lofn, Dedalo, ProxyPay, nome do
  site, flags de produção).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% das telas existentes (31 páginas e o painel administrativo) abrem e completam
  seus fluxos principais após a mudança, em desktop e celular.
- **SC-002**: Zero referências às bibliotecas visuais antigas e ao prefixo de variável antigo no
  repositório (exceto histórico de specs).
- **SC-003**: O tamanho total de estilos e scripts do build de produção diminui em relação ao build
  atual.
- **SC-004**: O fluxo de compra com PIX é concluído do início ao QR Code sem erro visual ou
  funcional.
- **SC-005**: Uma pessoa nova consegue configurar o frontend lendo só o arquivo de exemplo de
  variáveis, sem conhecer o padrão antigo.

## Assumptions

- O visual atual (identidade, cores, tipografia do MonexUp) é a referência; não é um redesenho. Pequenas
  diferenças de espaçamento são aceitáveis desde que a tela continue completa e legível.
- Os tokens de design já existentes no projeto (cores, tipografia) são reaproveitados.
- Componentes de UI acessíveis já usados no projeto (base Radix, padrão shadcn/ui) são a base para
  menus, diálogos e afins.
- Os pacotes externos `lofn-react` e `proxypay-react` são mantidos; se dependerem de estilos
  Bootstrap, a mudança fornece o mínimo de estilos para eles continuarem legíveis, sem alterar esses
  pacotes.
- O pacote interno de templates (`src/packages/template`), que consome o CMS Dedalo, entra na
  migração.
- A atualização da ferramenta de build para a versão 6 (`TODO(vite)`) fica fora do escopo, salvo se
  o Tailwind 4 exigir.
- A ausência de um testador visual automatizado é suprida por verificação manual tela a tela.
