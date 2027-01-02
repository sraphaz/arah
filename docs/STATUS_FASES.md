# Status das Fases

**Licenciamento (ADR-028)**: open source (AGPL-3.0-only) com licença comercial opcional; BSL 1.1 guardada como [plano de contingência](legal/LICENSING_TRANSITION.md), não ativada.

**Última Atualização**: 2026-12-08  
**Canvas executivo**: [ops/EXECUTIVE_CANVAS.md](./ops/EXECUTIVE_CANVAS.md)  
**Fase 16**: ✅ Completa (Finalização Completa Fases 1-15)  
**Fase 52**: ✅ Completa (CI/CD + pipelines; build Android do CD com Java 17 fixo desde 2026-12-03)  
**Prioridade atual**: 🔴 **FASE54** (config manual humana) + **FASE55** (v0 merchants/wallets/consumption) + **FASE62.0/62.a** (packs fiscais e KYC comercial ✅) + **TI-0** (docs/contratos)  
**Trilha nova**: 🟢 **Inteligência Territorial TI-0…TI-7** — TI-0 docs/contratos neste ciclo; MVP TI-1…TI-3 paralelo a 17–19  
**Design app**: ✅ Ondas A–I (APP-DS-01..17) — shell, jornadas, checkout PIX, CRUD/foto produtos, saldo vendedor, QR PIX, Em breve  
**Login parity mobile**: ✅ CI `0,70%` (limite 1%)
**Onboarding parity mobile**: ✅ CI `0,46%` (limite 1%); mapa porta o `MapCanvas` do handoff
**MainShell + Feed parity mobile**: ✅ visualmente no nível do handoff; gate com limite global de 3% + limites por região (top bar, filtros, banner, primeiro post, barra inferior)  
**Design system do app**: ✅ tokens gerados de `design-system/tokens`, tema, componentes e `ArahPage`; gate contra estilo à mão ([DESIGN_SYSTEM_APP](./frontend/flutter/DESIGN_SYSTEM_APP.md))  
**Abas principais (ADR-026)**: ✅ Feed, Explorar, Criar (folha de intenção), Território (Meu Território: precisa de você, intenções e diretório completo em /services) e Perfil; o feed intercala cartões de eventos, votações, compras coletivas e pedidos/ofertas/trocas do território  
**Prints das jornadas no CI**: ✅ 57 telas principais do app no artefato `jornadas-<run>` de cada run com a suíte verde; em falha, o artefato pode vir incompleto ou nem existir, e o diagnóstico fica em `jornadas-falha-<run>` ([como funciona](../frontend/arah.app/docs/CI_CD_AND_TESTS.md))  
**Assinaturas (UX)**: 🔄 planos em cards e "Apoiar o território" do `SubscriptionsScreen`; cupom validado antes de assinar  
**Mercado (UX)**: 🔄 busca em grade e seletor em blocos do `MarketScreen`; detalhe do produto com avaliações e perguntar ao vendedor (com a resposta da loja)  
**Fundação de territórios (FASE14, app + API)**: 🔄 1ª entrega. A primeira pessoa dentro do contorno funda o território (residência verificada e curadoria provisória até o mínimo de moradores ou o prazo, configuráveis). A conferência de residência usa o contorno do IBGE, e há um território por município. Ao fechar, a eleição de curadoria dá a curadoria aos mais votados e encerra a fundação. O território fundado já nasce com avisos, eventos, mercado, fotos e conexões ligados  
**Proposta de território (FASE14, app + API)**: ✅ território desenhado no mapa dentro de um município ativo vai para a fila da curadoria dele (aprovar ou recusar com motivo, quem propôs é avisado); sem território-mãe ativo, a administração decide  
**Termos, LGPD e segurança (app)**: ✅ aceite de termos/privacidade antes do app, leitura em Configurações, exportar dados, excluir conta, denunciar post/pessoa/conteúdo das funções da comunidade (com o que e o porquê na fila da curadoria) e bloquear (jornadas `terms`, `privacy`, `reports`, `blocks` no BFF). Excluir conta apaga a conta de recebimento, encerra o que estava em andamento nas funções da comunidade, no mercado (lojas, produtos, pedidos não pagos) e nos eventos, apaga a foto e revoga o login; com vendas esperando repasse, pede para concluir antes. A exportação inclui tudo (comunidade, mensagens, mercado, mapa, arquivos, assinaturas); limites de uso por pessoa  
**Produção exige banco durável (FASE54, API)**: ✅ código — a API não sobe em `Production` com persistência em memória ou sem connection string (TE-25.1)  
**Notificações (app)**: ✅ marcar todas como lidas, hora relativa e toque que abre o assunto; leitura persiste em Postgres  
**Push (app + API)**: ✅ código pronto — Firebase Cloud Messaging (HTTP v1) no Android e no iOS: todo aviso vai como push, tocar abre o assunto, token real do aparelho (troca de conta passa o token), tokens inválidos desativam o aparelho. Liga com a conta de serviço no deploy e a configuração do app no build ([guia](./ops/PUSH_FIREBASE.md)); web pendente  
**Configurações (app)**: ✅ editar perfil com foto, idioma do app (pt/en), privacidade das conexões, LGPD e termos  
**Eventos (app)**: ✅ detalhe com interesse/presença/desistir, quem vai e cancelar para quem criou  
**Residência (app)**: ✅ verificação pela localização ou por comprovante privado (curadoria); pedidos para morar aprovados ou recusados no app (comprovante do pedido privado, só a curadoria vê)  
**Mensagens diretas (app + API)**: ✅ caixa de entrada, abrir conversa pelo ⋯ de post/comentário, flag por território, bloqueio e quem pode receber; lido ao abrir e ponto de não lida sem bloqueados  
**Perfil de outra pessoa (app)**: ✅ perfil público com números e interesses, mensagem, conexão, denunciar e bloquear; aberto pelo feed, comentários, eventos e menu ⋯  
**BFF na web publicada (FASE54)**: ✅ código — CORS aceita origens HTTPS de `Bff:AllowedOrigins`  

**Login social seguro (API + app)**: ✅ código — `auth/social` confere o ID token do Firebase; sem projeto configurado, desligado em produção  

**Última Atualização**: 2026-12-05  
**Fonte de verdade** do que está pronto: cada PR atualiza este arquivo, o [CHANGELOG](./CHANGELOG.md) e a fase em [`backlog-api/`](./backlog-api/README.md). Estado operacional da plataforma: [ops/PLATFORM_STATE.md](./ops/PLATFORM_STATE.md) · canvas executivo: [ops/EXECUTIVE_CANVAS.md](./ops/EXECUTIVE_CANVAS.md).  
**Expansão territorial (proposta, sem mudança de status)**: [handoff](./handoff/territorial-expansion/README.md), [backlog TE-00…24](./handoff/territorial-expansion/BACKLOG.md), [spec draft](./specs/platform/territorial-expansion.spec.yaml). Auditar Core persistente, isolamento, IaC, ativação e cockpits antes da expansão; preservar F14, F55/62 e épicos existentes.

Legenda: ✅ pronto no código (com testes) · 🔄 1ª entrega no ar, com próximas entregas planejadas · 🟡 código pronto, falta configuração ou parte da fase · ⏳ não começado.

> **Ainda não testado ao vivo.** O que está marcado como pronto passou por testes automáticos e pela revisão do PR. O piloto (`arah-piloto`) roda o essencial; pagamentos reais, push, armazenamento em nuvem e App Links dependem da configuração do deploy listada em [ops/PILOT_STAGING_CONFIG_TODO.md](./ops/PILOT_STAGING_CONFIG_TODO.md) e no manual prático do piloto.

## Prioridade atual

**Redesign território vivo**: ✅ alternativa B aprovada (2026-12-20); protótipo comparativo e prints das ondas 1 a 3 (inclusive fotos e carrossel) em `design/redesign-territorio-vivo/`; ondas seguintes em [FASE63](backlog-api/FASE63.md) e ADR-026. Refinamentos pós-benchmark (`entregas/refinamentos-benchmark/`): parte 1 entregue (Criar → formulário, cartões → entidade, autoria, contraste), busca do território e parte 2 (projeto com quem colabora e o que falta no topo; remetente no canal; Projetos na legenda do mapa) e Meu Território vivo.  
**Identidade visual**: 🟡 conceito 04 Território Vivo aprovado; ativos e pipeline atualizados, validação de CI e aparelhos pendente. Sem alteração de status de fases funcionais.  

**Como testar o piloto (README)**: ✅ APK mais recente, instalação no Android, conta e feedback  
**Primeiro acesso no app (piloto)**: ✅ permissões de localização/notificação declaradas, lista de territórios sem GPS, voltar funcionando  
**Moeda (UX)**: ✅ valores em reais no formato do idioma (R$ 18,00)  
**Venda confirmada e repasse (FASE55, app + API)**: ✅ a venda entra no repasse depois do prazo para reclamar ou quando quem comprou toca "Recebi o pedido" (Minhas compras); a taxa sai uma vez só, da parte da loja  

**Entrada de loja (FASE55, app + API)**: ✅ jornada de quatro passos para abrir a loja, a partir do zero ou de um lugar do mapa; "esta loja é minha" com confirmação da curadoria e "Loja na Arah" no mapa  
**Vender sem assinatura (FASE55, app + API)**: ✅ receber pelo app só exige o cadastro fiscal; a taxa vale só para venda confirmada, é pública por território (`territories/{id}/market-fees`) e aparece em cada venda  
**Demonstração do Mercado (FASE55, app + API)**: ✅ (Mercado aparece na hora) a administração cria, num território, lojas, produtos, feira e votação fictícios marcados "(demonstração)"  
**Taxa e divisão por território (FASE55/56, app + API)**: ✅ curadoria eleita ou administração muda a taxa e a divisão; vale de agora em diante, com piso para a plataforma  
**Mercado: estoque e e-mails (FASE55)**: ✅ estoque opcional por produto (segura unidades de pedidos não pagos por `Marketplace__CheckoutHoldMinutes`), e-mail de pedido só após o pagamento, links pelo `BaseUrl` do deploy  
**Sessões persistentes (FASE5)**: ✅ com Postgres, as sessões ficam no banco (deploy e várias instâncias não derrubam o login); trocar a senha ou excluir a conta encerra todas  
**Links abrem o app (FASE13, app)**: 🔄 App Links e Universal Links pelo domínio de `APP_LINK_HOST`; o CD configura Android e iOS e gera o site com os arquivos de associação (artefato `arah-app-web`); falta criar as variáveis, publicar o site e conferir no aparelho ([guia](./ops/APP_LINKS.md))  
**Recuperação de senha (FASE13, app + API)**: ✅ "Esqueci minha senha" no login envia um link assinado, que vale uma vez e vence em `Auth__PasswordReset__TokenTtlMinutes` (padrão 60); a tela "Nova senha" troca a senha e encerra as sessões abertas  
**Gestão financeira do território (FASE55, app + API)**: ✅ a curadoria nomeia moradores (até `TerritoryFinance__MaxManagers`) que veem saldo, receitas, despesas e repasses do território e ajustam os repasses, sem depender do administrador do sistema  
**Segurança do mercado (FASE55)**: ✅ transações só para comprador, loja ou administrador; estorno devolve o dinheiro no provedor antes do ledger; desligar 2FA exige código; consolidado de repasses só para administrador  
**Dinheiro sem corrida (FASE55)**: ✅ um estorno por cobrança de cada vez (mercado e bem-estar), repasse e estorno do mesmo pedido nunca juntos, pagamento que chega com o pedido já cancelado é devolvido em vez de sobrescrever o cancelamento  
**Pagamentos reais (FASE6/7, API)**: 🔄 provedor desacoplado (`IPaymentProvider`) com o Asaas como primeira implementação: cobrança Pix e cartão do checkout do mercado e webhook. Liga com `Payments:Provider=asaas` e as chaves no deploy ([guia](./ops/PAGAMENTOS_PROVEDOR.md)). "Receber pelo Arah" (conta de recebimento com CPF/CNPJ e chave Pix; repasses só para conta ativa) pronto, com a subconta do Asaas pendente. Split, hospedagem e compra coletiva com pagamento vêm a seguir  
**Hospedagem (FASE18, app + API)**: 🔄 1ª entrega — moradores anunciam casa, quarto, cama ou camping com preço por noite; membros pedem estadia em três passos; quem hospeda aceita ou recusa; noites aceitas nunca se cruzam; avisos para os dois lados; taxa de limpeza, reserva automática, instruções de chegada privadas e check-in/check-out pelo app; reservas ao mesmo tempo cobertas em teste; quem hospeda bloqueia e libera períodos na agenda; escolha pelo mapa, com preço no lugar e busca na área que está na tela; busca por datas e pessoas; comodidades com filtro; salvar para ver depois; avaliações de quem se hospedou; preço por noite menor para semana e mês; regras para a reserva automática (noites, antecedência e identidade verificada; falta por valor), que valem mesmo se mudarem no meio de um pedido; quem hospeda marca o ponto e o tamanho da região aproximada, e o ponto exato só aparece para quem tem a estadia aceita. Pagamento combinado direto com quem hospeda até o provedor ser configurado  
**Compra coletiva (FASE17, app + API)**: 🔄 1ª entrega — rodada com meta, faixas de preço por quantidade e prazo (só moradores organizam); membros entram com a quantidade; quem organizou vê quem entrou, fecha (todos avisados com o preço) ou cancela. Pagamento em reais combinado com quem organiza; moeda territorial entra depois como opção. A compra pode se repetir: ao fechar, a próxima rodada abre com as mesmas condições, e quem entrou vota no que vem nela. Quem organiza diz onde e quando retirar, só ele e quem entrou veem, e com a compra fechada dá para pedir a entrega a um vizinho. As lojas que marcam "produzo aqui" aparecem em Produtores do território, e a compra pode ser de um produto delas  
**Demandas e ofertas (FASE19, app + API)**: 🔄 1ª entrega — pedir ao território (só moradores), ofertas dos vizinhos (só quem pediu e quem ofereceu veem), escolher, recusar, desistir, cancelar, concluir e conversar por mensagem; avisos; ofertas dos vizinhos ("ofereço") com interessados e filtros Tudo/Demandas/Ofertas; prazo opcional no pedido e filtros por categoria, valor e prazo; contraproposta de valor e prazo dentro da oferta; até 3 fotos na oferta. Pagamento com escrow fica para depois  
**Fotos e vídeos (FASE10, app + API)**: ✅ pedidos, ofertas, hospedagens e compras coletivas com até 10 fotos e 1 vídeo (capa, carrossel, tela cheia, editar depois). Em produção, falta configurar o armazenamento em nuvem (S3 ou Azure Blob)  
**Trocas comunitárias (FASE20, app + API)**: 🔄 1ª entrega — publicar o que dá e o que quer (sem dinheiro), vizinhos propõem, quem publicou escolhe e conversa; usa o fluxo das Demandas. Quem publicou vê as trocas que combinam com a sua. Um evento pode ser feira de trocas, com o que cada pessoa vai levar. Moeda territorial e gamificação ficam para depois  
**Entregas entre vizinhos (FASE21, app + API)**: 🔄 1ª entrega — entregadores do território (veículo e disponibilidade), pedir entrega, aceitar (um só), retirar, entregar, desistir, cancelar e avisos; aceites ao mesmo tempo cobertos em teste; pagamento combinado entre os dois. O entregador pode mostrar onde está a quem pediu, durante a corrida. Rotas e pagamento pelo app ficam para depois  
**KYC comercial (FASE62.a, app + API)**: ✅ cadastro fiscal da loja (CPF ou CNPJ com dígitos, razão social, município IBGE, regime e CNAE) em Minha loja; com o pacote fiscal ativo no território, a loja só publica, liga pagamentos e recebe pedido pago depois da conferência da administração (aprova ou recusa com motivo). Dados só da dona; entram na exportação LGPD e saem com a exclusão da conta. NFS-e (62.b) e guarda fiscal (62.c) pendentes  
**Carteira territorial (FASE22, app + API)**: 🔄 1ª entrega — carteira de cada membro na moeda do território, créditos comunitários da curadoria (motivo, teto mensal, lista pública), envios entre vizinhos (saldo, chave repetida não envia de novo), Receber por QR/link e avisos. Nome, símbolo, teto, máximos e atalhos ajustáveis pela curadoria (padrões no deploy, `CommunityWallet__*`). Caixa comum na API e no app (2026-12-30): membros contribuem e a curadoria usa para apoiar alguém, com tudo à vista. Histórico das regras da moeda na API e no app (2026-12-30). Comprar com reais, estornos e mint automático ficam para depois  
**Bem-estar (FASE51, app + API)**: ✅ entregue — espaços com agenda e pedidos de outros profissionais (aceitar/recusar), serviços com preço, vagas, público e forma de pagamento, horários que se repetem toda semana, agendar com vaga guardada até o Pix, reembolsos, recebimentos com divisão da cobrança, avaliações, fotos e LGPD (exportação e exclusão). Regras no deploy (`Wellness__*`). Pagamento simulado até o Asaas  
**Métricas (app)**: ✅ membros, novos membros, posts, eventos e vendas dos últimos 30 dias (sem o gráfico semanal: a API não tem série por dia)  
**Gestão (UX)**: 🔄 curadoria no visual do `ManageScreen` (cabeçalho, números, fila, votação)  
**Minha loja (UX)**: 🔄 convite para abrir e painel da loja no visual do `StoreScreen`; vendas e perguntas recebidas  
**Governança (UX)**: 🔄 votações no visual do `ElectionsScreen` do handoff, com resultado nas opções e eleições com candidatos moradores  
**Mapa (UX)**: 🔄 mapa interativo escuro no estilo do `MapCanvas` do handoff; mapa colaborativo (sugerir lugar e confirmar que existe)  
**Conversa e conta (UX onda 3)**: 🔄 detalhe do post com comentários na tela, chat em balões, caixa de entrada de DMs em páginas, Salvos (no servidor, iguais em qualquer aparelho) e Configurações  
**Telas secundárias (UX onda 1)**: 🔄 fundo do tema, cabeçalho de voltar do handoff, textos e estados vazios; ondas 2 (telas principais) e 3 (funcionalidades que faltam) pendentes
**Lembrete de evento (API)**: ✅ código — lembrete de 24 h enviado uma vez só; falha de envio é tentada de novo sem repetir para quem já recebeu (TE-25.8)  
**Capacidade hídrica**: 💧 **Corpos d'água curáveis** — [CORPOS_DAGUA_TERRITORIO](./backlog-api/CORPOS_DAGUA_TERRITORIO.md); ponte WA-E1…E4 ✅; **WA-N1** NaturalAsset ponto (FASE24.0a)  
**Tarefas periódicas por agendador (FASE54, API)**: ✅ código — `BackgroundJobs:Mode=Scheduled` + `POST /api/v1/internal/jobs/run` para hospedar a API escalando a zero (TE-25.4)  
**Fases em Andamento**: FASE54 (ops), FASE55 (backend), FASE62 (62.0)
**Fases Complementares**: 1 (Fase 14.5)  
**Fases Pendentes**: [Calcular: Total - Completas - Complementares - Fase 17]

- 🔴 **FASE54** — configuração humana do piloto (variáveis do deploy, armazenamento, Firebase, domínio).
- 🔴 **FASE55** — monetização: Asaas pronto e simulado até as chaves entrarem no deploy; subcontas de quem recebe.
- 🔴 **FASE62.b–c** — conformidade fiscal depois do KYC comercial (62.0 e 62.a ✅).
- 🟢 **Trilha TI** — Inteligência Territorial: TI-0 (docs e contratos) ✅, TI-1 ✅ (com TI-701, contrato do provedor), TI-2 (fila da curadoria e política por território) ✅ e TI-3 (alerta publicado com fonte, cenário de demonstração) ✅ — MVP completo.
- 🟢 **Site público** — novo site estático em `site/` publicado pelo GitHub Pages (spec `site-institucional`); DevPortal e wiki descontinuados como site. Inclui página de soberania da atenção, com princípios de privacidade e fontes públicas; não altera o comportamento do app.
- 🟢 **Redesign território vivo** — proposta e protótipo comparativo em `design/redesign-territorio-vivo/`; alternativa B aprovada (ADR-026), implementação em ondas.


- 🟡 **FASE63** — Projetos do território (redesign B, ADR-026): spec ativa (D1–D5 confirmadas); onda 1 (backend núcleo + BFF) e onda 2 (app: lista, detalhe, oferecer, propor, Meu Território) entregues, com fotos, cartão no feed, camada no mapa e LGPD (exportação e exclusão de conta).
- 🟡 **FASE64** — Insights do Território: 1ª entrega reconciliada com os projetos da main (API, BFF, app `/insights`); regras com dispensa por pessoa e ligar/desligar pela curadoria.
- 🟡 **FASE65** — Cooperação: modo (vender, compartilhar, emprestar, doar, bem comum) e condições das ofertas; dias e horários das ofertas de serviço, que preenchem o "quando" de quem tem interesse; projeto avisa quem oferece o que ele precisa.
- 🟡 **FASE66** — Modelo econômico (ADR-027, aceita): plataforma 4% garantida + território 0–10% (padrão 3%), parceiro local no lugar do implementador. Onda 1 entregue em 2026-12-23 (duas camadas, padrões, fim do implementador); ondas 2 e 3 pendentes. Antes de dinheiro real: D2 CNPJ, D3 guarda do fundo.
- 🟡 **FASE67** — Melhorias para as personas: onda 1 (confiança) entregue em 2026-12-26 — alertas oficiais iguais no feed, em Alertas e em Meu Território, aviso curto no feed, notificação em risco alto, textos coerentes e votação que diz quem vê o voto. Onda 2 (gente): convite e links, busca de lugares, Criar, foto de produto e página pública do projeto entregues; falta a vitrine com gente e lojas reais. Onda 3 (vínculo): faixa Hoje, mapa agrupado, boas-vindas, aviso de pedido que combina e evolução mensal entregues; faltam votação com resumo, letra e tema claro, e números para quem vende. Números do mês para quem vende ou hospeda (MP-20) em Minha loja e em Hospedagem.
- 🔄 **Funções da comunidade** — próximas entregas de compra coletiva, hospedagem, demandas, trocas, entregas e carteira (pagamento pelo app, matching, rotas).

## O que está no app hoje

### Conta, login e segurança

- **Login social seguro (API + app)**: ✅ código — `auth/social` confere o ID token do Firebase; sem projeto configurado, desligado em produção
- **Sessões persistentes (FASE5)**: ✅ com Postgres, as sessões ficam no banco (deploy e várias instâncias não derrubam o login); trocar a senha ou excluir a conta encerra todas
- **Recuperação de senha (FASE13, app + API)**: ✅ "Esqueci minha senha" no login envia um link assinado, que vale uma vez e vence em `Auth__PasswordReset__TokenTtlMinutes` (padrão 60); a tela "Nova senha" troca a senha e encerra as sessões abertas
- **Termos, LGPD e segurança (app)**: ✅ aceite de termos/privacidade antes do app, leitura em Configurações, exportar dados, excluir conta, denunciar post/pessoa/conteúdo das funções da comunidade (com o que e o porquê na fila da curadoria) e bloquear (jornadas `terms`, `privacy`, `reports`, `blocks` no BFF). Excluir conta apaga a conta de recebimento, encerra o que estava em andamento nas funções da comunidade, no mercado (lojas, produtos, pedidos não pagos) e nos eventos, apaga a foto e revoga o login; com vendas esperando repasse, pede para concluir antes. A exportação inclui tudo (comunidade, mensagens, mercado, mapa, arquivos, assinaturas); limites de uso por pessoa

### Território e governança

- **Fundação de territórios (FASE14, app + API)**: 🔄 1ª entrega. A primeira pessoa dentro do contorno funda o território (residência verificada e curadoria provisória até o mínimo de moradores ou o prazo, configuráveis). A conferência de residência usa o contorno do IBGE, e há um território por município. Ao fechar, a eleição de curadoria dá a curadoria aos mais votados e encerra a fundação. O território fundado já nasce com avisos, eventos, mercado, fotos e conexões ligados
- **Proposta de território (FASE14, app + API)**: ✅ território desenhado no mapa dentro de um município ativo vai para a fila da curadoria dele (aprovar ou recusar com motivo, quem propôs é avisado); sem território-mãe ativo, a administração decide
- **Residência (app)**: ✅ verificação pela localização ou por comprovante privado (curadoria); pedidos para morar aprovados ou recusados no app (comprovante do pedido privado, só a curadoria vê)
- **Governança (UX)**: 🔄 votações no visual do `ElectionsScreen` do handoff, com resultado nas opções e eleições com candidatos moradores
- **Gestão (UX)**: 🔄 curadoria no visual do `ManageScreen` (cabeçalho, números, fila, votação)
- **Publicação no padrão Instagram, fase 1 (F15-publicacao-carrossel)**: ✅ até 10 fotos em carrossel na criação e no feed, formato 1:1/4:5/1,91:1 pela capa, reordenar e tirar, envio que funciona no navegador, legenda no lugar do título, dois toques para curtir; escolher várias fotos pela galeria do navegador (foto que não abre fica de fora com aviso); post sem título mostra só a legenda, sem repetir o começo; fotos da galeria lidas no app web publicado (CSP com blob:); Mercado desligado explicado na tela
- **Entrada no território (F14-entrada-por-bairro)**: ✅ entrada direta pelo bairro da localização, sem escolher nem aprovar; busca pelo nome sem GPS; primeira pessoa vê que é a primeira
- **Território que já nasce com mapa (F14-semeadura-dados-abertos)**: 🔄 1ª entrega — fontes de dados abertos por território (ligadas por padrão, frequência própria, Gestão → Fontes de dados); OpenStreetMap semeia o mapa com sugestões; alertas do INMET e focos do INPE aparecem para todos no feed e no mapa; demais fontes "em breve"; pins com cor por tipo e detalhes do lugar ao tocar (foto pública do Wikimedia com crédito, descrição, endereço, telefone, site, horário); mapa abre no território também por link direto; folha do pin com o tipo do lugar
- **Auditoria de segurança, parte 1 (SEC-auditoria-2026-12)**: ✅ curadoria restrita ao próprio território; curadoria provisória sem poderes sobre outras pessoas; criação de território com login e limites; rotas internas só para administração
- **Validação da curadoria (app + API)**: ✅ lugares sugeridos e alertas pendentes aprovados ou recusados na Gestão; lugar validado fica visível a visitantes
- **Auditoria de segurança, parte 2 (SEC-auditoria-2026-12)**: ✅ limites por IP real e por conta no login; 2FA no banco com limite de tentativas; e-mail confirmado para publicar e vender; webhooks fechados sem segredo; sair encerra a sessão no servidor
- **Gestão financeira do território (FASE55, app + API)**: ✅ a curadoria nomeia moradores (até `TerritoryFinance__MaxManagers`) que veem saldo, receitas, despesas e repasses do território e ajustam os repasses, sem depender do administrador do sistema
- **Auditoria de segurança, parte 3 (SEC-auditoria-2026-12)**: ✅ mídia só para quem vê o dono; fotos do chat, de posts só para moradores e de ofertas saem sempre pela API, que confere o login (#720); post aberto pelo link segue as regras do feed; tipo do arquivo conferido pelo conteúdo; app web com cabeçalhos de segurança

### Feed, eventos, mapa e conversas

- **Eventos (app)**: ✅ detalhe com interesse/presença/desistir, quem vai e cancelar para quem criou
- **Lembrete de evento (API)**: ✅ código — lembrete de 24 h enviado uma vez só; falha de envio é tentada de novo sem repetir para quem já recebeu (TE-25.8)
- **Mapa (UX)**: 🔄 mapa interativo escuro no estilo do `MapCanvas` do handoff; mapa colaborativo (sugerir lugar e confirmar que existe)
- **Mensagens diretas (app + API)**: ✅ caixa de entrada, abrir conversa pelo ⋯ de post/comentário, flag por território, bloqueio e quem pode receber; lido ao abrir e ponto de não lida sem bloqueados
- **Perfil de outra pessoa (app)**: ✅ perfil público com números e interesses, mensagem, conexão, denunciar e bloquear; aberto pelo feed, comentários, eventos e menu ⋯
- **Sessão web e alertas oficiais**: ✅ sessão sobrevive a várias abas e a falha passageira de renovação; alerta oficial vencido sai do feed ao abrir; Métricas só com posts no ar
- **Salvos do Mercado (app + API)**: ✅ marcador no produto, aba Mercado de Salvos com loja, preço e disponibilidade
- **Pente fino de telas (app)**: ✅ 58 telas revisadas com servidor fora e território vazio; erro não aparece mais como vazio, mensagens sem termo técnico, termos abertos antes do cadastro, coluna centralizada no computador
- **Conexões (FASE49, app + API)**: ✅ pedidos recebidos, conexões e pedidos enviados com nome; aceitar, recusar, cancelar e desfazer; bloquear encerra a conexão e os pedidos; lista de bloqueados vem da API; busca e sugestões só nos territórios da pessoa e sem bloqueados; "só amigos de amigos" e a visibilidade das conexões no perfil valem de fato
- **Conversa e conta (UX onda 3)**: 🔄 detalhe do post com comentários na tela, chat em balões, caixa de entrada de DMs em páginas, Salvos (no servidor, iguais em qualquer aparelho) e Configurações
- **Notificações (app)**: ✅ marcar todas como lidas, hora relativa e toque que abre o assunto; leitura persiste em Postgres
- **Push (app + API)**: ✅ código pronto — Firebase Cloud Messaging (HTTP v1) no Android e no iOS: todo aviso vai como push, tocar abre o assunto, token real do aparelho (troca de conta passa o token), tokens inválidos desativam o aparelho. Liga com a conta de serviço no deploy e a configuração do app no build ([guia](./ops/PUSH_FIREBASE.md)); web pendente
- **Links abrem o app (FASE13, app)**: 🔄 App Links e Universal Links pelo domínio de `APP_LINK_HOST`; o CD configura Android e iOS e gera o site com os arquivos de associação (artefato `arah-app-web`); falta criar as variáveis, publicar o site e conferir no aparelho ([guia](./ops/APP_LINKS.md))
- **Fotos e vídeos (FASE10, app + API)**: ✅ pedidos, ofertas, hospedagens e compras coletivas com até 10 fotos e 1 vídeo (capa, carrossel, tela cheia, editar depois). Em produção, falta configurar o armazenamento em nuvem (S3 ou Azure Blob)
- **Métricas (app)**: ✅ membros, novos membros, posts, eventos e vendas dos últimos 30 dias (sem o gráfico semanal: a API não tem série por dia)

### Mercado, pagamentos e repasses

- **Mercado (UX)**: 🔄 busca em grade e seletor em blocos do `MarketScreen`; detalhe do produto com avaliações e perguntar ao vendedor (com a resposta da loja)
- **Minha loja (UX)**: 🔄 convite para abrir e painel da loja no visual do `StoreScreen`; vendas e perguntas recebidas
- **Venda confirmada e repasse (FASE55, app + API)**: ✅ a venda entra no repasse depois do prazo para reclamar ou quando quem comprou toca "Recebi o pedido" (Minhas compras); a taxa sai uma vez só, da parte da loja

- **Entrada de loja (FASE55, app + API)**: ✅ jornada de quatro passos para abrir a loja, a partir do zero ou de um lugar do mapa; "esta loja é minha" com confirmação da curadoria e "Loja na Arah" no mapa
- **Vender sem assinatura (FASE55, app + API)**: ✅ receber pelo app só exige o cadastro fiscal; a taxa vale só para venda confirmada, é pública por território (`territories/{id}/market-fees`) e aparece em cada venda
- **Demonstração do Mercado (FASE55, app + API)**: ✅ a administração cria, num território, lojas, produtos, feira e votação fictícios marcados "(demonstração)"
- **Taxa e divisão por território (FASE55/56, app + API)**: ✅ curadoria eleita ou administração muda a taxa e a divisão; vale de agora em diante, com piso para a plataforma
- **Mercado: estoque e e-mails (FASE55)**: ✅ estoque opcional por produto (segura unidades de pedidos não pagos por `Marketplace__CheckoutHoldMinutes`), e-mail de pedido só após o pagamento, links pelo `BaseUrl` do deploy
- **Segurança do mercado (FASE55)**: ✅ transações só para comprador, loja ou administrador; estorno devolve o dinheiro no provedor antes do ledger; desligar 2FA exige código; consolidado de repasses só para administrador
- **Dinheiro sem corrida (FASE55)**: ✅ um estorno por cobrança de cada vez (mercado e bem-estar), repasse e estorno do mesmo pedido nunca juntos, pagamento que chega com o pedido já cancelado é devolvido em vez de sobrescrever o cancelamento
- **Pagamentos reais (FASE6/7, API)**: 🔄 provedor desacoplado (`IPaymentProvider`) com o Asaas como primeira implementação: cobrança Pix e cartão do checkout do mercado e webhook. Liga com `Payments:Provider=asaas` e as chaves no deploy ([guia](./ops/PAGAMENTOS_PROVEDOR.md)). "Receber pelo Arah" (conta de recebimento com CPF/CNPJ e chave Pix; repasses só para conta ativa) pronto, com a subconta do Asaas pendente. Split, hospedagem e compra coletiva com pagamento vêm a seguir
- **KYC comercial (FASE62.a, app + API)**: ✅ cadastro fiscal da loja (CPF ou CNPJ com dígitos, razão social, município IBGE, regime e CNAE) em Minha loja; com o pacote fiscal ativo no território, a loja só publica, liga pagamentos e recebe pedido pago depois da conferência da administração (aprova ou recusa com motivo). Dados só da dona; entram na exportação LGPD e saem com a exclusão da conta. NFS-e (62.b) e guarda fiscal (62.c) pendentes
- **Assinaturas (UX)**: 🔄 planos em cards e "Apoiar o território" do `SubscriptionsScreen`; cupom validado antes de assinar
- **Moeda (UX)**: ✅ valores em reais no formato do idioma (R$ 18,00)

### Funções da comunidade

- **Compra coletiva (FASE17, app + API)**: 🔄 1ª entrega — rodada com meta, faixas de preço por quantidade e prazo (só moradores organizam); membros entram com a quantidade; quem organizou vê quem entrou, fecha (todos avisados com o preço) ou cancela. Pagamento em reais combinado com quem organiza; moeda territorial entra depois como opção. A compra pode se repetir: ao fechar, a próxima rodada abre com as mesmas condições, e quem entrou vota no que vem nela. Quem organiza diz onde e quando retirar, só ele e quem entrou veem, e com a compra fechada dá para pedir a entrega a um vizinho. As lojas que marcam "produzo aqui" aparecem em Produtores do território, e a compra pode ser de um produto delas
- **Hospedagem (FASE18, app + API)**: 🔄 1ª entrega — moradores anunciam casa, quarto, cama ou camping com preço por noite; membros pedem estadia em três passos; quem hospeda aceita ou recusa; noites aceitas nunca se cruzam; avisos para os dois lados; taxa de limpeza, reserva automática, instruções de chegada privadas e check-in/check-out pelo app; reservas ao mesmo tempo cobertas em teste; quem hospeda bloqueia e libera períodos na agenda; escolha pelo mapa, com preço no lugar e busca na área que está na tela; busca por datas e pessoas; comodidades com filtro; salvar para ver depois; avaliações de quem se hospedou; preço por noite menor para semana e mês; regras para a reserva automática (noites, antecedência e identidade verificada; falta por valor), que valem mesmo se mudarem no meio de um pedido; quem hospeda marca o ponto e o tamanho da região aproximada, e o ponto exato só aparece para quem tem a estadia aceita. Pagamento combinado direto com quem hospeda até o provedor ser configurado
- **Demandas e ofertas (FASE19, app + API)**: 🔄 1ª entrega — pedir ao território (só moradores), ofertas dos vizinhos (só quem pediu e quem ofereceu veem), escolher, recusar, desistir, cancelar, concluir e conversar por mensagem; avisos; ofertas dos vizinhos ("ofereço") com interessados e filtros Tudo/Demandas/Ofertas; prazo opcional no pedido e filtros por categoria, valor e prazo; contraproposta de valor e prazo dentro da oferta; até 3 fotos na oferta. Pagamento com escrow fica para depois
- **Trocas comunitárias (FASE20, app + API)**: 🔄 1ª entrega — publicar o que dá e o que quer (sem dinheiro), vizinhos propõem, quem publicou escolhe e conversa; usa o fluxo das Demandas. Quem publicou vê as trocas que combinam com a sua. Um evento pode ser feira de trocas, com o que cada pessoa vai levar. Moeda territorial e gamificação ficam para depois
- **Entregas entre vizinhos (FASE21, app + API)**: 🔄 1ª entrega — entregadores do território (veículo e disponibilidade), pedir entrega, aceitar (um só), retirar, entregar, desistir, cancelar e avisos; aceites ao mesmo tempo cobertos em teste; pagamento combinado entre os dois. O entregador pode mostrar onde está a quem pediu, durante a corrida. Rotas e pagamento pelo app ficam para depois
- **Carteira territorial (FASE22, app + API)**: 🔄 1ª entrega — carteira de cada membro na moeda do território, créditos comunitários da curadoria (motivo, teto mensal, lista pública), envios entre vizinhos (saldo, chave repetida não envia de novo), Receber por QR/link e avisos. Nome, símbolo, teto, máximos e atalhos ajustáveis pela curadoria (padrões no deploy, `CommunityWallet__*`). Caixa comum na API e no app (2026-12-30): membros contribuem e a curadoria usa para apoiar alguém, com tudo à vista. Histórico das regras da moeda na API e no app (2026-12-30). Comprar com reais, estornos e mint automático ficam para depois
- **Bem-estar (FASE51, app + API)**: ✅ entregue — espaços com agenda e pedidos de outros profissionais (aceitar/recusar), serviços com preço, vagas, público e forma de pagamento, horários que se repetem toda semana, agendar com vaga guardada até o Pix, reembolsos, recebimentos com divisão da cobrança, avaliações, fotos e LGPD (exportação e exclusão). Regras no deploy (`Wellness__*`). Pagamento simulado até o Asaas

### App: design e telas

- **Design app**: ✅ Ondas A–I (APP-DS-01..17) — shell, jornadas, checkout PIX, CRUD/foto produtos, saldo vendedor, QR PIX, Em breve
- **Design system do app**: ✅ tokens gerados de `design-system/tokens`, tema, componentes e `ArahPage`; gate contra estilo à mão ([DESIGN_SYSTEM_APP](./frontend/flutter/DESIGN_SYSTEM_APP.md))
- **Login parity mobile**: ✅ CI `0,70%` (limite 1%)
- **Onboarding parity mobile**: ✅ CI `0,46%` (limite 1%); mapa porta o `MapCanvas` do handoff
- **MainShell + Feed parity mobile**: ✅ visualmente no nível do handoff; gate com limite global de 3% + limites por região (top bar, filtros, banner, primeiro post, barra inferior)
- **Abas principais (ADR-026)**: ✅ Feed, Explorar, Criar (folha de intenção), Território (Meu Território: precisa de você, intenções e diretório completo em /services) e Perfil; o feed intercala cartões de eventos, votações, compras coletivas e pedidos/ofertas/trocas do território
- **Telas secundárias (UX onda 1)**: 🔄 fundo do tema, cabeçalho de voltar do handoff, textos e estados vazios; ondas 2 (telas principais) e 3 (funcionalidades que faltam) pendentes
- **Configurações (app)**: ✅ editar perfil com foto, idioma do app (pt/en), privacidade das conexões, LGPD e termos

### Operação e piloto

- **Produção exige banco durável (FASE54, API)**: ✅ código — a API não sobe em `Production` com persistência em memória ou sem connection string (TE-25.1)
- **Mídia em S3 compatível (FASE54)**: ✅ código — GCS/R2/MinIO sem upload em blocos nem ACL por objeto
- **Tarefas periódicas por agendador (FASE54, API)**: ✅ código — `BackgroundJobs:Mode=Scheduled` + `POST /api/v1/internal/jobs/run` para hospedar a API escalando a zero (TE-25.4)
- **APK do piloto (CD)**: ✅ `ARAH_BFF_BASE_URL` no build Android/iOS
- **Piloto gratuito no GCP (FASE54)**: 🔄 implantado no projeto `arah-piloto` (us-east1) pelo `bootstrap.sh`; API e BFF saudáveis, tarefas pelo agendador (TE-25.3)
- **Versão web no Firebase Hosting (FASE54)**: 🔄 script `deploy-web-hosting.py` e build web apontando para o BFF do piloto; publicação real em `arah-piloto.web.app` pendente de verificação
- **Mapa com pontos no Postgres**: 🔄 migração cria `post_geo_anchors` e `post_assets` (o mapa dava 500); verificação no piloto após o deploy
- **Mapa do território**: 🔄 abre no território, sugestão dentro do contorno e visível para quem sugeriu; verificação no piloto após o deploy
- **Cache do BFF após escrita**: 🔄 escrita aceita invalida o cache de leituras (antes o registro novo sumia por até 90 s); verificação no piloto após o deploy
- **Avisos de conexão**: 🔄 pedido e aceite enfileiram o aviso antes do commit (antes se perdiam no Postgres); verificação no piloto após o deploy
- **Busca do marketplace**: 🔄 lojas e itens consultados em sequência (antes 409 no Postgres por consultas paralelas no mesmo DbContext); verificação no piloto após o deploy
- **Permissão negada sem logout**: 🔄 403 em vez de 401 nas verificações de permissão (o app deslogava o visitante); verificação no piloto após o deploy
- **Avisos na caixa de entrada**: 🔄 outbox grava pela unidade de trabalho (antes os avisos se perdiam no Postgres); verificação no piloto após o deploy
- **Votações abrem para votar**: 🔄 abrem na criação (ou no início marcado); antes ficavam em rascunho sem caminho para abrir; verificação no piloto após o deploy
- **Sessão do app**: 🔄 401 renova o acesso e repete o pedido (antes deslogava após 1 h); verificação no piloto após o deploy
- **Loja do morador no marketplace**: 🔄 abrir a própria loja faz o opt-in (antes nenhum morador conseguia); verificação no piloto após o deploy
- **Eventos e mapa no Postgres (FASE54)**: 🔄 migração com valor padrão de `RowVersion` (criar evento/ponto no mapa dava 500); verificação no piloto após o deploy
- **Recursos do território no app**: 🔄 tela da curadoria para ligar mercado, chat, conexões etc. (antes só pela API); verificação no piloto após o deploy
- **Teste de fumaça do piloto**: ✅ health, login social protegido, cadastro, foto e exclusão de conta OK em `arah-piloto`
- **Como testar o piloto (README)**: ✅ APK mais recente, instalação no Android, conta e feedback

## Fases (numeração atual)

| Fase | Nome | Status | Documentação |
|------|------|--------|--------------|
| 1–8 | Fundação: segurança, qualidade, performance, observabilidade, segurança avançada, pagamentos, payout e mídia | ✅ Completo | [FASE1](./backlog-api/FASE1.md) … [FASE8](./backlog-api/FASE8.md) |
| 9 | Perfil de usuário | ✅ Completo | [FASE9.md](./backlog-api/FASE9.md) |
| 10 | Mídias em conteúdo (fotos e vídeos) | ✅ Completo · armazenamento em nuvem é configuração do deploy | [FASE10.md](./backlog-api/FASE10.md) |
| 11 | Edição, gestão e estatísticas | ✅ Completo | [FASE11.md](./backlog-api/FASE11.md) |
| 12 | Otimizações finais | ✅ Completo | [FASE12.md](./backlog-api/FASE12.md) |
| 13 | E-mails, recuperação de senha e links | ✅ Completo · App Links dependem do deploy | [FASE13.md](./backlog-api/FASE13.md) |
| 14 | Governança comunitária e fundação de territórios | ✅ Completo · fundação em 1ª entrega | [FASE14.md](./backlog-api/FASE14.md) |
| 14.5 | Itens faltantes das fases 1–14 | 🟡 Parcial (testes e documentação) | [FASE14_5.md](./backlog-api/FASE14_5.md) |
| 15 | Assinaturas | ✅ Completo · Mercado Pago simulado | [FASE15.md](./backlog-api/FASE15.md) |
| 16 | Finalização das fases 1–15 | ✅ Completo | [FASE16.md](./backlog-api/FASE16.md) |
| 17 | Compra coletiva | 🔄 1ª entrega | [FASE17.md](./backlog-api/FASE17.md) |
| BFF | Backend for Frontend de jornadas | 🔄 Em uso por todas as telas do app; OAuth2 para apps externos pendente | [FASE17_BFF.md](./backlog-api/FASE17_BFF.md) |
| 18 | Hospedagem | 🔄 1ª entrega | [FASE18.md](./backlog-api/FASE18.md) |
| 19 | Demandas e ofertas | 🔄 1ª entrega | [FASE19.md](./backlog-api/FASE19.md) |
| 20 | Trocas comunitárias | 🔄 1ª entrega | [FASE20.md](./backlog-api/FASE20.md) |
| 21 | Entregas entre vizinhos | 🔄 1ª entrega | [FASE21.md](./backlog-api/FASE21.md) |
| 22 | Moeda territorial (carteira) | 🔄 1ª entrega | [FASE22.md](./backlog-api/FASE22.md) |
| 23 | Inteligência artificial | ⏳ Pendente | [FASE23.md](./backlog-api/FASE23.md) |
| 24 | Saúde territorial | ⏳ Pendente · 24.0 corpos d'água em andamento | [FASE24.md](./backlog-api/FASE24.md) |
| 25 | Painel de métricas comunitárias | 🔄 Métricas de 30 dias no app; painel completo pendente | [FASE25.md](./backlog-api/FASE25.md) |
| 26 | Hub de serviços digitais | ⏳ Pendente | [FASE26.md](./backlog-api/FASE26.md) |
| 27 | Chat com IA e consumo consciente | ⏳ Pendente | [FASE27.md](./backlog-api/FASE27.md) |
| 28 | Negociação territorial | ⏳ Pendente | [FASE28.md](./backlog-api/FASE28.md) |
| 30 | Mobile avançado | ⏳ Pendente · push e links já entregues em outras fases | [FASE30.md](./backlog-api/FASE30.md) |
| 31 | Avaliação de blockchain | ⏳ Pendente | [FASE31.md](./backlog-api/FASE31.md) |
| 42 | Gamificação | ⏳ Pendente | [FASE42.md](./backlog-api/FASE42.md) |
| 43 | Arquitetura modular e deploy dual | ⏳ Pendente | [FASE43.md](./backlog-api/FASE43.md) |
| 44 | Integrações externas | ⏳ Pendente | [FASE44.md](./backlog-api/FASE44.md) |
| 48 | Banco de sementes e mudas | ⏳ Pendente | [FASE48.md](./backlog-api/FASE48.md) |
| 50 | Babás | ⏳ Pendente | [FASE50.md](./backlog-api/FASE50.md) |
| 51 | Bem-estar (espaços, profissionais e agenda) | ✅ Entregue | [FASE51.md](./backlog-api/FASE51.md) |
| 52 | Fundação técnica e CI/CD | ✅ Completo | [FASE52.md](./backlog-api/FASE52.md) · [spec](./specs/phases/FASE52-cicd.spec.yaml) |
| 53 | Arah Core | ✅ Completo | [FASE53.md](./backlog-api/FASE53.md) · [spec](./specs/phases/FASE53-arah-core.spec.yaml) |
| 54 | IaC e 1ª instância (piloto) | 🟡 Código pronto; configuração do deploy pendente | [FASE54.md](./backlog-api/FASE54.md) · [config](./ops/PILOT_STAGING_CONFIG_TODO.md) |
| 55 | Monetização (cobrança, carteira, divisão e repasses) | 🟡 Em progresso: mercado, estorno, estoque e repasses prontos; provedor real desligado | [FASE55.md](./backlog-api/FASE55.md) · [spec](./specs/phases/FASE55-monetization.spec.yaml) |
| 56 | Transparência e taxas | ⏳ Pendente | [FASE56.md](./backlog-api/FASE56.md) |
| 57 | Cockpit do implementador | ⏳ Pendente | [FASE57.md](./backlog-api/FASE57.md) |
| 58 | Operação multi-instância | ⏳ Pendente · sessões e travas já valem entre instâncias | [FASE58.md](./backlog-api/FASE58.md) |
| 59 | Federação | ⏳ Pendente | [FASE59.md](./backlog-api/FASE59.md) |
| 60 | App do implementador | ⏳ Pendente | [FASE60.md](./backlog-api/FASE60.md) |
| 61 | Capital territorial | ⏳ Pendente | [FASE61.md](./backlog-api/FASE61.md) |
| 62 | Conformidade fiscal e KYC comercial (BR) | 🟡 62.0 e 62.a ✅ · 62.b–c pendentes | [FASE62.md](./backlog-api/FASE62.md) · [spec](./specs/phases/FASE62-fiscal-kyc-br.spec.yaml) |
| 66 | Modelo econômico em duas camadas e parceiro local | 🟡 Onda 1 entregue; onda 2 completa, menos a vitrine real; onda 3 em andamento (ADR-027) | [FASE66.md](./backlog-api/FASE66.md) · [spec](./specs/features/F66-modelo-economico.spec.yaml) |
| 67 | Melhorias para as personas | 🟡 Onda 1 entregue; onda 2 completa, menos a vitrine real; onda 3 em andamento | [FASE67.md](./backlog-api/FASE67.md) · [spec](./specs/features/F67-melhorias-personas.spec.yaml) |

A antiga Fase 29 (Banco de Sementes) é hoje a [Fase 48](./backlog-api/FASE48.md). As fases 32–41, 45–47 e 49 são conceituais ([FASES_31_44_CONCEITUAIS](./FASES_31_44_CONCEITUAIS.md)). O roadmap de 2025 usava outra numeração; o mapeamento antigo está no [arquivo](./_archive/analyses/MAPEAMENTO_FASES_ATUALIZADO.md).

## Trilhas e capacidades transversais

- **Capacidade hídrica**: 💧 **Corpos d'água curáveis** — [CORPOS_DAGUA_TERRITORIO](./backlog-api/CORPOS_DAGUA_TERRITORIO.md); ponte WA-E1…E4 ✅; **WA-N1** NaturalAsset ponto (FASE24.0a)

### 🟢 Trilha TI — Inteligência Territorial (World Monitor) ⭐ NOVO 2026-07

Trilha **transversal** (não substitui numeração FASE*). Âncoras: FASE23, FASE24, FASE44; TI-7 após FASE53.

| ID | Nome | Prioridade | Status | Documentação |
|----|------|------------|--------|--------------|
| TI-0 | Pesquisa e contratos | 🔴 P0 | 🟡 Docs/contratos ✅ · jurídico pending | [TI0.md](./backlog-api/TI0.md) |
| TI-1 | Fundação + adapter WM | 🔴 P0 | ✅ ingestão, dedup, cota, emergência, adapter (fixtures/REST), flag por território, contrato e quebra de formato (TI-701) | [TI1.md](./backlog-api/TI1.md) · specs TI-101/102/103 |
| TI-2 | Intelligence Inbox | 🔴 P0 | ✅ correlação, nota em parcelas, fila SignalReview, decisão (409 na 2ª), varredura, política por território · specs TI-201/202 (ajuste visual 19/12, sem mudança de status) | [TI2.md](./backlog-api/TI2.md) · [spec](./specs/features/TI-201-signal-review.spec.yaml) |
| TI-3 | Publicação territorial | 🔴 P0 | ✅ alerta no feed/mapa com fonte, notificação por preferência, linha do tempo, encerramento · spec TI-301 | [TI3.md](./backlog-api/TI3.md) |
| TI-4 | Participação comunitária | 🟡 P1 | ⏳ Pendente | [TI4.md](./backlog-api/TI4.md) |
| TI-5 | Governança e ação | 🟡 P1 | ⏳ Pendente | [TI5.md](./backlog-api/TI5.md) |
| TI-6 | Aprendizado / memória | 🟡 P1 | ⏳ Pendente | [TI6.md](./backlog-api/TI6.md) |
| TI-7 | Federação de sinais | 🟢 P2 | ⏳ Pendente | [TI7.md](./backlog-api/TI7.md) |

**Realinhamento**: [REALINHAMENTO_INTELIGENCIA_TERRITORIAL.md](./backlog-api/REALINHAMENTO_INTELIGENCIA_TERRITORIAL.md) · **Handoff**: [inteligencia-territorial/](./handoff/inteligencia-territorial/)

### 💧 Corpos d'água do território (rios, córregos, nascentes, fontes) ⭐ NOVO 2026-08

Capacidade de domínio (não é trilha `kind: track` nem nova FASE*): rios, córregos, nascentes e fontes como **entidades curáveis** escopadas por território. Âncora de implementação: **FASE24.0**.

| Artefato | Papel |
|----------|--------|
| [CORPOS_DAGUA_TERRITORIO.md](./backlog-api/CORPOS_DAGUA_TERRITORIO.md) | Realinhamento + backlog WA-E* / 24.0 · WA-E1…E4 ✅ · **WA-N1 ponto** · AC-WA-1/2 parciais · AC-WA-6 covered · AC-WA-3…5 deferidos |
| [FASE24.md](./backlog-api/FASE24.md) §24.0 | Fundação NaturalAsset hídrico · WA-N1 ponto em revisão ([PR #466](https://github.com/sraphaz/arah/pull/466)) · AC-WA-1/2 parciais (ponto) · AC-WA-6 covered · AC-WA-3…5 deferidos |
| [water-bodies-curation.spec.yaml](./specs/features/water-bodies-curation.spec.yaml) | Spec SDD · **Spec-Id:** `water-bodies-curation` · WA-N1: AC-WA-6 covered; AC-WA-1/2 parciais (ponto); AC-WA-3…5 deferidos (curso/sensibilidade/refs) |

**Dono consultivo**: `mapa-lugares`.

## O que falta para ir ao ar

Nada abaixo é código: são contas, chaves e variáveis do deploy (segredos só como variáveis de ambiente, nunca no repositório).

- **Pagamentos (Asaas)**: chave de API e token do webhook no deploy ([guia](./ops/PAGAMENTOS_PROVEDOR.md)); subcontas de quem recebe.
- **Push (Firebase)**: projeto, apps Android/iOS, variáveis do repositório e conta de serviço no deploy ([guia](./ops/PUSH_FIREBASE.md)).
- **Armazenamento de mídia**: S3, GCS, R2 ou Azure Blob no deploy (`MediaStorage__*`).
- **Endereço do app e links**: `BaseUrl` no deploy; `APP_LINK_HOST` e dados de assinatura no repositório; publicar o site com `.well-known` ([guia](./ops/APP_LINKS.md)).
- **Piloto**: checklist completo em [ops/PILOT_STAGING_CONFIG_TODO.md](./ops/PILOT_STAGING_CONFIG_TODO.md).

## Referências

- [Backlog da API](./backlog-api/README.md) — todas as fases e trilhas
- [Roadmap](./product/02_ROADMAP.md) · [Backlog de produto](./product/03_BACKLOG.md)
- [Matriz API × BFF × App](./FEATURE_MATRIX_API_BFF_APP.md)
- [Changelog](./CHANGELOG.md)
- [Handoff de design](./handoff/README.md) · [Análise fiscal BR](./compliance/ANALISE_FISCAL_BR.md)
