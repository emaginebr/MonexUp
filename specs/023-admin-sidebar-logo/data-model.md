# Data Model: Logomarca no menu lateral do admin

Esta feature não cria nem altera entidades, tabelas, DTOs ou chamadas de API.

## Estado de interface reaproveitado

| Estado | Onde fica | Valores | Efeito na logomarca |
|---|---|---|---|
| `collapsed` (menu lateral) | `AdminSidebar` (`useState`, salvo em `localStorage` na chave `mnx.adminSidebar.collapsed`) | `false` (expandido), `true` (recolhido) | `false` → logomarca completa (`/logo.png`), alinhada à esquerda; `true` → só o símbolo (`/logo-mark.png`), centralizado |

- **Valor inicial** (sem mudança): o valor salvo, se houver. Sem valor salvo, `true` em telas menores que 1024 px e `false` nas demais.
- **Transições**: o botão de recolher alterna entre `false` e `true`. A logomarca acompanha no mesmo render.
