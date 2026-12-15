# Quickstart: validar a spec 022

Ambiente: Docker local, com a API em `http://localhost:5000/api`. Use um usuário de teste que seja `NetworkManager` de uma rede e um segundo usuário que seja membro comum dessa rede.

1. **Migração**: gere o SQL da migração `ProductCatalog` e aplique no `monexup-postgres`. Confira que existem as tabelas `monexup_products`, `monexup_product_categories` e `monexup_product_images` e as colunas `product_id` e `delivery_amount` em `monexup_orders`.
2. **Categorias** (US4): `POST /ProductCategory/insert` com "Cursos" responde 201. Repetir com "cursos" responde 409.
3. **Produto simples** (US1):
   - `POST /Product/insert` com `{code:"P001", name:"Consultoria", price:100, commissionType:1, commissionValue:10}` responde 201, com o produto ativo, do tipo Compra e com frequência 0.
   - Repetir com o código "p001" responde 409.
   - Com o membro comum, a mesma chamada responde 403.
4. **Validações**:
   - Assinatura com frequência 0 responde 400.
   - Compra com frequência 1 responde 400.
   - Comissão de 150% responde 400.
   - Comissão fixa de R$ 200 num produto de R$ 100 responde 400.
5. **Fotos** (US5):
   - Enviar 2 imagens: a primeira vira a principal.
   - `POST …/images/{id2}/main` troca a principal.
   - Enviar um arquivo `.txt` responde 400.
6. **Cobrança** (US2), com a chave do Sandbox no `.env`:
   - `POST /Charge/create` com `productId` do P001, mais entrega de R$ 15 cadastrada: a cobrança fica com `amount` 115 e `deliveryAmount` 15.
   - Sem `productId` responde 400.
   - Com um produto inativo responde 400.
   - Sem chave do Sandbox a resposta é 503, como já acontece desde a spec 021. Nesse caso, valide o restante pelos testes unitários.
7. **Página `/pay/{code}`**: mostra o nome, a descrição, a foto principal, o valor e a entrega separados e, quando for o caso, o selo "Doação".
8. **Comissão** (US3), coberta por testes unitários do `BillingFeeService`:
   - pagamento de R$ 120 com entrega de R$ 20 e comissão de 10% gera R$ 10 de comissão total;
   - comissão fixa de R$ 7 gera R$ 7;
   - a divisão entre rede e vendedor segue a proporção entre a comissão da rede e a do perfil, e o arredondamento fica com o vendedor;
   - cobrança antiga (sem produto) gera o mesmo resultado de antes.
9. **Exclusão**:
   - Produto com cobrança: `DELETE` responde 409, e a desativação funciona.
   - Categoria com produtos: `DELETE` responde 409.
10. **Frontend**:
    - `/admin/products` e `/admin/product-categories` carregam sem erro de JS.
    - O formulário de nova cobrança exige um produto e só deixa editar o valor quando o preço é livre.
