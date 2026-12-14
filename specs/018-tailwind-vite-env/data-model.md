# Data Model — 018 Tailwind 4 + VITE_

Sem mudança de banco ou de API. A única "entidade" é a configuração pública do frontend.

## Variáveis públicas do frontend (`import.meta.env`)

| Variável | Antes | Uso | Obrigatória |
|---|---|---|---|
| `VITE_API_URL` | `REACT_APP_API_URL` | API do MonexUp (`https://monexup.com/api` em produção) | Sim |
| `VITE_LOFN_API_URL` | `REACT_APP_LOFN_API_URL` | API do Lofn | Sim |
| `VITE_DEDALO_API_URL` | `REACT_APP_DEDALO_API_URL` | API do Dedalo | Sim |
| `VITE_TENANT_ID` | `REACT_APP_TENANT_ID` | Header `X-Tenant-Id` (Lofn/Dedalo) | Sim |
| `VITE_PROXYPAY_API_URL` | `REACT_APP_PROXYPAY_API_URL` | `proxypay-react` | Sim |
| `VITE_PROXYPAY_CLIENT_ID` | `REACT_APP_PROXYPAY_CLIENT_ID` | `proxypay-react` | Não |
| `VITE_PROXYPAY_TENANT_ID` | `REACT_APP_PROXYPAY_TENANT_ID` | `proxypay-react` | Não (padrão `monexup`) |
| `VITE_PROXYPAY_RETURN_URL_BASE` | `REACT_APP_PROXYPAY_RETURN_URL_BASE` | retorno do pagamento | Não |
| `VITE_PROXYPAY_COMPLETION_URL_BASE` | `REACT_APP_PROXYPAY_COMPLETION_URL_BASE` | conclusão do pagamento | Não |
| `VITE_SITE_BASENAME` | `REACT_APP_SITE_BASENAME` | base do React Router | Não (padrão `/`) |
| `VITE_PRODUCTION` | `REACT_APP_PRODUCTION` | flag de produção | Não |
| `VITE_PROJECT_NAME` / `VITE_WEBSITE_NAME` | `REACT_APP_*` | nome do site | Não |
| — | `REACT_APP_NAUTH_API_URL` | removida (NAuth saiu na spec 013) | — |
| `import.meta.env.BASE_URL` | `process.env.PUBLIC_URL` | caminho de assets públicos | — |
| `import.meta.env.DEV` | `process.env.NODE_ENV === 'development'` | debug do i18n | — |

Tipos em `frontend/src/vite-env.d.ts` (`interface ImportMetaEnv`).
