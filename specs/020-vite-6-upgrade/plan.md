# Implementation Plan: Atualizar a ferramenta de build do frontend (Vite 5 → 6)

**Branch**: `020-vite-6-upgrade` | **Date**: 2026-12-14 | **Spec**: [spec.md](./spec.md)
**Input**: Feature specification from `/specs/020-vite-6-upgrade/spec.md`

## Summary

Subir `vite` de 5.4.x para a última 6.x (6.4.x) e `vitest` de 2.1.x para a última 3.x (3.2.x), a
linha compatível com Vite 6. `@vitejs/plugin-react` 4.7.x (peer `^4.2 || ^5 || ^6 || ^7`),
`@tailwindcss/vite` 4.3.x (peer `^5.2 || ^6 || ^7 || ^8`) e `vite-tsconfig-paths` 5.1.x (peer `*`)
já aceitam a 6 e ficam. `vite.config.ts` só muda se o build/teste acusar opção obsoleta. Constitution
v2.2.2 remove `TODO(vite)`.

## Technical Context

**Language/Version**: TypeScript 5.3 / React 18; Node 22 (dev local v22.19, `node:22-alpine` nos Dockerfiles e na pipeline)
**Primary Dependencies**: vite 6.4.x, vitest 3.2.x, @vitejs/plugin-react 4.7.x, @tailwindcss/vite 4.3.x
**Storage**: N/A
**Testing**: Vitest (`npm test` / `npx vitest run`) — 3 arquivos, 9 testes
**Target Platform**: navegador (SPA servida por nginx) + Capacitor Android (pasta `build/`)
**Project Type**: web (só `frontend/` muda)
**Performance Goals**: pacote final ≤ +5% (baseline 1 174 722 bytes JS+CSS após a spec 019)
**Constraints**: mesma porta (3000), mesma saída (`build/`), mesmas variáveis `VITE_*`
**Scale/Scope**: `frontend/package.json`, `package-lock.json`, eventualmente `vite.config.ts`; constitution

## Constitution Check

| Regra | Situação |
|---|---|
| Frontend: Vite 6.x na tabela de stack | ✅ objetivo da feature (`TODO(vite)`) |
| Variáveis `VITE_*` via `import.meta.env`, sem mapeamento no `vite.config.ts` | ✅ inalterado |
| Agentes: `frontend/` → `react-developer`; `/speckit.implement` com model `sonnet` | ✅ implementação delegada |
| Commits `fix:` | ✅ |

Sem violações. Re-check pós-design: sem mudanças.

## Project Structure

### Documentation (this feature)

```text
specs/020-vite-6-upgrade/
├── plan.md
├── research.md
├── quickstart.md
└── tasks.md
```

Sem `data-model.md` (sem dados) e sem `contracts/` (nenhuma interface externa muda).

### Source Code (repository root)

```text
frontend/
├── package.json         # vite ^6.4, vitest ^3.2
├── package-lock.json
└── vite.config.ts       # só se houver opção obsoleta
.specify/memory/constitution.md   # remove TODO(vite) (v2.2.2)
```

**Structure Decision**: mudança restrita ao `frontend/` (react-developer) e à constitution.

## Complexity Tracking

Nenhuma violação.
