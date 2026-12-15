# Pagamentos

> Visão geral do sistema de cobranças do MonexUp: fluxos, estados, rotas, configuração e cadastro do webhook.

**Created:** 2026-12-14
**Last Updated:** 2026-12-14

---

## Visão geral

O MonexUp cobra clientes por **PIX**, **boleto** e **cartão de crédito** (à vista) numa conta única de um provedor de pagamentos. O cliente paga numa página pública do próprio MonexUp (`/pay/<code>`), sem redirecionamento e sem páginas de terceiros. Esta feature (spec 021) substituiu o ProxyPay e o AbacatePay.

Regras centrais:

- **Provedor invisível**: nome, ids, URLs e mensagens do provedor nunca aparecem em telas, emails, respostas da API nem no bundle do frontend. Colunas do banco usam o prefixo `gateway_*`.
- **Confirmação conferida no provedor**: um aviso (webhook) nunca marca uma cobrança como paga sozinho. O backend consulta o pagamento no provedor (situação e valor) antes.
- **Comissões exatamente uma vez**: a geração é idempotente, mesmo com avisos repetidos.
- **Frontend nunca fala com o provedor**: tudo passa pela API do MonexUp.
- **Dados sensíveis**: número, validade e CVV do cartão não são gravados nem logados. O MonexUp guarda só bandeira e 4 últimos dígitos. CPF/CNPJ aparece sempre mascarado.
- **Cobrança parte de um produto**: `POST /Charge/create` exige `productId` (produto ativo da rede). O valor da parcela é o preço do produto (ou o valor livre informado) mais a entrega; frequência, doação e comissão vêm do produto. Veja [`PRODUCTS.md`](PRODUCTS.md).
- **Valor mínimo** R$ 5,00 por parcela (preço + entrega); PIX válido por 24 h; boleto vence em 3 dias corridos; fuso `America/Sao_Paulo`.

---

## Fluxos

### Cobrança avulsa

```mermaid
sequenceDiagram
    actor M as Membro (vendedor/gestor/admin)
    actor C as Cliente
    participant API as MonexUp API
    participant P as Provedor
    M->>API: POST /Charge/create
    API-->>M: orderId, publicCode, payUrl
    API-->>C: email com o link /pay/code
    C->>API: GET /pay/code
    C->>API: POST /pay/code/checkout (pix, boleto ou cartão)
    API->>P: cria a cobrança
    API-->>C: QR Code, linha digitável ou resultado do cartão
    loop a cada 3 s
        C->>API: GET /pay/code/status (lê só do banco)
    end
    P->>API: POST /webhooks/payments
    API->>P: confere situação e valor
    API-->>C: status paid (comissões geradas)
```

- Criar a cobrança não chama o provedor; a parcela é criada no checkout.
- PIX e boleto: trocar de forma de pagamento cancela a parcela aberta antes de criar a nova. PIX expirado pode ser gerado de novo na mesma página.
- Cartão: cobrança síncrona; recusa devolve mensagem neutra e permite nova tentativa (com limite por IP).
- O PDF do boleto é servido pela API (`/pay/{code}/boleto/{paymentId}.pdf`), nunca por redirecionamento.

### Cobrança recorrente

Frequências: mensal, bimestral, trimestral, semestral e anual, com data de início. A frequência vem do produto (produto do tipo Assinatura).

A página pública `/pay/{code}` mostra o bloco do produto: nome, descrição, foto principal, valor e entrega separados, frequência e o selo "Doação" quando aplicável (campos nulos em cobranças antigas).

- A primeira chamada de checkout cria a recorrência e fixa a forma de pagamento.
- **Cartão**: cada renovação é cobrada automaticamente no mesmo cartão (guardado pelo provedor). O cliente pode trocar o cartão em `POST /pay/{code}/card`.
- **PIX/boleto**: o provedor gera a nova parcela e o MonexUp envia ao cliente, por email, o link dela.
- Cada parcela paga gera suas comissões. Cancelar encerra a recorrência; parcelas pagas permanecem.

### Confirmação, webhook e conciliação

```mermaid
flowchart TD
    A[Aviso do provedor<br/>POST /webhooks/payments] --> B{Token do header<br/>válido?}
    B -- não --> X[401, corpo não lido]
    B -- sim --> C[Registra o evento<br/>idempotente]
    C --> D[Consulta o pagamento<br/>no provedor]
    D --> E{Valor igual<br/>ao gravado?}
    E -- sim --> F[Parcela Paid<br/>gera comissões uma vez]
    E -- não --> G[Cobrança UnderReview<br/>sem comissões, registrado]
    H[Worker a cada 10 min<br/>conciliação] --> D
```

- **Webhook**: autenticado pelo header `asaas-access-token`, comparado em tempo constante. Token inválido responde `401` sem ler o corpo. Depois de autenticado, responde sempre `200` (evento repetido, desconhecido ou com erro interno registrado), pois o provedor pausa a fila ao receber erro. O corpo nunca é logado.
- **Conciliação**: o `MonexUp.BackgroundService` roda a cada 10 minutos, consulta no provedor as parcelas pendentes e aplica as mesmas regras do webhook. Recupera avisos perdidos (alvo: até 15 minutos).
- **Aviso fora de ordem**: um "confirmado" depois de um "estornado" não reaplica o pagamento.

### Estorno

Pagamento estornado ou com chargeback, detectado pelo aviso ou pela conciliação, leva a parcela a `Refunded` e a cobrança a "Estornada". As comissões ainda não sacadas são revertidas, como já ocorria.

### Valor divergente

Se o valor confirmado no provedor difere do valor gravado, a cobrança vai para "Em revisão" (`UnderReview`), nenhuma comissão é gerada e o caso fica registrado para análise manual.

### Provedor fora do ar

O cliente vê "tente novamente em instantes". Nada é marcado como pago; a conciliação resolve depois.

---

## Estados

**Cobrança (Order)**: Aguardando pagamento, Paga, Em atraso, Em revisão, Estornada, Cancelada. A recorrente paga fica ativa (`active` na página pública).

**Parcela (`monexup_order_payments`)**:

| Valor | Nome | Significado |
|---|---|---|
| 1 | `Pending` | Aguardando pagamento |
| 2 | `Paid` | Paga (comissões geradas) |
| 3 | `Overdue` | Vencida sem pagamento |
| 4 | `Refused` | Cartão recusado |
| 5 | `Canceled` | Cancelada |
| 6 | `Refunded` | Estornada |
| 7 | `UnderReview` | Valor divergente, em análise |

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Paid: confirmado e valor conferido
    Pending --> UnderReview: valor divergente
    Pending --> Overdue: vencida
    Pending --> Refused: cartão recusado
    Pending --> Canceled: cancelada ou troca de método
    Overdue --> Pending: nova forma de pagamento
    Paid --> Refunded: estorno ou chargeback
```

---

## Rotas

Base da API: `/api` (`UsePathBase`). Contrato completo em `specs/021-asaas-payments/contracts/api.md`.

### Admin (JWT)

| Método | Rota | Descrição |
|---|---|---|
| POST | `/Charge/create` | Cria a cobrança a partir de um produto (`productId` obrigatório; avulsa ou recorrente conforme o produto); vendedor = usuário logado; envia o link por email |
| POST | `/Charge/{orderId}/cancel` | Cancela (criador, gestor da rede ou admin) |
| POST | `/Charge/{orderId}/resend` | Reenvia o link ao cliente por email |
| POST | `/Order/search`, `/Order/list` | Listagens |
| GET | `/Order/getById/{orderId}` | Detalhe com parcelas |
| GET | `/Order/listInvoices/{orderId}` | Parcelas da cobrança |
| POST | `/Billing/searchInvoices` | Parcelas paginadas, por papel |

### Página pública (anônima, limite por IP)

| Método | Rota | Descrição |
|---|---|---|
| GET | `/pay/{code}` | Dados da cobrança (`paymentsEnabled = false` sem chave) |
| POST | `/pay/{code}/checkout` | Escolhe PIX, boleto ou cartão |
| GET | `/pay/{code}/status` | Polling (lê só do banco) |
| GET | `/pay/{code}/boleto/{paymentId}.pdf` | PDF do boleto |
| POST | `/pay/{code}/card` | Troca o cartão da recorrência |

### Webhook

| Método | Rota | Descrição |
|---|---|---|
| POST | `/webhooks/payments` | Avisos do provedor (header `asaas-access-token`) |

### Removidas

`Order/checkPixStatus`, `Order/simulatePixPayment`, `Billing/payment-completed`, `Network/ensure-store` e `Network/{id}/abacatepay-apikey`.

### Erros

Respostas `{ code, message }` com mensagens fixas: `invalid_request` (400), `card_refused` (402), `already_paid` e `method_locked` (409), `too_many_requests` (429), `payment_provider_error` (502) e `payments_unavailable` (503).

---

## Configuração

| Secret (`.env` / GitHub) | Chave no ASP.NET Core | Uso |
|---|---|---|
| `MONEXUP_PAYMENT_API_KEY` | `Asaas__ApiKey` | Chave da API do provedor (sandbox em dev/homologação, produção em prod) |
| `MONEXUP_PAYMENT_WEBHOOK_TOKEN` | `Asaas__WebhookToken` | Token do header `asaas-access-token` |

Gere o token do webhook com `openssl rand -hex 32`. A chave de sandbox é recusada em produção e vice-versa.

Valor não secreto: `Payments__PublicBaseUrl` (base do link de pagamento; em produção `https://monexup.com`, gera `https://monexup.com/pay/<code>`). Valores fixos de produção ficam em `appsettings.Production.json`.

**Pagamento desligado sem chave**: se `Asaas__ApiKey` estiver vazia, a plataforma sobe normalmente. Criar cobrança e pagar respondem `503 payments_unavailable`; listagens, extrato e cancelamento continuam funcionando.

Nunca commite chaves nem tokens. Os secrets vivem só em `.env` (gitignored) e nos secrets do GitHub.

---

## Cadastro do webhook no painel do provedor

1. Entre no painel do provedor (use o **Sandbox** para homologação; produção só após validar).
2. Em Integrações, Webhooks, crie um webhook de cobranças.
3. URL: `https://monexup.com/api/webhooks/payments` (em dev, a URL do túnel local com o mesmo caminho).
4. Token de autenticação: o mesmo valor de `MONEXUP_PAYMENT_WEBHOOK_TOKEN`.
5. Marque os eventos de pagamento (criado, confirmado, recebido, vencido, estornado, chargeback).
6. Sem webhook, a conciliação do worker ainda confirma os pagamentos em até 10 minutos.

---

## Roteiro de homologação (Sandbox)

1. Criar cobrança avulsa de R$ 10,00 e abrir o link anônimo.
2. Pagar por PIX, boleto e cartão de teste; conferir "Paga" e as comissões no extrato.
3. Reenviar o mesmo aviso: as comissões não duplicam.
4. Desligar o webhook, pagar e aguardar a conciliação (até 10 min).
5. Estornar no painel Sandbox: cobrança `Refunded` e comissões revertidas.
6. Recorrente mensal no cartão e no PIX; cancelar a recorrência.
7. Subir sem `MONEXUP_PAYMENT_API_KEY`: leituras funcionam, checkout responde 503.
8. DevTools na página de pagamento: nenhuma requisição fora de `/api` e nenhuma menção ao provedor.

Roteiro detalhado em `specs/021-asaas-payments/quickstart.md`.
