# API Contract — 021 Pagamentos pelo Asaas

Base: `/api` (`UsePathBase`). Respostas no padrão atual do MonexUp (`{ sucesso, mensagemErro, ... }`
nos controllers existentes; os novos devolvem JSON direto + erros `{ code, message }`).
**Nenhuma resposta contém ids, URLs, nomes ou mensagens do provedor.**

## Admin (JWT, `[Authorize]`)

### `POST /Charge/create`
Cria a cobrança (não chama o provedor). Quem: membro ativo da rede (vendedor = usuário logado).
```json
{ "networkId": 1, "customerName": "Ana", "customerEmail": "ana@x.com", "customerDocument": "12345678909",
  "customerPhone": "11999999999", "description": "Mentoria", "amount": 150.00,
  "frequency": 0, "startDate": "2026-12-20" }
```
→ `201 { "orderId": 10, "publicCode": "...", "payUrl": "https://monexup.com/pay/<code>" }`.
Validação (FluentValidation, mensagens fixas): nome, email, documento com DV, descrição ≤ 250,
`amount ≥ 5.00` com 2 casas, `frequency ∈ {0,1,3,6,12}`, `startDate ≥ hoje` (Brasília) se recorrente.
Erros: `400 invalid_request`, `403 forbidden`, `503 payments_unavailable` (sem chave).

### `POST /Charge/{orderId}/cancel`
Criador, gestor da rede ou admin. Avulsa não paga → cancela parcela aberta no provedor; recorrente →
encerra a assinatura. `200 { status }`. Paga avulsa → `409 already_paid`.

### `POST /Charge/{orderId}/resend`
Reenvia o link por email ao cliente. `204`.

### Listagens e detalhe (rotas existentes, contrato ajustado)
- `POST /Order/search`, `POST /Order/list`, `GET /Order/getById/{orderId}` — passam a devolver
  `OrderInfo` novo:
  `orderId, networkId, sellerId, sellerName, customerName, customerEmail, customerDocumentMasked,
  description, amount, frequency, startDate, status, paymentMethod, card { brand, last4 } | null,
  payUrl, createdAt, nextDueDate, payments: PaymentInfo[]` (`payments` só no getById).
- `PaymentInfo`: `paymentId, method, amount, paidAmount, dueDate, status, paidAt, card {brand,last4}|null`.
- `GET /Order/listInvoices/{orderId}` → `PaymentInfo[]`; `GET /Order/getInvoice/{orderId}/{paymentId}`
  → `PaymentInfo` + comissões (`fees[]` como hoje).
- `POST /Billing/searchInvoices` → paginado de `PaymentInfo & { orderId, customerName, description, networkId, sellerName }`
  com os filtros atuais (palavra-chave, situação, período) e a visibilidade por papel atual.
- `GET /Billing/getInvoice/{networkId}/{paymentId}` — mesmo shape do detalhe.
- Saldo/extrato (`my-balance`, `network-balance`, `searchStatement`, `getBalance`,
  `getAvailableBalance`) — contrato inalterado.

### Removidas
`Order/checkPixStatus`, `Order/simulatePixPayment`, `Billing/payment-completed`, `Network/ensure-store`,
`Network/{id}/abacatepay-apikey` (PUT e status), `Billing/getInvoice/{n}/{proxypayInvoiceId}` (substituída).

## Página pública (anônima, rate limit por IP)

### `GET /pay/{code}`
```json
{ "networkName": "Rede X", "sellerName": "João", "description": "Mentoria", "amount": 150.00,
  "frequency": 1, "customerName": "Ana", "status": "pending",
  "allowedMethods": ["pix","boleto","credit_card"], "lockedMethod": null,
  "card": null,
  "current": { "paymentId": 5, "method": "pix", "status": "pending", "amount": 150.00, "dueDate": "2026-12-15",
               "pix": { "qrCodeImage": "data:image/png;base64,...", "copyPaste": "000201...", "expiresAt": "..." },
               "boleto": null } | null }
```
`status`: `pending | paid | active | overdue | canceled | refunded | under_review`.
`404 not_found` (código inexistente). Cobrança cancelada → `200` com `status: canceled` (tela informa).
Sem chave → `allowedMethods: []` + `paymentsEnabled: false`.

### `POST /pay/{code}/checkout`
```json
{ "method": "pix" }
{ "method": "boleto" }
{ "method": "credit_card",
  "creditCard": { "holderName": "...", "number": "...", "expiryMonth": "05", "expiryYear": "2030", "ccv": "123" },
  "holder": { "name": "...", "email": "...", "document": "...", "postalCode": "...", "addressNumber": "...", "phone": "..." } }
```
- PIX/boleto: cria (ou devolve a aberta do mesmo método) parcela; troca de método cancela a aberta.
- Cartão: cobrança síncrona; `200 { status: "paid"|"pending", current }` ou
  `402 card_refused` (mensagem fixa "Pagamento não aprovado. Confira os dados ou use outro cartão.").
- Recorrente: 1ª chamada cria a recorrência e fixa o método; depois só o método fixado é aceito
  (`409 method_locked`), exceto antes do 1º pagamento (troca recria a recorrência).
- `[SensitivePayload]`: erro de binding → `400` com mensagem fixa, sem eco.
- Erros: `400 invalid_request`, `409 already_paid|method_locked`, `429 too_many_requests`,
  `502 payment_provider_error`, `503 payments_unavailable`.

### `GET /pay/{code}/status`
Polling (3 s). `{ "status": "...", "current": { "paymentId", "status", "method" } }`. Lê só do banco.

### `GET /pay/{code}/boleto/{paymentId}.pdf`
Proxy do PDF do boleto (stream `application/pdf`), nunca redireciona para URL do provedor.

### `POST /pay/{code}/card`
Troca o cartão da recorrência no cartão (mesmo corpo de `creditCard`+`holder`). `200 { card { brand, last4 } }`.

## Webhook

### `POST /webhooks/payments`
Header `asaas-access-token` (comparação em tempo constante). Inválido → `401` sem ler o corpo.
Autenticado → sempre `200` (inclusive evento repetido, desconhecido ou erro interno registrado).

## Códigos de erro (mensagens fixas, i18n no frontend)

| HTTP | `code` | Mensagem (pt) |
|---|---|---|
| 400 | `invalid_request` | Dados inválidos. Confira os campos. |
| 402 | `card_refused` | Pagamento não aprovado. Confira os dados ou use outro cartão. |
| 403 | `forbidden` | Você não tem permissão para esta ação. |
| 404 | `not_found` | Cobrança não encontrada. |
| 409 | `already_paid` | Esta cobrança já foi paga. |
| 409 | `method_locked` | Esta cobrança recorrente já tem uma forma de pagamento definida. |
| 429 | `too_many_requests` | Muitas tentativas. Aguarde alguns minutos. |
| 502 | `payment_provider_error` | Não foi possível processar o pagamento agora. Tente novamente. |
| 503 | `payments_unavailable` | Pagamentos indisponíveis no momento. |
