# Status das Fases - Backlog API

**Última Atualização**: 2026-12-05  
**Expansão territorial (proposta, sem mudança de status)**: [handoff](./handoff/territorial-expansion/README.md), [backlog TE-00…24](./handoff/territorial-expansion/BACKLOG.md), [spec draft](./specs/platform/territorial-expansion.spec.yaml). Auditar Core persistente, isolamento, IaC, ativação e cockpits antes da expansão; preservar F14, F55/62 e épicos existentes.  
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
**Abas principais (UX onda 2)**: 🔄 Explorar, Publicar, Serviços e Perfil montadas com o design system  
**Assinaturas (UX)**: 🔄 planos em cards e "Apoiar o território" do `SubscriptionsScreen`; cupom validado antes de assinar  
**Mercado (UX)**: 🔄 busca em grade e seletor em blocos do `MarketScreen`; detalhe do produto com avaliações e perguntar ao vendedor (com a resposta da loja)  
**Fundação de territórios (FASE14, app + API)**: 🔄 1ª entrega. A primeira pessoa dentro do contorno funda o território (residência verificada e curadoria provisória até o mínimo de moradores ou o prazo, configuráveis). A conferência de residência usa o contorno do IBGE, e há um território por município. Ao fechar, a eleição de curadoria dá a curadoria aos mais votados e encerra a fundação  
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
**Login social seguro (API + app)**: ✅ código — `auth/social` confere o ID token do Firebase; sem projeto configurado, desligado em produção  

**Mídia em S3 compatível (FASE54)**: ✅ código — GCS/R2/MinIO sem upload em blocos nem ACL por objeto  

**APK do piloto (CD)**: ✅ `ARAH_BFF_BASE_URL` no build Android/iOS  

**Piloto gratuito no GCP (FASE54)**: 🔄 implantado no projeto `arah-piloto` (us-east1) pelo `bootstrap.sh`; API e BFF saudáveis, tarefas pelo agendador (TE-25.3)  
**Teste de fumaça do piloto**: ✅ health, login social protegido, cadastro, foto e exclusão de conta OK em `arah-piloto`  

**Como testar o piloto (README)**: ✅ APK mais recente, instalação no Android, conta e feedback  
**Primeiro acesso no app (piloto)**: ✅ permissões de localização/notificação declaradas, lista de territórios sem GPS, voltar funcionando  
**Moeda (UX)**: ✅ valores em reais no formato do idioma (R$ 18,00)  
**Mercado: estoque e e-mails (FASE55)**: ✅ estoque opcional por produto (segura unidades de pedidos não pagos por `Marketplace__CheckoutHoldMinutes`), e-mail de pedido só após o pagamento, links pelo `BaseUrl` do deploy  
**Sessões persistentes (FASE5)**: ✅ com Postgres, as sessões ficam no banco (deploy e várias instâncias não derrubam o login); trocar a senha ou excluir a conta encerra todas  
**Links abrem o app (FASE13, app)**: 🔄 App Links e Universal Links pelo domínio de `APP_LINK_HOST`; o CD configura Android e iOS e gera o site com os arquivos de associação (artefato `arah-app-web`); falta criar as variáveis, publicar o site e conferir no aparelho ([guia](./ops/APP_LINKS.md))  
**Recuperação de senha (FASE13, app + API)**: ✅ "Esqueci minha senha" no login envia um link assinado, que vale uma vez e vence em `Auth__PasswordReset__TokenTtlMinutes` (padrão 60); a tela "Nova senha" troca a senha e encerra as sessões abertas  
**Gestão financeira do território (FASE55, app + API)**: ✅ a curadoria nomeia moradores (até `TerritoryFinance__MaxManagers`) que veem saldo, receitas, despesas e repasses do território e ajustam os repasses, sem depender do administrador do sistema  
**Segurança do mercado (FASE55)**: ✅ transações só para comprador, loja ou administrador; estorno devolve o dinheiro no provedor antes do ledger; desligar 2FA exige código; consolidado de repasses só para administrador  
**Dinheiro sem corrida (FASE55)**: ✅ um estorno por cobrança de cada vez (mercado e bem-estar), repasse e estorno do mesmo pedido nunca juntos, pagamento que chega com o pedido já cancelado é devolvido em vez de sobrescrever o cancelamento  
**Pagamentos reais (FASE6/7, API)**: 🔄 provedor desacoplado (`IPaymentProvider`) com o Asaas como primeira implementação: cobrança Pix e cartão do checkout do mercado e webhook. Liga com `Payments:Provider=asaas` e as chaves no deploy ([guia](./ops/PAGAMENTOS_PROVEDOR.md)). "Receber pelo Arah" (conta de recebimento com CPF/CNPJ e chave Pix; repasses só para conta ativa) pronto, com a subconta do Asaas pendente. Split, hospedagem e compra coletiva com pagamento vêm a seguir  
**Hospedagem (FASE18, app + API)**: 🔄 1ª entrega — moradores anunciam casa, quarto, cama ou camping com preço por noite; membros pedem estadia em três passos; quem hospeda aceita ou recusa; noites aceitas nunca se cruzam; avisos para os dois lados; taxa de limpeza, reserva automática, instruções de chegada privadas e check-in/check-out pelo app; reservas ao mesmo tempo cobertas em teste. Pagamento combinado direto com quem hospeda até o provedor ser configurado  
**Compra coletiva (FASE17, app + API)**: 🔄 1ª entrega — rodada com meta, faixas de preço por quantidade e prazo (só moradores organizam); membros entram com a quantidade; quem organizou vê quem entrou, fecha (todos avisados com o preço) ou cancela. Pagamento em reais combinado com quem organiza; moeda territorial entra depois como opção  
**Demandas e ofertas (FASE19, app + API)**: 🔄 1ª entrega — pedir ao território (só moradores), ofertas dos vizinhos (só quem pediu e quem ofereceu veem), escolher, recusar, desistir, cancelar, concluir e conversar por mensagem; avisos; ofertas dos vizinhos ("ofereço") com interessados e filtros Tudo/Demandas/Ofertas. Pagamento com escrow e negociação dentro da oferta ficam para depois  
**Fotos e vídeos (FASE10, app + API)**: ✅ pedidos, ofertas, hospedagens e compras coletivas com até 10 fotos e 1 vídeo (capa, carrossel, tela cheia, editar depois). Em produção, falta configurar o armazenamento em nuvem (S3 ou Azure Blob)  
**Trocas comunitárias (FASE20, app + API)**: 🔄 1ª entrega — publicar o que dá e o que quer (sem dinheiro), vizinhos propõem, quem publicou escolhe e conversa; usa o fluxo das Demandas. Matching, eventos de troca, moeda territorial e gamificação ficam para depois  
**Entregas entre vizinhos (FASE21, app + API)**: 🔄 1ª entrega — entregadores do território (veículo e disponibilidade), pedir entrega, aceitar (um só), retirar, entregar, desistir, cancelar e avisos; aceites ao mesmo tempo cobertos em teste; pagamento combinado entre os dois. Rotas, rastreamento ao vivo e pagamento pelo app ficam para depois  
**KYC comercial (FASE62.a, app + API)**: ✅ cadastro fiscal da loja (CPF ou CNPJ com dígitos, razão social, município IBGE, regime e CNAE) em Minha loja; com o pacote fiscal ativo no território, a loja só publica, liga pagamentos e recebe pedido pago depois da conferência da administração (aprova ou recusa com motivo). Dados só da dona; entram na exportação LGPD e saem com a exclusão da conta. NFS-e (62.b) e guarda fiscal (62.c) pendentes  
**Carteira territorial (FASE22, app + API)**: 🔄 1ª entrega — carteira de cada membro na moeda do território, créditos comunitários da curadoria (motivo, teto mensal, lista pública), envios entre vizinhos (saldo, chave repetida não envia de novo), Receber por QR/link e avisos. Nome, símbolo, teto, máximos e atalhos ajustáveis pela curadoria (padrões no deploy, `CommunityWallet__*`). Comprar com reais, estornos, fundos e mint automático ficam para depois  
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

---

## 📊 Visão Geral

| Status | Quantidade | Percentual |
|--------|------------|------------|
| ✅ Completo | 16 | 55% |
| ⏳ Pendente | 15 | 45% |
| 🚧 Em Andamento | 2 | 7% |

---

## ✅ Fases Completas (1-16)

## ⏳ Fases Pendentes

### 🟢 Trilha TI — Inteligência Territorial (World Monitor) ⭐ NOVO 2026-07

Trilha **transversal** (não substitui numeração FASE*). Âncoras: FASE23, FASE24, FASE44; TI-7 após FASE53.

| ID | Nome | Prioridade | Status | Documentação |
|----|------|------------|--------|--------------|
| TI-0 | Pesquisa e contratos | 🔴 P0 | 🟡 Docs/contratos ✅ · jurídico pending | [TI0.md](./backlog-api/TI0.md) |
| TI-1 | Fundação + adapter WM | 🔴 P0 | ⏳ Pendente | [TI1.md](./backlog-api/TI1.md) |
| TI-2 | Intelligence Inbox | 🔴 P0 | ⏳ Pendente | [TI2.md](./backlog-api/TI2.md) · [spec](./specs/features/TI-201-signal-review.spec.yaml) |
| TI-3 | Publicação territorial | 🔴 P0 | ⏳ Pendente | [TI3.md](./backlog-api/TI3.md) |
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

### 🔴 Sustentação Operacional (52–61) — PRIORIDADE ATUAL

| Fase | Nome | Prioridade | Onda | Status | Documentação |
|------|------|------------|------|--------|--------------|
| 52 | Fundação Técnica e CI/CD | 🔴 P0 | S0 | ✅ Completo | [FASE52.md](./backlog-api/FASE52.md) · [CI/CD](../ops/CI_CD_PIPELINE.md) |
| 53 | Arah Core | 🔴 P0 | S0 | ✅ Completo | [FASE53.md](./backlog-api/FASE53.md) · [spec](../specs/phases/FASE53-arah-core.spec.yaml) |
| 54 | IaC e 1ª Instância | 🔴 P0 | S0 | 🟡 Config ops pendente | [FASE54.md](./backlog-api/FASE54.md) · [config TODO](../ops/PILOT_STAGING_CONFIG_TODO.md) |
| 55 | Monetização Open-Core | 🔴 P0 | S1 | 🟡 Em progresso (v0 + merchants/wallets/consumption) | [FASE55.md](./backlog-api/FASE55.md) · [spec](../specs/phases/FASE55-monetization.spec.yaml) |
| 56 | Transparência e Taxas | 🔴 P0 | S2 | ⏳ Pendente | [FASE56.md](./backlog-api/FASE56.md) |
| 57 | Cockpit Implementador | 🔴 P0 | S1–S2 | ⏳ Pendente | [FASE57.md](./backlog-api/FASE57.md) |
| 58 | Operação Multi-Instância | 🟡 P1 | S1–S2 | ⏳ Pendente | [FASE58.md](./backlog-api/FASE58.md) |
| 59 | Federação | 🟡 P2→P1 | S3 | ⏳ Pendente | [FASE59.md](./backlog-api/FASE59.md) |
| 60 | App Implementador | 🟡 P1 | S3 | ⏳ Pendente | [FASE60.md](./backlog-api/FASE60.md) |
| 61 | Capital Territorial | 🟢 P2 | S3–S4 | ⏳ Pendente | [FASE61.md](./backlog-api/FASE61.md) |
| 62 | Conformidade fiscal & KYC comercial (BR) | 🔴 P0 (62.0+a) | S1 | 🟡 62.0 API ✅ · 62.a ✅ (KYC comercial) · 62.b–c pendente | [FASE62.md](./backlog-api/FASE62.md) · [spec](./specs/phases/FASE62-fiscal-kyc-br.spec.yaml) · [análise](./compliance/ANALISE_FISCAL_BR.md) · [packs/jornadas](./compliance/PACOTES_FISCAIS_POR_TERRITORIO.md) |

**Handoff**: [docs/handoff/](./handoff/README.md)  
**Análise fiscal BR**: [docs/compliance/ANALISE_FISCAL_BR.md](./compliance/ANALISE_FISCAL_BR.md)

| Fase | Nome | Prioridade | Status | Documentação |
|------|------|------------|--------|--------------|
| 17 | Backend for Frontend (BFF) - Aplicação Externa com OAuth2 | 🟡 ALTA | 🔄 BFF de jornadas em uso pelo app (todas as telas passam por ele); OAuth2 para apps externos pendente | [FASE17_BFF.md](./backlog-api/FASE17_BFF.md) |

---

## ✅ Fases Completas (1-16)

| Fase | Nome | Status | Data de Conclusão | Documentação |
|------|------|--------|-------------------|--------------|
| 1 | Segurança e Fundação Crítica | ✅ Completo | 2025-01 | [FASE1.md](./backlog-api/FASE1.md) |
| 2 | Qualidade de Código | ✅ Completo | 2025-01-15 | [FASE2.md](./backlog-api/FASE2.md) |
| 3 | Performance e Escalabilidade | ✅ Completo | 2025-01-15 | [FASE3.md](./backlog-api/FASE3.md) |
| 4 | Observabilidade | ✅ Completo | 2025-01-15 | [FASE4.md](./backlog-api/FASE4.md) |
| 5 | Segurança Avançada | ✅ Completo | 2025-01-15 | [FASE5.md](./backlog-api/FASE5.md) |
| 6 | Sistema de Pagamentos | ✅ Completo | 2025-01 | [FASE6.md](./backlog-api/FASE6.md) |
| 7 | Sistema de Payout | ✅ Completo | 2025-01 | [FASE7.md](./backlog-api/FASE7.md) |
| 8 | Infraestrutura de Mídia | ✅ Completo | 2025-01-16 | [FASE8.md](./backlog-api/FASE8.md) |
| 9 | Perfil de Usuário Completo | ✅ Completo | 2025-01 | [FASE9.md](./backlog-api/FASE9.md) |
| 10 | Mídias Avançadas | ✅ Completo | 2025-01 | [FASE10.md](./backlog-api/FASE10.md) |
| 11 | Edição e Gestão | ✅ Completo | 2025-01 | [FASE11.md](./backlog-api/FASE11.md) |
| 12 | Otimizações Finais | ✅ Completo | 2025-01 | [FASE12.md](./backlog-api/FASE12.md) |
| 13 | Conector de Emails | ✅ Completo | 2026-01-25 | [FASE13.md](./backlog-api/FASE13.md) |
| 14 | Governança Comunitária | ✅ Completo | 2025-01 | [FASE14.md](./backlog-api/FASE14.md) |
| 15 | Subscriptions & Recurring Payments | ✅ Completo | 2026-01-26 | [FASE15.md](./backlog-api/FASE15.md) |
| 16 | Finalização Completa Fases 1-15 | ✅ Completo | 2026-01-26 | [FASE16.md](./backlog-api/FASE16.md) |
| 17 | Backend for Frontend (BFF) - Aplicação Externa com OAuth2 | 🔄 BFF de jornadas em uso pelo app (todas as telas passam por ele); OAuth2 para apps externos pendente | - | [FASE17_BFF.md](./backlog-api/FASE17_BFF.md) |

> **Numeração antiga.** As tabelas abaixo seguem o roadmap de 2025, com números de fase diferentes dos atuais (por exemplo, Compra coletiva hoje é a FASE17 e Entregas a FASE21). O estado atual de cada função está no topo deste arquivo e em `docs/backlog-api/FASE*.md`.

## 🔄 Fases Complementares (Itens Faltantes)

| Fase | Nome | Prioridade | Status | Dependências |
|------|------|------------|--------|--------------|
| **14.5** | **Itens Faltantes e Complementos Fases 1-14** | 🟡 Importante | ⏳ Pendente | Fases 1-14 (parcialmente implementadas) |

**Nota**: A Fase 1.5 foi consolidada na Fase 14.5 para centralizar todas as pendências. A Fase 16 (anteriormente 14.8) foi completada e consolida todos os gaps restantes das fases 1-15, incluindo Sistema de Políticas de Termos (requisito legal).

---

## 🔴 Fases Críticas - Comunicação e Governança (13-14)

| Fase | Nome | Prioridade | Status | Dependências |
|------|------|------------|--------|--------------|
| 13 | Conector de Emails | 🔴 CRÍTICO | ✅ Completo | Nenhuma |
| 14 | Governança Comunitária | 🔴 CRÍTICO | ✅ Completo | Nenhuma |
| **14.5** | **Governança — Itens Faltantes** | 🟡 Importante | ⏳ Pendente | Fase 14 |

---

## 🟡 Fases Importantes - Otimizações (12, 15)

| Fase | Nome | Prioridade | Status | Dependências | Progresso |
|------|------|------------|--------|--------------|-----------|
| 15 | Subscriptions & Recurring Payments | 🔴 CRÍTICO | ✅ Completo | Fase 6, 7 | 100% |

---

## 🟢 Fases de Diferenciais - Soberania Territorial (16-18)

| Fase | Nome | Prioridade | Status | Dependências |
|------|------|------------|--------|--------------|
| 16 | Entregas Territoriais | 🟢 MÉDIA | 🔄 1ª entrega (hoje FASE21) | Fase 12 |
| 17 | Gamificação Harmoniosa | 🟢 MÉDIA | ⏳ Pendente | Fase 15 |
| 18 | Saúde Territorial | 🟢 MÉDIA | ⏳ Pendente | Fase 17 |

---

## 🟢 Fases de Diferenciais - Economia Local (19-24)

| Fase | Nome | Prioridade | Status | Dependências |
|------|------|------------|--------|--------------|
| 19 | Arquitetura Modular | 🟢 MÉDIA | ⏳ Pendente | Fase 18 |
| 20 | Moeda Territorial | 🟢 MÉDIA | ⏳ Pendente | Fase 19 |
| 21 | Criptomoedas | 🟢 MÉDIA | ⏳ Pendente | Fase 20 |
| 22 | Integrações Externas | 🟢 MÉDIA | ⏳ Pendente | Fase 21 |
| 23 | Compra Coletiva | 🟢 MÉDIA | 🔄 1ª entrega (hoje FASE17) | Fase 22 |
| 24 | Sistema de Trocas | 🟢 MÉDIA | 🔄 1ª entrega (hoje FASE20) | Fase 23 |

---

## 🟢 Fases de Autonomia Digital e Economia Circular (25-28)

| Fase | Nome | Prioridade | Status | Dependências |
|------|------|------------|--------|--------------|
| 25 | Hub de Serviços Digitais | 🟢 MÉDIA | ⏳ Pendente | Fase 1, 9 |
| 26 | Chat com IA e Consumo Consciente | 🟢 MÉDIA | ⏳ Pendente | Fase 25 |
| 27 | Negociação Territorial | 🟢 MÉDIA | ⏳ Pendente | Fase 26 |
| 28 | Banco de Sementes e Mudas | 🟢 MÉDIA | ⏳ Pendente | Fase 27 |

---

## 🟡 Fases Técnicas - Arquitetura e Performance (17)

| Fase | Nome | Prioridade | Status | Dependências |
|------|------|------------|--------|--------------|
| 17 | Backend for Frontend (BFF) - Aplicação Externa com OAuth2 | 🟡 ALTA | 🔄 BFF de jornadas em uso pelo app (todas as telas passam por ele); OAuth2 para apps externos pendente | Fase 1, 4, 6, 8 |

---

## 🟡 Fases de Mobile Avançado (29)

| Fase | Nome | Prioridade | Status | Dependências |
|------|------|------------|--------|--------------|
| 29 | Suporte Mobile Avançado | 🟡 ALTA | ⏳ Pendente | Fase 9, 10 |

---

## 📈 Progresso por Onda Estratégica

### Onda 1: Fundação Crítica (1-8) ✅
- **Status**: 100% Completo (8/8 fases)
- **Valor Entregue**: ~40% do valor total

### Onda 2: MVP Essencial (9-11) 🔴
- **Status**: 0% Completo (0/3 fases)
- **Prioridade**: CRÍTICO
- **Bloqueadores**: Nenhum (dependências completas)

### Onda 3: Comunicação e Governança (13-14) 🔴
- **Status**: 50% Completo (1/2 fases)
- **Prioridade**: CRÍTICO
- **Bloqueadores**: Fase 9

### Onda 4: Otimizações e IA (12, 15) 🟡
- **Status**: 42.5% Completo (0.85/2 fases) - Fase 12 em andamento (85%)
- **Prioridade**: ALTA
- **Bloqueadores**: Fase 11, 14

### Onda 5: Soberania Territorial (16-18) 🟢
- **Status**: 0% Completo (0/3 fases)
- **Prioridade**: MÉDIA
- **Bloqueadores**: Fase 12, 15, 17

### Onda 6: Economia Local (19-24) 🟢
- **Status**: 0% Completo (0/6 fases)
- **Prioridade**: MÉDIA
- **Bloqueadores**: Fase 18, 19, 20, 21, 22, 23

### Onda 7: Autonomia Digital e Economia Circular (25-28) 🟢
- **Status**: 0% Completo (0/4 fases)
- **Prioridade**: MÉDIA
- **Bloqueadores**: Fase 1, 9, 25, 26, 27

### Onda 8: Mobile Avançado (29) 🟡
- **Status**: 0% Completo (0/1 fases)
- **Prioridade**: ALTA
- **Bloqueadores**: Fase 9, 10

---

## 🎯 Próximas Fases Recomendadas

### Sequência Recomendada (Ordem de Prioridade)

1. **Fase 9: Perfil de Usuário Completo** 🔴
   - Dependências: ✅ Fase 1 (completa)
   - Bloqueador para: Fase 10, 11, 13, 25, 29

2. **Fase 10: Mídias em Conteúdo** 🔴
   - Dependências: ✅ Fase 8 (completa)
   - Bloqueador para: Fase 11, 29

3. **Fase 11: Edição e Gestão** 🔴
   - Dependências: Fase 9, 10
   - Bloqueador para: Fase 12

4. **Fase 13: Conector de Emails** 🔴
   - Dependências: Fase 9
   - Bloqueador para: Fase 14

5. **Fase 14: Governança Comunitária** 🔴 ✅ Implementado
   - Dependências: Nenhuma
   - Bloqueador para: Fase 14.5, Fase 15
6. **Fase 14.5: Governança — Itens Faltantes** 🟡
   - Dependências: Fase 14
   - Itens: testes dedicados (feed filtrado, performance, segurança), Swagger, cobertura. Ver [FASE14_5.md](./backlog-api/FASE14_5.md).

---

## 📊 Métricas de Progresso

- **Valor Total Entregue**: ~40% (Ondas 1-2 críticas)
- **Tempo Estimado Restante**: ~170 dias com paralelização
- **Fases Críticas Restantes**: 5 (9, 10, 11, 13, 14)
- **Fases Importantes Restantes**: 3 (12, 15, 29)
- **Fases de Diferenciais Restantes**: 13 (16-28)

---

## 🔗 Referências

- **[Backlog API Completo](./backlog-api/README.md)** - Detalhes completos de todas as 29 fases
- **[Roadmap](./02_ROADMAP.md)** - Planejamento de funcionalidades
- **[Changelog](./CHANGELOG.md)** - Histórico de mudanças

---

**Última Atualização**: 2026-01-28  
**Próxima Revisão**: Após conclusão de cada fase

---

## 📋 Fase 16 - Status Detalhado

**Status**: ✅ **COMPLETA** (~98% - Funcionalidades Críticas: 100%, Testes de Integração: 100%)  
**Documentação**: [FASE16_COMPLETA.md](./backlog-api/FASE16_COMPLETA.md) | [AVALIACAO_COMPLETA_FASES_1_16.md](./backlog-api/AVALIACAO_COMPLETA_FASES_1_16.md)

### ✅ Componentes Completos:
- ✅ Sistema de Políticas de Termos e Critérios de Aceite (100%)
- ✅ Validação Completa de Endpoints (Fases 9, 11, 12, 13) (100%)
- ✅ Cobertura de Testes Fase 15 (93% - 75/81 cenários) ✅
- ✅ Testes de Integração Subscriptions (100% - 9/9 testes passando) ✅
- ✅ Documentação Atualizada (100%)

### ⚠️ Componentes Pendentes (Opcionais - Não Bloqueantes):
- ⏳ Testes de Performance (opcional)
- ⏳ Otimizações Finais baseadas em métricas reais (opcional)
- ⏳ Documentação Operacional (recomendado para produção)
- ⚠️ Verificar endpoints opcionais de analytics (Fase 12)
