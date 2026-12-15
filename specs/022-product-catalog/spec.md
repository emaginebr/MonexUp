# Feature Specification: Cadastro de produtos da rede

**Feature Branch**: `022-product-catalog`
**Created**: 2026-12-14
**Status**: Draft
**Input**: User description: "Implemente um cadastro de produtos: pode ser simples (só código, nome e valor da comissão) ou complexo; categorias; descrição e fotos; valor fixo ou livre; comissão fixa ou porcentagem; preço de entrega que não entra na porcentagem; tipo Compra ou Assinatura, podendo ser marcado como doação; frequência única, mensal, bimestral, trimestral, semestral ou anual."

## Contexto

Hoje o MonexUp não tem produtos:

- O membro da rede cria uma cobrança digitando descrição, valor e frequência livremente.
- A comissão sai só das porcentagens da rede e do perfil do vendedor.
- A constitution proíbe cadastro de produto (`TODO(api-vendas)`), à espera de uma API de vendas futura.

Esta feature cria um catálogo de produtos **por rede** e passa a exigir um produto em toda cobrança nova.

Decisões do usuário:

| Tema | Decisão |
|---|---|
| Constitution | Emenda liberando **só o cadastro** de produtos e categorias por rede, usado na criação de cobranças. Vitrine, loja pública, página pública de produto e compra sem o membro continuam proibidas. `TODO(api-vendas)` é resolvido por esta feature. |
| Quem cadastra | Dono/administrador da rede. Os demais membros só escolhem produtos ao cobrar. |
| Cobranças | Toda cobrança nova exige um produto. A cobrança avulsa (sem produto) deixa de existir. |
| Comissão | A comissão do produto é o **total** a distribuir. A divisão entre rede e vendedor segue as regras atuais de rede e perfil. Produto sem comissão própria usa as porcentagens da rede, como hoje. |

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Administrador cadastra um produto simples (Priority: P1)

O administrador da rede cadastra um produto informando só o código, o nome, o valor e a comissão. O produto fica disponível para os membros da rede.

**Why this priority**: sem produto cadastrado nenhuma cobrança nova pode ser criada. É o mínimo para a rede continuar cobrando.

**Independent Test**: com um administrador, cadastrar "P001 – Consultoria", valor fixo R$ 100,00, comissão de 10%. Conferir que o produto aparece na lista da rede e que um membro comum não consegue editá-lo.

**Acceptance Scenarios**:

1. **Given** um administrador da rede, **When** ele salva um produto só com código, nome, valor fixo e comissão, **Then** o produto é criado como ativo, do tipo Compra, com frequência única e sem categoria.
2. **Given** um produto com código "P001" na rede, **When** o administrador tenta criar outro produto "P001" na mesma rede, **Then** o sistema recusa com a mensagem "Já existe um produto com este código nesta rede".
3. **Given** um membro que não é administrador, **When** ele tenta criar, editar ou desativar um produto, **Then** o sistema recusa a ação.
4. **Given** um produto com cobranças já criadas, **When** o administrador o desativa, **Then** ele some da escolha de novas cobranças e as cobranças existentes continuam iguais.

---

### User Story 2 - Membro cria uma cobrança a partir de um produto (Priority: P1)

O membro escolhe um produto ativo da rede e informa os dados do cliente. A partir do produto, a cobrança recebe:

- o valor;
- a entrega;
- a frequência;
- a comissão;
- a marcação de doação.

**Why this priority**: é o uso do catálogo. Sem isto o produto não gera receita nem comissão.

**Independent Test**: criar uma cobrança do produto "P001", pagar em homologação e conferir no extrato a comissão calculada pelo produto.

**Acceptance Scenarios**:

1. **Given** um produto com valor fixo de R$ 100,00 e entrega de R$ 15,00, **When** o membro cria a cobrança, **Then** o cliente paga R$ 115,00 e o valor não pode ser alterado pelo membro.
2. **Given** um produto de valor livre, **When** o membro cria a cobrança, **Then** ele informa o valor (no mínimo R$ 5,00), e a entrega do produto, se houver, é somada.
3. **Given** um produto do tipo Assinatura, com frequência bimestral, **When** o cliente paga a primeira parcela, **Then** as próximas são cobradas a cada 2 meses.
4. **Given** um produto marcado como doação, **When** o cliente abre a página de pagamento, **Then** a cobrança aparece identificada como doação.
5. **Given** a tela de nova cobrança, **When** o membro tenta criar a cobrança sem escolher um produto, **Then** o sistema não deixa criar.
6. **Given** uma cobrança criada, **When** o administrador altera o preço, a comissão ou a entrega do produto, **Then** a cobrança existente e as parcelas futuras dela mantêm os valores do momento da criação.

---

### User Story 3 - Comissão do produto, fixa ou em porcentagem (Priority: P1)

Quando uma parcela é paga, o total de comissão vem do produto:

- **porcentagem**: aplicada sobre o valor pago **sem** a entrega;
- **valor fixo**: o mesmo valor em cada parcela paga.

Esse total é dividido entre a rede e o vendedor pelas regras atuais.

**Why this priority**: comissão é a razão de existir da rede de vendas. Um cálculo errado gera pagamento indevido.

**Independent Test**:

- produto a R$ 100,00, entrega R$ 20,00, comissão de 10%: o pagamento de R$ 120,00 gera R$ 10,00 de comissão total;
- mesmo produto com comissão fixa de R$ 7,00: gera R$ 7,00.

**Acceptance Scenarios**:

1. **Given** um produto com comissão de 10% e entrega de R$ 20,00, **When** uma parcela de R$ 120,00 é paga, **Then** a comissão total é R$ 10,00 (10% de R$ 100,00).
2. **Given** um produto com comissão fixa de R$ 7,00, **When** uma parcela é paga, **Then** a comissão total é R$ 7,00, dividida entre rede e vendedor na proporção das porcentagens atuais da rede e do perfil do vendedor.
3. **Given** um produto sem comissão própria, **When** uma parcela é paga, **Then** as comissões seguem as porcentagens atuais da rede e do perfil, calculadas sobre o valor sem a entrega.
4. **Given** uma comissão fixa maior que o valor do produto, **When** o administrador tenta salvar, **Then** o sistema recusa.
5. **Given** um pagamento estornado, **When** o estorno é aplicado, **Then** as comissões do produto são revertidas como as demais.

---

### User Story 4 - Categorias de produtos (Priority: P2)

O administrador cria categorias na rede e associa cada produto a uma delas. Assim o catálogo fica organizado e o membro filtra os produtos ao cobrar.

**Why this priority**: organização. Útil em redes com muitos produtos, mas o cadastro simples funciona sem categorias.

**Independent Test**: criar as categorias "Cursos" e "Mentorias", associar produtos a elas e filtrar a lista por categoria.

**Acceptance Scenarios**:

1. **Given** um administrador, **When** ele cria a categoria "Cursos", **Then** ela aparece na escolha de categoria do produto.
2. **Given** uma categoria com produtos, **When** o administrador tenta excluí-la, **Then** o sistema recusa e pede para mover ou remover os produtos antes.
3. **Given** uma lista de produtos, **When** o membro filtra por "Cursos", **Then** só aparecem os produtos ativos dessa categoria.

---

### User Story 5 - Descrição e fotos do produto (Priority: P3)

O administrador adiciona uma descrição e fotos ao produto. A página de pagamento do cliente mostra o nome, a descrição e a foto principal do produto cobrado.

**Why this priority**: melhora a apresentação e a confiança do cliente, mas não muda o fluxo de cobrança.

**Independent Test**: enviar duas fotos a um produto, marcar uma como principal e abrir a página de pagamento de uma cobrança desse produto.

**Acceptance Scenarios**:

1. **Given** um produto, **When** o administrador envia uma foto JPG, PNG ou WebP de até 5 MB, **Then** a foto aparece na galeria do produto.
2. **Given** um produto com várias fotos, **When** o administrador marca uma como principal, **Then** ela vira a foto exibida na lista e na página de pagamento.
3. **Given** um arquivo que não é imagem, ou uma imagem com mais de 5 MB, **When** o administrador tenta enviar, **Then** o sistema recusa com uma mensagem clara.
4. **Given** um produto com 10 fotos, **When** o administrador tenta enviar a 11ª, **Then** o sistema recusa.

---

### Edge Cases

- **Valor livre abaixo do mínimo:** se o valor informado mais a entrega ficar abaixo de R$ 5,00, a cobrança é recusada (mínimo por cobrança da feature 021).
- **Comissão em porcentagem fora da faixa:** só de 0% a 100%.
- **Comissão fixa em produto de valor livre:** é aceita. Se, na cobrança, o valor informado ficar abaixo da comissão fixa, a cobrança é recusada.
- **Tipo e frequência incoerentes:**
  - produto do tipo Compra só aceita frequência única;
  - produto do tipo Assinatura só aceita frequência mensal, bimestral, trimestral, semestral ou anual.
- **Doação:** pode ser Compra ou Assinatura. A marcação não altera o cálculo de comissão.
- **Excluir produto:**
  - produto com cobranças só pode ser desativado;
  - produto sem cobranças pode ser excluído, junto com as fotos dele.
- **Produto desativado com assinatura em andamento:** a assinatura continua sendo cobrada até ser cancelada.
- **Cobranças anteriores a esta feature (sem produto):** continuam visíveis e pagáveis como antes. Na lista, aparecem com a descrição original.
- **Código do produto:** sem diferenciar maiúsculas e minúsculas, sem espaços nas pontas e com até 30 caracteres.
- **Entrega zero ou vazia:** o produto não tem entrega.

## Requirements *(mandatory)*

### Functional Requirements

**Produto**

- **FR-001**: O sistema MUST permitir que o administrador da rede crie, edite, ative, desative e exclua produtos da própria rede. Os demais membros só consultam.
- **FR-002**: Os campos obrigatórios do produto MUST ser:
  - código, único por rede, com até 30 caracteres;
  - nome, com até 120 caracteres;
  - tipo de preço: fixo ou livre;
  - valor, obrigatório quando o preço é fixo, de no mínimo R$ 5,00.
- **FR-003**: Os campos opcionais do produto MUST ser:
  - categoria;
  - descrição, com até 4.000 caracteres;
  - valor de entrega, maior ou igual a zero;
  - comissão;
  - fotos.
- **FR-004**: A comissão do produto MUST ser de um destes tipos:
  - **porcentagem**: de 0 a 100, com até duas casas decimais;
  - **valor fixo**: maior que zero e não maior que o valor do produto, quando o preço é fixo.
- **FR-005**: O produto MUST ter um tipo: **Compra** ou **Assinatura**. Ele pode ainda ser marcado como **doação**, independentemente do tipo.
- **FR-006**: A frequência do produto MUST seguir o tipo:
  - Compra usa sempre a frequência **única**;
  - Assinatura usa uma destas: **mensal**, **bimestral**, **trimestral**, **semestral** ou **anual**.
- **FR-007**: Novos produtos MUST seguir estes padrões quando o campo não for informado:
  - tipo Compra;
  - frequência única;
  - preço fixo;
  - sem entrega;
  - não doação;
  - ativo.
- **FR-008**: Produto com cobranças MUST NOT ser excluído, só desativado. Produto desativado MUST NOT aparecer na escolha de novas cobranças.

**Categoria e fotos**

- **FR-009**: O administrador MUST poder criar, renomear e excluir categorias da rede. O nome da categoria é único por rede. Categoria com produtos MUST NOT ser excluída.
- **FR-010**: Cada produto MUST aceitar até 10 fotos:
  - formatos JPG, PNG ou WebP;
  - até 5 MB cada;
  - uma delas marcada como principal; sem escolha, a primeira enviada.
  - Remover a foto principal promove a próxima.

**Cobrança**

- **FR-011**: Toda cobrança nova MUST referenciar um produto ativo da mesma rede. Criar cobrança sem produto MUST ser recusado.
- **FR-012**: Ao criar a cobrança, o sistema MUST copiar do produto, e nunca recalcular depois:
  - código e nome;
  - valor (fixo, ou o valor livre informado pelo membro);
  - entrega;
  - frequência;
  - marcação de doação;
  - comissão, com o tipo e o valor dela.
- **FR-013**: O valor de cada parcela MUST ser o valor do produto (ou o valor informado) mais a entrega. Ele MUST ser de no mínimo R$ 5,00.
- **FR-014**: A frequência **bimestral** (a cada 2 meses) MUST ser suportada nas cobranças recorrentes, ao lado das já existentes.
- **FR-015**: A página de pagamento do cliente MUST mostrar:
  - o nome do produto;
  - a descrição;
  - a foto principal;
  - o valor do produto e o da entrega, separados;
  - a frequência;
  - a indicação "Doação", quando for o caso.

**Comissão**

- **FR-016**: Para cada parcela paga de uma cobrança com comissão de produto, a comissão total MUST ser calculada assim:
  - **porcentagem**: a porcentagem do produto sobre o valor pago **menos** a entrega;
  - **valor fixo**: o valor fixo do produto.
- **FR-017**: A comissão total do produto MUST ser dividida entre a rede e o vendedor na proporção atual entre a comissão da rede e a do perfil do vendedor. Se as duas forem zero, o total vai para o vendedor.
- **FR-018**: Em cobrança de produto sem comissão própria, as comissões MUST seguir as porcentagens atuais da rede e do perfil, aplicadas sobre o valor pago menos a entrega.
- **FR-019**: A taxa da plataforma (plano gratuito) e as regras de estorno das comissões MUST continuar valendo sem mudança.

**Consulta**

- **FR-020**: Os membros da rede MUST poder listar e buscar os produtos ativos:
  - por nome ou código;
  - com filtro por categoria;
  - com paginação.
- **FR-021**: O administrador MUST ver também os produtos inativos e poder filtrar por situação.

### Key Entities

- **Categoria de produto**: agrupa produtos de uma rede. Tem nome, único na rede.
- **Produto**: item que a rede vende. Pertence a uma rede e, opcionalmente, a uma categoria. Tem:
  - código, nome e descrição;
  - tipo de preço (fixo ou livre) e valor;
  - entrega;
  - comissão, com o tipo (porcentagem ou fixa) e o valor;
  - tipo (Compra ou Assinatura) e frequência;
  - marcação de doação;
  - situação (ativo ou inativo).
- **Foto do produto**: imagem ligada a um produto, com ordem e marcação de principal.
- **Cobrança (existente)**: passa a referenciar o produto e a guardar uma cópia dos dados comerciais dele no momento da criação (nome, valores, entrega, frequência, doação e comissão).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Um administrador cadastra um produto simples (código, nome, valor e comissão) em menos de 1 minuto.
- **SC-002**: Um membro cria uma cobrança a partir de um produto em menos de 1 minuto, sem digitar valor nem frequência quando o preço é fixo.
- **SC-003**: Em 100% das parcelas pagas, a comissão total confere com a regra do produto (porcentagem sobre o valor sem entrega, ou valor fixo), com tolerância de um centavo.
- **SC-004**: Alterar um produto não muda o valor nem a comissão de nenhuma cobrança já criada (0 divergências na conferência).
- **SC-005**: Nenhum membro sem papel de administrador consegue criar, alterar ou excluir produtos ou categorias.
- **SC-006**: A busca de produtos de uma rede com até 1.000 produtos devolve resultados em menos de 2 segundos.

## Assumptions

- **"Administrador da rede":** é o papel de gestão já existente na rede (Network Manager). Não é criado papel novo.
- **Escopo das categorias:** cada produto tem no máximo uma categoria. Categorias não têm subcategorias.
- **Divisão da comissão:** "segue as regras atuais" significa manter a proporção entre a porcentagem da rede e a do perfil do vendedor. Os valores são arredondados no centavo, e a diferença de arredondamento fica com o vendedor.
- **Valor livre:**
  - o membro informa o valor ao criar a cobrança;
  - o cliente não escolhe o valor;
  - não há página pública de compra.
- **Fotos:** guardadas no armazenamento de arquivos já usado pelo projeto.
- **Cobranças antigas:** as cobranças anteriores a esta feature não são migradas para produtos. Elas mantêm a descrição e as comissões calculadas pelas regras antigas.
- **Fora de escopo:**
  - vitrine ou loja pública;
  - carrinho com vários produtos;
  - estoque;
  - variações de produto (tamanho, cor);
  - cupons;
  - importação em massa;
  - compra iniciada pelo cliente.
- **Constitution:** esta feature depende de uma emenda que libera o cadastro de produtos e categorias por rede, mantendo a proibição de vitrine e checkout público. A emenda resolve `TODO(api-vendas)`.
