# Implementation Plan: Sair do zTools (arquivos e email próprios)

**Branch**: `014-remove-ztools` | **Date**: 2026-12-13 | **Spec**: [spec.md](spec.md)

## Summary

Remover o pacote `zTools` (0.3.8) do backend. O armazenamento da imagem da rede passa para um
`IS3AppService` próprio (skill `dotnet-s3`, AWSSDK.S3 4.x, DigitalOcean Spaces em produção, MinIO no
Docker local). O envio de email passa para um `IMailerSendAppService` próprio (skill
`dotnet-mailersend`), usado para mandar o link do convite de rede ao convidado (best-effort).
Slug e CPF/CNPJ já são locais (`Core.Domain.SlugHelper` / `DocumentUtils`); só confirmamos que nada
mais depende do zTools.

## Technical Context

**Language/Version**: C# / .NET 8; frontend React 18 + TS + Vite 5 (sem mudança funcional)
**Primary Dependencies**: `AWSSDK.S3` 4.x (Infra + Application), `Microsoft.Extensions.Http` (já há); remove `zTools`
**Storage**: PostgreSQL (sem mudança de schema: `monexup_networks.image` passa a guardar a chave S3 relativa); objetos em S3/Spaces
**Testing**: xUnit + Moq (`MonexUp.UnitTests`)
**Target Platform**: Linux containers (Docker local via WSL; produção via SSH + compose)
**Project Type**: web (backend + frontend)
**Constraints**: nenhum segredo versionado; listagem de redes nunca depende de chamada externa por imagem
**Scale/Scope**: 1 endpoint (upload de imagem de rede), 1 fluxo de email (convite)

## Constitution Check

| Regra | Status |
|---|---|
| Estrutura `backend/` + `frontend/`, camadas DDD (DTO → Infra.Interfaces → Domain → Infra → Application → API) | ✅ settings/DTOs em DTO, interfaces em Infra.Interfaces, implementações em Infra, DI no `Initializer` |
| Config só via `IConfiguration`/appsettings + env `__` | ✅ seções `S3`, `MailerSend`, `Invite:LinkBaseUrl` |
| Sem `catch` vazio | ✅ falhas de email/S3 em leitura logadas com `ILogger` |
| Sem zTools (`TODO(ztools)`) | ✅ objetivo da spec |
| Commits `fix:` | ✅ |

## Project Structure (arquivos tocados)

```text
backend/
├── MonexUp.DTO/Settings/{S3Settings,MailerSendSettings}.cs, Storage/S3Dtos.cs, MailerSend/MailerSendDtos.cs
├── MonexUp.Infra.Interfaces/AppServices/{IS3AppService,IMailerSendAppService}.cs
├── MonexUp.Infra/AppServices/{S3AppService,MailerSendAppService}.cs
├── MonexUp.Domain/Services/{NetworkService,NetworkImageService?,InviteEmailService}.cs (+ interfaces)
├── MonexUp.Application/Initializer.cs (remove zTools, registra S3/MailerSend)
├── MonexUp.API/Controllers/ImageController.cs, appsettings*.json
├── MonexUp.BackgroundService/appsettings*.json
└── MonexUp.UnitTests/…
docker-compose.yml (MinIO local + env), docker-compose-prod.yml, .env.example, .env.prod.example, deploy-prod.yml
```

## Complexity Tracking

Nenhuma violação.
