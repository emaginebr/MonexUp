# Tasks: Retirar a loja virtual (Lofn)

**Input**: Design documents from `/specs/019-remove-lofn-store/`
**Prerequisites**: plan.md, spec.md, research.md, data-model.md, contracts/

**Tests**: sem testes novos; ajustar/remover os existentes que dependem do Lofn.

## Format: `[ID] [P?] [Story] Description`

## Phase 1: Setup

- [X] T001 Registrar baseline: `dotnet build backend/MonexUp.sln`, `dotnet test backend/MonexUp.UnitTests`, `npm run build` e `npx vitest run` em `frontend/` (anotar resultado em quickstart.md)

## Phase 2: Foundational (backend sem Lofn — bloqueia US1–US4)

- [X] T002 Remover checkout: `Order/createPixPayment` em `backend/MonexUp.API/Controllers/OrderController.cs`, `SubscriptionService.cs` + `ISubscriptionService.cs`, `CreateQRCode` em `ProxyPayService.cs`/`IProxyPayService.cs` (manter checkPixStatus/simulate/confirmação de PIX emitido)
- [X] T003 Remover ProductLink: `ProductLinkController.cs`, `ProductLinkService.cs` (+ interface), `ProductLinkModel.cs`/`IProductLinkModel.cs`, `ProductLinkDomainFactory.cs` (+ interface), `ProductLinkRepository.cs`/`IProductLinkRepository.cs`, `Infra/Context/ProductLink.cs`, `DTO/ProductLink/`, `ProductLinkInsertInfoValidator.cs`
- [X] T004 Remover loja Lofn: `LofnStoreProvisioningService.cs` (+ interface), `LofnStoreClient.cs`/`ILofnStoreClient.cs`, `LofnProductClient.cs`/`ILofnProductClient.cs`, `DTO/Lofn/`, endpoint `ensure-lofn-store` em `NetworkController.cs`, exceções só do Lofn em `MonexUpException.cs`
- [X] T005 `LofnStoreId` fora de `NetworkModel`/`INetworkModel`/`NetworkInfo`/`Infra/Context/Network.cs`/`NetworkRepository`/`INetworkRepository`/`NetworkService`; `MonexUpContext.cs` sem `ProductLink`
- [X] T006 `OrderItemInfo.Product` removido; `OrderService.cs` sem consulta ao Lofn; `BillingService.cs` descrição do extrato `"Produto #{productId} ({quantity})"`
- [X] T007 `backend/MonexUp.Application/Initializer.cs` sem registros Lofn/ProductLink/Subscription/HttpClient Lofn; seção `Lofn` fora de todos os `appsettings*.json` (API, BG, ApiTests)
- [X] T008 Migração `RemoveLofn` em `backend/MonexUp.Infra/Migrations/` (drop `monexup_product_links`, drop `monexup_networks.lofn_store_id`; Down recria vazios)
- [X] T009 Testes: ajustar `MonexUp.UnitTests` (Billing/Order/ExternalAuthUnavailable) e `MonexUp.ApiTests` (remover `ProductLinkControllerTests.cs`, ajustar Network/Order/Fixture/TestDataHelper); `dotnet build` + `dotnet test` UnitTests verdes

## Phase 3: User Story 1 — Painel sem loja (P1)

- [X] T010 [P] [US1] Apagar `frontend/src/Pages/Admin/{ProductManagePage,ProductFormPage,ProductSearchPage,CategoryManagePage,FilterManagePage}`, `DTO/Domain/Admin/Product*Form.tsx`, `Hooks/useDefaultCategory.ts`, `Hooks/useStoreScope.ts`
- [X] T011 [US1] `frontend/src/App.tsx`: rotas `/admin/products*`, `/admin/categories`, `/admin/filters` → `<Navigate to="/admin/dashboard" replace />`; `frontend/src/Components/AdminSidebar.tsx` sem Produtos/Categorias/Filtros

## Phase 4: User Story 2 — Páginas públicas sem vitrine e sem compra (P1)

- [X] T012 [P] [US2] Apagar `Pages/StorefrontPage/`, `Pages/VendorProductPage/`, `Pages/ProductPage/`, `Pages/CheckoutSuccessPage/`
- [X] T013 [US2] `App.tsx`: redirecionamentos públicos de `contracts/routes.md`
- [X] T014 [US2] Template: apagar `ProductListPart`, `Product01Part`, `Plan3ColsPart`, `Plan4ColsPart` (e exports em `packages/template/index.ts`); `NetworkPage`/`SellerPage` ignoram esses tipos de bloco; `EditMode` não oferece esses blocos

## Phase 5: User Story 3 — Histórico financeiro preservado (P1)

- [X] T015 [US3] `DTO/Domain/OrderItemInfo.tsx` sem `product`; `OrderDetailPage`, lista de pedidos e `StatementPage` mostram "Produto #id"; `UserSearchPage`/`UserSearchRow` sem dependência de produto

## Phase 6: User Story 4 — Projeto sem Lofn (P2)

- [X] T016 [US4] Frontend: remover Product/ProductLink (Contexts, Business, Services, DTOs, `ServiceFactory`), `Infra/Compat/lofnAuthCompat.ts`, `DTO/Lofn/`, `lofn-react` de `package.json`, alias em `vite.config.ts`, import em `styles/globals.css` (+ regra de translate), `VITE_LOFN_API_URL` de `vite-env.d.ts`/`.env.example`/`.env.production`/`.env`; `HttpClient`/`IHttpClient` sem Lofn
- [X] T017 [P] [US4] Infra: `docker-compose.yml`, `.env.example`, `frontend/Dockerfile.prod`/`.dev`, `.github/workflows/deploy-prod.yml` sem Lofn
- [X] T018 [P] [US4] Docs: apagar `docs/LOFN_INTEGRATION.md`; atualizar `CLAUDE.md`, `README.md`, `.github/copilot-instructions.md`, `docs/monexup.md`, `docs/SDD_WORKFLOW_GUIDE.md`
- [X] T019 [US4] Constitution v2.2.0 via `/speckit.constitution` (Lofn fora de Integrações; `TODO(auth-integracoes)` só ProxyPay; novo `TODO(api-vendas)`)

## Phase 7: Polish

- [X] T020 `npm run build`, `npx vitest run`, `dotnet build`, `dotnet test` UnitTests; grep de quickstart.md vazio
- [X] T021 Docker local + migração aplicada + verificação no navegador (quickstart.md)

## Dependencies

- Phase 2 antes de US1–US4 (contratos da API mudam). US1, US2, US3 em paralelo (arquivos distintos, exceto `App.tsx` — T011 e T013 sequenciais). T016 após US1–US3. T019 após T018. T020–T021 por último.

## Implementation Strategy

Backend (T002–T009) com `dotnet-developer`; frontend (T010–T016) com `react-developer` em paralelo; infra/docs/constitution (T017–T019) direto; verificação final (T020–T021).
