# Produtos

> Catálogo de produtos por rede: cadastro, categorias, fotos, cobrança a partir do produto e cálculo da comissão.

**Created:** 2026-12-14
**Last Updated:** 2026-12-14

---

## Finalidade

Cada rede tem o seu catálogo de produtos. Toda cobrança nova (`POST /Charge/create`) parte de um produto ativo da rede: o produto define valor, entrega, frequência, marcação de doação e comissão. Os dados são **copiados** para a cobrança no momento da criação (snapshot); editar ou desativar o produto depois não altera cobranças existentes. Spec: `specs/022-product-catalog/`.

Não existe vitrine, loja pública, página pública de produto nem compra iniciada pelo cliente. O catálogo é só um cadastro interno usado pelo membro ao cobrar. O cliente só vê o produto na página de pagamento (`/pay/{code}`) de uma cobrança criada por um membro.

## Quem gerencia

| Papel | Permissão |
|---|---|
| Gestor da rede (`NetworkManager`) ou admin global | Cria, edita, ativa, desativa e exclui produtos e categorias; envia e remove fotos |
| Membro ativo da rede | Lê produtos **ativos** e categorias; escolhe o produto ao criar a cobrança |

Não há papel novo. A regra é a mesma da imagem da rede.

## Campos do produto

| Campo | Regra |
|---|---|
| `code` | Obrigatório, até 30 caracteres, único por rede sem diferenciar maiúsculas de minúsculas |
| `name` | Obrigatório, até 120 caracteres |
| Categoria | Opcional; no máximo uma (sem subcategorias) |
| `description` | Opcional, até 4.000 caracteres |
| Fotos | Até 10 por produto, JPG, PNG ou WebP, até 5 MB cada; uma é a principal (a primeira enviada, por padrão) |
| Tipo de preço | `Fixed` (fixo) ou `Free` (livre) |
| `price` | Obrigatório e mínimo R$ 5,00 no preço fixo; nulo no preço livre (o membro informa ao cobrar) |
| `deliveryPrice` | Opcional, maior ou igual a zero; não entra na base da comissão |
| Comissão | Opcional. `Percent` (0 a 100, até 2 casas) ou `Fixed` (maior que zero e não maior que o preço no preço fixo). Em ambos os casos é o **total a distribuir** entre rede e vendedor |
| `productType` | `Purchase` (compra) ou `Subscription` (assinatura) |
| `frequency` | Compra: sempre única. Assinatura: mensal, bimestral, trimestral, semestral ou anual |
| `isDonation` | Marcação independente do tipo; a página de pagamento mostra "Doação" |
| `status` | `Active` ou `Inactive` |

Padrões quando omitido: tipo Compra, frequência única, preço fixo, sem entrega, não doação, ativo.

Frequências (valor = meses): única 0, mensal 1, bimestral 2, trimestral 3, semestral 6, anual 12.

Regras de exclusão:

- Produto com cobranças não é excluído, só desativado (`409`). Produto inativo some da escolha de novas cobranças.
- Categoria com produtos não é excluída (`409`).
- Excluir um produto apaga as fotos do armazenamento (best-effort, com log).

## Rotas

Base `/api`, todas com JWT Bearer. Contrato completo em `specs/022-product-catalog/contracts/api.md`.

### Produto

| Método | Rota | Quem | Descrição |
|---|---|---|---|
| GET | `/Product/search?networkId=&keyword=&categoryId=&status=&pageNum=` | membro | Lista paginada (20 por página). Membro comum só vê `Active` |
| GET | `/Product/{productId}` | membro | Detalhe |
| POST | `/Product/insert` | gestor | Cria (201) |
| PUT | `/Product/update` | gestor | Atualiza |
| DELETE | `/Product/{productId}` | gestor | Exclui (204) ou 409 se houver cobranças |
| POST | `/Product/{productId}/images` | gestor | Envia foto (multipart `file`); 400 para arquivo inválido ou 11ª foto; 503 se o armazenamento falhar |
| DELETE | `/Product/{productId}/images/{imageId}` | gestor | Remove foto; a próxima vira principal se necessário |
| POST | `/Product/{productId}/images/{imageId}/main` | gestor | Marca a foto principal (204) |

### Categoria

| Método | Rota | Quem | Descrição |
|---|---|---|---|
| GET | `/ProductCategory/list?networkId=` | membro | Categorias ordenadas por nome, com `productCount` |
| POST | `/ProductCategory/insert` | gestor | Cria (nome único por rede, 409 se repetido) |
| PUT | `/ProductCategory/update` | gestor | Renomeia |
| DELETE | `/ProductCategory/{categoryId}` | gestor | Exclui; 409 se houver produtos |

Erros: validação `400 { sucesso: false, mensagem }`, sem permissão `403`, não encontrado `404`, duplicado `409`.

## Cobrança a partir do produto

```mermaid
flowchart TD
    A[Membro escolhe produto ativo<br/>da rede] --> B[POST /Charge/create<br/>productId + dados do cliente]
    B --> C{Produto ativo<br/>e da rede?}
    C -- não --> X[400 invalid_request]
    C -- sim --> D[Snapshot: código, nome, valor,<br/>entrega, frequência, doação, comissão]
    D --> E{Parcela >= R$ 5,00?}
    E -- não --> Y[400 amount_below_minimum]
    E -- sim --> F[Cobrança criada<br/>link /pay/code por email]
    F --> G[Cliente paga]
    G --> H[Comissões por parcela paga]
```

Regras de `POST /Charge/create`:

- `productId` é obrigatório (produto `Active` da rede `networkId`); caso contrário `400 invalid_request`.
- `amount` só vale para produto de preço `Free` e é o valor **sem** a entrega. Em preço `Fixed` é ignorado.
- `frequency` e `description` são ignorados: vêm do produto (a descrição vira o nome do produto).
- Valor da parcela = preço (ou `amount`) + entrega, mínimo R$ 5,00 (`amount_below_minimum`).
- Comissão fixa maior que o valor informado (preço livre) responde `400 invalid_request`.
- A cobrança guarda `product_id`, `product_code`, `product_name`, `delivery_amount`, `commission_type`, `commission_value` e `is_donation`. Descrição longa e fotos são lidas do produto atual (apresentação, não valores).

## Cálculo da comissão

Executado por `BillingFeeService` a cada parcela paga (confirmada no provedor, uma única vez).

1. **Base** = valor pago menos a entrega (piso 0).
2. **Total a distribuir (`T`)**, quando a cobrança tem comissão de produto:
   - `Percent`: `T = round(base x valor / 100, 2)`.
   - `Fixed`: `T = valor`, em cada parcela paga.
3. **Divisão** com `n` = comissão da rede (%) e `p` = comissão do perfil do vendedor (%):
   - `n + p > 0`: `rede = round(T x n / (n + p), 2)` e `vendedor = T - rede` (a diferença de arredondamento fica com o vendedor).
   - `n + p = 0`: o total vai para o vendedor.
   - Sem vendedor: o total vai para a rede.
   - Linhas de valor 0 não são gravadas.
4. **Sem comissão no produto** (ou cobrança legada, sem `commission_type`): vale a regra antiga, `n%` e `p%` sobre a base. Em cobranças legadas a entrega é 0, então o resultado é idêntico ao anterior.
5. **Taxa da plataforma** (plano Free, 5%) continua sobre o valor pago **inteiro**, entrega incluída.
6. Idempotência (`payment_id`, `user_id`, `role`) e estorno não mudam.

### Exemplo

Produto: preço R$ 100,00, entrega R$ 20,00, comissão `Percent` 10%. Rede com `n = 20` e vendedor com `p = 30`. O cliente paga R$ 120,00.

| Item | Cálculo | Valor |
|---|---|---|
| Base | 120,00 - 20,00 | R$ 100,00 |
| Total a distribuir | 10% de 100,00 | R$ 10,00 |
| Rede | round(10,00 x 20 / 50) | R$ 4,00 |
| Vendedor | 10,00 - 4,00 | R$ 6,00 |
| Taxa da plataforma (Free) | 5% de 120,00 | R$ 6,00 |

Com comissão `Fixed` de R$ 7,00 o total seria R$ 7,00 (rede R$ 2,80, vendedor R$ 4,20), independentemente da entrega.

## Fora de escopo

Vitrine, loja pública, página pública de produto, compra iniciada pelo cliente, estoque, variações e subcategorias. As cobranças anteriores à feature não são migradas para produtos e mantêm as comissões pela regra antiga.

Veja também [`PAYMENTS.md`](PAYMENTS.md) e [`COMMISSION_LEDGER.md`](COMMISSION_LEDGER.md).
