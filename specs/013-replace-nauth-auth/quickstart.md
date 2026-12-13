# Quickstart — validar 013 (autenticação própria)

## 1. Recriar o banco local (APAGA DADOS — confirmar antes)

```bash
# raiz do repo, via WSL (skill wsl-docker)
wsl --cd /mnt/c/repos/MonexUp -e docker compose down -v      # remove o volume monexup_postgres_data
wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d postgres
dotnet ef database update --project backend/MonexUp.Infra --startup-project backend/MonexUp.API
```
Esperado: todas as tabelas `monexup_*` (inclusive `monexup_users`) e `__EFMigrationsHistory`
preenchido; **nenhum** banco `nauth_db`.

## 2. Subir e testar a API

```bash
wsl --cd /mnt/c/repos/MonexUp -e docker compose up -d --build
curl -s -X POST localhost:5000/Auth/register -H 'Content-Type: application/json' \
  -d '{"name":"Ana Teste","email":"ana@ex.com","phone":"11999998888","idDocument":"<CPF válido>","password":"segredo123"}'
curl -s -X POST localhost:5000/Auth/login -H 'Content-Type: application/json' \
  -d '{"email":"ANA@ex.com ","password":"segredo123"}'          # 200 (email normalizado)
curl -s localhost:5000/Auth/me -H "Authorization: Bearer $TOKEN"   # 200
curl -s -o /dev/null -w '%{http_code}' localhost:5000/Auth/me      # 401
```
Bloqueio: 5 logins errados seguidos → o 6º com senha certa também retorna 401 até 15 min depois.

Promover administrador:
```sql
UPDATE monexup_users SET is_admin = true WHERE email = 'ana@ex.com';
```

## 3. Frontend (`localhost:3000`)

1. Nova conta → entra automaticamente.
2. Sair → `/login`; entrar de novo.
3. Editar conta: mudar apelido para um usado por outro usuário → erro; para um livre → link
   `/{rede}/@/{apelido}` funciona.
4. Trocar senha com a atual errada → erro; certa → login com a nova.
5. `/recovery-password` → aviso de indisponível.
6. Admin de produtos (Lofn) → mensagem de integração indisponível; demais telas funcionam.
7. Repetir 1–5 em en, es e fr (textos traduzidos).

## 4. Fluxo de negócio (US2)

Com Ana (admin) e Beto (comum): Ana cria rede → convida beto@ex.com → Beto se cadastra e aceita →
hierarquia mostra Beto → Beto gera PIX de um produto (nome/telefone/CPF vêm da conta) → Beto tenta
operação de admin → 403.

## 5. Ausência do NAuth

```bash
git grep -niE "nauth" -- ':!specs/' ':!docs/superpowers/' ':!.claude/'   # esperado: vazio
```

## 6. Testes

```bash
dotnet test backend/MonexUp.UnitTests     # ≥ 193 aprovados, 0 falhas
cd frontend && npm run build
```
