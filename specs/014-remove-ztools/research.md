# Research — 014 Sair do zTools

## R1 — Uso real do zTools
- **Fato**: só `IFileClient` é usado (`ImageController.uploadImageNetwork` → `UploadFileAsync`/`GetFileUrlAsync`; `NetworkService.GetImageUrl` → `GetFileUrlAsync` a cada rede listada). `IMailClient` é registrado e nunca chamado. Slug (`SlugHelper`) e CPF/CNPJ (`DocumentUtils`) já são código próprio em `MonexUp.Infra.Interfaces/Utils`.
- **Decisão**: trocar `IFileClient` por `IS3AppService`; apagar `IMailClient`; nenhum trabalho em slug/documento além de confirmar.

## R2 — URL da imagem
- **Decisão**: objetos gravados com ACL `public-read` e `S3:PublicUrl` configurado; `GetUrlAsync` monta a URL sem rede (`PublicUrl/{folder}/{key}`). Listagem de redes não faz chamada externa (SC-002). Sem `PublicUrl`, cai em URL pré-assinada (também local, só assinatura).
- **Alternativa rejeitada**: gravar a URL completa no banco — acopla o banco ao CDN/bucket.

## R3 — Chave e validação do arquivo
- **Decisão**: chave `networks/{guid}.{ext}` gerada pelo `S3AppService`; Domain valida tipo (`image/jpeg|png|webp` + extensão) e tamanho ≤ 5 MB antes do upload; gestor da rede (ou admin) apenas. Imagem anterior apagada best-effort (log em falha).

## R4 — Ambiente local
- **Decisão**: MinIO no `docker-compose.yml` (+ `minio-init` que cria o bucket e libera leitura anônima). `PublicUrl` local `http://localhost:9000/{bucket}`. Produção: DigitalOcean Spaces (`https://nyc3.digitaloceanspaces.com`, CDN como `PublicUrl`), credenciais `MONEXUP_S3_ACCESS_KEY` / `MONEXUP_S3_SECRET_KEY`.
- **Fail-fast**: `S3Settings` validado na subida (skill) na API e no BackgroundService (mesmo `Initializer`).

## R5 — Email
- **Decisão**: `IMailerSendAppService` (skill) + `IInviteEmailService` no Domain. Disparado após `InviteByEmail` criar/reaproveitar o convite; link = `Invite:LinkBaseUrl` + rota do frontend (`/invite/accept?token=` ou `/{networkSlug}/new-seller?invite=`), igual ao que o frontend monta. Token/FromEmail/LinkBaseUrl ausentes → não envia, `LogWarning`. Falha HTTP → `LogWarning` sem corpo/token. Nunca falha o convite (FR-007).
- Credencial: `MONEXUP_MAILERSEND_API_TOKEN` → `MailerSend__ApiToken`; remetente `MAILERSEND_SENDER` → `MailerSend__FromEmail`.

## R6 — Remoção
- Remover `PackageReference zTools` (Domain, Application), seções `zTools` dos appsettings (API e BackgroundService), `zTools__ApiURL`/`ZTOOLS_API_URL` do compose/.env.example, docs e constitution (`TODO(ztools)` resolvido).
