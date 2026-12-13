# Data Model — 014

Sem mudança de schema.

| Entidade | Campo | Mudança |
|---|---|---|
| `monexup_networks` | `image` (varchar) | Passa a guardar a **chave S3 relativa** (`networks/{guid}.{ext}`) em vez do nome de arquivo do zTools. Banco recriado na 013: sem dados legados. |

Não persistido: email de convite (destinatário, nome da rede, quem convidou, link).
