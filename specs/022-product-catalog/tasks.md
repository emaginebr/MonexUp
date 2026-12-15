# Tasks: Cadastro de produtos da rede (spec 022)

**Input**: `plan.md`, `spec.md`, `research.md`, `data-model.md`, `contracts/api.md`, `quickstart.md`
**Agentes** (constitution IV, model `sonnet`):
- `backend/` → `dotnet-developer`
- testes → `qa-developer`
- `frontend/` → `react-developer`
- `docs/` → `analyst`

**Tests**: incluídos para a comissão (US3) e para as regras de produto, porque o cálculo de dinheiro exige testes (SC-003).

## Phase 1: Setup

- [X] T001 Criar os enums `ProductPriceTypeEnum`, `ProductCommissionTypeEnum`, `ProductTypeEnum` e `ProductStatusEnum` em `backend/MonexUp.DTO/Product/ProductEnums.cs`. Adicionar `Bimonthly = 2` em `backend/MonexUp.DTO/Payment/PaymentEnums.cs`.
- [X] T002 [P] Adicionar `AsaasCycle.BIMONTHLY` em `backend/MonexUp.DTO/Asaas/AsaasDtos.cs` e o mapeamento `Bimonthly → BIMONTHLY` em `backend/MonexUp.Domain/Services/PaymentCheckoutService.cs`. Conferir que o cálculo de `NextDueDate` em `PaymentMapper` usa os meses do enum.

## Phase 2: Foundational (bloqueia todas as histórias)

- [X] T003 Criar as entidades EF `Product`, `ProductCategory` e `ProductImage` e adicionar as 7 colunas de cópia do produto em `Order`, em `backend/MonexUp.Infra/Context/*.cs`. Mapear tudo em `MonexUpContext.cs`, com tabelas, índices únicos `lower()` e FKs conforme `data-model.md`.
- [X] T004 Gerar a migração `ProductCatalog` em `backend/MonexUp.Infra/Migrations/`. Os índices únicos por `lower(code)` e `lower(name)` vão via `migrationBuilder.Sql`.
- [X] T005 Criar os DTOs `ProductInfo`, `ProductInsertInfo`, `ProductUpdateInfo`, `ProductSearchResult`, `ProductImageInfo`, `ProductCategoryInfo`, `ProductCategoryInsertInfo` e `ProductCategoryUpdateInfo` em `backend/MonexUp.DTO/Product/`, conforme `contracts/api.md`.
- [X] T006 Criar os modelos de domínio e as factories de produto, categoria e imagem em `backend/MonexUp.Domain/Entities/` e `backend/MonexUp.Domain/Interfaces/`.
- [X] T007 Criar os repositórios de produto, categoria e imagem: interfaces em `backend/Core.Domain/Repository/` e implementações em `backend/MonexUp.Infra/Repository/`.
  - Busca paginada (20 por página) por rede, palavra-chave (código ou nome), categoria e situação.
  - Os métodos `ExistsCode`, `ExistsName`, `HasCharges` e `CountByCategory`.
- [X] T008 Extrair a checagem de gestor da rede para `backend/MonexUp.Domain/Services/NetworkAccess.cs` (gestor `NetworkManager` ou admin global; leitura para membro ativo). Extrair as regras de arquivo de imagem para `ImageUploadRules.cs`. Reaproveitar os dois em `NetworkImageService`.
- [X] T009 Registrar repositórios, factories, serviços e validadores no DI em `backend/MonexUp.Application/Initializer.cs`.

## Phase 3: US1 — Cadastro de produto simples (P1) 🎯 MVP

**Independent test**: o gestor cria P001 (R$ 100, comissão 10%); o código duplicado dá 409; o membro comum recebe 403.

- [X] T010 [US1] Criar `ProductInsertInfoValidator` e `ProductUpdateInfoValidator` em `backend/MonexUp.Application/Validators/`, com as regras FR-002 a FR-007 e as mensagens de `contracts/api.md`.
- [X] T011 [US1] Criar `IProductService`/`ProductService` em `backend/MonexUp.Domain/Services/`:
  - insert, update, get, search, ativar/desativar (pelo `status` do update) e delete;
  - o delete é bloqueado se o produto tiver cobranças (409) e apaga as fotos no S3 em best-effort;
  - código normalizado com `trim`;
  - 409 quando o código já existe;
  - a categoria precisa ser da mesma rede.
- [X] T012 [US1] Criar `ProductController` em `backend/MonexUp.API/Controllers/` com as rotas de `contracts/api.md`, exceto as de imagem, e respostas de erro no padrão dos controllers.
- [X] T013 [P] [US1] Criar testes em `backend/MonexUp.UnitTests/Services/ProductServiceTests.cs`:
  - valores padrão;
  - código duplicado sem diferenciar maiúsculas;
  - permissão (gestor, membro e admin);
  - combinações de tipo e frequência;
  - limites de comissão;
  - delete com cobranças → 409;
  - membro só vê produtos ativos.

## Phase 4: US2 — Cobrança a partir do produto (P1)

**Independent test**: cobrança de P001 com entrega de R$ 15 sai com amount 115; sem `productId` → 400; produto inativo → 400.

- [X] T014 [US2] Adicionar `productId` em `backend/MonexUp.DTO/Payment/ChargeInsertInfo.cs`. Ajustar `ChargeInsertInfoValidator`: `productId` obrigatório, `amount` só no preço livre, `frequency` e `description` deixam de ser obrigatórios.
- [X] T015 [US2] Em `backend/MonexUp.Domain/Services/ChargeService.cs`:
  - carregar o produto ativo da rede;
  - copiar para a cobrança código, nome, entrega, comissão, doação e frequência;
  - calcular `Amount = preço (ou amount livre) + entrega`, com mínimo de 5,00;
  - recusar comissão fixa maior que o valor livre;
  - gravar em `Description` o nome do produto.
- [X] T016 [US2] Expor os campos do produto:
  - em `OrderInfo`: `productId`, `productCode`, `productName`, `deliveryAmount` e `isDonation`;
  - em `PublicChargeInfo`: `productName`, `productDescription`, `productImageUrl`, `productAmount`, `deliveryAmount` e `isDonation`;
  - preencher pelo `PaymentMapper` / serviço de `/pay`. A foto principal vem do S3, e a falha do S3 só registra warning.
- [X] T017 [P] [US2] Atualizar `backend/MonexUp.UnitTests/Services/ChargeServiceTest.cs` e `ChargeMinimumAmountTest.cs` para o fluxo com produto:
  - preço fixo com entrega;
  - preço livre;
  - produto inativo ou de outra rede;
  - cópia dos valores;
  - assinatura bimestral.

## Phase 5: US3 — Comissão do produto (P1)

**Independent test**: em R$ 120 pagos com entrega de R$ 20, a comissão de 10% dá R$ 10 e a fixa de R$ 7 dá R$ 7.

- [X] T018 [US3] Alterar `backend/MonexUp.Infra/Services/BillingFeeService.cs` conforme research R4:
  - base da comissão = pago − entrega;
  - total vem do produto (porcentagem ou fixo);
  - divisão proporcional entre rede e perfil, com o arredondamento para o vendedor;
  - se rede e perfil forem 0, o total vai para o vendedor; sem vendedor, vai para a rede;
  - cobrança legada continua idêntica;
  - taxa da plataforma sobre o valor pago inteiro.
- [X] T019 [P] [US3] Adicionar testes em `backend/MonexUp.UnitTests/Services/BillingFeeServiceTests.cs`:
  - porcentagem com entrega;
  - valor fixo;
  - divisão proporcional e arredondamento;
  - rede e perfil zerados;
  - sem vendedor;
  - regressão da cobrança legada;
  - estorno proporcional ainda funcionando.

## Phase 6: US4 — Categorias (P2)

- [X] T020 [US4] Criar `ProductCategoryService` com validator e `ProductCategoryController` com list/insert/update/delete:
  - nome único por rede (409);
  - delete com produtos → 409.
- [X] T021 [P] [US4] Criar `backend/MonexUp.UnitTests/Services/ProductCategoryServiceTests.cs`.

## Phase 7: US5 — Descrição e fotos (P3)

- [X] T022 [US5] Criar `ProductImageService`:
  - upload para S3 na pasta `products`, com até 10 fotos;
  - a primeira foto vira a principal;
  - ações de marcar principal e remover; ao remover a principal, a próxima é promovida;
  - falha do S3 → 503.

  Adicionar as rotas de imagem em `ProductController`, com `RequestSizeLimit` de 6 MB.
- [X] T023 [P] [US5] Criar `backend/MonexUp.UnitTests/Services/ProductImageServiceTests.cs`, com o S3 fake:
  - limite de 10;
  - tipo e tamanho inválidos;
  - troca de principal;
  - promoção ao remover.

## Phase 8: Frontend (US1, US2, US4, US5)

- [X] T024 [US1] Criar `frontend/src/types/product.ts`, `frontend/src/Services/ProductService.ts` e `frontend/src/Services/ProductCategoryService.ts`.
- [X] T025 [US1] Criar `frontend/src/Pages/ProductManagePage/`:
  - lista paginada com busca, categoria e situação;
  - formulário com modo simples (código, nome, valor e comissão) e seção "Mais opções" (categoria, descrição, preço livre, entrega, tipo, frequência, doação e situação);
  - galeria de fotos com upload, principal e remover (US5).

  Ligar a rota `/admin/products` em `App.tsx`, no lugar do redirect, e incluir no `AdminSidebar`.
- [X] T026 [US4] Criar `frontend/src/Pages/ProductCategoryPage/`, com rota `/admin/product-categories` e item no menu.
- [X] T027 [US2] Em `frontend/src/Pages/BillingManagePage/NewBillingForm.tsx`:
  - seletor obrigatório de produto, com busca e filtro por categoria;
  - valor só editável no preço livre;
  - frequência e entrega só exibidas;
  - total mostrado.

  Incluir a frequência bimestral em `payHelpers` e nos enums do frontend.
- [X] T028 [US5] Em `frontend/src/Pages/PayPage/`, mostrar o bloco do produto: foto principal, nome, descrição, valor e entrega separados e selo "Doação".
- [X] T029 Adicionar as chaves de i18n em `frontend/public/locales/{pt,en,es,fr}/translation.json`.

## Phase 9: Polish

- [X] T030 [P] Criar arquivos Bruno em `backend/bruno/Product/` e `backend/bruno/ProductCategory/`, e ajustar o `Charge/create` para usar `productId`.
- [X] T031 [P] Documentação (`analyst`):
  - criar `docs/PRODUCTS.md`;
  - em `docs/PAYMENTS.md`, registrar a cobrança por produto, a comissão do produto e a frequência bimestral.
- [X] T032 Atualizar `CLAUDE.md` (orquestrador): trocar a seção "Virtual store (removed)" por "Products (spec 022)" e atualizar a linha de entidades.
- [X] T033 Verificação final:
  - `dotnet build` e `dotnet test`;
  - `npx tsc --noEmit`, `npm test` e `npm run build`;
  - aplicar a migração no Postgres local;
  - smoke test da API conforme `quickstart.md`.

## Dependencies

- Setup → Foundational → US1 → US2 (precisa do produto) → US3 (precisa das colunas da cobrança, que vêm na Foundational).
- US4 e US5 dependem só da Foundational e de US1 (controller).
- O frontend depende dos contratos, que são fixos, e pode rodar em paralelo ao backend a partir da Phase 3.
- Os testes ([P]) rodam depois das tarefas de código correspondentes.

## Parallel

- Backend (T001–T023, `dotnet-developer`) ∥ Frontend (T024–T029, `react-developer`).
- Depois do backend, rodam em paralelo os testes (T013, T017, T019, T021, T023, `qa-developer`) e os docs (T031, `analyst`).

## Implementation Strategy

- O MVP é US1 + US2 + US3: a rede cadastra o produto, cobra com ele e paga a comissão certa.
- US4 e US5 vêm em seguida, na mesma entrega.
