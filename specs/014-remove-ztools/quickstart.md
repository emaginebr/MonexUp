# Quickstart — 014

1. `.env`: preencher `MONEXUP_S3_ACCESS_KEY`/`MONEXUP_S3_SECRET_KEY` (MinIO local, senha ≥ 8), `S3_BUCKET_NAME=monexup`; opcional `MONEXUP_MAILERSEND_API_TOKEN`, `MAILERSEND_SENDER`, `INVITE_LINK_BASE_URL=http://localhost:3000`.
2. `wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build` → `minio`, `minio-init`, `monexup-api`, `monexup-app` sobem.
3. Gestor: `POST /Image/uploadImageNetwork` com JPG → 200 com URL `http://localhost:9000/monexup/...`; `curl` na URL → 200 `image/jpeg`; `GET /Network/getById/{id}` traz `imageUrl`.
4. Arquivo `.txt` → 400; outro usuário → 403; `docker compose stop minio` + upload → 503 e `GET /Network/listAll` → 200.
5. `POST /Network/invite` sem token MailerSend → convite criado (200) + log `LogWarning` de email desligado.
6. `git grep -ni ztools -- ':!specs/'` → vazio (exceto histórico).
