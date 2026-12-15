# Research: Cadastro de produtos da rede (spec 022)

## R1. Padrão de camadas para Produto e Categoria

- **Decision**: seguir o padrão Factory/Model/Repository já usado por `Order`/`OrderPayment`:
  - `IProductModel`/`ProductModel` + `IProductDomainFactory`;
  - `IProductCategoryModel` + factory;
  - `IProductImageModel` + factory;
  - repositórios genéricos em `Core.Domain.Repository` (`IProductRepository<TModel,TFactory>`...) implementados em `MonexUp.Infra/Repository`;
  - serviços `ProductService`, `ProductCategoryService`, `ProductImageService` em `MonexUp.Domain/Services`;
  - registro em `Initializer.cs`.
- **Rationale**: é o padrão do projeto (CLAUDE.md "Factory pattern for models"). Criar outro padrão só para produtos aumentaria a complexidade.
- **Alternatives**: acessar o `DbContext` direto nos serviços. Rejeitada: quebra a arquitetura em camadas.

## R2. Permissão de administração do catálogo

- **Decision**: quem pode escrever é o `UserNetwork.Role == NetworkManager` da rede ou o usuário com `IsAdmin`. É a mesma regra de `NetworkImageService.EnsureManagerAsync`.
  - Essa checagem fica num helper compartilhado `NetworkAccess.EnsureManagerAsync`, reaproveitado pelos três serviços.
  - Para ler, basta ser membro ativo da rede, com `Role >= User`. O administrador global também lê.
- **Rationale**: o papel "dono/admin da rede" já existe e não se cria papel novo (Assumptions da spec).

## R3. Snapshot do produto na cobrança

- **Decision**: novas colunas em `monexup_orders`:
  - `product_id` (FK nullable, `ON DELETE RESTRICT`);
  - `product_code`, `product_name`;
  - `delivery_amount numeric(12,2) default 0`;
  - `commission_type int null` e `commission_value numeric(12,2) null`;
  - `is_donation bool default false`.

  Outras regras:
  - `Amount` continua sendo o valor total da parcela, já com a entrega.
  - `Description` recebe o nome do produto, para que as listas existentes continuem funcionando.
  - A descrição longa e as fotos são lidas do produto atual: são apresentação, não valores.
- **Rationale**: FR-012 e SC-004 exigem que os valores não mudem depois que a cobrança é criada. As cobranças antigas ficam com `product_id` nulo e `commission_type` nulo, e com isso seguem a regra antiga (edge case da spec).

## R4. Cálculo da comissão por produto (`BillingFeeService.RecordFeesForPayment`)

- **Decision**:
  - `base = paid − order.DeliveryAmount`, com piso de 0.
  - A taxa da plataforma (plano Free, 5%) continua calculada sobre o `paid` inteiro (FR-019 manda manter sem mudança).
  - Se `order.CommissionType` for nulo (cobrança legada, ou produto sem comissão):
    - aplica a regra atual: `network% × base` e `profile% × base`;
    - na cobrança legada, `DeliveryAmount = 0`, então o resultado é idêntico ao de hoje.
  - Se `order.CommissionType` for preenchido, o total é:
    - `T = round(base × value/100, 2)` quando o tipo é Percent;
    - `T = value` quando o tipo é Fixed.
  - Divisão do total entre rede e vendedor:
    - Com `n = network.Commission` e `p = profile.Commission` (sem vendedor, `p = 0`).
    - Se `n + p > 0`: `networkShare = round(T × n/(n+p), 2)` e `sellerShare = T − networkShare`, de modo que a diferença de arredondamento fica com o vendedor.
    - Se `n + p == 0`: o total inteiro vai para o vendedor.
    - Sem vendedor, o total inteiro vai para a rede.
    - Linhas de valor 0 não são gravadas.
- **Rationale**: atende FR-016, FR-017 e FR-018. A idempotência (`InsertFeeIfAbsent`) e o estorno continuam iguais.

## R5. Frequência bimestral

- **Decision**:
  - `ChargeFrequencyEnum.Bimonthly = 2` (o valor do enum é o número de meses);
  - `AsaasCycle.BIMONTHLY = "BIMONTHLY"`, ciclo que a API v3 do Asaas aceita;
  - mapeamento em `PaymentCheckoutService`;
  - o cálculo de `NextDueDate` já usa o número de meses.
- **Rationale**: FR-014 com a menor mudança possível.

## R6. Fotos

- **Decision**:
  - Tabela `monexup_product_images` com as colunas `image_id`, `product_id`, `image_key`, `sort_order`, `is_main` e `created_at`.
  - O upload usa `IS3AppService.UploadAsync(..., subFolder: "products")` e as mesmas validações de `NetworkImageService`: até 5 MB, JPG/PNG/WEBP, e 503 quando o armazenamento falha.
  - As validações de arquivo vão para um helper `ImageUploadRules`, reaproveitado pelos dois serviços.
  - A URL pública vem de `GetUrlAsync`.
  - O máximo é de 10 fotos por produto.
  - A primeira foto vira a principal. Quando a principal é removida, a menor `sort_order` restante é promovida.
  - Ao excluir um produto, as fotos são apagadas do S3 em best-effort, com log de warning em caso de falha.
- **Rationale**: o projeto já usa o S3 para a imagem da rede (skill `dotnet-s3`).

## R7. Unicidade

- **Decision**:
  - Índice único `(network_id, lower(code))` em produtos. O código é gravado com `Trim()` e comparado sem diferenciar maiúsculas de minúsculas.
  - Índice único `(network_id, lower(name))` em categorias.
  - A violação do índice (`23505`) vira 409 com a mensagem da spec.
  - O serviço também consulta antes de gravar, para devolver a mensagem amigável.
- **Rationale**: o índice protege contra corrida (dois cadastros ao mesmo tempo). A consulta prévia serve à mensagem amigável.

## R8. Frontend

- **Decision**:
  - Telas novas `/admin/products` (lista, filtros e formulário com fotos) e `/admin/product-categories`.
  - As rotas antigas de redirect (`products/*` e `categories`) são substituídas pelas novas.
  - `NewBillingForm` passa a mostrar um seletor de produto, com filtro por categoria e busca:
    - o valor só é editável quando o preço é livre;
    - a frequência só é exibida, porque vem do produto.
  - `PayPage` mostra o nome do produto, a descrição, a foto principal, valor e entrega em separado, e o selo "Doação".
  - Tudo com i18n nos 4 idiomas.
- **Rationale**: as convenções de UI já existentes no projeto (Tailwind, Radix e sonner).
