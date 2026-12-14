# Research: Retirar a loja virtual (Lofn)

## R1 — O que depende do Lofn hoje

- **Decision**: inventário por camada (ver plan.md). Dependências que **não** são óbvias pelo nome:
  - `SubscriptionService.CreatePixPayment` (chamado por `Order/createPixPayment`) busca o produto no
    Lofn: é o checkout de produto, assinatura **e** doação.
  - Blocos `Plan3ColsPart`/`Plan4ColsPart` listam produtos do Lofn (planos = produtos com
    frequência). Saem junto com `ProductListPart` e `Product01Part`.
  - `BillingService` (extrato) e `OrderService` (detalhe/lista) consultam o Lofn por item para
    montar nome do produto.
  - `ProxyPayService.CreateQRCode` recebe `LofnProductInfo`; único chamador é `SubscriptionService`.
  - `vite.config.ts` tem alias `nauth-react → lofnAuthCompat.ts` só por causa do `lofn-react`.
  - `globals.css` importa `lofn-react/styles` em `layer(components)` e neutraliza `transform` de
    `-translate-x/y-1/2` por causa do CSS v3 do Lofn (spec 018).
- **Rationale**: evita deixar código morto ou quebrar build por referência remanescente.

## R2 — Checkout PIX

- **Decision**: remover `Order/createPixPayment`, `SubscriptionService` e `ProxyPayService.CreateQRCode`.
  Manter `Order/checkPixStatus`, `Order/simulatePixPayment` (dev), `Billing/paymentCompleted`, o
  fluxo de confirmação e geração de comissões (`BillingService`), e o provisionamento de loja no
  ProxyPay (usado por Cobranças).
- **Rationale**: FR-005 (sem compra nova) + FR-006 (PIX já emitido continua confirmável).
- **Alternatives**: manter o endpoint retornando 410 — descartado (nenhum cliente restante o chama).

## R3 — Itens de pedido sem catálogo

- **Decision**: `OrderItemInfo.Product` é removido; o item expõe `productId`, `quantity`,
  `price`/valor. A descrição do extrato passa a ser `"Produto #<id> (<qtd>)"` (texto do backend,
  como já era o fallback `"?"`). O frontend mostra o código via chave i18n `product_code`.
- **Rationale**: sem fonte de nome; nenhuma chamada externa por item (SC-004).
- **Alternatives**: copiar nomes do Lofn antes de desligar — descartado pela spec (premissa).

## R4 — Banco de dados

- **Decision**: migração `RemoveLofn`: `DropTable("monexup_product_links")` e
  `DropColumn("lofn_store_id", "monexup_networks")`. `Down` recria a estrutura vazia.
- **Rationale**: premissa da spec (vínculos descartados). Pedidos não são tocados.
- **Risco**: perda de dados irreversível em produção (os vínculos). Aceito pela spec.

## R5 — Blocos de template salvos no Dedalo

- **Decision**: manter os valores de `WebsitePartEnum` dos blocos removidos (para reconhecer o tipo)
  e não renderizar nada para eles; tirá-los da lista de blocos do `EditMode`.
- **Rationale**: páginas já configuradas no Dedalo continuam com esses blocos; precisam ser
  ignorados sem erro (FR-009). Não alteramos dados no Dedalo.
- **Alternatives**: apagar do enum — descartado (tipo desconhecido poderia cair no `default` e
  quebrar a ordem/exibição).

## R6 — Rotas antigas

- **Decision**: `Navigate replace` do react-router (ver contracts/routes.md). Admin → `/admin/dashboard`;
  vitrine e produto do vendedor → página do vendedor; produto da rede → página da rede;
  `checkout/success` → `/`.
- **Rationale**: FR-002/FR-004, SC-002.

## R7 — localStorage

- **Decision**: no bootstrap do app, `localStorage.removeItem("mnx.productLink.pending")`.
- **Rationale**: edge case da spec; chave órfã sem uso.

## R8 — Constitution

- **Decision**: emenda PATCH 2.1.5 → 2.1.6 via `/speckit.constitution`: remover Lofn de "V.
  Integrações Externas" e da tabela de variáveis (`VITE_LOFN_API_URL`); ajustar
  `TODO(auth-integracoes)` (só ProxyPay); adicionar `TODO(api-vendas)`.
- **Rationale**: FR-012; constitution só muda pelo fluxo próprio.
