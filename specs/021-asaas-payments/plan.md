# Implementation Plan: Pagamentos pelo Asaas (substitui ProxyPay e AbacatePay)

**Branch**: `021-asaas-payments` | **Date**: 2026-12-14 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `/specs/021-asaas-payments/spec.md`

## Summary

Trocar o ProxyPay/AbacatePay pelo Asaas, numa **conta única do MonexUp**, seguindo as skills
`pagamento-asaas` (desenho) e `dotnet-asaas` (adaptador HTTP).

- **Cobrança**: o membro cria a cobrança no admin. O `Order` passa a ser a cobrança: cliente avulso,
  descrição, valor `decimal`, periodicidade, data de início e código público.
- **Página de pagamento**: o cliente paga numa página pública do MonexUp (`/pay/:code`), por PIX,
  boleto ou cartão à vista. Não há redirecionamento, e o navegador só fala com a API do MonexUp.
- **Parcelas**: cada cobrança gerada no provedor vira uma linha em `monexup_order_payments`.
- **Confirmação**:
  - O webhook usa a rota neutra `POST /webhooks/payments`, com token em tempo constante e
    idempotência por `monexup_payment_events`.
  - O pagamento só é aplicado depois de `GET payments/{id}` conferir situação e valor.
  - A aplicação é única: `UPDATE … WHERE applied_at IS NULL`.
  - As comissões seguem a regra atual (`BillingFeeService`), agora indexadas pela parcela.
- **Recorrência**: vira uma assinatura no provedor. As parcelas novas chegam por `PAYMENT_CREATED`,
  e o cliente recebe o link por email (MailerSend).
- **Conciliação**: roda no projeto `MonexUp.BackgroundService` (NCrontab, a cada 10 min), que passa
  a ter deploy no cluster (`monexup-worker`).
- **Legado**:
  - Tudo do ProxyPay/AbacatePay sai: backend, frontend (`proxypay-react`), configuração e docs.
  - Uma migração apaga o histórico ProxyPay.
  - A constitution sobe para **v2.3.0**.

## Technical Context

**Language/Version**: C# / .NET 8 (backend); TypeScript 5 + React 18 (frontend)
**Primary Dependencies**: EF Core 9 + Npgsql, FluentValidation, `IHttpClientFactory` (adaptador Asaas, sem SDK), NCrontab (worker), MailerSend (emails); React Router, i18next, Tailwind 4, Radix `ui/`, sonner. Removido: `proxypay-react`.
**Storage**: PostgreSQL. Tabelas novas `monexup_order_payments`, `monexup_payment_events` e `monexup_payment_customers`. Mudanças em `monexup_orders`, `monexup_invoice_fees` e `monexup_networks`. `monexup_order_items` é removida.
**Testing**: xUnit (`MonexUp.UnitTests`) com Moq; Vitest no frontend; roteiro manual no Sandbox do Asaas.
**Target Platform**: API e worker em Linux (containers no cluster k8s); SPA em nginx.
**Project Type**: web (backend + frontend).
**Performance Goals**:
- Polling da página a cada 3 s, por até 30 min.
- A confirmação aparece em ≤ 10 s depois do aviso.
- A conciliação recupera avisos perdidos em ≤ 15 min.
**Constraints**:
- Provedor invisível fora da camada Infra.
- Nenhum dado de cartão guardado.
- Pagamento desligável: sem `Asaas:ApiKey`, as rotas de cobrança respondem 503.
- Valor mínimo de R$ 5,00.
- Fuso `America/Sao_Paulo`.
**Scale/Scope**:
- Volume baixo: dezenas de cobranças por dia.
- Por volta de 6 telas afetadas e 10 endpoints novos ou alterados.

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Regra (constitution v2.2.2) | Situação |
|---|---|
| I. Backend .NET 8 DDD (DTO → Domain → Infra → Application → API), factory/repository | ✅ O adaptador fica em `MonexUp.Infra/AppServices` + `MonexUp.Infra.Interfaces`, os serviços no Domain e o DI em `Initializer.cs` |
| Configuração só por `IConfiguration`/`IOptions`, secrets fora do repositório | ✅ `AsaasSettings` via `IOptions`; a chave e o token do webhook só em secrets (`MONEXUP_PAYMENT_API_KEY`, `MONEXUP_PAYMENT_WEBHOOK_TOKEN`) |
| Trabalhos agendados no projeto BackgroundService (NCrontab, `DbContextFactory`) | ✅ A conciliação fica no worker. ⚠ O worker não tem deploy: a feature adiciona `monexup-worker` em `deploy/k8s` (devops-engineer) |
| Frontend nunca chama provedor de pagamento direto | ✅ Tudo passa pela API (FR-025) |
| Nunca `catch` vazio; nunca logar senha/token/secrets | ✅ Exceções do provedor mapeadas e logadas só com ids; cartão e CPF nunca logados |
| Sem catálogo/loja (`TODO(api-vendas)`) | ✅ A cobrança é avulsa (descrição + valor), sem produto |
| V. Integrações: ProxyPay como provedor de pagamento | ⚠ **Muda**: a emenda MINOR v2.3.0 troca o ProxyPay pelo Asaas (conta única), resolve `TODO(auth-integracoes)` e registra o worker no cluster. A emenda é a tarefa T001 e vem antes do código |
| Agentes: `backend/` → dotnet-developer; `frontend/` → react-developer; testes → qa-developer; infra → devops-engineer; docs → analyst; `/speckit.implement` com sonnet | ✅ Tarefas rotuladas por agente |
| Commits `fix:` | ✅ |

**Resultado**: aprovado. O único desvio (o ProxyPay é a integração de pagamento oficial) é o próprio
objetivo da feature e é resolvido por emenda formal antes da implementação.

**Re-check pós-design**: aprovado. O design não adiciona projeto novo, só tabelas, um adaptador e
um deployment.

## Project Structure

### Documentation (this feature)

```text
specs/021-asaas-payments/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   └── api.md
└── tasks.md            # /speckit.tasks
```

### Source Code (repository root)

```text
backend/
├── MonexUp.DTO/
│   ├── Settings/AsaasSettings.cs, PaymentsSettings.cs        # novo
│   ├── Asaas/AsaasDtos.cs                                    # novo (só servidor)
│   └── Payment/*.cs                                          # novo: contratos neutros (Charge*, PaymentInfo, PaymentCheckoutInfo, PublicChargeInfo)
├── MonexUp.Infra.Interfaces/AppServices/IAsaasAppService.cs  # novo
├── MonexUp.Infra/
│   ├── AppServices/AsaasAppService.cs                        # novo, único ponto que fala com o provedor
│   ├── Context/{Order,OrderPayment,PaymentEvent,PaymentCustomer,InvoiceFee,Network}.cs + MonexUpContext.cs
│   ├── Repository/*                                          # repositórios das novas entidades
│   ├── Services/BillingFeeService.cs                         # passa a usar payment_id
│   └── Migrations/<ts>_AsaasPayments.cs                      # nova migração (apaga o legado)
├── MonexUp.Domain/Services/
│   ├── ChargeService.cs                    # criar, listar, detalhar, cancelar, reenviar link
│   ├── PaymentCheckoutService.cs           # página pública: PIX/boleto/cartão, troca de forma, troca de cartão
│   ├── PaymentApplyService.cs              # aplica pagamento conferido (uma vez) + comissões / estorno
│   ├── PaymentWebhookService.cs            # token, idempotência, conferência, roteamento
│   ├── PaymentReconciliationService.cs     # usado pelo worker
│   ├── PaymentCustomerService.cs           # cliente no provedor por CPF/CNPJ
│   ├── BillingService.cs                   # saldo/extrato mantidos; sai tudo de ProxyPay
│   └── (removidos) ProxyPayService.cs, OrderService (partes ProxyPay)
├── MonexUp.API/Controllers/
│   ├── ChargeController.cs                 # admin (autenticado)
│   ├── PayController.cs                    # público (anônimo, rate limit)
│   ├── PaymentWebhookController.cs         # POST /webhooks/payments
│   └── BillingController.cs / OrderController.cs / NetworkController.cs   # rotas ProxyPay removidas
├── MonexUp.Application/Initializer.cs      # DI, AddHttpClient, validação na subida, rate limiter
├── MonexUp.BackgroundService/Service.cs    # agenda */10 → PaymentReconciliationService
└── MonexUp.UnitTests/                      # testes novos (qa-developer)

frontend/src/
├── types/payment.ts, Services/ChargeService.ts, Services/PayService.ts
├── Pages/BillingManagePage/*               # formulário novo sem proxypay-react
├── Pages/PayPage/*                         # página pública /pay/:code (PIX, boleto, cartão, polling)
├── Pages/OrderDetailPage, InvoiceDetailPage, OrderSearchPage, StatementPage   # ajustes
└── (removidos) NetworkAwareProxyPayProvider, AbacatePayApiKeySection, BillingPaymentCompletedPage, proxypay-react

deploy/k8s/monexup/worker-deployment.yaml   # novo (devops-engineer) + pipeline + secrets
```

**Structure Decision**: o monorepo web existente (backend/ + frontend/) continua como está. O
`Order` deixa de ser "pedido ligado a uma fatura ProxyPay" e passa a ser a cobrança. As parcelas
ficam numa tabela filha. Não há projeto novo.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|---|---|---|
| Deploy do worker (`monexup-worker`) | A conciliação é obrigatória (FR-013), e a constitution manda jobs agendados para o BackgroundService | `IHostedService` dentro da API violaria a constitution e rodaria duplicado com mais de uma réplica da API |
| Página pública anônima com cartão | O cliente da cobrança não tem conta (spec, Assumptions) | Exigir login do cliente quebraria o fluxo atual de link de pagamento |
