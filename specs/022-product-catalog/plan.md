# Implementation Plan: Cadastro de produtos da rede

**Branch**: `022-product-catalog` | **Date**: 2026-12-14 | **Spec**: [spec.md](spec.md)
**Input**: Feature specification from `specs/022-product-catalog/spec.md`

## Summary

Esta feature cria um catálogo de produtos por rede:
- produto, categoria e até 10 fotos por produto;
- preço fixo ou livre e valor de entrega;
- comissão em porcentagem ou valor fixo;
- tipo Compra ou Assinatura, com marcação de doação;
- frequência única, mensal, bimestral, trimestral, semestral ou anual.

Toda cobrança nova (`/Charge/create`) passa a exigir um produto. A cobrança guarda uma cópia dos valores do produto: preço, entrega, comissão, tipo, frequência e doação.

A comissão de cada parcela paga sai do produto: porcentagem sobre o valor pago sem a entrega, ou valor fixo. Esse total é dividido entre a rede e o vendedor na proporção atual entre a comissão da rede e a do perfil.

A frequência bimestral é nova.

## Technical Context

**Language/Version**: C# / .NET 8 (backend); TypeScript 5 / React 18 (frontend)
**Primary Dependencies**:
- backend: EF Core 9 + Npgsql, FluentValidation, AWSSDK.S3 (`IS3AppService`) e o adaptador Asaas, que já existe;
- frontend: Vite 6, Tailwind 4, Radix UI, sonner e i18next.

**Storage**: PostgreSQL, com 3 tabelas novas e 7 colunas novas em `monexup_orders`. As fotos vão para o S3 (DigitalOcean Spaces), pasta `products/`.
**Testing**: xUnit em `MonexUp.UnitTests` e Vitest no frontend.
**Target Platform**: API e worker no cluster k8s; SPA servida pelo nginx.
**Project Type**: web (backend + frontend)
**Performance Goals**: busca de até 1.000 produtos por rede em menos de 2 s, paginada (20 por página) e com índice por rede.
**Constraints**:
- valores das cobranças já criadas nunca são recalculados;
- o provedor de pagamento continua invisível ao frontend;
- sem vitrine pública.

**Scale/Scope**: dezenas a poucos milhares de produtos por rede.

## Constitution Check

| Regra (constitution v2.4.0) | Situação |
|---|---|
| V. Catálogo por rede, só o gestor escreve, a cobrança copia os valores, sem vitrine nem checkout do cliente | ✅ é o desenho desta feature |
| Arquitetura DDD com Factory/Repository e DI em `Initializer.cs` | ✅ R1 |
| Pagamento: provedor invisível; aplicação do pagamento só após conferência | ✅ nada muda no fluxo de pagamento; só entra o ciclo `BIMONTHLY` no adaptador |
| S3 pela skill `dotnet-s3`, sem secrets em código | ✅ reutiliza o `IS3AppService` |
| Proibido `catch` vazio | ✅ a remoção das fotos no S3 em best-effort registra warning |
| Frontend: Tailwind/Radix, i18n em 4 idiomas, sem Bootstrap/MUI | ✅ |
| IV. Agentes: backend → `dotnet-developer`; frontend → `react-developer`; testes → `qa-developer`; docs → `analyst` | ✅ em `tasks.md` |
| Migrações aplicadas manualmente | ✅ migração `ProductCatalog` |

Nenhuma violação. A reavaliação depois do desenho dá o mesmo resultado.

## Project Structure

### Documentation (this feature)

```text
specs/022-product-catalog/
├── spec.md  plan.md  research.md  data-model.md  quickstart.md
├── contracts/api.md
├── checklists/requirements.md
└── tasks.md
```

### Source Code

```text
backend/
├── MonexUp.DTO/Product/            ProductEnums, ProductInfo, ProductInsertInfo/UpdateInfo, ProductSearchInfo,
│                                   ProductImageInfo, ProductCategoryInfo/InsertInfo/UpdateInfo
├── MonexUp.DTO/Payment/            ChargeInsertInfo (+productId), PublicChargeInfo (+product*), PaymentEnums (+Bimonthly)
├── MonexUp.DTO/Asaas/AsaasDtos.cs  AsaasCycle.BIMONTHLY
├── MonexUp.Domain/Entities/        ProductModel, ProductCategoryModel, ProductImageModel (+ interfaces e factories)
├── MonexUp.Domain/Services/        ProductService, ProductCategoryService, ProductImageService, NetworkAccess (helper),
│                                   ImageUploadRules (helper), ChargeService (produto obrigatório), PaymentMapper
├── Core.Domain/Repository/         IProductRepository, IProductCategoryRepository, IProductImageRepository
├── MonexUp.Infra/Context/          Product, ProductCategory, ProductImage, Order (+colunas), MonexUpContext
├── MonexUp.Infra/Repository/       ProductRepository, ProductCategoryRepository, ProductImageRepository
├── MonexUp.Infra/Services/BillingFeeService.cs   comissão do produto e base sem entrega
├── MonexUp.Infra/Migrations/       *_ProductCatalog.cs
├── MonexUp.Application/            Initializer (DI), Validators (Product*, ProductCategory*, ChargeInsertInfo)
├── MonexUp.API/Controllers/        ProductController, ProductCategoryController
├── MonexUp.UnitTests/              ProductServiceTests, ProductCategoryServiceTests, ProductImageServiceTests,
│                                   BillingFeeServiceTests (+produto), ChargeServiceTest (ajuste)
└── bruno/                          Product/, ProductCategory/
frontend/src/
├── types/product.ts  Services/ProductService.ts  Services/ProductCategoryService.ts
├── Pages/ProductManagePage/        lista, filtros, formulário, galeria de fotos
├── Pages/ProductCategoryPage/
├── Pages/BillingManagePage/NewBillingForm.tsx    seletor de produto
├── Pages/PayPage/                  bloco do produto
├── Components/AdminSidebar.tsx  App.tsx
└── public/locales/{pt,en,es,fr}/translation.json
docs/PRODUCTS.md (novo), docs/PAYMENTS.md, CLAUDE.md
```

**Structure Decision**: segue o monorepo `backend/` + `frontend/` que já existe, com as camadas atuais.

## Complexity Tracking

Sem violações a justificar.
