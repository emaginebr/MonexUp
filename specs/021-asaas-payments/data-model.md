# Data Model — 021 Pagamentos pelo Asaas

Convenções:

- PostgreSQL com nomes em `snake_case` e prefixo `monexup_`.
- Ids do provedor sempre em colunas `gateway_*`, nunca `asaas_*`.
- Dinheiro em `numeric(12,2)` no C# (`decimal`), exceto no ledger de comissões existente, que
  continua `double` (fora do escopo).
- Datas em `timestamp without time zone` (UTC). As datas de negócio, como vencimento, são `date`
  no fuso de Brasília.

## `monexup_orders` (Cobrança) — alterada

| Coluna | Tipo | Regra |
|---|---|---|
| `order_id` | bigint PK | |
| `network_id` | bigint FK | rede da cobrança |
| `seller_id` | bigint FK nulo → users | membro que criou (base da comissão do vendedor) |
| `user_id` | bigint FK **nulo** → users | usuário MonexUp com o mesmo email do cliente, se existir |
| `customer_name` | varchar(120) | obrigatório |
| `customer_email` | varchar(180) | obrigatório, email válido |
| `customer_document` | varchar(14) | CPF (11) ou CNPJ (14), só dígitos, DV validado; sempre exibido mascarado |
| `customer_phone` | varchar(20) nulo | só dígitos |
| `description` | varchar(250) | obrigatório |
| `amount` | numeric(12,2) | ≥ 5,00; gravado na criação, nunca recalculado |
| `frequency` | int | 0 = avulsa, 1 = mensal, 3 = trimestral, 6 = semestral, 12 = anual |
| `start_date` | date | vencimento da 1ª parcela (recorrente); hoje para avulsa |
| `public_code` | varchar(32) único | 22 caracteres base62 aleatórios |
| `status` | int | situação da cobrança (abaixo) |
| `payment_method` | int nulo | 1 = PIX, 2 = boleto, 3 = cartão (fixado na 1ª escolha da recorrência) |
| `gateway_customer_id` | varchar(64) nulo | **nunca sai da API** |
| `gateway_subscription_id` | varchar(64) nulo único | recorrência; **nunca sai da API** |
| `card_brand`, `card_last4` | varchar(20), char(4) nulos | só exibição (recorrência no cartão) |
| `canceled_at` | timestamp nulo | |
| `created_at`, `updated_at` | timestamp | |

Colunas removidas: `proxypay_invoice_id`. Tabela removida: `monexup_order_items`.

### Situação da cobrança (`OrderStatusEnum`, reescrito)

| Valor | Nome | Significado |
|---|---|---|
| 1 | `Pending` | Aguardando pagamento (nenhuma parcela paga; ou avulsa com parcela aberta) |
| 2 | `Paid` | Avulsa paga |
| 3 | `Active` | Recorrente em dia (≥ 1 parcela paga, nenhuma vencida) |
| 4 | `Overdue` | Recorrente com parcela vencida |
| 5 | `UnderReview` | Valor pago divergente; sem comissão |
| 6 | `Refunded` | Estornada / chargeback |
| 7 | `Canceled` | Cancelada (avulsa não paga ou recorrência encerrada) |

```mermaid
stateDiagram-v2
  [*] --> Pending
  Pending --> Paid: avulsa aplicada
  Pending --> Active: 1ª parcela recorrente aplicada
  Active --> Overdue: parcela vence
  Overdue --> Active: parcela aplicada
  Pending --> UnderReview: valor divergente
  Active --> UnderReview: valor divergente
  Paid --> Refunded: estorno/chargeback
  Active --> Refunded: estorno da parcela (recorrência é cancelada)
  Pending --> Canceled: cancelar
  Active --> Canceled: cancelar recorrência
  Overdue --> Canceled: cancelar recorrência
```

## `monexup_order_payments` (Parcela) — nova

| Coluna | Tipo | Regra |
|---|---|---|
| `payment_id` | bigint PK | |
| `order_id` | bigint FK | |
| `gateway_payment_id` | varchar(64) único | **nunca sai da API** |
| `method` | int | 1 PIX, 2 boleto, 3 cartão |
| `amount` | numeric(12,2) | valor esperado (o da cobrança) |
| `paid_amount` | numeric(12,2) nulo | valor conferido no provedor |
| `due_date` | date | |
| `status` | int | 1 `Pending`, 2 `Paid`, 3 `Overdue`, 4 `Refused` (cartão), 5 `Canceled`, 6 `Refunded`, 7 `UnderReview` |
| `pix_copy_paste` | text nulo | |
| `pix_qr_image` | text nulo | base64 PNG |
| `pix_expires_at` | timestamp nulo | |
| `boleto_line` | varchar(60) nulo | linha digitável |
| `card_brand`, `card_last4` | nulos | só exibição |
| `paid_at` | timestamp nulo | |
| `applied_at` | timestamp nulo | **aplicação única**: `UPDATE … SET applied_at = now() WHERE payment_id = @id AND applied_at IS NULL` |
| `reversed_at` | timestamp nulo | |
| `created_at`, `updated_at` | timestamp | |

Índices:

- `ux_order_payments_gateway` em `gateway_payment_id`.
- `ix_order_payments_order` em `order_id`.
- Índice único parcial `ux_order_payments_open_single` em `(order_id) WHERE status = 1 AND method <> 3`.
  Garante uma única parcela PIX ou boleto em aberto por cobrança e trava o clique duplo.

O cartão é síncrono: um cartão recusado é gravado como `Refused` e não bloqueia uma nova tentativa.

## `monexup_payment_events` (Evento) — nova

| Coluna | Tipo | Regra |
|---|---|---|
| `event_id` | bigint PK | |
| `gateway_event_id` | varchar(80) **único** | idempotência |
| `event_type` | varchar(60) | ex.: `PAYMENT_CONFIRMED` |
| `gateway_payment_id` | varchar(64) nulo | |
| `received_at` | timestamp | |
| `processed_at` | timestamp nulo | nulo = a conciliação retoma |
| `error` | varchar(250) nulo | mensagem interna curta, sem dados sensíveis |

O corpo do aviso **não** é guardado. Os campos ficam restritos a ids e tipo.

## `monexup_payment_customers` (Cliente pagador) — nova

| Coluna | Tipo | Regra |
|---|---|---|
| `customer_id` | bigint PK | |
| `document` | varchar(14) único | CPF/CNPJ só dígitos |
| `gateway_customer_id` | varchar(64) | |
| `name`, `email` | varchar | último valor enviado ao provedor |
| `created_at`, `updated_at` | timestamp | |

## `monexup_invoice_fees` (Comissão) — alterada

- `proxypay_invoice_id` → **`payment_id bigint` FK → `monexup_order_payments`**.
- O índice único de idempotência passa a cobrir as mesmas colunas de hoje, trocando
  `proxypay_invoice_id` por `payment_id`.
- O resto não muda: `network_id`, `user_id`, `role`, `amount` double, `paid_amount_cents_at_record`,
  `paid_at`, `withdrawal_due_date`, `reversed_at`.

## `monexup_networks` — alterada

Saem `proxypay_store_id` e `proxypay_client_id`.

## Migração `AsaasPayments`

1. `DELETE FROM monexup_invoice_fees`, `monexup_order_items` e `monexup_orders`. É o histórico
   ProxyPay, e a remoção é irreversível.
2. Drop de `monexup_order_items`, `orders.proxypay_invoice_id`, `invoice_fees.proxypay_invoice_id`
   (com o índice) e `networks.proxypay_*`.
3. Colunas novas em `orders` (com `user_id` nulo), `invoice_fees.payment_id` + índice, e as 3
   tabelas novas.
4. `Down`: recria a estrutura anterior, vazia.

`backend/monexup.sql` é atualizado no mesmo formato.
