# Data Model — 013 Autenticação própria

## Tabela nova: `monexup_users`

| Coluna | Tipo | Regras |
|---|---|---|
| `user_id` | `bigserial` PK | — |
| `name` | `varchar(120)` NOT NULL | 2–120 caracteres, trim |
| `slug` | `varchar(60)` NOT NULL, **unique** | `^[a-z0-9]+(-[a-z0-9]+)*$`, 3–60; gerado do nome com sufixo numérico; editável |
| `email` | `varchar(180)` NOT NULL, **unique** | trim + minúsculas; formato de email; não editável |
| `phone` | `varchar(20)` NOT NULL | só dígitos, 10–13 |
| `id_document` | `varchar(18)` NOT NULL | CPF (11) ou CNPJ (14) dígitos válidos (regra atual do projeto) |
| `password_hash` | `varchar(260)` NULL | PBKDF2 (`PasswordHasher`); nunca exposto |
| `is_admin` | `boolean` NOT NULL default `false` | só alterado direto no banco |
| `failed_login_count` | `integer` NOT NULL default `0` | zera no login certo |
| `lockout_until` | `timestamptz` NULL | `now + 15 min` ao chegar a 5 falhas |
| `created_at` | `timestamptz` NOT NULL | UTC |
| `updated_at` | `timestamptz` NOT NULL | UTC |

Índices: `ux_monexup_users_email`, `ux_monexup_users_slug`.

## Referências existentes (sem FK — ver research R10)

Colunas que antes guardavam o id do usuário do NAuth e passam a guardar `monexup_users.user_id`:
membros de rede (`monexup_user_networks.user_id`, referrer), convites (`monexup_network_invites`:
inviter/invitee), pedidos (`monexup_orders.user_id`, `seller_id`), faturas/comissões, saques
(`monexup_withdrawals.user_id`), perfis, vínculos de produto (`monexup_product_links.user_id`).
Banco recriado → não há ids antigos a conciliar.

## Estados da conta no login

```
ativo (failed=0) --senha errada--> ativo (failed=n<5)
ativo (failed=4) --senha errada--> bloqueado (lockout_until = now+15min)
bloqueado --qualquer tentativa antes de lockout_until--> bloqueado (resposta genérica 401)
bloqueado --após lockout_until + senha certa--> ativo (failed=0)
qualquer --senha certa--> ativo (failed=0, rehash se necessário)
```

## DTOs (`backend/MonexUp.DTO`)

- `User/UserInfo`: `userId`, `name`, `slug`, `email`, `phone`, `idDocument`, `isAdmin`,
  `imageUrl` (sempre `null`). **Sem** `passwordHash`.
- `User/UserUpdateInfo`: `name`, `slug`, `phone`, `idDocument`.
- `User/ChangePasswordInfo`: `currentPassword`, `newPassword`.
- `Auth/RegisterInfo`: `name`, `email`, `phone`, `idDocument`, `password`.
- `Auth/LoginInfo`: `email`, `password`.
- `Auth/AuthResult`: `token`, `expiresAt` (UTC), `user` (`UserInfo`).
- `Settings/JwtSettings`: `Secret`, `Issuer` (`monexup`), `Audience` (`monexup`),
  `ExpirationDays` (90).

Política de senha (cadastro e troca): ≥ 8 caracteres, ao menos uma letra e um número.
