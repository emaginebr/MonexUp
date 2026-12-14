# Implementation Plan: Retirar a loja virtual (Lofn) do MonexUp

**Branch**: `019-remove-lofn-store` | **Date**: 2026-12-14 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/019-remove-lofn-store/spec.md`

## Summary

Remover toda a integração com o Lofn (catálogo, loja, vitrine, planos, checkout de produto) do
backend e do frontend, preservando pedidos, faturas, comissões, extrato e a confirmação de PIX já
emitido. No backend saem `LofnProductClient`, `LofnStoreClient`, `LofnStoreProvisioningService`,
`ProductLink*`, `SubscriptionService`, o endpoint `Order/createPixPayment`, o endpoint
`Network/ensure-lofn-store` e a seção `Lofn` das configurações; uma migração EF apaga
`monexup_product_links` e `monexup_networks.lofn_store_id`. Itens de pedido passam a ser exibidos
pelo `productId`. No frontend saem o pacote `lofn-react`, o alias de compatibilidade, as telas de
produtos/categorias/filtros, vitrine, página de produto, checkout, blocos de produtos e de planos;
rotas antigas viram redirecionamentos. Configuração, docs e constitution são atualizadas
(emenda PATCH: Lofn sai de "Integrações Externas"; nova pendência `TODO(api-vendas)`).

## Technical Context

**Language/Version**: C# / .NET 8 (backend); TypeScript 5 / React 18 (frontend)
**Primary Dependencies**: ASP.NET Core 8, EF Core 9 + Npgsql; React 18, Vite 5.4, Tailwind 4,
react-router 6, i18next, proxypay-react (mantido para Cobranças)
**Storage**: PostgreSQL — remove tabela `monexup_product_links` e coluna
`monexup_networks.lofn_store_id` (migração `RemoveLofn`)
**Testing**: xUnit (`MonexUp.UnitTests`, `MonexUp.ApiTests`), Vitest + `npm run build`,
verificação manual (quickstart)
**Target Platform**: Linux containers (k8s em produção, Docker local), navegadores modernos
**Project Type**: web (monorepo `backend/` + `frontend/`)
**Performance Goals**: telas de pedidos e extrato sem chamadas HTTP externas por item (SC-004)
**Constraints**: não apagar pedidos/itens/faturas/comissões; PIX já emitido continua confirmável;
sem tela de erro em URLs antigas; textos em pt/en/es/fr
**Scale/Scope**: ~55 arquivos backend, ~80 arquivos frontend, 6 arquivos de config/infra, 6 docs

## Constitution Check

| Regra (constitution v2.1.5) | Status |
|---|---|
| V. Integrações Externas — Lofn listado como integração | ⚠ muda: a feature retira o Lofn; emenda PATCH via `/speckit.constitution` (T-constitution) |
| NÃO criar CRUD de produto/template no backend | ✅ nada de produto é criado; só remoção |
| Dedalo segue como integração de templates | ✅ mantido; só blocos de produto/plano deixam de ser renderizados |
| Frontend nunca chama ProxyPay direto | ✅ sem mudança (Cobranças continua via backend) |
| Configuração só via `IConfiguration`/appsettings; segredos fora do Git | ✅ remove seção `Lofn`; nenhum segredo novo |
| EF Core: migrações via `dotnet ef` no `MonexUp.Infra` | ✅ migração `RemoveLofn` |
| Nunca `catch` vazio | ✅ nenhum `catch` novo |
| Strings traduzidas (pt, en, es, fr) | ✅ chaves só da loja removidas nos 4 idiomas |
| Agentes: `dotnet-developer` → backend; `react-developer` → frontend; `qa-developer` → testes; `devops-engineer` → compose/Dockerfile/pipeline/appsettings; `analyst` → docs | ✅ seguido em tasks |
| Commits `fix:` | ✅ |

Gate: aprovado (a única divergência é o objetivo da feature e é resolvida pela emenda).
Pós-design: sem mudança.

## Project Structure

### Documentation (this feature)

```text
specs/019-remove-lofn-store/
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── api-changes.md     # endpoints removidos/alterados
│   └── routes.md          # rotas do frontend removidas → redirecionamentos
└── tasks.md               # /speckit.tasks
```

### Source Code (repository root)

```text
backend/
├── MonexUp.API/
│   ├── Controllers/ProductLinkController.cs          # remover
│   ├── Controllers/OrderController.cs                # remover createPixPayment + ILofnProductClient
│   ├── Controllers/NetworkController.cs              # remover ensure-lofn-store
│   └── appsettings*.json                             # remover seção Lofn
├── MonexUp.Application/Initializer.cs                # remover registros Lofn/ProductLink/Subscription
├── MonexUp.Application/Validators/ProductLinkInsertInfoValidator.cs   # remover
├── MonexUp.Domain/
│   ├── Entities/ProductLinkModel.cs, Interfaces/IProductLinkModel.cs # remover
│   ├── Entities/NetworkModel.cs, Interfaces/INetworkModel.cs         # remover LofnStoreId/TrySetLofnStoreId
│   ├── Factory/ProductLinkDomainFactory.cs (+ interface)             # remover
│   ├── Services/LofnStoreProvisioningService.cs, ProductLinkService.cs, SubscriptionService.cs (+ interfaces) # remover
│   ├── Services/OrderService.cs, BillingService.cs   # descrição/itens sem Lofn
│   ├── Services/ProxyPayService.cs (+ interface)     # remover CreateQRCode
│   ├── Services/NetworkService.cs                    # remover LofnStoreId
│   └── Exceptions/MonexUpException.cs                # remover tipos só do Lofn
├── MonexUp.DTO/Lofn/, DTO/ProductLink/               # remover
├── MonexUp.DTO/Order/OrderItemInfo.cs                # remover Product (LofnProductInfo)
├── MonexUp.DTO/Network/NetworkInfo.cs                # remover LofnStoreId
├── MonexUp.Infra/AppServices/LofnProductClient.cs, LofnStoreClient.cs   # remover
├── MonexUp.Infra/Context/ProductLink.cs, Network.cs, MonexUpContext.cs  # remover entidade/coluna
├── MonexUp.Infra/Repository/ProductLinkRepository.cs, NetworkRepository.cs
├── MonexUp.Infra/Migrations/<ts>_RemoveLofn.cs       # novo
├── MonexUp.Infra.Interfaces/AppServices/ILofn*.cs, Repository/IProductLinkRepository.cs, INetworkRepository.cs
├── MonexUp.UnitTests/Services/*                      # ajustar
└── MonexUp.ApiTests/*                                # remover ProductLinkControllerTests; ajustar demais

frontend/
├── package.json, vite.config.ts                      # remover lofn-react e alias nauth-react
├── .env.example, .env.production, src/vite-env.d.ts  # remover VITE_LOFN_API_URL
├── src/App.tsx                                       # rotas → redirecionamentos; providers
├── src/Infra/Compat/lofnAuthCompat.ts                # remover
├── src/Pages/{Admin/ProductManagePage,Admin/ProductFormPage,Admin/ProductSearchPage,
│   Admin/CategoryManagePage,Admin/FilterManagePage,StorefrontPage,VendorProductPage,
│   ProductPage,CheckoutSuccessPage}                  # remover
├── src/Pages/{NetworkPage,SellerPage,OrderDetailPage,Admin/StatementPage,UserSearchPage}  # ajustar
├── src/{Business,Services,Contexts,DTO}/**/Product*  # remover
├── src/Hooks/useDefaultCategory.ts, useStoreScope.ts # remover
├── src/packages/template/WebParts/{Product01Part,ProductListPart,Plan3ColsPart,Plan4ColsPart}.tsx # remover
├── src/packages/template/Components/TemplateUtils.tsx, EditMode  # tipos antigos ignorados; fora do editor
├── src/Components/AdminSidebar.tsx                   # remover itens de menu
├── src/styles/globals.css                            # remover @import lofn-react/styles e o fix de transform
└── public/locales/{pt,en,es,fr}/translation.json     # remover chaves só da loja

docker-compose.yml, .env.example, frontend/Dockerfile.{prod,dev}, .github/workflows/deploy-prod.yml
docs/LOFN_INTEGRATION.md (remover), docs/monexup.md, docs/SDD_WORKFLOW_GUIDE.md, README.md, CLAUDE.md,
.github/copilot-instructions.md, .specify/memory/constitution.md
```

**Structure Decision**: monorepo existente; só remoções e ajustes, nenhum projeto novo.

## Complexity Tracking

Sem violações a justificar.
