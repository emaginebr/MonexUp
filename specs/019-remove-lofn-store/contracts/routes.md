# Contrato: rotas do frontend

## Painel (`/admin/...`)

| Rota antiga | Destino |
|---|---|
| `/admin/products` | `/admin/dashboard` |
| `/admin/products/new` | `/admin/dashboard` |
| `/admin/products/:productId/edit` | `/admin/dashboard` |
| `/admin/products/:pageNum` (busca) | `/admin/dashboard` |
| `/admin/categories` | `/admin/dashboard` |
| `/admin/filters` | `/admin/dashboard` |

Itens de menu Produtos, Categorias e Filtros removidos do `AdminSidebar`.

## Público

| Rota antiga | Destino |
|---|---|
| `/:networkSlug/store/:sellerSlug` | `/:networkSlug/@/:sellerSlug` |
| `/:networkSlug/store/:sellerSlug/:productSlug` | `/:networkSlug/@/:sellerSlug` |
| `/:networkSlug/@/:sellerSlug/:productSlug` | `/:networkSlug/@/:sellerSlug` |
| `/:networkSlug/:productSlug` | `/:networkSlug` |
| `/@/:sellerSlug/:productSlug` (sem rede) | `/@/:sellerSlug` |
| `/:productSlug` (raiz, sem rede) | página de rede `/:networkSlug` já casa esse padrão; sem mudança |
| `/checkout/success` | `/` |

Observação: `/:networkSlug/:productSlug` conflita com sub-rotas reais da rede (`account`, `login`,
`new-seller`, `request-access` etc.). Rotas explícitas continuam com prioridade (react-router
ranqueia segmentos estáticos acima de dinâmicos); só o segmento dinâmico restante redireciona.

## Blocos de template (Dedalo)

Tipos `PLAN_3_COLS`, `PLAN_4_COLS`, `PRODUCT_01`, `PRODUCT_LIST`: reconhecidos e não renderizados;
fora da lista de blocos do `EditMode`.
