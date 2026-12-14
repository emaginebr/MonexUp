# Quickstart: verificar Vite 6

```bash
cd frontend
npm ls vite vitest            # uma só versão de vite (6.4.x), vitest 3.2.x
npx tsc --noEmit
npx vitest run                # 9/9
npm run build                 # sem erros/avisos novos de config
du -cb build/assets/*.js build/assets/*.css | tail -1   # ≤ 1 233 458 (baseline 1 174 722 +5%)
npm start                     # dev em http://localhost:3000, HMR ao editar
```

Docker: `wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build monexup-app`, depois abrir
home, login, painel, equipes, pedidos, extrato, cobranças, página da rede/vendedor e recarregar uma
rota interna (`/admin/dashboard`) — sem erros no console.

## Resultado (2026-12-14)

| Item | Antes (Vite 5.4.21 / Vitest 2.1.9) | Depois (Vite 6.4.6 / Vitest 3.2.7) |
|---|---|---|
| `npm install` | — | sem `--force`, sem ERESOLVE; uma única cópia de vite (deduped) |
| `tsc --noEmit` | limpo | limpo |
| Vitest | 9/9 | 9/9 |
| `npm run build` | ok (aviso de chunk grande) | ok (mesmo aviso) |
| JS+CSS | 1 174 722 bytes | 1 177 806 bytes (+0,26%) |

- `vite.config.ts` sem alteração. Dev server 6.4.6 sobe em ~0,7 s e serve `/src/main.tsx`.
- Docker local (`monexup-app` rebuild): `/`, `/login`, painel, equipes, assinaturas, extrato,
  cobranças, página da rede e do vendedor abrem; recarga direta em `/admin/statement` ok; sem erros
  de JS. Conteúdo Dedalo não verificado (Dedalo fora do ar no local).
