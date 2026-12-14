# Feature Specification: Pagamentos pelo Asaas (substitui ProxyPay e AbacatePay)

**Feature Branch**: `021-asaas-payments`
**Created**: 2026-12-14
**Status**: Draft
**Input**: User description: "Substitua toda a parte de pagamento usando AbacatePay e ProxyPay pelo Asaas usando a skill /pagamento-asaas"

## Contexto

Hoje o MonexUp cobra assim:

- O membro da rede cria uma "Cobrança" (cliente, item, valor, frequência e data de início).
- O pagamento é por PIX, por meio do ProxyPay.
- Cada rede tem uma loja no ProxyPay e cadastra a própria chave AbacatePay, então o dinheiro cai na conta de cada rede.
- A confirmação chega por um aviso do ProxyPay e gera as comissões da rede e dos membros.

Problemas do modelo atual:

- Depende de um sistema legado: o ProxyPay ainda valida o token antigo de login. Por isso o provisionamento da loja e o cadastro da chave AbacatePay respondem "indisponível" (constitution `TODO(auth-integracoes)`).
- O navegador fala direto com o provedor.

Decisões do usuário:

| Tema | Decisão |
|---|---|
| Quem recebe | **Uma conta única do MonexUp** no novo provedor. A plataforma recebe todo o valor e registra quanto deve à rede e a cada membro (comissões). |
| Formas de pagamento | **PIX, boleto e cartão de crédito à vista**, tudo dentro do próprio site. |
| Histórico do ProxyPay | **Apagado.** Cobranças, faturas e comissões ligadas ao ProxyPay, além dos dados de loja/chave das redes, são removidos. |

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Cliente paga uma cobrança avulsa sem sair do site (Priority: P1)

O membro da rede (vendedor, gestor ou administrador) cria uma cobrança avulsa para um cliente e envia o link de pagamento. O cliente abre a página de pagamento do MonexUp e escolhe PIX, boleto ou cartão. Ele paga ali mesmo, sem ser levado a nenhuma página de terceiros. Quando o pagamento é confirmado, a cobrança fica "Paga" e as comissões são geradas.

**Why this priority**: é o fluxo de receita principal e hoje está quebrado (dependência do login legado). Sozinho já entrega valor: a rede volta a cobrar.

**Independent Test**: criar uma cobrança avulsa em homologação e pagar por PIX, depois por boleto e depois por cartão. Conferir que a cobrança vira "Paga" e que as comissões aparecem no extrato.

**Acceptance Scenarios**:

1. **Given** um membro com papel de venda numa rede ativa, **When** ele cria uma cobrança avulsa com cliente (nome, email, CPF/CNPJ), descrição e valor ≥ R$ 5,00, **Then** a cobrança é criada como "Aguardando pagamento" e ele recebe um link de pagamento para enviar ao cliente.
2. **Given** um cliente no link de pagamento, **When** ele escolhe PIX, **Then** vê o QR Code e o código copia e cola na própria página, com a validade (24 h).
3. **Given** o cliente escolheu PIX, **When** o pagamento é confirmado, **Then** a página passa a "Pagamento confirmado" em até alguns segundos sem recarregar, e a cobrança aparece como "Paga" para o membro.
4. **Given** um cliente no link de pagamento, **When** ele escolhe boleto, **Then** vê a linha digitável e consegue baixar o PDF, servido pelo próprio MonexUp. O vencimento é em 3 dias corridos.
5. **Given** um cliente no link de pagamento, **When** ele informa um cartão de crédito válido e confirma, **Then** recebe a resposta (aprovado ou recusado) na mesma página.
6. **Given** um cartão recusado, **When** a resposta chega, **Then** o cliente vê uma mensagem neutra e pode tentar de novo ou escolher outra forma.
7. **Given** uma cobrança já paga, **When** alguém abre o link de novo, **Then** vê "Pagamento confirmado" e nenhuma nova cobrança é gerada.
8. **Given** um cliente que clica duas vezes em "Pagar", **When** as duas requisições chegam, **Then** existe no máximo uma cobrança ativa no provedor para aquela forma de pagamento.

---

### User Story 2 - Confirmação confiável e comissões exatamente uma vez (Priority: P1)

Quando o provedor avisa que um pagamento foi confirmado, o MonexUp confere o pagamento no próprio provedor (situação e valor) antes de marcar a cobrança como paga. As comissões da rede e dos membros são geradas uma única vez. Avisos perdidos são recuperados por uma conferência periódica.

**Why this priority**: sem isso o dinheiro e as comissões ficam errados. Faz parte do mínimo entregável junto com a US1.

**Independent Test**: simular o mesmo aviso de pagamento duas vezes e um aviso com valor divergente. Desligar os avisos e confirmar que a conferência periódica marca a cobrança como paga.

**Acceptance Scenarios**:

1. **Given** um aviso de pagamento confirmado, **When** ele chega sem a credencial de aviso correta, **Then** é rejeitado e nada muda.
2. **Given** um aviso autenticado, **When** ele chega, **Then** o sistema confere o pagamento no provedor e só então marca a cobrança como paga e gera as comissões.
3. **Given** o mesmo aviso entregue duas ou mais vezes, **When** cada entrega é processada, **Then** as comissões são geradas uma única vez.
4. **Given** um pagamento confirmado com valor diferente do valor gravado na cobrança, **When** o aviso é processado, **Then** a cobrança vai para "Em revisão", nenhuma comissão é gerada e o caso fica registrado para análise.
5. **Given** um aviso que nunca chegou, **When** a conferência periódica roda (a cada 10 minutos), **Then** as cobranças pendentes confirmadas no provedor são marcadas como pagas, com as mesmas regras.
6. **Given** um pagamento estornado ou com chargeback no provedor, **When** o aviso ou a conferência o detecta, **Then** a cobrança fica "Estornada" e as comissões ainda não sacadas são revertidas, como já acontece hoje com estornos.

---

### User Story 3 - Cobrança recorrente (Priority: P2)

O membro cria uma cobrança recorrente: mensal, trimestral, semestral ou anual, com data de início. O cliente paga a primeira parcela pela página de pagamento com PIX, boleto ou cartão. As parcelas seguintes são geradas automaticamente pelo provedor:

- No cartão, cada renovação é cobrada no mesmo cartão.
- No PIX e no boleto, o cliente recebe do MonexUp, por email, o link da nova parcela.

Cada parcela paga gera suas comissões. O membro ou o cliente podem cancelar a recorrência.

**Why this priority**: a recorrência já existe hoje (campo "Frequência") e é importante para redes que vendem mensalidades. Mas a cobrança avulsa já entrega valor sozinha.

**Independent Test**: criar uma cobrança mensal no ambiente de testes do provedor e pagar a primeira parcela. Forçar a geração da segunda e pagá-la. Conferir as duas parcelas e as comissões de cada uma, depois cancelar.

**Acceptance Scenarios**:

1. **Given** um membro criando uma cobrança, **When** ele escolhe uma frequência (mensal, trimestral, semestral ou anual) e a data de início, **Then** a cobrança fica recorrente e o link de pagamento cobra a primeira parcela.
2. **Given** uma recorrência paga com cartão, **When** chega a data da próxima parcela, **Then** o mesmo cartão é cobrado automaticamente, sem o cliente digitar nada.
3. **Given** uma recorrência por PIX ou boleto, **When** a nova parcela é gerada, **Then** o cliente recebe do MonexUp um email com o link de pagamento dela.
4. **Given** cada parcela confirmada e conferida, **When** ela é aplicada, **Then** gera suas próprias comissões, uma vez cada.
5. **Given** uma parcela vencida e não paga, **When** o prazo passa, **Then** a recorrência aparece como "Em atraso" para o membro.
6. **Given** uma recorrência ativa, **When** o membro que a criou (ou o gestor da rede) a cancela, **Then** nenhuma parcela futura é gerada e as parcelas já pagas e suas comissões continuam válidas.
7. **Given** uma recorrência ativa, **When** o cliente quer trocar o cartão, **Then** pode informar um novo cartão na página da cobrança, e as próximas parcelas usam o novo.

---

### User Story 4 - Gestão e acompanhamento das cobranças (Priority: P2)

Membros, gestores e administradores acompanham as cobranças nas telas existentes ("Cobranças", pedidos/assinaturas, detalhe da fatura, extrato). Elas mostram a situação, a forma de pagamento, as parcelas e o link de pagamento. Nenhum dado do provedor aparece nas telas.

**Why this priority**: as telas existem e precisam funcionar com os novos dados, mas dependem das US1–US3.

**Independent Test**: com cobranças em vários estados, abrir cada tela com cada papel e conferir as informações e as permissões.

**Acceptance Scenarios**:

1. **Given** cobranças da rede em vários estados, **When** o gestor abre "Cobranças", **Then** vê todas as cobranças da rede com cliente, valor, forma, situação, recorrência e data.
2. **Given** um vendedor, **When** ele abre "Cobranças", **Then** vê só as cobranças que ele criou, como na regra de papéis atual.
3. **Given** o detalhe de uma cobrança, **When** é aberto, **Then** mostra as parcelas, a situação de cada uma, o link de pagamento (copiável) e, para parcelas em aberto, a opção de reenviar o link ao cliente por email.
4. **Given** qualquer tela ou email do produto, **When** são exibidos, **Then** não aparecem o nome do provedor, identificadores do provedor nem endereços do provedor.
5. **Given** o extrato e os saldos de comissão, **When** são abertos, **Then** refletem as comissões das cobranças confirmadas, com as regras de maturação e saque atuais.

---

### User Story 5 - Remoção do ProxyPay e do AbacatePay (Priority: P3)

Tudo o que é do ProxyPay e do AbacatePay sai do sistema:

- a seção da chave AbacatePay na edição da rede;
- o provisionamento de loja por rede;
- a biblioteca de pagamento do ProxyPay no frontend;
- configurações, variáveis de ambiente e documentação.

O histórico de cobranças, faturas e comissões ligado ao ProxyPay é apagado.

**Why this priority**: é limpeza. Ela pode ser feita junto com a troca, mas não entrega valor novo por si.

**Independent Test**: buscar referências ao ProxyPay/AbacatePay no código, na configuração e nas telas. Abrir a edição da rede e conferir que a seção da chave sumiu. Conferir que o banco não tem mais dados do ProxyPay.

**Acceptance Scenarios**:

1. **Given** a edição da rede, **When** o gestor a abre, **Then** não há mais seção de chave de pagamento nem de loja.
2. **Given** o código, a configuração e a documentação, **When** se busca por ProxyPay ou AbacatePay, **Then** só há menções em registros históricos (specs antigas e migrações do banco).
3. **Given** o banco após a migração, **When** é consultado, **Then** não existem cobranças, faturas, comissões nem colunas ligadas ao ProxyPay.
4. **Given** o navegador, **When** qualquer tela de pagamento é usada, **Then** o navegador conversa só com o MonexUp, nunca com o provedor.

---

### Edge Cases

- **Pagamento desligado**: a plataforma sobe sem a credencial do provedor.
  - Criar cobrança e pagar respondem "pagamento indisponível".
  - Listagens, extrato e cancelamento de recorrência continuam funcionando.
- **Valor abaixo de R$ 5,00** (mínimo do provedor): a cobrança é recusada na criação com mensagem clara.
- **CPF/CNPJ inválido** (dígito verificador): é recusado antes de qualquer chamada ao provedor. No sistema ele aparece sempre mascarado.
- **PIX expirado (24 h)**: o cliente pode gerar um novo PIX na mesma página. O anterior é cancelado e continua existindo no máximo uma cobrança ativa.
- **Boleto vencido sem pagamento**: a cobrança volta a "Aguardando pagamento" e o cliente pode gerar outra forma.
- **Troca de forma de pagamento**: o cliente gerou PIX e depois quer boleto ou cartão. A cobrança anterior em aberto é cancelada no provedor antes de criar a nova.
- **Aviso fora de ordem**: um "confirmado" que chega depois de um "estornado" não reaplica o pagamento.
- **Provedor fora do ar ou lento**: o cliente vê "tente novamente em instantes". Nada é marcado como pago, e a conferência periódica resolve depois.
- **Rede inativa ou membro removido**:
  - Não se criam cobranças novas.
  - Cobranças já geradas ainda podem ser pagas.
  - As comissões seguem a regra atual para quem saiu.
- **Dados do cartão**: número, validade e código de segurança nunca são gravados, registrados em log nem devolvidos pelo MonexUp. Eles só passam para o provedor na mesma requisição.

## Requirements *(mandatory)*

### Functional Requirements

**Cobrança e pagamento**

- **FR-001**: O sistema MUST permitir que membros com papel de venda (vendedor, gestor da rede, administrador) criem cobranças com:
  - cliente: nome, email, CPF ou CNPJ e telefone opcional;
  - descrição e valor;
  - tipo: avulsa, ou recorrente mensal, trimestral, semestral ou anual;
  - data de início, para as recorrentes.
- **FR-002**: O sistema MUST recusar cobranças com valor abaixo de R$ 5,00 e CPF/CNPJ com dígito verificador inválido.
- **FR-003**: O sistema MUST gerar para cada cobrança um link de pagamento público do MonexUp. Ele identifica a cobrança por um código não sequencial e não adivinhável.
- **FR-004**: A página de pagamento MUST oferecer PIX, boleto e cartão de crédito à vista, todos exibidos no próprio site, sem redirecionar nem embutir páginas de terceiros:
  - **PIX**: QR Code e código copia e cola.
  - **Boleto**: linha digitável e PDF, servido pelo MonexUp.
  - **Cartão de crédito**: formulário.
- **FR-005**: A página de pagamento MUST atualizar a situação sozinha (a cada ~3 s, por até 30 min) e mostrar "Pagamento confirmado" quando a cobrança for aplicada.
- **FR-006**: O sistema MUST garantir no máximo uma cobrança ativa no provedor por cobrança/parcela. Ao trocar a forma de pagamento ou gerar um novo PIX, a anterior é cancelada.
- **FR-007**: O valor cobrado MUST ficar gravado na cobrança no momento da criação e nunca ser recalculado. Valores monetários usam precisão decimal com centavos.

**Confirmação, idempotência e conciliação**

- **FR-008**: O sistema MUST aceitar avisos do provedor numa rota de aviso neutra (sem o nome do provedor). A credencial do aviso é validada antes de qualquer processamento, e o sistema responde sucesso a todo aviso autenticado, mesmo os ignorados.
- **FR-009**: O sistema MUST processar cada aviso uma única vez, pelo identificador do evento.
- **FR-010**: O sistema MUST marcar uma cobrança/parcela como paga somente depois de conferir no provedor a situação e o valor do pagamento. O corpo do aviso ou o retorno do navegador, sozinhos, nunca liberam nada.
- **FR-011**: A aplicação de um pagamento confirmado (situação "Paga" + geração das comissões) MUST acontecer exatamente uma vez, mesmo com avisos repetidos ou simultâneos e com a conferência periódica.
- **FR-012**: Um pagamento com valor divergente do gravado MUST deixar a cobrança "Em revisão", sem gerar comissões.
- **FR-013**: O sistema MUST rodar uma conferência periódica (primeira rodada ~1 min após subir, depois a cada 10 min). Ela relê no provedor as cobranças pendentes e aplica, com as mesmas regras, o que os avisos não trouxeram, incluindo vencimentos, estornos e parcelas novas de recorrências.
- **FR-014**: Estornos e chargebacks MUST deixar a cobrança "Estornada" e reverter as comissões, seguindo a regra de reversão atual.

**Recorrência**

- **FR-015**: Cobranças recorrentes MUST virar recorrências no provedor com a periodicidade escolhida. As parcelas seguintes são geradas automaticamente.
- **FR-016**: Na recorrência por cartão, as renovações MUST ser cobradas no mesmo cartão sem nova digitação. O cliente pode trocar o cartão pela página da cobrança.
- **FR-017**: Na recorrência por PIX ou boleto, o sistema MUST enviar ao cliente, por email do MonexUp, o link de pagamento de cada nova parcela. O provedor não envia notificações próprias ao cliente.
- **FR-018**: Parcelas vencidas MUST deixar a recorrência "Em atraso" até o pagamento.
- **FR-019**: O criador da cobrança, o gestor da rede ou um administrador MUST poder cancelar uma recorrência. O cancelamento encerra as parcelas futuras no provedor e mantém as pagas.

**Comissões**

- **FR-020**: Cada pagamento aplicado MUST gerar as comissões da rede e dos membros com as regras de cálculo, maturação e saque atuais. Só muda a origem do pagamento.
- **FR-021**: Como o dinheiro entra na conta única do MonexUp, a parte da rede MUST ficar registrada como saldo devido à rede, visível ao gestor no saldo da rede, assim como as comissões dos membros.

**Telas e permissões**

- **FR-022**: As telas de cobranças, pedidos/assinaturas, detalhe de fatura e extrato MUST mostrar as cobranças e parcelas novas com as regras de visibilidade por papel atuais:
  - administrador e gestor veem todas as da rede;
  - vendedor vê as que criou;
  - usuário vê as próprias.
- **FR-023**: O detalhe da cobrança MUST permitir copiar o link de pagamento e reenviá-lo ao cliente por email quando houver parcela em aberto.

**Provedor invisível e dados sensíveis**

- **FR-024**: O nome do provedor, seus identificadores, endereços e mensagens de erro originais MUST NOT aparecer em nenhum destes lugares:
  - telas, emails e mensagens de erro;
  - rotas públicas e respostas da API;
  - textos e código do frontend.
  As mensagens de erro ao usuário são fixas e neutras.
- **FR-025**: O navegador MUST NOT se comunicar diretamente com o provedor. Toda operação de pagamento passa pela API do MonexUp.
- **FR-026**: Número do cartão, validade e código de segurança MUST NOT ser gravados, registrados em log, guardados em cache ou devolvidos. Eles existem só durante a requisição que os envia ao provedor e, no navegador, só no estado local do formulário.
- **FR-027**: CPF/CNPJ MUST aparecer sempre mascarado nas telas e nunca em logs.

**Configuração**

- **FR-028**: A credencial do provedor e a credencial dos avisos MUST ser secrets, configurados fora do código, e opcionais. Sem eles, o pagamento fica desligado conforme os edge cases.
- **FR-029**: A subida da plataforma MUST recusar uma credencial de produção fora de produção e uma credencial de testes em produção.

**Remoção do legado**

- **FR-030**: O sistema MUST remover a integração ProxyPay/AbacatePay por completo:
  - provisionamento de loja por rede e cadastro de chave de pagamento por rede (telas e endpoints);
  - aviso de conclusão do ProxyPay e consulta de faturas no ProxyPay;
  - biblioteca de pagamento do ProxyPay no frontend;
  - configurações, variáveis de ambiente e documentação.
- **FR-031**: O sistema MUST apagar do banco as cobranças, faturas e comissões ligadas ao ProxyPay e os dados de loja/cliente ProxyPay das redes. A remoção é irreversível e exige backup antes, em produção.
- **FR-032**: A constitution MUST ser emendada:
  - O provedor de pagamento passa a ser o novo provedor, com conta única do MonexUp.
  - O ProxyPay sai das integrações.
  - `TODO(auth-integracoes)` é resolvido, porque não sobra integração que dependa do login legado.

### Key Entities

- **Cobrança**: o que o membro criou. Guarda:
  - rede e membro criador (vendedor);
  - cliente: nome, email, CPF/CNPJ e telefone;
  - descrição e valor gravado;
  - tipo (avulsa ou recorrente) e periodicidade;
  - data de início e situação: Aguardando pagamento, Paga, Em atraso, Em revisão, Estornada, Cancelada;
  - código público do link de pagamento.

  Substitui o pedido/fatura ligado ao ProxyPay.
- **Parcela / Pagamento**: cada cobrança gerada no provedor para uma cobrança. A avulsa tem uma; a recorrente tem uma por período. Guarda:
  - forma de pagamento, valor e vencimento;
  - situação;
  - momento em que foi aplicada (garante a aplicação única);
  - referência interna ao pagamento no provedor (nunca exposta).
- **Recorrência**: o vínculo com a recorrência no provedor. Guarda periodicidade, próxima data, situação (ativa, em atraso, cancelada) e forma de pagamento.
- **Cliente pagador**: o cliente no provedor, reaproveitado por CPF/CNPJ, com notificações do provedor desligadas.
- **Evento de pagamento**: cada aviso recebido. Guarda o identificador único do evento, o tipo, quando foi recebido e quando foi processado. Serve à idempotência e à auditoria e não guarda dados de cartão.
- **Comissão**: a entidade existente (parte da rede e dos membros), agora ligada à Parcela em vez da fatura ProxyPay.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Um cliente conclui o pagamento de uma cobrança avulsa por PIX, boleto ou cartão sem sair do site do MonexUp em 100% dos testes de homologação. A página mostra a confirmação em até 10 segundos depois do pagamento confirmado.
- **SC-002**: Nenhum pagamento gera comissão em duplicidade. Num teste de 20 entregas repetidas do mesmo aviso, as comissões são geradas uma única vez.
- **SC-003**: 100% dos pagamentos cujo aviso foi descartado de propósito são reconhecidos pela conferência periódica em até 15 minutos.
- **SC-004**: Zero ocorrências de número de cartão, código de segurança, validade ou token em claro em banco, logs ou respostas, verificado por teste automatizado de vazamento.
- **SC-005**: Zero menções ao provedor (nome, identificadores, endereços) no bundle do frontend, nas respostas da API, nos emails e nas telas, verificado por busca automatizada.
- **SC-006**: Uma recorrência mensal por cartão gera e cobra a segunda parcela sem nenhuma ação do cliente, e as comissões de cada parcela aparecem no extrato.
- **SC-007**: Depois da entrega, buscas por ProxyPay/AbacatePay no código, na configuração e nas telas não retornam nada fora de specs antigas e migrações. O banco não guarda nenhum dado do ProxyPay.
- **SC-008**: Sem as credenciais do provedor, a plataforma sobe normalmente. Só as ações de cobrar ficam indisponíveis, e as demais telas funcionam.

## Assumptions

- **Conta e ambientes**:
  - Conta única do MonexUp no novo provedor, com um ambiente de testes (homologação/local) e um de produção.
  - As credenciais vêm dos secrets padronizados da skill `pagamento-asaas`.
- **Repasse às redes e aos membros**: o pagamento real dos saldos (rede e membros) continua como hoje, fora do sistema. O MonexUp só registra os saldos e os saques. O repasse automático (subcontas/split) fica fora do escopo.
- **Cartão do cliente**: o cliente da cobrança não precisa ter conta no MonexUp. A funcionalidade "cartão salvo por usuário" da skill não se aplica. Na recorrência por cartão, o cartão fica guardado pelo provedor, vinculado à recorrência. O MonexUp guarda só a bandeira e os 4 últimos dígitos para exibição.
- **Cartão**: à vista, sem parcelamento. Cartão de débito fica fora (exigiria página do provedor).
- **Regras da skill `pagamento-asaas`**: valem os padrões de validade do PIX (24 h), vencimento do boleto (+3 dias), mínimo (R$ 5,00), polling (3 s / 30 min), conciliação (10 min) e fuso `America/Sao_Paulo`.
- **Recorrência**: a primeira parcela vence na data de início escolhida (ou hoje, se for passada). As periodicidades trimestral e semestral são suportadas pelo provedor.
- **Comissões**: cálculo, maturação, estorno e saque continuam como estão. Só muda a fonte do evento "pagamento confirmado".
- **Histórico**: não há dados reais do ProxyPay a preservar. Em produção, o banco é copiado em backup antes de a migração apagar o histórico.
- **Fora do escopo**: venda de produtos/planos pela vitrine, que continua removida (constitution `TODO(api-vendas)`); subcontas e split automático; parcelamento no cartão; cartão de débito.
- **Emails**: os emails ao cliente (link da cobrança, nova parcela) saem pelo serviço de email já usado pelo MonexUp.
