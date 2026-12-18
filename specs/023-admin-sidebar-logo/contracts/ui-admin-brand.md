# UI Contract: Logomarca do admin

## `HomeHeader` (`frontend/src/Pages/HomePage/Header.tsx`)

| Prop | Tipo | Padrão | Comportamento |
|---|---|---|---|
| `hideBrand` | `boolean` | `false` | `true`: não renderiza o link com a logomarca. Os demais controles (seletor de rede, idioma, menu do usuário, menu mobile) continuam iguais. |

- `LayoutAdmin` (`App.tsx`) usa `<HomeHeader hideBrand />`. Os outros layouts continuam com `<HomeHeader />`, sem mudança (FR-007).

## Faixa do topo do `AdminSidebar`

| Estado | Conteúdo | Alinhamento |
|---|---|---|
| Expandido (`w-[260px]`) | Link `/` com `<img src="/logo.png" alt="MonexUp">` (altura `h-9`) + botão de recolher | Mesma linha: logomarca à esquerda, com o recuo dos itens do menu (`px-3`); botão à direita |
| Recolhido (`w-16`) | Link `/` com `<img src="/logo-mark.png" alt="MonexUp">` (236×224, altura `h-8`, largura automática) + botão de expandir | Em coluna, ambos centralizados |

- O link tem `aria-label="MonexUp — Home"`, como no header atual (FR-005), e anel de foco visível.
- O botão de recolher mantém `aria-expanded` e `aria-controls`.
- A imagem tem `width` e `height` intrínsecos para não deslocar o layout no carregamento.

## Asset

- `frontend/public/logo-mark.png`: quadrado laranja "up" recortado de `logo.png`, com fundo transparente fora do quadrado e proporção original.
