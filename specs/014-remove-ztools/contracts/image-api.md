# Contrato — Imagem da rede

`POST /Image/uploadImageNetwork` (Bearer) — `multipart/form-data`: `networkId` (long), `file`.

| Status | Quando | Corpo |
|---|---|---|
| 200 | gravado | string: URL pública da imagem (igual ao contrato atual) |
| 400 | sem arquivo, vazio, > 5 MB, tipo fora de JPG/PNG/WEBP, rede inexistente | `{sucesso:false, mensagem}` |
| 401 | sem token | — |
| 403 | caller não é gestor da rede nem admin | `{sucesso:false, mensagem}` |
| 503 | armazenamento indisponível | `{sucesso:false, mensagem:"Armazenamento de arquivos indisponível."}` |

`NetworkInfo.imageUrl` continua sendo a URL pública (montada localmente a partir da chave).

# Contrato — Convite (sem mudança de API)
`POST /Network/invite` mantém a resposta atual (`token`, `hasAccount`…). Efeito novo: email ao convidado (best-effort).
