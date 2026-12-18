# UI Contract: Logomarca do admin

## `HomeHeader` (`frontend/src/Pages/HomePage/Header.tsx`)

| Prop | Tipo | Padrão | Comportamento |
|---|---|---|---|
| `hideBrand` | `boolean` | `false` | `true`: não renderiza o link com a logomarca. Os demais controles (seletor de rede, idioma, menu do usuário, menu mobile) continuam iguais. |

- `AdminLayout` renderiza `<HomeHeader hideBrand />` dentro da coluna de conteúdo. Os outros layouts continuam com `<HomeHeader />`, sem mudança (FR-007).

## Shell do admin (padrão Viralt)

- `AdminSidebar`: `fixed inset-y-0 left-0`, altura total, `w-[260px]` quando expandido e `w-16` quando recolhido. Recebe `collapsed` e `onToggle` do `AdminLayout` (hook `useSidebarCollapsed`).
- Coluna de conteúdo: `pl-[260px]` ou `pl-16`, com o header sticky e a página.

| Região do sidebar | Expandido | Recolhido |
|---|---|---|
| Topo (`h-16 lg:h-20`, `border-b`, alinhado com o header) | Link `/` com `logo.png` (`h-10 lg:h-12`), à esquerda (`px-5`) | Link `/` com `logo-mark.png` (236×224, `h-8`), centralizado |
| Meio | Seletor de papel + nav (rolagem própria, scrollbar fino) | Ícones |
| Rodapé (`border-t`) | Versão + botão de recolher à direita | Botão de expandir centralizado |

- O link tem `aria-label="MonexUp — Home"`, como no header atual (FR-005), e anel de foco visível.
- O botão de recolher mantém `aria-expanded` e `aria-controls`.
- A imagem tem `width` e `height` intrínsecos para não deslocar o layout no carregamento.

## Asset

- `frontend/public/logo-mark.png`: quadrado laranja "up" recortado de `logo.png`, com fundo transparente fora do quadrado e proporção original.
