# Research: Logomarca no menu lateral do admin

## R1 — Onde a logomarca vive no admin

- **Decision** (revisada após validação visual): replicar o shell do painel do Viralt.
  - O `AdminSidebar` passa a ser `fixed` com altura total da tela.
  - No topo do sidebar fica uma faixa da mesma altura do header (`h-16 lg:h-20`), com a logomarca à esquerda (`px-5`) ou só o símbolo, centralizado.
  - O nav rola no meio.
  - O botão de recolher fica no rodapé.
  - O estado `collapsed` sobe para o hook `Hooks/useSidebarCollapsed.ts`, usado pelo `AdminLayout`, que aplica o `padding-left` da largura do sidebar na coluna de conteúdo.
  - O `HomeHeader hideBrand` fica dentro dessa coluna, então começa depois do sidebar.
- **Rationale**:
  - A primeira versão manteve o sidebar abaixo do header global, com a logomarca pequena ao lado do botão. O header ocupava toda a largura com um vazio à esquerda. Visualmente, ficou ruim.
  - O shell do Viralt resolve isso: logomarca e header ficam alinhados na mesma faixa superior.
  - O hook lê o `localStorage` no valor inicial, então não há flash (SC-003).
- **Alternatives considered**:
  - *Logomarca na faixa do topo do sidebar, abaixo do header global* (primeira versão). Foi rejeitada na validação visual.
  - *Manter a logomarca no header, alinhada à esquerda e trocando para o símbolo.* O header não conhece o estado do sidebar. Seria preciso subir esse estado para um contexto, e a logomarca ficaria desalinhada com a largura do menu (64 px ou 260 px) por causa do `max-w-container`.
  - *Detectar `/admin` pela rota dentro do `HomeHeader`.* Funciona, mas esconde a regra dentro do header. A prop explícita no `LayoutAdmin` deixa claro quem decide.

## R2 — Arquivo do símbolo laranja

- **Decision**: Gerar `frontend/public/logo-mark.png`, recortado de `public/logo.png` (877×257) na caixa do quadrado laranja. A medição por pixels dá x 624–859 e y 17–240; o recorte usa uma margem de 1 px para manter a suavização das bordas. O arquivo é gerado uma única vez e versionado.
- **Rationale**: atende FR-006, porque reaproveita a arte original sem redesenho nem distorção. Um PNG pequeno à parte evita carregar a logomarca inteira só para mostrar o símbolo.
- **Alternatives considered**:
  - *Recorte com CSS sobre o `logo.png`* (`object-position` + `overflow-hidden`). Depende de coordenadas mágicas no CSS, fica frágil se a arte mudar, carrega a imagem inteira e piora o contraste do foco.
  - *SVG redesenhado.* Fora do escopo (spec: "sem redesenho").

## R3 — Testes

- **Decision**: Nenhum teste automatizado novo. O frontend ainda não tem testes de componente (nenhum `*.test.tsx`). A verificação é manual pelo `quickstart.md`, mais `tsc` e `npm run build`.
- **Rationale**: criar a infraestrutura de testes de componente (setup do jsdom, providers de contexto e i18n) só para uma troca de imagem custaria mais do que a própria mudança.
- **Alternatives considered**: teste Vitest do `AdminSidebar` cobrindo `collapsed` com a logomarca. Fica adiado para quando houver a infraestrutura de testes de componente.
