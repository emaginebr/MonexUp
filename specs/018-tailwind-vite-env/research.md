# Research — 018 Tailwind 4 + VITE_

## R1. Inventário do que depende de Bootstrap/MUI

- **React-Bootstrap**: importado em 26 arquivos (20 em `src/Components` + `src/Pages`, 6 em
  `src/packages/template`). Componentes usados: `Container`, `Row`, `Col`, `Button`, `Form`
  (`Form.Group/Label/Control/Select/Check`), `InputGroup`, `Modal`, `Navbar`, `Nav`, `NavDropdown`,
  `Card` (+ `CardHeader/Body/Title/Text`), `Table`, `Pagination`, `Toast`/`ToastContainer`.
- **Classes Bootstrap em `className`** (`row`, `col-md-*`, `btn btn-*`, `form-control`, `d-flex`,
  `mb-3`, `text-center`, `card`, `table`, `alert`, `badge`...): ~84 arquivos.
- **CSS Bootstrap**: `src/monexup-theme.scss` compila o Bootstrap via SCSS (`@import
  "../node_modules/bootstrap/scss/..."`) com as cores do MonexUp; `src/monexup-styles.scss` estende
  com classes do projeto. `src/bootstrap-bwhale.css` (+ `.map`) **não é importado** por ninguém
  (arquivo morto).
- **MUI 6 (`@mui/*`, `@emotion/*`)**: **nenhum import** em `src/` — só dependência no `package.json`.
- **Pacotes externos**: `lofn-react` traz o próprio `style.css` e não usa classes Bootstrap
  (2 ocorrências de `"row"` isoladas); `proxypay-react` não usa classes Bootstrap. Nenhum precisa de
  CSS de compatibilidade.

## R2. Tailwind 3 → 4

- **Decision**: Tailwind `4.x` com o plugin `@tailwindcss/vite` (sem PostCSS/autoprefixer);
  configuração CSS-first (`@import "tailwindcss"` + `@theme` em `src/styles/globals.css`, tokens de
  `tokens.css`). Remove `tailwind.config.js` e `postcss.config.js`. Preflight **ligado** (sem
  Bootstrap Reboot não há reset duplo); as classes escopadas `.mnx-surface-*` deixam de ser
  necessárias para o reset.
- **Rationale**: padrão da v4; `@tailwindcss/vite` aceita Vite `^5.2 || ^6`, então o Vite 5.4 atual
  serve (o `TODO(vite)` continua fora do escopo).
- **Alternatives**: manter `tailwind.config.js` via `@config` (compatibilidade) — rejeitado: mantém
  dívida; usar PostCSS — desnecessário com o plugin Vite.
- Dark mode atual: `darkMode: ["class", '[data-theme="dark"]']` → v4:
  `@custom-variant dark (&:where(.dark, .dark *, [data-theme="dark"], [data-theme="dark"] *));`.

## R3. Substituto dos componentes React-Bootstrap

- **Decision**: componentes próprios em `src/Components/ui/` no padrão shadcn/ui (Radix + Tailwind +
  `class-variance-authority` + `clsx`, já instalados): reaproveitar `button`, `card`, `badge`,
  `skeleton`; criar `dialog` (Radix Dialog, já instalado), `dropdown-menu`
  (`@radix-ui/react-dropdown-menu`), `input`, `label`, `select` (nativo estilizado), `checkbox`
  (nativo estilizado), `table`, `pagination`, `toast` via `sonner` (skill `react-alert`), `navbar`
  responsivo (estado local + Tailwind), `input-group`.
- **Rationale**: acessibilidade (foco preso, Esc, ARIA) vem do Radix; a constitution exige Tailwind e
  o padrão shadcn é o da skill `ui-styling`/`react-modal`.
- **Alternatives**: Headless UI — rejeitado (Radix já está no projeto); manter Bootstrap só como CSS —
  viola a constitution.
- Grid `Container/Row/Col` → utilitários (`mx-auto max-w-7xl px-4`, `flex flex-wrap -mx-3`,
  `w-full md:w-1/2 px-3` ou `grid grid-cols-12 gap-*`).

## R4. Classes utilitárias Bootstrap em `className`

- **Decision**: reescrever para utilitários Tailwind equivalentes arquivo a arquivo (mapa em
  `contracts/class-map.md`). Classes de componente (`btn`, `form-control`, `card`, `table`,
  `alert`, `badge`) viram os componentes de `ui/` ou classes Tailwind diretas.
- **Rationale**: elimina a dependência real; sem camada de compatibilidade "bootstrap-like".
- **Conteúdo do CMS (Dedalo)**: HTML vindo do CMS com classes Bootstrap pode perder estilo; os
  WebParts do pacote `template` são componentes React (migrados aqui). Risco aceito (edge case da spec).

## R5. Variáveis de ambiente

- **Decision**: renomear `REACT_APP_X` → `VITE_X` e ler via `import.meta.env.VITE_X`; `PUBLIC_URL` →
  `import.meta.env.BASE_URL`; `NODE_ENV === 'development'` → `import.meta.env.DEV`. Remover todo o
  bloco `define`/`loadEnv` de `vite.config.ts`. Tipar em `src/vite-env.d.ts` (`ImportMetaEnv`).
- Variáveis usadas no código: `API_URL`, `DEDALO_API_URL`, `LOFN_API_URL`, `PRODUCTION`,
  `PROXYPAY_API_URL`, `PROXYPAY_CLIENT_ID`, `PROXYPAY_COMPLETION_URL_BASE`, `PROXYPAY_RETURN_URL_BASE`,
  `PROXYPAY_TENANT_ID`, `SITE_BASENAME`, `TENANT_ID` (+ `PROJECT_NAME`, `WEBSITE_NAME` nos `.env`).
  `REACT_APP_NAUTH_API_URL` sai (NAuth removido na spec 013).
- Onde trocar: `frontend/.env*`, `Dockerfile.prod`, `Dockerfile.dev`, `Dockerfile.bak` (morto →
  apagar), `docker-compose.yml` (build args), `.github/workflows/deploy-prod.yml` (build args),
  docs (README, CLAUDE.md, copilot-instructions, constitution).
- **Alternatives**: `envPrefix: ['VITE_', 'REACT_APP_']` — rejeitado: é o mapeamento que o TODO manda
  tirar.

## R6. Dependências removidas / adicionadas

- Remover: `bootstrap`, `react-bootstrap`, `@mui/material`, `@mui/styles`, `@mui/icons-material` (se
  houver), `@emotion/react`, `@emotion/styled`, `sass` (se nenhum `.scss` restar), `autoprefixer`,
  `postcss`, `tailwindcss-animate` (substituir por `tw-animate-css` se usado).
- Adicionar: `tailwindcss@4`, `@tailwindcss/vite@4`, `@radix-ui/react-dropdown-menu`, `sonner`.
- `src/monexup-theme.scss` e `src/monexup-styles.scss`: classes do projeto ainda usadas migram para
  `globals.css` (`@layer components`) ou para utilitários; arquivos removidos junto com `sass`.

## R7. Verificação

- `npm run build` sem erros e `vitest run` verde; varredura `grep` sem `react-bootstrap|@mui|bootstrap|REACT_APP_`.
- Docker local (`monexup-app`) com build args `VITE_*`; percorrer as páginas (quickstart) em 1366 px e 390 px.
- Comparar tamanho de `build/assets/*.{js,css}` antes/depois (SC-003). Baseline registrado no quickstart.
