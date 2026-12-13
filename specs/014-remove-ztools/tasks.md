# Tasks: Sair do zTools (arquivos e email próprios)

**Input**: `specs/014-remove-ztools/` (spec, plan, research, data-model, contracts, quickstart)

## Phase 1: Setup

- [X] T001 Adicionar `AWSSDK.S3` 4.x em `backend/MonexUp.Infra/MonexUp.Infra.csproj` e `backend/MonexUp.Application/MonexUp.Application.csproj`

## Phase 2: Foundational

- [X] T002 [P] Criar `backend/MonexUp.DTO/Settings/S3Settings.cs` e `backend/MonexUp.DTO/Storage/S3Dtos.cs` (+ `S3StorageException`) conforme skill `dotnet-s3`
- [X] T003 [P] Criar `backend/MonexUp.DTO/Settings/MailerSendSettings.cs` e `backend/MonexUp.DTO/MailerSend/MailerSendDtos.cs` (só o necessário para envio simples HTML/texto) conforme skill `dotnet-mailersend`
- [X] T004 Criar `backend/MonexUp.Infra.Interfaces/AppServices/IS3AppService.cs` e `IMailerSendAppService.cs`
- [X] T005 Criar `backend/MonexUp.Infra/AppServices/S3AppService.cs` e `MailerSendAppService.cs` (namespace `DB.Infra.AppServices`)
- [X] T006 `backend/MonexUp.Application/Initializer.cs`: remover região zTools e usings; registrar `S3Settings` (validação na subida), `IAmazonS3` singleton, `IS3AppService`, `MailerSendSettings`, HttpClient nomeado e `IMailerSendAppService`; adicionar `Invite:LinkBaseUrl` às settings de convite

## Phase 3: User Story 1 — Imagem da rede (P1)

- [X] T007 [US1] Domain: serviço de imagem da rede (validação JPG/PNG/WEBP ≤ 5 MB, só gestor/admin, upload em `networks/`, grava chave em `Network.Image`, apaga anterior best-effort, `S3StorageException` → 503)
- [X] T008 [US1] `backend/MonexUp.Domain/Services/NetworkService.cs`: `IFileClient` → `IS3AppService`; `GetImageUrl` usa `GetUrlAsync` e nunca derruba a listagem (log em falha)
- [X] T009 [US1] `backend/MonexUp.API/Controllers/ImageController.cs`: usar o serviço novo; respostas conforme `contracts/image-api.md`; remover `FormFileWrapper`/zTools; mapear `S3StorageException` → 503 no middleware (`Startup.cs`)
- [X] T010 [P] [US1] Testes: serviço de imagem (tipo, tamanho, permissão, chave gravada, falha S3) e `NetworkService` (URL a partir da chave; falha não derruba)

## Phase 4: User Story 2 — Email de convite (P2)

- [X] T011 [US2] Domain: `IInviteEmailService`/`InviteEmailService` montando assunto/HTML/texto em pt-BR com nome da rede, quem convidou e link (`Invite:LinkBaseUrl` + `/invite/accept?token=` ou `/{networkSlug}/new-seller?invite=`)
- [X] T012 [US2] `NetworkService.InviteByEmail` dispara o email após criar/reaproveitar o convite; config ausente → `LogWarning` e segue; falha → `LogWarning` sem token/corpo; nunca falha o convite
- [X] T013 [P] [US2] Testes: email enviado nos dois fluxos (com/sem conta) com link certo; falha/config ausente não impede o convite

## Phase 5: User Story 3 — Operação sem zTools (P1)

- [X] T014 [US3] Remover `PackageReference zTools` de `MonexUp.Domain.csproj` e `MonexUp.Application.csproj`; remover `using zTools*` do código e dos testes (`MonexUp.UnitTests`)
- [X] T015 [US3] appsettings (`API` e `BackgroundService`, todos os ambientes): remover `zTools`; adicionar `S3`, `MailerSend` e `Invite:LinkBaseUrl` (secrets vazios; Development com MinIO local)
- [X] T016 [US3] `docker-compose.yml`: remover `zTools__ApiURL`/`ZTOOLS_API_URL`; adicionar `minio` + `minio-init` (bucket + leitura anônima) e env `S3__*`, `MailerSend__*`, `Invite__LinkBaseUrl` na API; `docker-compose-prod.yml` e `.github/workflows/deploy-prod.yml` com `MONEXUP_S3_ACCESS_KEY`, `MONEXUP_S3_SECRET_KEY`, `MONEXUP_MAILERSEND_API_TOKEN`
- [X] T017 [US3] `.env.example`, `.env.prod.example` (e `.env` local, gitignored) com as novas variáveis; remover `ZTOOLS_API_URL`
- [X] T018 [US3] Confirmar slug/CPF sem zTools: `dotnet test --filter "SlugHelper|Document|AuthValidators"` verde

## Phase 6: Polish

- [X] T019 [P] Docs: `CLAUDE.md`, `README.md`, `.github/copilot-instructions.md`, `docs/*` sem zTools; constitution: `TODO(ztools)` resolvido (PATCH)
- [X] T020 `dotnet build backend/MonexUp.sln` 0 erros; `dotnet test backend/MonexUp.UnitTests` verde
- [X] T021 Docker local: `docker compose up -d --build`; quickstart passos 3–5 (imagens `minio/minio`/`minio/mc` não são mais publicadas: MinIO via `cgr.dev/chainguard/minio`, init do bucket via `amazon/aws-cli` + `docker/minio-init.sh`)
- [X] T022 Varredura `git grep -ni ztools -- ':!specs/' ':!docs/superpowers/' ':!.claude/'` vazia (SC-004) — restam só menções intencionais: regra "zTools legado/proibido" na constitution e "zTools was removed" no copilot-instructions

## Dependencies

Setup → Foundational → US1 / US2 (paralelos após T006) → US3 → Polish. MVP: US1 + US3.
