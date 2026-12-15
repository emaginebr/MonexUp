# Data Model: Cadastro de produtos (spec 022)

Migração EF única: `ProductCatalog`. Ela é aplicada manualmente, como as anteriores.

## Enums (`MonexUp.DTO/Product/ProductEnums.cs`)

| Enum | Valores |
|---|---|
| `ProductPriceTypeEnum` | `Fixed = 1`, `Free = 2` |
| `ProductCommissionTypeEnum` | `Percent = 1`, `Fixed = 2` |
| `ProductTypeEnum` | `Purchase = 1`, `Subscription = 2` |
| `ProductStatusEnum` | `Active = 1`, `Inactive = 2` |
| `ChargeFrequencyEnum` (existente) | + `Bimonthly = 2` (valores = meses: 0, 1, 2, 3, 6, 12) |

## `monexup_product_categories`

| Coluna | Tipo | Regra |
|---|---|---|
| `category_id` | bigserial PK | |
| `network_id` | bigint FK → networks, `ON DELETE CASCADE` | |
| `name` | varchar(80) not null | trim, único por rede (`ux_monexup_product_categories_network_name` em `(network_id, lower(name))`) |
| `created_at` | timestamp not null | |

## `monexup_products`

| Coluna | Tipo | Regra |
|---|---|---|
| `product_id` | bigserial PK | |
| `network_id` | bigint FK → networks | índice `ix_monexup_products_network` |
| `category_id` | bigint null FK → categories, `ON DELETE RESTRICT` | categoria com produtos não pode ser excluída |
| `code` | varchar(30) not null | trim, único por rede sem diferenciar maiúsculas (`ux_monexup_products_network_code` em `(network_id, lower(code))`) |
| `name` | varchar(120) not null | |
| `description` | varchar(4000) null | |
| `price_type` | int not null default 1 | |
| `price` | numeric(12,2) null | obrigatório e ≥ 5,00 quando `Fixed`; nulo quando `Free` |
| `delivery_price` | numeric(12,2) not null default 0 | ≥ 0 |
| `commission_type` | int null | nulo = sem comissão própria |
| `commission_value` | numeric(12,2) null | Percent: 0 a 100. Fixed: > 0 e ≤ `price` quando `Fixed` |
| `product_type` | int not null default 1 | |
| `frequency` | int not null default 0 | Purchase → 0. Subscription → 1, 2, 3, 6 ou 12 |
| `is_donation` | bool not null default false | |
| `status` | int not null default 1 | |
| `created_at`, `updated_at` | timestamp not null | |

## `monexup_product_images`

| Coluna | Tipo | Regra |
|---|---|---|
| `image_id` | bigserial PK | |
| `product_id` | bigint FK → products, `ON DELETE CASCADE` | |
| `image_key` | varchar(260) not null | chave S3 relativa (`products/{guid}.{ext}`) |
| `sort_order` | int not null | ordem de envio |
| `is_main` | bool not null | exatamente uma por produto que tenha fotos |
| `created_at` | timestamp not null | |

Limite: 10 fotos por produto, checado no serviço.

## `monexup_orders` (colunas novas, cópia do produto)

| Coluna | Tipo | Regra |
|---|---|---|
| `product_id` | bigint null FK → products, `ON DELETE RESTRICT` | nulo em cobranças anteriores à spec |
| `product_code` | varchar(30) null | cópia |
| `product_name` | varchar(120) null | cópia (`description` também recebe o nome) |
| `delivery_amount` | numeric(12,2) not null default 0 | cópia; `amount` = preço + entrega |
| `commission_type` | int null | cópia; nulo = regra antiga (rede/perfil) |
| `commission_value` | numeric(12,2) null | cópia |
| `is_donation` | bool not null default false | cópia |

Índice `ix_monexup_orders_product` em `product_id`. Ele é usado para saber se um produto tem cobranças (exclusão × desativação).

## Regras de estado

- **Produto:**
  - `Active ↔ Inactive` a qualquer momento, pelo administrador.
  - **Exclusão:** só sem cobranças. As fotos são apagadas do S3 junto, em best-effort.
- **Cobrança:**
  - a criação exige produto `Active` da mesma rede;
  - depois de criada, não lê mais preço nem comissão do produto.
