# Data Model: Retirar a loja virtual (Lofn)

## Removido

| Item | Antes | Depois |
|---|---|---|
| Tabela `monexup_product_links` (`ProductLink`) | `(lofn_product_id, network_id, user_id)` idempotente | apagada (migração `RemoveLofn`) |
| Coluna `monexup_networks.lofn_store_id` | `bigint null` | apagada |
| `NetworkInfo.lofnStoreId` (DTO/JSON) | presente | removido |
| `OrderItemInfo.product` (`LofnProductInfo`) | preenchido por consulta ao Lofn | removido |
| `LofnProductInfo`, `ProductLinkInfo`, `ProductLinkInsertInfo`, `ProductLinkApiResult` | DTOs | removidos |

## Mantido (sem mudança de dados)

- `monexup_orders`, `monexup_order_items` (`product_id`, `quantity`, valores), `monexup_invoices`,
  `monexup_invoice_fees`, `monexup_withdrawals`, `monexup_networks` (exceto a coluna acima).
- `OrderItemInfo`: `itemId`, `orderId`, `productId`, `quantity` (+ valores já existentes).

## Regras

- Descrição de item no extrato: `"Produto #{productId} ({quantity})"`.
- Migração `Down`: recria tabela e coluna vazias (sem restaurar dados).
- Nenhuma alteração em pedidos/itens/faturas/comissões.
