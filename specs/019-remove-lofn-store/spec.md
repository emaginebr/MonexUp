# Feature Specification: Retirar a loja virtual (Lofn) do MonexUp

**Feature Branch**: `019-remove-lofn-store`
**Created**: 2026-12-14
**Status**: Draft
**Input**: User description: "O MonexUp fornecia uma loja virtual para o usuário da rede vender seus produtos. Essa loja era feita atraves do Lofn. A ideia e retirar o Lofn do projeto. Futuramente as interações serão feitas atraves de API, que será implementada posteriormente"

## Contexto

Hoje o MonexUp oferece a cada rede e a cada vendedor uma loja virtual: cadastro de produtos,
categorias e filtros no painel, vitrine pública da rede e do vendedor, página de produto, blocos
de planos (assinaturas e doações, que também são produtos da loja) e compra por PIX. Todo o catálogo e a loja são mantidos por um serviço externo de e-commerce
(Lofn). Esse serviço deixa de fazer parte do MonexUp: a loja virtual sai do produto. A forma
futura de registrar vendas (uma API própria, para sistemas externos) é **outra** feature e não
faz parte desta.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Painel da rede sem gestão de loja (Priority: P1)

O gestor da rede e o vendedor entram no painel e não veem mais as opções de produtos,
categorias e filtros. O restante do painel (dashboard, rede, equipes, hierarquia, pedidos,
extrato, cobranças, estrutura de equipe, perfis e conta) continua funcionando como antes.

**Why this priority**: é a parte visível da retirada; sem ela o usuário encontraria telas que
não funcionam mais (o serviço de loja deixou de existir).

**Independent Test**: entrar como gestor e como vendedor, percorrer todo o menu do painel e
confirmar que nenhuma opção de loja aparece e que as demais telas abrem sem erro.

**Acceptance Scenarios**:

1. **Given** um gestor logado, **When** abre o menu do painel, **Then** não existem as entradas
   Produtos, Categorias e Filtros.
2. **Given** um gestor logado, **When** acessa diretamente um endereço antigo de gestão de
   produtos, categorias ou filtros, **Then** é levado ao dashboard do painel, sem tela de erro.
3. **Given** um gestor logado, **When** usa qualquer outra tela do painel, **Then** ela funciona
   igual a antes desta mudança.

---

### User Story 2 - Páginas públicas sem vitrine e sem compra (Priority: P1)

O visitante acessa a página pública da rede ou de um vendedor e vê o conteúdo da página
(apresentação, equipe, perfil) sem lista de produtos e sem blocos de planos. Endereços antigos de vitrine e de
produto não quebram: levam à página da rede ou do vendedor correspondente.

**Why this priority**: as páginas públicas são a porta de entrada da rede; não podem exibir
blocos vazios, erros ou um botão de compra que não funciona.

**Independent Test**: abrir a página de uma rede e de um vendedor, e os endereços antigos de
vitrine e de produto, e confirmar o conteúdo e os redirecionamentos.

**Acceptance Scenarios**:

1. **Given** uma rede cuja página tinha blocos de lista de produtos ou de planos, **When** o
   visitante abre a página da rede ou do vendedor, **Then** a página aparece completa, sem esses
   blocos e sem espaço vazio ou mensagem de erro no lugar.
2. **Given** um endereço antigo de vitrine (`/{rede}/store/{vendedor}`), **When** é acessado,
   **Then** o visitante é levado à página pública do vendedor na rede.
3. **Given** um endereço antigo de página de produto (da rede ou do vendedor), **When** é
   acessado, **Then** o visitante é levado à página pública da rede ou do vendedor.
4. **Given** qualquer página pública, **When** o visitante a percorre, **Then** não há opção de
   comprar produto, assinar plano ou fazer doação.
5. **Given** o editor de página da rede (modo de edição), **When** o gestor adiciona blocos,
   **Then** os blocos de lista de produtos, de produto e de planos não estão mais disponíveis.

---

### User Story 3 - Histórico financeiro preservado (Priority: P1)

Pedidos, faturas, comissões, extrato, saldo e saques já registrados continuam visíveis para
gestores e vendedores, mesmo que os produtos vendidos não existam mais no MonexUp.

**Why this priority**: são dados financeiros e de comissão; perdê-los ou exibi-los com erro
afeta pagamento de comissões e a confiança na rede.

**Independent Test**: com pedidos e comissões antigos no banco, abrir lista de pedidos, detalhe
do pedido, faturas e extrato, e conferir valores e datas iguais aos de antes da mudança.

**Acceptance Scenarios**:

1. **Given** pedidos antigos de produtos, **When** o gestor abre a lista e o detalhe do pedido,
   **Then** vê comprador, vendedor, valores, status, datas e faturas como antes, e cada item
   aparece identificado pelo código do produto, com quantidade e valor.
2. **Given** comissões geradas por pedidos antigos, **When** o vendedor abre o extrato, **Then**
   valores, status e datas são os mesmos de antes; a descrição usa o código do produto no lugar
   do nome.
3. **Given** o histórico financeiro, **When** é exibido, **Then** nenhuma tela depende de
   consultar o serviço de loja retirado e nenhuma fica lenta ou com erro por isso.

---

### User Story 4 - Projeto sem dependência do serviço de loja (Priority: P2)

A equipe técnica implanta e opera o MonexUp sem precisar do serviço de loja: não há
configuração, variável de ambiente, chamada, biblioteca ou documentação que o exija. A
documentação e as regras do projeto deixam de descrever a integração com a loja e registram que
a entrada de vendas por API é uma feature futura.

**Why this priority**: elimina custo de operação e pontos de falha, mas não muda o que o usuário
final vê.

**Independent Test**: subir o ambiente local e o de produção sem nenhuma configuração do serviço
de loja e procurar referências a ele no projeto (código, configuração, documentação).

**Acceptance Scenarios**:

1. **Given** o ambiente local e o de produção, **When** sobem sem nenhuma configuração do serviço
   de loja, **Then** todas as funcionalidades restantes funcionam.
2. **Given** o código, as configurações e a documentação, **When** se procura o nome do serviço
   de loja, **Then** ele só aparece em registros históricos (specs antigas, notas de versão,
   histórico de migrações do banco).
3. **Given** a constitution do projeto, **When** lida, **Then** não exige mais a integração com
   o serviço de loja e registra a futura API de vendas como pendência.

---

### Edge Cases

- Pedido antigo com vários itens: cada item aparece pelo código do produto, com quantidade e
  valor, e o total continua igual.
- Pedido antigo ainda aguardando pagamento PIX: o pagamento continua podendo ser confirmado e
  gerar as comissões normalmente; só não é possível criar pedido novo de produto.
- Endereço antigo de produto compartilhado em redes sociais ou salvo pelo visitante: não pode
  terminar em tela de erro (redireciona conforme a User Story 2).
- Página da rede configurada com blocos de produtos ou de planos: os blocos são ignorados na
  exibição sem quebrar a ordem dos demais.
- Tentativas pendentes de vínculo de produto guardadas no navegador de quem já usava o painel:
  são descartadas sem erro.
- Usuário logado na tela de produtos no momento da atualização: ao navegar, cai no dashboard.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O painel MUST deixar de oferecer cadastro, edição, listagem e busca de produtos,
  categorias e filtros, para gestores e vendedores.
- **FR-002**: Endereços antigos de gestão de produtos, categorias e filtros MUST redirecionar ao
  dashboard do painel.
- **FR-003**: As páginas públicas da rede e do vendedor MUST deixar de exibir lista de produtos,
  vitrine e página de produto, sem deixar blocos vazios ou mensagens de erro.
- **FR-004**: Endereços antigos de vitrine e de página de produto MUST redirecionar à página
  pública do vendedor (quando o endereço tiver vendedor) ou da rede.
- **FR-005**: O sistema MUST deixar de permitir a compra de produto, a assinatura de plano e a
  doação (criação de pedido e de cobrança PIX) pelo site.
- **FR-006**: Pedidos com pagamento PIX já emitido antes da mudança MUST continuar podendo ser
  confirmados e MUST gerar comissões como antes.
- **FR-007**: Pedidos, faturas, comissões, extrato, saldo e saques existentes MUST continuar
  consultáveis com os mesmos valores, status e datas; itens de pedido MUST ser identificados pelo
  código do produto quando o nome não estiver disponível.
- **FR-008**: Nenhuma tela ou operação restante MAY depender de consultar o serviço de loja.
- **FR-009**: O editor de páginas da rede MUST deixar de oferecer os blocos de lista de
  produtos, de produto e de planos; páginas já configuradas com eles MUST ser exibidas sem esses
  blocos.
- **FR-010**: Os vínculos entre produtos e redes/vendedores e o vínculo de cada rede com sua loja
  MUST ser retirados do MonexUp, junto com as operações que os mantinham.
- **FR-011**: A configuração (local, testes e produção), as variáveis de ambiente, a pipeline de
  implantação e as dependências do projeto MUST deixar de incluir o serviço de loja.
- **FR-012**: A documentação do projeto e a constitution MUST deixar de descrever a integração
  com a loja e MUST registrar a API de vendas como pendência futura.
- **FR-013**: Textos de interface que só existiam para a loja MUST ser removidos dos quatro
  idiomas suportados (pt, en, es, fr).
- **FR-014**: Testes automatizados que cobriam a loja MUST ser removidos ou ajustados, e a suíte
  restante MUST continuar passando.

### Key Entities

- **Pedido / Item de pedido**: continuam existindo; o item guarda o código do produto vendido,
  quantidade e valor. Passam a ser exibidos sem consultar o catálogo externo.
- **Comissão / Extrato / Fatura / Saque**: sem mudança de dados; só a descrição deixa de trazer
  o nome do produto.
- **Vínculo produto ↔ rede/vendedor**: retirado.
- **Vínculo rede ↔ loja**: retirado.
- **Blocos de página de produtos e de planos**: deixam de ser oferecidos e exibidos.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 0 opções de produtos, categorias ou filtros no menu do painel, para gestor e
  vendedor.
- **SC-002**: 100% dos endereços antigos de loja, produto e gestão de produtos levam a uma página
  válida (nenhuma tela de erro ou "página não encontrada").
- **SC-003**: 100% dos pedidos, faturas e comissões existentes continuam exibidos com os mesmos
  valores, status e datas de antes da mudança.
- **SC-004**: As telas de pedidos e extrato abrem sem nenhuma chamada ao serviço de loja e sem
  atraso causado por ele.
- **SC-005**: O ambiente local e o de produção sobem e funcionam sem nenhuma configuração do
  serviço de loja.
- **SC-006**: O nome do serviço de loja não aparece em código, configuração ou documentação
  atual (só em registros históricos).
- **SC-007**: A suíte de testes automatizados restante passa 100%.

## Assumptions

- A API de vendas para sistemas externos é uma feature futura e está fora do escopo; até lá não
  há nova forma de registrar vendas de produto no MonexUp.
- Os vínculos produto ↔ rede/vendedor e rede ↔ loja guardados no banco perdem o sentido sem o
  serviço de loja e são descartados (não há migração de dados para outro lugar). Pedidos e itens
  de pedido não são apagados.
- Nomes de produtos de pedidos antigos não são copiados para o MonexUp antes da retirada; o
  histórico passa a mostrar o código do produto.
- Os dados guardados no próprio serviço de loja (catálogo, imagens) não são apagados por esta
  feature: ficam sob responsabilidade de quem opera aquele serviço.
- Planos de assinatura e doações eram produtos da loja: saem junto com ela. Cobranças da rede
  (área "Cobranças"), a confirmação de PIX já emitido, o provedor de pagamento, equipes, convites,
  perfis e templates de página continuam como estão, exceto os blocos de produtos e de planos.
- A alteração na constitution é feita pelo fluxo próprio de emenda do projeto.
