# Research — 021 Pagamentos pelo Asaas

Fontes: skills `pagamento-asaas` (desenho, referências em `.claude/skills/pagamento-asaas/references/`)
e `dotnet-asaas` (adaptador). Este arquivo só registra decisões específicas do MonexUp; regras gerais
ficam nas skills e devem ser lidas pelos agentes.

## D1 — Conta única e repasse

- **Decisão**: uma conta Asaas do MonexUp. As comissões (`monexup_invoice_fees`) registram o que a
  plataforma deve à rede (linha com `network_id`, `user_id` nulo) e aos membros. O saque continua
  manual (tabela `monexup_withdrawals`).
- **Motivo**: decisão do usuário. Elimina a credencial por rede e o `TODO(auth-integracoes)`.
- **Alternativas**: chave por rede (rejeitada pelo usuário); split/subcontas Asaas (fora do escopo,
  pode vir depois).

## D2 — `Order` vira a Cobrança; `OrderItem` sai

- **Decisão**: `monexup_orders` ganha os dados do cliente avulso, a descrição, `amount numeric(12,2)`,
  `frequency`, `start_date`, `public_code`, `payment_status`, `gateway_customer_id` e
  `gateway_subscription_id`. `user_id` passa a ser **nulo**: preenchido quando o email do cliente é de
  um usuário MonexUp, para o papel "Usuário vê as próprias". `monexup_order_items` é removida.
- **Motivo**: hoje toda linha de pedido está ligada a uma fatura ProxyPay. Como o histórico é apagado
  (decisão do usuário), não há dado a migrar. Uma tabela só é mais simples que pedido + item com
  `ProductId` sem catálogo.
- **Alternativas**: tabela nova `monexup_charges` mantendo `orders`. Rejeitada porque duplicaria a
  tela "Pedidos/Assinaturas" e as permissões.

## D3 — Parcelas em `monexup_order_payments`

- **Decisão**: uma linha por cobrança gerada no provedor, com `gateway_payment_id` (único), método,
  valor, vencimento, situação, dados de exibição (PIX copia e cola/QR com expiração, linha digitável),
  `card_brand`/`card_last4` e `applied_at`/`reversed_at`. Índice único parcial: uma parcela "aberta"
  por (order, período) e no máximo uma parcela `pending` ativa por cobrança avulsa.
- **Motivo**: FR-006 (uma cobrança ativa), FR-011 (aplicação única) e o histórico de parcelas da
  recorrência.

## D4 — Comissões indexadas pela parcela

- **Decisão**: `monexup_invoice_fees.proxypay_invoice_id` → `payment_id bigint` (FK para
  `monexup_order_payments`). O índice único de idempotência passa para `payment_id`. A regra de
  cálculo de `BillingFeeService` (5% de plataforma no plano Free, `% da rede`, `% do perfil do
  vendedor`, maturação por `WithdrawalPeriod`) **não muda**. Os valores continuam `double` no ledger
  existente (fora do escopo).
- **Estorno**: o `ReverseProxyPayInvoice` vira `ReversePayment(paymentId, refundedCents, originalCents)`,
  com a mesma regra (total → marca `reversed_at`; parcial → linhas negativas proporcionais).

## D5 — Página pública e identificação

- **Decisão**: rota SPA `/pay/:code` e rotas de API `GET/POST /pay/{code}...` anônimas.
  `public_code` tem 22 caracteres base62 gerados por `RandomNumberGenerator`, com índice único.
- **Proteção**: o rate limiter nativo do ASP.NET Core 8 (`AddRateLimiter`, janela fixa por IP)
  protege as rotas `/pay/*`: 10 tentativas com cartão por 10 min por IP e 60 req/min para o resto.
  O IP real vem do `X-Forwarded-For` (o ingress já confia no Cloudflare).
- **Motivo**: o cliente não tem conta, e uma página com cartão é alvo de *card testing*.

## D6 — Recorrência

- **Decisão**: na primeira escolha de forma de pagamento de uma cobrança recorrente, o backend cria
  a **assinatura** no provedor:
  - `cycle`: `MONTHLY`, `QUARTERLY`, `SEMIANNUALLY` ou `YEARLY`;
  - `nextDueDate`: o maior entre `start_date` e hoje (Brasília);
  - `billingType`: igual à forma escolhida.

  A forma de pagamento fica fixa na assinatura; no cartão, o cliente pode trocar o cartão
  (`PUT subscriptions/{id}/creditCard`). Cada parcela vem pelo evento `PAYMENT_CREATED` ou pela
  conciliação (`GET subscriptions/{id}/payments`) e vira uma linha em `monexup_order_payments`. No
  PIX e no boleto, o MonexUp envia por email o link `/pay/{code}`.
- **Trocar a forma numa recorrência ainda sem pagamento**: cancelar a assinatura e criar outra
  (mesma regra da troca na avulsa).
- **Cancelamento**: `DELETE subscriptions/{id}`. As parcelas pagas e as comissões ficam.
- **Alternativa rejeitada**: o MonexUp gerar cada parcela avulsa sozinho. Duplica o agendador e
  perde a cobrança automática no cartão.

## D7 — Webhook

- Rota neutra `POST /webhooks/payments`.
- O header `asaas-access-token` é comparado com `CryptographicOperations.FixedTimeEquals`; inválido
  → 401, sem ler o corpo.
- Idempotência: `monexup_payment_events.event_id` único (`id` do evento Asaas). Duplicado → 200.
- Eventos tratados:
  - `PAYMENT_CREATED` → registra a parcela da assinatura e envia o email;
  - `PAYMENT_RECEIVED` / `PAYMENT_CONFIRMED` → confere com `GET payments/{id}` e aplica;
  - `PAYMENT_OVERDUE` → em atraso;
  - `PAYMENT_REFUNDED`, `PAYMENT_CHARGEBACK_REQUESTED` e `PAYMENT_DELETED` → estorno/cancelamento.
  Os outros eventos são registrados e ignorados.
- Sempre responde 200 depois de autenticado. Erro interno → o evento fica com `processed_at` nulo
  e a conciliação o retoma.
- O corpo nunca é logado.

## D8 — Conciliação no worker

- **Decisão**: `MonexUp.BackgroundService/Service.cs` troca o job do ProxyPay por
  `IPaymentReconciliationService.ReconcileAsync()`, com cron `*/10 * * * *` e uma rodada 1 min depois
  de subir. Ela:
  - relê as parcelas `pending`/`overdue` não aplicadas;
  - relê as parcelas novas das assinaturas ativas;
  - reprocessa os eventos não processados.
- **Deploy**: novo `deploy/k8s/monexup/worker-deployment.yaml` (1 réplica, imagem `monexup-worker`,
  os mesmos secrets da API) e build da imagem na pipeline. Exige o ok do usuário antes de qualquer
  ação no cluster: a pipeline é manual.
- **Alternativa rejeitada**: `IHostedService` na API (constitution; réplicas duplicadas).

## D9 — Cliente no provedor

- `monexup_payment_customers (cpf_cnpj unique, gateway_customer_id)`: um cliente por CPF/CNPJ, criado
  na primeira cobrança paga, com `notificationDisabled: true` (os emails são do MonexUp).
- Nome e email são atualizados no provedor quando mudam.
- Resposta 404 do provedor → a linha é apagada e o cliente é recriado.

## D10 — Configuração e secrets

| Item | Onde |
|---|---|
| `Asaas:Environment` | `appsettings.json` = `Sandbox`; `appsettings.Production.json` = `Production` |
| `Asaas:ApiKey` | secret `MONEXUP_PAYMENT_API_KEY` → `Asaas__ApiKey` (opcional; vazio = pagamento desligado) |
| `Asaas:WebhookToken` | secret `MONEXUP_PAYMENT_WEBHOOK_TOKEN` → `Asaas__WebhookToken` (obrigatório com a chave) |
| Local Docker | `.env`: `MONEXUP_PAYMENT_API_KEY`, `MONEXUP_PAYMENT_WEBHOOK_TOKEN` (Sandbox) |
| `Payments:PublicBaseUrl` | link enviado por email (`https://monexup.com` em produção) — reaproveita `Invite:LinkBaseUrl` se já existir |

- Na subida, a API recusa uma chave `$aact_prod_` fora de `Production` e uma `$aact_hmlg_` em
  `Production` (FR-029). A pipeline faz a mesma checagem.
- Sem cartão salvo por usuário, não há chave de cifragem (`SECRET_ENCRYPTION_KEY`).

## D11 — Remoção do legado

- **Backend**: `ProxyPayService`, `IProxyPayService`, `ProxyPayAppService`/`IProxyPayClient`, DTOs
  ProxyPay, `BillingReconciliationService` (ProxyPay), `EnsureStore`, `abacatepay-apikey`,
  `PaymentCompletion`, `checkPixStatus`, `simulatePixPayment`, `getInvoice/{proxypayInvoiceId}`,
  `ExternalAuthUnavailableException` (se não sobrar uso), seção `ProxyPay` dos appsettings,
  `ProxyPay__*` do compose e `.env.example`, e os `.bru` do ProxyPay.
- **Frontend**: `proxypay-react`, `NetworkAwareProxyPayProvider`, `ProxyPayProvider` no `App.tsx`,
  `AbacatePayApiKeySection`, `BillingPaymentCompletedPage` e a rota, `VITE_PROXYPAY_*`
  (`vite-env.d.ts`, Dockerfiles, compose, pipeline), `proxypayClientId` nos tipos e as chaves i18n
  órfãs.
- **Docs**: `docs/PROXYPAY_*`, README, `copilot-instructions` e CLAUDE.md (analyst e orquestrador).

## D12 — Migração

- Uma migração `AsaasPayments`, com `Down` que recria a estrutura vazia:
  - `DELETE` de `monexup_invoice_fees` ligadas a ProxyPay (todas) e de `monexup_order_items`/
    `monexup_orders`;
  - drop das colunas `proxypay_*`;
  - drop de `monexup_order_items`;
  - criação das 3 tabelas novas e das colunas novas de `orders`.
- **Saques**: `monexup_withdrawals` não é tocada. Os saldos zerados pela remoção das comissões são
  o efeito esperado, já que o histórico ProxyPay sai por inteiro (sem dados reais).
- **Produção**: backup antes, aplicação manual (a API não aplica migrações).
