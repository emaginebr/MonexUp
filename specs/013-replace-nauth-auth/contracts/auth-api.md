# Contrato — endpoints de autenticação e conta (MonexUp API)

Base: mesma URL da API atual. JSON camelCase. Autenticado = header `Authorization: Bearer {token}`.

## `POST /Auth/register` — anônimo (rate limit por IP)

Request `RegisterInfo`:
```json
{ "name": "João Silva", "email": "joao@ex.com", "phone": "11999998888", "idDocument": "12345678909", "password": "segredo123" }
```
- **201** `AuthResult` — `{ "token": "...", "expiresAt": "2027-03-13T12:00:00Z", "user": { ...UserInfo } }`
- **400** validação (`{ "sucesso": false, "mensagem": "...", "erros": [...] }`)
- **409** email já usado
- **429** limite por IP

## `POST /Auth/login` — anônimo (rate limit por IP)

Request `LoginInfo`: `{ "email": "joao@ex.com", "password": "segredo123" }`
- **200** `AuthResult`
- **401** `{ "sucesso": false, "mensagem": "Email ou senha inválidos." }` — mesma resposta para email
  inexistente, senha errada e conta bloqueada
- **429** limite por IP

## `GET /Auth/me` — autenticado

- **200** `UserInfo` · **401** sem token/expirado/inválido/conta inexistente

## `PUT /User/update` — autenticado (sempre a própria conta, userId do token)

Request `UserUpdateInfo`: `{ "name": "...", "slug": "joao-silva", "phone": "...", "idDocument": "..." }`
- **200** `UserInfo` · **400** validação · **409** slug em uso · **401**

## `POST /User/changePassword` — autenticado

Request `ChangePasswordInfo`: `{ "currentPassword": "...", "newPassword": "..." }`
- **204** · **400** senha atual errada ou nova fora da política · **401**

## `GET /User/getBySlug/{slug}` — anônimo

Usado pelos links públicos de vendedor.
- **200** `UserInfo` **público**: só `userId`, `name`, `slug`, `imageUrl` (sem email, telefone,
  documento, isAdmin) · **404**

## `UserInfo`

```json
{ "userId": 1, "name": "João Silva", "slug": "joao-silva", "email": "joao@ex.com",
  "phone": "11999998888", "idDocument": "12345678909", "isAdmin": false, "imageUrl": null }
```
Nunca contém senha ou hash. Em respostas de outros endpoints (membros de rede, pedidos), o
`UserInfo` embutido segue as regras de visibilidade atuais.

## Erros de integração externa (FR-015)

Operações que repassam o token ao Lofn/ProxyPay (criar loja, chave AbacatePay, etc.) respondem
**503** `{ "sucesso": false, "mensagem": "Integração temporariamente indisponível." }` quando o
serviço externo recusa o token.

## Removidos

`POST /Image/uploadImageUser` (foto de perfil fora de escopo). Nenhuma chamada a NAuth.
