# Tasks: Pagamentos pelo Asaas (substitui ProxyPay e AbacatePay)

**Input**: `specs/021-asaas-payments/` (spec, plan, research, data-model, contracts/api.md, quickstart)
**Skills obrigatórias**: `pagamento-asaas` (desenho e referências), `dotnet-asaas` (adaptador),
`dotnet-architecture`, `dotnet-fluent-validation`, `dotnet-test`, `k8s-deploy`.
**Agentes** (constitution IV, model `sonnet`): `[BE]` dotnet-developer · `[FE]` react-developer ·
`[QA]` qa-developer · `[OPS]` devops-engineer · `[DOC]` analyst · `[ORQ]` orquestrador.

## Phase 1: Setup

- [X] T001 [ORQ] Emendar a constitution para v2.3.0 (MINOR) via `/speckit.constitution`, em `.specify/memory/constitution.md`:
  - V. Integrações: o ProxyPay sai e entra o Asaas, numa conta única do MonexUp, invisível ao usuário e acessado só pelo backend;
  - resolver `TODO(auth-integracoes)`;
  - registrar o deploy do worker `monexup-worker`;
  - manter `TODO(api-vendas)`.
- [X] T002 [BE] Adicionar `AsaasSettings`, `PaymentsSettings` e os DTOs do provedor:
  - `backend/MonexUp.DTO/Settings/AsaasSettings.cs`, `backend/MonexUp.DTO/Settings/PaymentsSettings.cs`, `backend/MonexUp.DTO/Asaas/AsaasDtos.cs` (skill `dotnet-asaas`);
  - seções `Asaas` e `Payments` em `backend/MonexUp.API/appsettings*.json`, com a chave vazia.
- [X] T003 [P] [OPS] Configurar os secrets:
  - `MONEXUP_PAYMENT_API_KEY` e `MONEXUP_PAYMENT_WEBHOOK_TOKEN` em `.env.example` e `docker-compose.yml` (`Asaas__ApiKey`, `Asaas__WebhookToken`), sem valores reais;
  - remover `ProxyPay__*` e `VITE_PROXYPAY_*`.

## Phase 2: Foundational (bloqueia todas as histórias)

- [X] T004 [BE] Adaptador `IAsaasAppService`/`AsaasAppService` em `backend/MonexUp.Infra.Interfaces/AppServices/IAsaasAppService.cs` e `backend/MonexUp.Infra/AppServices/AsaasAppService.cs` (skill `dotnet-asaas`):
  - clientes, cobrança PIX/boleto/cartão, QR do PIX, linha digitável, PDF, `GET payments/{id}`, cancelar;
  - assinatura (criar, listar parcelas, trocar cartão, apagar);
  - mapeamento de erros e `AddHttpClient`;
  - validação na subida (chave × ambiente, token obrigatório com a chave; sem chave = pagamento desligado).
- [X] T005 [BE] Entidades e contexto em `backend/MonexUp.Infra/Context/` e `MonexUpContext.cs`, conforme `data-model.md`:
  - `Order` com as colunas novas, `user_id` nulo e `OrderItem` removido;
  - `OrderPayment`, `PaymentEvent` e `PaymentCustomer`;
  - `InvoiceFee.PaymentId`;
  - `Network` sem `proxypay_*`.
- [X] T006 [BE] Reescrever `OrderStatusEnum` e criar `PaymentStatusEnum`, `PaymentMethodEnum` e `ChargeFrequencyEnum` em `backend/MonexUp.DTO/`.
- [X] T007 [BE] Criar a migração `AsaasPayments` em `backend/MonexUp.Infra/Migrations/`:
  - apaga o histórico ProxyPay, droppa o legado e cria as tabelas novas e os índices (`ux_order_payments_open_single` parcial, `gateway_*` únicos);
  - `Down` recria a estrutura vazia;
  - atualizar `backend/monexup.sql`.
- [X] T008 [BE] Repositórios e modelos de domínio (factory/repository, padrão do projeto) para `OrderPayment`, `PaymentEvent` e `PaymentCustomer`, e o `OrderModel` ajustado, em `backend/MonexUp.Domain/` e `backend/MonexUp.Infra/Repository/`.
- [X] T009 [BE] Ajustar `BillingFeeService` em `backend/MonexUp.Infra/Services/BillingFeeService.cs`:
  - indexar por `payment_id` (`RecordFeesForPayment(paymentId)`, `ReversePayment(paymentId, refunded, original)`);
  - manter a mesma regra de cálculo, a idempotência e a maturação.
- [X] T010 [BE] Criar `PaymentCustomerService` em `backend/MonexUp.Domain/Services/PaymentCustomerService.cs`: um cliente por documento, `notificationDisabled`, recriação no 404.
- [X] T011 [BE] Criar os contratos neutros (`OrderInfo` novo, `PaymentInfo`, `ChargeInsertInfo`, `PublicChargeInfo`, `PaymentCheckoutInfo`, `PaymentErrorInfo`) em `backend/MonexUp.DTO/Payment/`, mais os validators FluentValidation (CPF/CNPJ com DV, mínimo de R$ 5,00, Luhn/validade/CVV) e `[SensitivePayload]` em `backend/MonexUp.API/`.
- [X] T012 [BE] Registrar o DI em `backend/MonexUp.Application/Initializer.cs`:
  - adaptador e serviços novos;
  - rate limiter (`AddRateLimiter`, políticas `pay` e `pay-card`) em `backend/MonexUp.API/Program.cs`;
  - remover os registros ProxyPay.

**Checkpoint**: `dotnet build` limpo, com a migração gerada.

## Phase 3: US1 — Cliente paga cobrança avulsa (P1) 🎯 MVP

**Independent test**: criar uma avulsa de R$ 10,00, abrir `/pay/<code>` sem login, pagar por PIX, boleto e cartão no Sandbox e ver a confirmação.

- [X] T013 [US1] [BE] Criar `ChargeService` (criar com `public_code` e vínculo `user_id` pelo email; cancelar; reenviar o link por MailerSend) em `backend/MonexUp.Domain/Services/ChargeService.cs`, e `ChargeController` (`POST /Charge/create|{id}/cancel|{id}/resend`) em `backend/MonexUp.API/Controllers/ChargeController.cs`.
- [X] T014 [US1] [BE] Criar `PaymentCheckoutService`, que trata a forma de pagamento escolhida pelo cliente:
  - PIX ou boleto: cria a parcela, ou devolve a parcela aberta do mesmo método; trocar de método cancela a anterior;
  - cartão: cobrança síncrona, recusa com mensagem fixa e nada do cartão gravado;
  - os dados de exibição ficam na parcela.

  Arquivo: `backend/MonexUp.Domain/Services/PaymentCheckoutService.cs`.
- [X] T015 [US1] [BE] Criar `PayController`, anônimo e com rate limit, em `backend/MonexUp.API/Controllers/PayController.cs`, com as rotas `GET /pay/{code}`, `POST /pay/{code}/checkout`, `GET /pay/{code}/status` e `GET /pay/{code}/boleto/{paymentId}.pdf` (proxy do PDF).
- [X] T016 [P] [US1] [FE] Remover `proxypay-react`:
  - criar `frontend/src/types/payment.ts`, `frontend/src/Services/ChargeService.ts` e `frontend/src/Services/PayService.ts`;
  - reescrever `frontend/src/Pages/BillingManagePage/NewBillingForm.tsx` (cliente, descrição, valor ≥ 5, periodicidade, início; ao criar, mostrar o link `/pay/<code>` com botão de copiar).
- [X] T017 [US1] [FE] Criar a página pública `frontend/src/Pages/PayPage/` (rota `/pay/:code` em `App.tsx`, fora do layout logado):
  - resumo da cobrança e abas PIX / boleto / cartão;
  - QR do PIX e copia e cola, linha digitável do boleto com o PDF via API, formulário do cartão só em estado local;
  - polling a cada 3 s por 30 min;
  - estados pago, cancelado e indisponível;
  - textos neutros com i18n nos 4 idiomas.

## Phase 4: US2 — Confirmação, comissões e conciliação (P1)

**Independent test**: pagar no Sandbox e conferir as comissões. Reenviar o webhook e ver que nada duplica. Com o webhook desligado, a conciliação confirma em até 10 min. O estorno reverte as comissões.

- [X] T018 [US2] [BE] Criar `PaymentApplyService` em `backend/MonexUp.Domain/Services/PaymentApplyService.cs`:
  - confere com `GET payments/{id}` a situação e o valor;
  - `applied_at` é gravado por `UPDATE` atômico;
  - atualiza a situação da cobrança;
  - registra as comissões numa transação;
  - valor divergente → `UnderReview`, sem comissão;
  - estorno e chargeback → `Refunded` + `ReversePayment`.
- [X] T019 [US2] [BE] Criar `PaymentWebhookService` e `PaymentWebhookController` (`POST /webhooks/payments`) em `backend/MonexUp.Domain/Services/PaymentWebhookService.cs` e `backend/MonexUp.API/Controllers/PaymentWebhookController.cs`:
  - token em tempo constante;
  - idempotência por `gateway_event_id`;
  - roteamento dos eventos (research D7);
  - sempre 200 depois de autenticado;
  - o corpo nunca é logado.
- [X] T020 [US2] [BE] Criar `PaymentReconciliationService` (pendentes e vencidas, parcelas de assinatura, eventos não processados) e agendá-lo no worker (`*/10`, 1ª rodada 1 min após a subida), substituindo o job do ProxyPay. Arquivos: `backend/MonexUp.Domain/Services/PaymentReconciliationService.cs` e `backend/MonexUp.BackgroundService/Service.cs`.
- [X] T021 [P] [US2] [OPS] Criar o deployment do worker em `deploy/k8s/monexup/worker-deployment.yaml` + `kustomization.yaml`:
  - mesmos `envFrom` da API;
  - build e push da imagem `monexup-worker` e rollout em `.github/workflows/deploy-prod.yml`;
  - validação dos secrets de pagamento na pipeline (chave `$aact_prod_` obrigatória se presente; token obrigatório com a chave).

  Sem aplicar nada no cluster.

## Phase 5: US3 — Cobrança recorrente (P2)

**Independent test**: recorrente mensal no cartão com a 1ª parcela paga e o cartão exibido (troca de cartão funciona). Recorrente no PIX: a parcela nova gera o email com o link, e pagar leva a cobrança para `Active`.

- [X] T022 [US3] [BE] Tratar a recorrência no `PaymentCheckoutService`:
  - a 1ª escolha cria a assinatura (`cycle` conforme a periodicidade, `nextDueDate` = max(início, hoje)) e fixa o método;
  - trocar de método antes do 1º pagamento recria a assinatura;
  - `POST /pay/{code}/card` troca o cartão;
  - `PAYMENT_CREATED` e a conciliação criam as parcelas e enviam o email com o link (PIX/boleto);
  - `Overdue`/`Active` seguem as parcelas;
  - cancelar apaga a assinatura.
- [X] T023 [US3] [FE] Recorrência na `PayPage`: método travado, cartão salvo com bandeira e final, opção de trocar o cartão, histórico de parcelas e próxima data.

## Phase 6: US4 — Acompanhamento nas telas (P2)

**Independent test**: membro, gestor e admin veem as cobranças e parcelas com as regras de papel atuais e sem nenhum dado do provedor.

- [X] T024 [US4] [BE] Reescrever `Order/search|list|getById|listInvoices|getInvoice` e `Billing/searchInvoices|getInvoice` sobre as tabelas novas, com o novo contrato (`contracts/api.md`) e a mesma visibilidade por papel. Arquivos: `backend/MonexUp.API/Controllers/OrderController.cs`, `BillingController.cs` e `backend/MonexUp.Domain/Services/BillingService.cs`.
- [X] T025 [US4] [FE] Ajustar `BillingManagePage` (lista, cancelar, reenviar, copiar link), `OrderSearchPage`, `OrderDetailPage`, `InvoiceDetailPage` e `InvoiceFactory`/tipos para o contrato novo, em `frontend/src/Pages/` e `frontend/src/Business/`.

## Phase 7: US5 — Remoção do legado (P3)

**Independent test**: o grep de `proxypay|abacate` volta vazio fora de `Migrations`/`specs`, e a edição da rede não tem mais a seção da chave.

- [X] T026 [US5] [BE] Remover do backend:
  - `ProxyPayService`/`IProxyPayService`, o cliente e os DTOs ProxyPay e o `BillingReconciliationService` ProxyPay;
  - as rotas `ensure-store`, `abacatepay-apikey`, `payment-completed`, `checkPixStatus` e `simulatePixPayment`;
  - `ExternalAuthUnavailableException`, se ficar sem uso;
  - a seção `ProxyPay` dos appsettings;
  - os `.bru` ProxyPay em `backend/bruno/`.
- [X] T027 [P] [US5] [FE] Remover do frontend:
  - `proxypay-react` do `package.json`, `NetworkAwareProxyPayProvider` e `ProxyPayProvider` no `App.tsx`;
  - `AbacatePayApiKeySection` e `BillingPaymentCompletedPage` com a rota;
  - `proxypayClientId` nos tipos e `VITE_PROXYPAY_*` em `vite-env.d.ts` e nos Dockerfiles;
  - as chaves i18n órfãs.
- [X] T028 [P] [US5] [DOC] Atualizar a documentação:
  - criar `docs/PAYMENTS.md` (fluxos, estados, configuração, roteiro Sandbox, sem chaves);
  - remover `docs/PROXYPAY*`;
  - limpar README, `.github/copilot-instructions.md` e `docs/monexup.md`.

## Phase 8: Polish

- [X] T029 [QA] Escrever os testes unitários em `backend/MonexUp.UnitTests/`:
  - `AsaasAppService` com handler fake: erros e validação da chave × ambiente;
  - `PaymentApplyService`: aplicação única, valor divergente e estorno;
  - `PaymentWebhookService`: token inválido → 401, evento duplicado, sempre 200;
  - validators: DV, mínimo e Luhn;
  - `ChargeService`: permissão e `public_code`;
  - teste de vazamento: número, CVV e token não aparecem em logs nem em respostas.
- [X] T030 [ORQ] Atualizar `CLAUDE.md` (seção de pagamentos/env, sem ProxyPay).
- [X] T031 [ORQ] Rodar os gates do `quickstart.md`:
  - build, testes, tsc, vitest, build do frontend;
  - greps `proxypay` e `asaas` (este no bundle);
  - aplicar a migração local e subir o docker;
  - executar o roteiro do Sandbox se houver chave; registrar os resultados em `quickstart.md`.

## Dependencies

- Setup (T001–T003) → Foundational (T004–T012) → US1 → US2 → US3. US4 depende de T005–T011. US5 pode começar logo depois de US1 (T016–T017 já tiram o `proxypay-react` do fluxo novo).
- Backend antes do frontend da mesma história (contrato em `contracts/api.md` permite paralelizar FE com mocks).
- T021, T027 e T028 marcados [P]: agentes/arquivos distintos.

## Parallel Example

```text
Depois do T012: [BE] T013→T015  ‖  [FE] T016 (contrato fixado)  ‖  [OPS] T021
Depois do US1:   [BE] T018→T020  ‖  [FE] T027  ‖  [DOC] T028
```

## Implementation Strategy

- O MVP é US1 + US2: a cobrança avulsa paga e confirmada com comissão. Só com a US2 o pagamento
  fica seguro (conferência + idempotência), então as duas entram juntas.
- Depois vêm US3 (recorrência), US4 (telas) e US5 (limpeza). A limpeza fecha o PR, que é único.
