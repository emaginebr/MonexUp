# Research: Logomarca no menu lateral do admin

## R1 — Onde a logomarca vive no admin

- **Decision**: Mover a logomarca para a faixa do topo do `AdminSidebar`. Hoje essa faixa só tem o botão de recolher. A logomarca fica à esquerda e o botão à direita. Com o menu recolhido, o símbolo fica centralizado e o botão vai para a linha de baixo, também centralizado. O `HomeHeader` ganha a prop `hideBrand`, que o `LayoutAdmin` liga para não repetir a logomarca.
- **Rationale**:
  - No Viralt, a logomarca fica no topo do menu lateral e a barra superior do painel não a repete no desktop.
  - No MonexUp, o menu lateral fica **abaixo** do header global (`top-16 lg:top-20`) e aparece em todas as larguras: no mobile ele já vira um trilho de 64 px. Por isso, colocar a logomarca no topo desse menu já a alinha à borda esquerda em qualquer tela.
  - O estado `collapsed` já existe no próprio sidebar. A logomarca reaproveita esse estado, sem contexto nem prop nova entre os componentes.
  - Esse estado é lido do `localStorage` já no `useState` inicial, então o primeiro render já sai no estado salvo e não há flash (SC-003).
- **Alternatives considered**:
  - *Sidebar de altura total, como no Viralt, com o header deslocado para a direita.* Exigiria refatorar o `HomeHeader`, o `AdminLayout` e as alturas sticky. É uma mudança grande para uma questão só visual.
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
