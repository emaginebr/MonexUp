# Contrato: mudanças na API do MonexUp

## Endpoints removidos

| Método | Rota | Motivo |
|---|---|---|
| POST | `/Order/createPixPayment` | checkout de produto/plano/doação (FR-005) |
| POST | `/ProductLink` | vínculo de produto do Lofn (FR-010) |
| GET | `/ProductLink/by-network/{id}` | idem |
| GET | `/ProductLink/by-user/{id}` | idem |
| DELETE | `/ProductLink/by-network/{id}` | idem |
| POST | `/Network/ensure-lofn-store/{networkId}` | provisionamento de loja no Lofn |

Chamadas a essas rotas passam a responder 404 (rota inexistente).

## Endpoints mantidos com payload alterado

| Rota | Mudança |
|---|---|
| `Order/getById`, `Order/list`, `Order/search` | `items[].product` removido; `items[].productId` permanece |
| `Billing/searchStatement` | `description` do item usa `"Produto #<id> (<qtd>)"` |
| `Network/*` que devolvem `NetworkInfo` | campo `lofnStoreId` removido |

## Endpoints mantidos sem mudança

`Order/checkPixStatus/{id}`, `Order/simulatePixPayment/{id}` (dev), `Order/update`,
`Order/{orderId}/invoices`, `Order/{orderId}/invoices/{invoiceId}`, todo `Billing/*`,
`Network/*` (exceto o removido), `Auth/*`, `User/*`, `Profile/*`, `Image/*`.

## Configuração

- Seção `Lofn` (`Lofn:ApiURL`) removida de todos os `appsettings*.json`; variável
  `Lofn__ApiURL`/`LOFN_API_URL` removida do compose e `.env.example`.
- `VITE_LOFN_API_URL` removida do frontend (build args, `.env*`, `vite-env.d.ts`, pipeline).
