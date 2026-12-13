# Feature Specification: Autenticação própria no lugar do NAuth

**Feature Branch**: `013-replace-nauth-auth`
**Created**: 2026-12-13
**Status**: Draft
**Input**: User description: "Trocar NAuth (backend) e nauth-react (frontend) pela skill dotnet-auth. Pode limpar o banco e não precisa preocupar com usuários existentes"

## Contexto

Hoje as contas de usuário do MonexUp (cadastro, login, perfil, troca e recuperação de senha, papel de
administrador) ficam num serviço externo legado (NAuth). A constitution v2.1.1 exige que a
autenticação seja própria do MonexUp (`TODO(auth)`). Esta feature traz contas e sessão para dentro
do MonexUp.

O banco pode ser recriado do zero: **não há migração de usuários nem de dados existentes**.

Lofn (produtos) e ProxyPay (lojas de pagamento) também validam o token de sessão pelo NAuth. Por
decisão do usuário, esta feature **não** resolve essa integração: as operações que dependem do token
do usuário nesses serviços ficam indisponíveis até uma spec própria (ver Escopo).

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Visitante cria conta e entra (Priority: P1)

Um visitante cria uma conta informando nome, email, telefone, CPF/CNPJ e senha; em seguida entra
com email e senha e passa a usar as áreas restritas (minhas redes, painel, extrato). Ao sair, a
sessão termina neste dispositivo.

**Why this priority**: Sem conta e sessão nenhuma área restrita funciona; é o núcleo da troca.

**Independent Test**: Com o banco vazio, criar uma conta pela tela de cadastro, entrar pela tela de
login, abrir uma página restrita, sair e confirmar que a página restrita volta a exigir login.

**Acceptance Scenarios**:

1. **Given** banco sem usuários, **When** o visitante preenche o cadastro com dados válidos,
   **Then** a conta é criada e ele já fica autenticado (ou é levado ao login), sem erro.
2. **Given** uma conta existente, **When** alguém tenta cadastrar outra com o mesmo email (ignorando
   maiúsculas/minúsculas), **Then** o cadastro é recusado com mensagem clara.
3. **Given** uma conta existente, **When** o usuário entra com email e senha corretos, **Then** é
   autenticado e vê as áreas restritas.
4. **Given** uma conta existente, **When** o usuário erra a senha ou o email não existe, **Then** vê
   a mesma mensagem genérica ("email ou senha inválidos"), sem revelar qual dos dois errou.
5. **Given** um usuário autenticado, **When** clica em sair, **Then** a sessão termina e páginas
   restritas exigem login de novo.
6. **Given** uma sessão expirada ou inválida, **When** o usuário acessa uma área restrita, **Then** é
   levado ao login, sem tela quebrada.

---

### User Story 2 - Regras de negócio continuam usando o usuário logado (Priority: P1)

Tudo que hoje depende de "quem está logado" continua funcionando com a nova conta: criar e
administrar redes, convidar e aceitar membros, hierarquia, pedidos, faturas, comissões, extrato,
saques, perfis da rede e o acesso de administrador do sistema.

**Why this priority**: A troca não pode mudar o comportamento do produto; sem isso, a autenticação
nova não tem utilidade.

**Independent Test**: Com dois usuários novos (um administrador do sistema, um comum), percorrer:
criar rede, convidar o segundo usuário, aceitar o convite, ver hierarquia e extrato; confirmar que o
usuário comum não acessa operações de administrador.

**Acceptance Scenarios**:

1. **Given** um usuário autenticado, **When** cria uma rede, **Then** ele vira dono/gestor dela,
   como hoje.
2. **Given** um convite por email para alguém que já tem conta, **When** o convite é criado,
   **Then** é vinculado à conta existente; se não houver conta, segue o fluxo de convite sem conta,
   como hoje.
3. **Given** um usuário marcado como administrador do sistema, **When** acessa uma operação
   restrita a administradores, **Then** é permitido; um usuário comum recebe "acesso negado".
4. **Given** um comprador autenticado, **When** gera uma cobrança PIX, **Then** o nome, email,
   telefone e CPF/CNPJ do comprador vêm da conta do MonexUp, e a cobrança é emitida como hoje.
5. **Given** um usuário autenticado, **When** consulta dados de outro usuário que não tem permissão
   de ver, **Then** recebe "acesso negado" (as regras de posse atuais continuam valendo).

---

### User Story 3 - Usuário gerencia a própria conta (Priority: P2)

O usuário autenticado vê e edita nome, apelido público (slug), telefone e CPF/CNPJ, e troca a própria senha informando a
senha atual.

**Why this priority**: Necessário para manter os dados de cobrança corretos, mas o produto funciona
sem isso por um tempo.

**Independent Test**: Logado, editar telefone e CPF/CNPJ, sair e entrar de novo e conferir que os
dados persistiram; trocar a senha e entrar com a nova (a antiga não funciona mais).

**Acceptance Scenarios**:

1. **Given** um usuário autenticado, **When** edita nome, apelido público, telefone ou CPF/CNPJ com
   valores válidos, **Then** os dados são salvos e usados nas próximas cobranças e nos links públicos.
5. **Given** um usuário autenticado, **When** tenta usar um apelido já usado por outra conta, **Then**
   a alteração é recusada com mensagem clara.
2. **Given** um usuário autenticado, **When** troca a senha informando a atual corretamente,
   **Then** a nova senha passa a valer e a antiga deixa de funcionar.
3. **Given** um usuário autenticado, **When** informa a senha atual errada na troca, **Then** a
   troca é recusada com mensagem clara.
4. **Given** um usuário autenticado, **When** tenta trocar o email para um já usado por outra conta,
   **Then** a alteração é recusada (ou o email não é editável — ver Assumptions).

---

### User Story 4 - Ambiente sobe sem o NAuth (Priority: P2)

O desenvolvedor sobe o ambiente local e o de produção sem nenhum serviço, banco, variável ou pacote
do NAuth; o banco é criado do zero com o schema atual.

**Why this priority**: Concluir a remoção do legado e deixar o projeto conforme a constitution.

**Independent Test**: Apagar o volume do banco local, subir o ambiente, aplicar o schema, criar uma
conta e entrar; procurar referências ao NAuth no código, na configuração e nas dependências e não
encontrar nenhuma.

**Acceptance Scenarios**:

1. **Given** volume do banco apagado, **When** o ambiente local sobe, **Then** o banco do MonexUp é
   criado com todas as tabelas (inclusive a de usuários) e o banco `nauth_db` não é mais criado.
2. **Given** o código após a feature, **When** se procura por dependências, configurações e
   variáveis do NAuth, **Then** não há nenhuma.
3. **Given** a constitution, **When** a feature é concluída, **Then** `TODO(auth)` sai da lista de
   pendências.

---

### Edge Cases

- Dois usuários com o mesmo nome: o segundo recebe apelido com sufixo (ex.: `joao-silva-2`).
- Usuário troca o apelido: links antigos com o apelido anterior deixam de funcionar (sem redirecionamento).
- Email com maiúsculas/espaços: tratado de forma normalizada (cadastro e login não diferenciam
  maiúsculas/minúsculas nem espaços nas pontas).
- Senha fraca: cadastro e troca recusam senhas abaixo da política mínima, com mensagem clara.
- Muitas tentativas de login erradas: não podem permitir adivinhar senha em volume (limitação de
  tentativas).
- Token adulterado, expirado ou assinado com outra chave: tratado como "não autenticado".
- Usuário que deixou de existir (banco recriado) mas ainda tem token antigo salvo no navegador:
  tratado como "não autenticado" e levado ao login.
- Telas que hoje dependem do NAuth e ficam fora do escopo (recuperação de senha): não podem quebrar
  a navegação — ficam ocultas/indisponíveis com mensagem.
- Operações que dependem do Lofn/ProxyPay com token do usuário: retornam erro claro ("indisponível
  temporariamente"), sem quebrar as demais telas.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O sistema DEVE permitir criar conta com nome, email, telefone, CPF/CNPJ e senha.
- **FR-002**: O email DEVE ser único por conta, comparado de forma normalizada (sem diferenciar
  maiúsculas/minúsculas e sem espaços nas pontas).
- **FR-003**: O sistema DEVE autenticar com email e senha e emitir uma sessão com validade limitada;
  a mensagem de falha DEVE ser a mesma para email inexistente e senha errada.
- **FR-004**: Senhas NUNCA DEVEM ser guardadas em texto puro nem aparecer em logs ou respostas; DEVEM
  ser armazenadas com hash forte e salt.
- **FR-005**: O sistema DEVE oferecer ao usuário autenticado: consultar a própria conta, editar
  nome/apelido/telefone/CPF-CNPJ e trocar a senha mediante a senha atual.
- **FR-006**: O sistema DEVE manter o papel de administrador do sistema por conta e aplicá-lo nas
  mesmas verificações que existem hoje.
- **FR-007**: Todas as regras que hoje identificam o usuário logado (redes, convites, hierarquia,
  pedidos, faturas, comissões, extrato, saques, perfis, posse de dados) DEVEM passar a usar a conta
  do MonexUp, sem mudança de comportamento.
- **FR-008**: A busca de usuário por email (usada em convites) e por id (usada em hierarquia, pedidos
  e cobrança) DEVE funcionar com as contas do MonexUp.
- **FR-009**: A cobrança PIX DEVE usar nome, email, telefone e CPF/CNPJ da conta do MonexUp; quando o
  comprador informar telefone/CPF-CNPJ novos no checkout, eles DEVEM ser gravados na conta, como hoje.
- **FR-010**: Cada conta DEVE ter um apelido público (slug) único, gerado automaticamente a partir
  do nome no cadastro (com sufixo quando já existir) e editável pelo usuário na tela de conta. Links
  públicos de vendedor (vitrine `/{rede}/store/{vendedor}` e convite de revenda `/{rede}/@/{vendedor}`)
  DEVEM continuar identificando o vendedor por esse apelido.
- **FR-010a**: A edição do apelido DEVE recusar valores já usados por outra conta, vazios ou com
  caracteres fora do padrão de URL (minúsculas, números e hífen), com mensagem clara.
- **FR-011**: O sistema DEVE limitar tentativas de login repetidas para impedir adivinhação de senha.
- **FR-012**: Requisições com sessão ausente, expirada ou inválida a áreas restritas DEVEM ser
  recusadas como "não autenticado"; o frontend DEVE levar o usuário ao login.
- **FR-013**: O frontend DEVE substituir todas as telas e componentes do NAuth (login, cadastro,
  editar conta, trocar senha) por telas próprias, nos idiomas pt, en, es e fr.
- **FR-014**: As telas de "esqueci minha senha" e "redefinir senha" DEVEM ficar indisponíveis nesta
  feature (sem link visível ou com mensagem de indisponível), sem quebrar a navegação.
- **FR-015**: As operações que dependem do token do usuário no Lofn ou no ProxyPay (administração de
  produtos, criação de loja no Lofn, criação/consulta de loja e chave AbacatePay no ProxyPay) DEVEM
  falhar de forma controlada, com mensagem clara, sem afetar o restante do sistema.
- **FR-016**: Nenhuma dependência, configuração, variável de ambiente, serviço ou banco do NAuth DEVE
  permanecer no backend, no frontend, no ambiente local nem na produção.
- **FR-017**: O banco DEVE poder ser recriado do zero com o schema completo (inclusive contas), sem
  passos manuais além do procedimento documentado.
- **FR-018**: Os testes automatizados existentes que dependem do NAuth DEVEM ser adaptados para a
  autenticação nova e continuar passando.

### Key Entities

- **Conta de usuário**: id, nome, apelido público (slug, único, editável), email (único, normalizado), telefone, CPF/CNPJ, senha (somente
  hash), administrador do sistema (sim/não), datas de criação e atualização. Referenciada pelos
  dados existentes do MonexUp que hoje guardam o id do usuário do NAuth (membros de rede, pedidos,
  faturas, saques, perfis, convites, vínculos de produto).
- **Sessão**: credencial emitida no login, com validade limitada, que identifica a conta e se ela é
  administradora; não é guardada no servidor.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Um visitante cria conta e entra no sistema em menos de 2 minutos, sem erro.
- **SC-002**: 100% das telas e operações restritas que funcionavam antes funcionam com a conta nova,
  exceto as listadas como fora de escopo (recuperação de senha e operações com Lofn/ProxyPay que usam
  o token do usuário).
- **SC-003**: 0 referências ao NAuth em dependências, configuração, variáveis e código após a
  feature.
- **SC-004**: Nenhuma senha aparece em texto puro no banco, em logs ou em respostas (verificável por
  inspeção).
- **SC-005**: Após 5 tentativas de login erradas seguidas para a mesma conta, novas tentativas são
  bloqueadas temporariamente.
- **SC-006**: A suíte de testes automatizados passa integralmente (mesma contagem de testes ou maior).
- **SC-007**: O ambiente local sobe do zero (banco vazio) e permite cadastro + login sem nenhum
  passo além do documentado.

## Escopo

**Dentro**: contas e sessão próprias, cadastro, login, logout, editar conta, trocar senha, papel de
administrador, substituição do NAuth em todas as regras do backend, telas próprias no frontend,
remoção do NAuth do ambiente, recriação do banco, adaptação dos testes, atualização da constitution.

**Fora**:
- Recuperação de senha por email ("esqueci minha senha" / "redefinir senha").
- Integração de autenticação com Lofn e ProxyPay (credencial de serviço ou token compatível): fica
  para spec própria. Até lá, administração de produtos no Lofn e provisionamento de loja/chave no
  ProxyPay ficam indisponíveis. **A cobrança PIX e a consulta de faturas continuam funcionando**
  (usam a credencial do MonexUp no ProxyPay, não o token do usuário).
- Foto de perfil e login social.
- Migração de usuários ou dados existentes (o banco é recriado).

## Assumptions

- O banco local e o de produção podem ser apagados e recriados; não há dados a preservar
  (confirmado pelo usuário).
- O email é o identificador de login e **não é editável** pela tela de conta nesta feature (evita
  verificação de troca de email).
- A sessão segue o padrão da skill `dotnet-auth` (token assinado com validade padrão da skill, enviado
  pelo frontend em cada requisição e guardado no navegador conforme a constitution).
- Política mínima de senha: pelo menos 8 caracteres com letras e números.
- O primeiro administrador do sistema é definido diretamente no banco (procedimento documentado);
  não há tela para promover administradores.
- Telefone e CPF/CNPJ são obrigatórios no cadastro porque a cobrança PIX depende deles; a validação
  de CPF/CNPJ segue a regra atual do projeto.
- Os vínculos existentes com Lofn/ProxyPay (ids de loja na rede) continuam no schema; apenas as
  operações que exigem o token do usuário nesses serviços ficam indisponíveis.

## Dependencies

- Skill `dotnet-auth` (padrão obrigatório da constitution para autenticação).
- Spec futura para autenticação MonexUp → Lofn/ProxyPay (fora deste repositório possivelmente exige
  mudança no Lofn e no ProxyPay).
