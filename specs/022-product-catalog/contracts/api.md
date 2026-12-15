# API Contracts: Produtos (spec 022)

Todas as rotas ficam sob `/api` e exigem `Authorization: Bearer`.

Erros:
- validação → 400 `{ sucesso: false, mensagem }`, no padrão dos controllers de rede;
- sem permissão → 403;
- não encontrado → 404;
- duplicado → 409.

Permissões:
- **Leitura**: membro ativo da rede (`Role >= User`) ou admin global.
- **Escrita**: `NetworkManager` da rede ou admin global.

## Tipos (JSON camelCase, enums numéricos)

```jsonc
// ProductInfo
{
  "productId": 1, "networkId": 4, "categoryId": 2, "categoryName": "Cursos",
  "code": "P001", "name": "Consultoria", "description": "…",
  "priceType": 1, "price": 100.00, "deliveryPrice": 15.00,
  "commissionType": 1, "commissionValue": 10.00,
  "productType": 1, "frequency": 0, "isDonation": false, "status": 1,
  "mainImageUrl": "https://…", "images": [{ "imageId": 9, "url": "https://…", "isMain": true, "sortOrder": 1 }],
  "hasCharges": false
}
// ProductInsertInfo / ProductUpdateInfo (update + productId)
{ "networkId": 4, "categoryId": null, "code": "P001", "name": "Consultoria", "description": null,
  "priceType": 1, "price": 100.00, "deliveryPrice": 0, "commissionType": 1, "commissionValue": 10,
  "productType": 1, "frequency": 0, "isDonation": false, "status": 1 }
// ProductCategoryInfo
{ "categoryId": 2, "networkId": 4, "name": "Cursos", "productCount": 3 }
```

## Produto

| Método | Rota | Quem | Resposta |
|---|---|---|---|
| GET | `/Product/search?networkId=&keyword=&categoryId=&status=&pageNum=1` | leitura (membro só vê `Active`; `status` é ignorado se não for gestor) | `{ items: ProductInfo[], pageNum, pageCount }` (20 por página) |
| GET | `/Product/{productId}` | leitura | `ProductInfo` |
| POST | `/Product/insert` | escrita | 201 `ProductInfo` |
| PUT | `/Product/update` | escrita | `ProductInfo` |
| DELETE | `/Product/{productId}` | escrita | 204. Se o produto tiver cobranças: 409 "Produto com cobranças não pode ser excluído; desative-o." |
| POST | `/Product/{productId}/images` (multipart `file`, até 6 MB de request) | escrita | 201 `ProductImageInfo`. Arquivo inválido → 400. 11ª foto → 400 "O produto já tem 10 fotos." Armazenamento → 503 |
| DELETE | `/Product/{productId}/images/{imageId}` | escrita | 204 (promove a próxima foto a principal) |
| POST | `/Product/{productId}/images/{imageId}/main` | escrita | 204 |

Mensagens de validação (fixas, pt-BR):
- "Já existe um produto com este código nesta rede" (409).
- "Informe o valor do produto (mínimo R$ 5,00)."
- "A comissão em porcentagem deve ficar entre 0 e 100."
- "A comissão fixa deve ser maior que zero e não pode passar do valor do produto."
- "Produto do tipo Compra usa frequência única."
- "Assinatura deve ser mensal, bimestral, trimestral, semestral ou anual."

## Categoria

| Método | Rota | Quem | Resposta |
|---|---|---|---|
| GET | `/ProductCategory/list?networkId=` | leitura | `ProductCategoryInfo[]` (ordenada por nome) |
| POST | `/ProductCategory/insert` `{ networkId, name }` | escrita | 201 `ProductCategoryInfo`. Duplicada → 409 "Já existe uma categoria com este nome nesta rede" |
| PUT | `/ProductCategory/update` `{ categoryId, name }` | escrita | `ProductCategoryInfo` |
| DELETE | `/ProductCategory/{categoryId}` | escrita | 204. Com produtos: 409 "Mova ou remova os produtos desta categoria antes de excluí-la." |

## Mudanças em rotas existentes

### `POST /Charge/create` (`ChargeInsertInfo`)

| Campo | Antes | Agora |
|---|---|---|
| `productId` | — | **obrigatório**: produto `Active` da rede `networkId`. Inexistente, inativo ou de outra rede → 400 `invalid_request` |
| `amount` | obrigatório | só para produto de preço `Free`: valor **sem** a entrega. Ignorado no preço `Fixed` |
| `frequency` | obrigatório | **ignorado**: vem do produto |
| `description` | obrigatório | **ignorado**: vira o nome do produto |
| `startDate`, dados do cliente | — | iguais |

- O valor da parcela é `price (ou amount) + deliveryPrice` e precisa ser ≥ 5,00. Abaixo disso → 400 `amount_below_minimum`, que já existe.
- Comissão fixa maior que o valor informado (preço livre) → 400 `invalid_request`.

### `GET /pay/{code}` (`PublicChargeInfo`)

Campos novos, todos opcionais e nulos em cobranças antigas:

```jsonc
{ "productName": "Consultoria", "productDescription": "…", "productImageUrl": "https://…",
  "productAmount": 100.00, "deliveryAmount": 15.00, "isDonation": false }
```

`amount` continua sendo o total da parcela.

### `OrderInfo` (listas e detalhe autenticados)

Campos novos: `productId`, `productCode`, `productName`, `deliveryAmount`, `isDonation`.

### Frequência

`frequency` aceita também `2` (bimestral) em todos os DTOs.
