# Quickstart: verificar a retirada do Lofn

## Automático

```bash
dotnet build backend/MonexUp.sln
dotnet test backend/MonexUp.UnitTests/MonexUp.UnitTests.csproj
cd frontend && npm install && npm run build && npx vitest run && cd ..

# nenhuma referência atual ao Lofn (só registros históricos)
grep -rniE "lofn|ProductLink" backend frontend/src frontend/package.json frontend/vite.config.ts \
  frontend/.env.example frontend/.env.production frontend/Dockerfile* docker-compose.yml .env.example \
  .github/workflows deploy docs README.md CLAUDE.md .specify/memory/constitution.md \
  --exclude-dir=bin --exclude-dir=obj --exclude-dir=node_modules --exclude-dir=Migrations
```

Esperado: build e testes verdes; grep vazio (exceto o Sync Impact Report da constitution, que é
histórico).

## Banco

```bash
dotnet ef database update --project backend/MonexUp.Infra --startup-project backend/MonexUp.API
# psql: \d monexup_networks  → sem lofn_store_id; \dt monexup_product_links → inexistente
```

## Docker local + navegador

`wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build` (sem `LOFN_API_URL` no `.env`).

1. Painel (gestor): menu sem Produtos/Categorias/Filtros; `/admin/products`, `/admin/categories`,
   `/admin/filters` → dashboard.
2. Pedidos: lista e detalhe com itens por código; faturas abrem.
3. Extrato: valores e datas iguais; descrição "Produto #id (qtd)".
4. Página pública da rede e do vendedor: sem blocos de produtos/planos, sem espaço vazio.
5. URLs antigas: `/{rede}/store/{vendedor}`, `/{rede}/@/{vendedor}/{produto}`, `/{rede}/{produto}`,
   `/checkout/success` → destinos de contracts/routes.md.
6. Modo de edição da página: blocos de produto/plano fora da lista.
7. Cobranças (`/admin/billing`) continua funcionando.

## Resultado (2026-12-14)

- Baseline: backend 0 erros, UnitTests 293 ok / 2 ignorados; frontend build ok, Vitest 9/9.
- Depois: backend 0 erros, UnitTests 291 ok / 2 ignorados (2 testes do provisionamento Lofn
  removidos); `tsc --noEmit` limpo; build ok; Vitest 9/9; grep sem ocorrências fora de
  Migrations e registros históricos.
- Banco local: `RemoveLofn` aplicada (coluna `lofn_store_id` e tabela `monexup_product_links` fora).
- API: `/Order/createPixPayment` e `/ProductLink/*` → 404; `/api/health/ready` 200.
- Navegador: redirecionamentos de contracts/routes.md conferidos (store, produto, checkout/success,
  admin/products|categories|filters). Conteúdo Dedalo não verificado (Dedalo fora do ar no local).
