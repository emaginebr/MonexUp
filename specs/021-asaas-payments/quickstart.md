# Quickstart — 021 Pagamentos pelo Asaas

## Pré-requisitos

- Conta Sandbox do Asaas (do MonexUp). Gere a chave `$aact_hmlg_...` e um token de webhook
  (`openssl rand -hex 32`).
- `.env` local (nunca commitado):
  ```
  MONEXUP_PAYMENT_API_KEY=<chave sandbox>
  MONEXUP_PAYMENT_WEBHOOK_TOKEN=<token>
  ```
- Webhook do Sandbox apontando para `https://<túnel local>/api/webhooks/payments` com o mesmo token
  (opcional: sem webhook, a conciliação do worker confirma em até 10 min).

## Gates automáticos

```bash
dotnet build backend/MonexUp.sln
dotnet test backend/MonexUp.UnitTests
cd frontend && npx tsc --noEmit && npm test -- --run && npm run build
grep -rniE "proxypay|abacate" backend frontend/src docker-compose.yml .env.example deploy .github \
  --exclude-dir={bin,obj,node_modules,Migrations}   # esperado: vazio
grep -rniE "asaas|aact_" frontend/src frontend/build   # esperado: vazio (provedor invisível)
```

## Migração local

```bash
dotnet ef migrations script <anterior> AsaasPayments --project backend/MonexUp.Infra --startup-project backend/MonexUp.API > migr.sql
# aplicar via psql no container monexup-postgres
```

## Roteiro no Sandbox

1. Admin → Cobranças → Nova cobrança avulsa R$ 10,00 → copiar link.
2. Abrir `/pay/<code>` anônimo → PIX → QR e copia e cola aparecem; no painel Sandbox, "Confirmar
   recebimento" → página muda para "Pagamento confirmado" em ≤ 10 s; comissões aparecem no extrato.
3. Nova avulsa → Boleto → linha digitável + PDF (pela API); confirmar no Sandbox → pago.
4. Nova avulsa → Cartão `5162306219378829` (Sandbox aprovado), validade futura, CVV 318 → pago na hora.
   Cartão de recusa do Sandbox → mensagem fixa, nova tentativa possível.
5. Valor R$ 4,99 → bloqueado no formulário e na API.
6. Recorrente mensal no cartão → 1ª parcela paga; `card { brand, last4 }` na tela; trocar cartão.
7. Recorrente mensal no PIX → parcela criada; email com link; pagar → `Active`.
8. Repetir o mesmo webhook (reenviar no painel) → comissões não duplicam.
9. Desligar o webhook, pagar uma parcela, aguardar a conciliação (≤ 10 min) → aplicada.
10. Estornar no Sandbox → `Refunded`, comissões estornadas.
11. Cancelar cobrança avulsa aberta e recorrência → `Canceled`; parcelas pagas permanecem.
12. Sem `MONEXUP_PAYMENT_API_KEY` → API sobe; criar cobrança/checkout → 503 com mensagem fixa;
    leituras funcionam.
13. DevTools na página de pagamento: nenhuma requisição fora de `/api`; nenhuma ocorrência de "asaas".

## Resultados

_(preenchido no `/speckit.implement`)_
