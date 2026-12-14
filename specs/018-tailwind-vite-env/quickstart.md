# Quickstart — validar 018

## 0. Baseline (antes de mudar)

```bash
cd frontend && npm run build
du -cb build/assets/*.js build/assets/*.css | tail -1   # anotar total (SC-003)
```

**Baseline (2026-12-13, antes da 018)**: 2 713 720 bytes (JS + CSS).
**Depois da 018**: 2 634 584 bytes (−2,9%).

**Verificação manual (2026-12-13, Docker local)**: Home, login, cadastro, `/network` (wizard), painel,
menu do usuário, Equipes + modal de convite, Produtos (lista e formulário do Lofn) em desktop.
Correções feitas durante a verificação: CSS do `lofn-react` (build Tailwind 3 sem layer) importado em
`@layer components`; `transform` duplicado em `-translate-x/y-1/2` (modais descentralizados);
foco programático (`tabindex=-1`) sem anel.
Pendente (pré-existente, não regressão): header logado da Home e `AdminSidebar` sem layout de
celular (itens sobrepostos / sidebar ocupando a tela em 375px).

## 1. Build e testes

```bash
cd frontend
npm install
npm run build          # sem erros
npx vitest run         # verde
grep -rnE "react-bootstrap|@mui/|@emotion/|from ['\"]bootstrap|REACT_APP_|process\.env" src  # vazio
grep -nE "bootstrap|@mui|@emotion|\"sass\"|postcss|autoprefixer" package.json              # vazio
grep -n "define\|loadEnv\|REACT_APP" vite.config.ts                                        # vazio
```

## 2. Docker local

```bash
wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build monexup-app
```

Abrir `http://localhost:3000` em 1366 px e 390 px (DevTools) e percorrer:

1. Home / vitrine da rede (`/{slug}`), página de produto, checkout PIX (até o QR Code).
2. Cadastro, login, logout, recuperar senha.
3. Painel: dashboard, redes (criar, editar, imagem), vendedores, convite (modal), hierarquia,
   produtos (Lofn), pedidos (detalhe + modal de status), faturas, saques, perfil.
4. Menus: recolher/abrir no celular; dropdown do usuário e de idioma (teclado: Tab, Enter, Esc).
5. Modais: fechar por botão, Esc e clique fora; foco preso.
6. Toasts de sucesso/erro aparecem.
7. Tema escuro (onde existir) e os 4 idiomas.

## 3. Tamanho

```bash
du -cb build/assets/*.js build/assets/*.css | tail -1   # menor que o baseline
```
