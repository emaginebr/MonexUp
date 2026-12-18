# Quickstart: validar a logomarca do admin

```bash
cd frontend
npx tsc --noEmit
npm run build
npm start   # http://localhost:3000
```

1. Faça login e abra `/admin/dashboard` com a janela ≥ 1024 px e o menu expandido.
   - A logomarca completa aparece no topo do menu lateral, à esquerda (US1-1).
   - A barra superior não mostra a logomarca (US1-4).
2. Aumente a janela para 1920 px ou mais. A logomarca continua junto à borda esquerda (US1-2, SC-001).
3. Clique na logomarca. Deve ir para `/` (US1-3).
4. Volte ao admin e recolha o menu. Aparece só o quadrado laranja "up", centralizado (US2-1).
5. Recarregue a página e navegue para `/admin/orders`. O símbolo continua sozinho, sem aparecer a logomarca completa por um instante (US2-3, SC-003).
6. Expanda o menu. A logomarca completa volta (US2-2).
7. Reduza a janela para menos de 1024 px (com o estado salvo apagado: `localStorage.removeItem('mnx.adminSidebar.collapsed')`). O menu começa recolhido e mostra o símbolo.
8. Abra `/`, `/login` e uma página de rede. A logomarca continua na barra superior, como antes (FR-007).
