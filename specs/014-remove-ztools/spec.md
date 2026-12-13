# Feature Specification: Sair do zTools (arquivos e email próprios)

**Feature Branch**: `014-remove-ztools`
**Created**: 2026-12-13
**Status**: Draft
**Input**: User description: "Sair do zTools (email, S3, slug) e usar as skills dotnet-mailersend (envio de email via MailerSend) e dotnet-s3 (armazenamento de arquivos S3/DigitalOcean Spaces). Remover o pacote zTools e todos os seus clientes (IMailClient, IFileClient, slug/validação de documento) do backend."

## Contexto

O MonexUp depende do zTools, um serviço externo legado, para guardar e servir as imagens das redes e
(em tese) para enviar email. Hoje:

- **Imagem da rede**: o upload e o endereço público da imagem passam pelo zTools. Se o zTools estiver
  fora, o gestor não consegue trocar a imagem e a listagem de redes perde as imagens.
- **Email**: o cliente de email do zTools está registrado, mas nenhum fluxo envia email. Os convites
  de revenda dependem do gestor copiar e repassar o link manualmente.
- **Apelido (slug) e validação de CPF/CNPJ**: já são feitos por código próprio do MonexUp; só falta
  garantir que nada mais dependa do zTools.

A constitution registra `TODO(ztools)`: remover essa dependência.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Gestor troca a imagem da rede (Priority: P1)

O gestor da rede envia uma nova imagem para a rede e ela passa a aparecer imediatamente na página
da rede, na vitrine e na lista de redes, servida pelo armazenamento de arquivos do próprio MonexUp.

**Why this priority**: É o único fluxo do produto que depende do zTools hoje; sem ele, a identidade
visual das redes fica quebrada.

**Independent Test**: Logado como gestor, enviar uma imagem JPG/PNG para a rede e abrir a página
pública da rede: a imagem nova aparece; o endereço da imagem não aponta para o zTools.

**Acceptance Scenarios**:

1. **Given** um gestor logado na própria rede, **When** envia uma imagem válida (JPG, PNG ou WEBP até
   5 MB), **Then** recebe o endereço público da imagem e a rede passa a exibi-la.
2. **Given** uma rede com imagem, **When** qualquer visitante lista ou abre a rede, **Then** a imagem
   é exibida a partir do endereço público guardado.
3. **Given** um usuário que não é gestor da rede, **When** tenta enviar imagem para ela, **Then** é
   recusado (sem alterar a imagem).
4. **Given** um arquivo vazio, maior que 5 MB ou de tipo não permitido, **When** é enviado, **Then** é
   recusado com mensagem clara e nada é gravado.
5. **Given** o armazenamento de arquivos indisponível, **When** o gestor envia a imagem, **Then** recebe
   erro claro de indisponibilidade e a imagem anterior continua valendo; a listagem de redes nunca
   quebra por causa de imagem.

---

### User Story 2 - Convidado recebe o convite por email (Priority: P2)

Quando o gestor convida alguém por email para a rede, o convidado recebe um email com o link do
convite (cadastro para quem ainda não tem conta, aceitar/recusar para quem já tem). O gestor continua
vendo e podendo copiar o link, como hoje.

**Why this priority**: Dá uso real ao envio de email que motivou a troca do zTools e remove um passo
manual do gestor; não é bloqueante, porque o link manual continua existindo.

**Independent Test**: Convidar um email; verificar que o provedor de email registrou o envio para esse
endereço com o link do convite e que a tela do gestor continua mostrando o link.

**Acceptance Scenarios**:

1. **Given** um gestor convidando um email sem conta, **When** o convite é criado, **Then** o email é
   enviado com o link de cadastro do convite e o nome da rede.
2. **Given** um gestor convidando um email com conta, **When** o convite é criado, **Then** o email é
   enviado com o link de aceitar/recusar.
3. **Given** o envio de email falha ou o email não está configurado, **When** o convite é criado,
   **Then** o convite é criado normalmente, o link aparece para o gestor e a falha fica registrada no
   log (sem dados sensíveis).
4. **Given** um convite repetido para o mesmo email, **When** reenviado, **Then** um novo email é
   enviado com o mesmo convite (o convite continua único).

---

### User Story 3 - Operação sem zTools (Priority: P1)

O time de operação sobe o MonexUp (local e produção) sem nenhum serviço, pacote, variável ou
configuração do zTools.

**Why this priority**: Objetivo central do TODO(ztools); reduz dependências externas e pontos de
falha.

**Independent Test**: Subir o ambiente local do zero e verificar que nenhuma configuração do zTools é
pedida e que nenhuma referência ao zTools resta no código ou na configuração.

**Acceptance Scenarios**:

1. **Given** o ambiente local recriado, **When** a aplicação sobe, **Then** não há variável, serviço ou
   configuração do zTools.
2. **Given** a configuração de armazenamento ou de email ausente/incompleta, **When** a aplicação sobe,
   **Then** ela informa claramente qual configuração falta (armazenamento) ou sobe com o envio de
   email desligado e registrado no log (email).
3. **Given** cadastro, edição de conta e criação de rede, **When** usados, **Then** apelido e CPF/CNPJ
   continuam sendo gerados/validados exatamente como antes.

### Edge Cases

- Nome do arquivo enviado com caracteres especiais ou extensão falsa: o nome guardado é gerado pelo
  sistema; o tipo é validado pelo conteúdo declarado e pela extensão permitida.
- Duas trocas de imagem seguidas: vale a última; a imagem anterior pode ser apagada (best-effort).
- Rede com imagem gravada mas arquivo apagado no armazenamento: a página mostra a imagem quebrada
  sem derrubar a listagem.
- Provedor de email limita envios (cota/limite de taxa): o convite é criado e a falha registrada.
- Email do convidado inválido: o convite já é recusado antes (regra atual).

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: O sistema DEVE armazenar as imagens das redes num armazenamento de arquivos próprio do
  MonexUp (compatível com S3 / DigitalOcean Spaces), sem passar pelo zTools.
- **FR-002**: Somente o gestor da rede (ou administrador) DEVE poder enviar a imagem da rede.
- **FR-003**: O envio DEVE aceitar apenas JPG, PNG ou WEBP de até 5 MB; o nome do arquivo guardado é
  gerado pelo sistema.
- **FR-004**: A rede DEVE guardar a referência da imagem e expor um endereço público estável para
  exibição, sem chamada a serviço externo a cada listagem.
- **FR-005**: Falha no armazenamento DEVE resultar em erro claro de indisponibilidade no envio e
  nunca quebrar a listagem/visualização das redes.
- **FR-006**: Ao criar (ou repetir) um convite de rede por email, o sistema DEVE enviar ao convidado um
  email com o nome da rede, quem convidou e o link correspondente (cadastro ou aceitar/recusar).
- **FR-007**: Falha ou ausência de configuração do envio de email NÃO DEVE impedir a criação do
  convite; a falha DEVE ser registrada no log sem o conteúdo do email nem segredos.
- **FR-008**: O link do convite DEVE continuar disponível ao gestor na tela, como hoje.
- **FR-009**: A geração de apelido (slug) e a validação de CPF/CNPJ DEVEM continuar com o mesmo
  comportamento, sem depender do zTools.
- **FR-010**: Nenhum pacote, cliente, configuração, variável de ambiente, serviço ou documentação do
  zTools DEVE permanecer no projeto (exceto histórico de specs).
- **FR-011**: As credenciais do armazenamento e do provedor de email DEVEM vir apenas de configuração
  de ambiente/segredos, nunca do código versionado.

### Key Entities

- **Imagem da rede**: arquivo guardado no armazenamento, referenciado pela rede (chave do arquivo) e
  exibido por endereço público.
- **Email de convite**: mensagem enviada ao convidado com nome da rede, nome de quem convidou e link do
  convite; não é persistida.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: 100% dos envios válidos de imagem de rede ficam visíveis na página da rede em menos de 5
  segundos após o envio.
- **SC-002**: A listagem de redes continua respondendo normalmente mesmo com o armazenamento de
  arquivos indisponível (0 erros de listagem causados por imagem).
- **SC-003**: Todo convite criado gera uma tentativa de email ao convidado; 0 convites deixam de ser
  criados por falha de email.
- **SC-004**: Busca por "zTools" no código, configuração e documentação ativa retorna 0 ocorrências.
- **SC-005**: Os testes existentes de apelido, CPF/CNPJ e convites continuam passando sem alteração de
  comportamento.

## Assumptions

- O banco foi recriado do zero na spec 013; não há imagens antigas do zTools a migrar.
- O armazenamento é o DigitalOcean Spaces já previsto no `.env` (`DO_SPACES_*`), com objetos públicos
  para leitura; o endereço público é montado a partir da URL pública/CDN configurada.
- O provedor de email é a MailerSend já prevista no `.env` (`MAILERSEND_API_TOKEN`,
  `MAILERSEND_SENDER`); o email de convite é texto/HTML simples em português, sem template no
  provedor.
- Email de recuperação de senha continua fora de escopo (decisão da spec 013).
- Upload/foto de usuário continua fora de escopo (removido na spec 013).
- O BackgroundService não envia email nem arquivo; só perde a configuração do zTools.
