# Roadmap Estratégico - Arah
## Planejamento de Desenvolvimento e Evolução da Plataforma

**Versão**: 3.3  
**Data**: 2025-01-20  
**Última Atualização**: 2026-12-05  
**Status**: ✅ Fases 1–16 completas · 🔄 economia local (17–22) em 1ª entrega · ✅ bem-estar (51) · 🔴 **Prioridade: configurar o piloto e ligar a cobrança (FASE54–55, 62)**

---

## 📋 Visão Executiva

O roadmap do Arah apresenta uma estratégia de desenvolvimento progressivo que evolui de um MVP sólido para uma plataforma completa de organização comunitária territorial com governança descentralizada e economia circular tokenizada. O planejamento incorpora padrões de mercado estabelecidos por plataformas líderes, mantendo os valores fundamentais do projeto (território-first, comunidade-first).

**Referência Estratégica**: [Estratégia de Convergência de Mercado](./39_ESTRATEGIA_CONVERGENCIA_MERCADO.md) | [Mapa de Funcionalidades](./38_MAPA_FUNCIONALIDADES_MERCADO.md)

---

## ✅ Estado Atual - Fases Implementadas

### MVP Completo

O MVP do Arah foi concluído com sucesso, estabelecendo uma base técnica robusta e funcionalidades core essenciais para operação de comunidades territoriais.

**Funcionalidades Core Implementadas**:
- ✅ Backend estruturado com Clean Architecture
- ✅ Descoberta e seleção de territórios geográficos
- ✅ Sistema de membership (Visitor/Resident) com verificação de identidade e residência
- ✅ Feed territorial cronológico com georreferenciamento
- ✅ Mapa territorial integrado com pins e entidades
- ✅ Marketplace completo (Stores, Items, Cart, Checkout, Inquiries)
- ✅ Eventos comunitários com georreferenciamento
- ✅ Chat territorial (canais públicos/moradores, grupos, DM)
- ✅ Assets territoriais com geolocalização obrigatória
- ✅ Sistema completo de mídia (upload, armazenamento, processamento)
- ✅ Sistema de moderação (reports, bloqueios, sanções, automações)
- ✅ Notificações in-app confiáveis (Outbox/Inbox pattern)

**Infraestrutura e Qualidade**:
- ✅ Testes automatizados com cobertura >90%
- ✅ CI/CD com builds reprodutíveis
- ✅ Observabilidade completa (Serilog, Prometheus, OpenTelemetry)
- ✅ Segurança avançada (JWT, 2FA, rate limiting, CSRF, sanitização)

### Entregas desde o MVP (até 2026-12)

| Fase | Título | Status |
|------|--------|--------|
| 1–12 | Fundação e MVP essencial | ✅ Completo |
| 13–16 | E-mails, governança, assinaturas e finalização | ✅ Completo (recuperação de senha e eleição de curadoria em 2026-12) |
| 17 | Compra coletiva | 🔄 1ª entrega |
| 18 | Hospedagem | 🔄 1ª entrega |
| 19 | Demandas e ofertas | 🔄 1ª entrega |
| 20 | Trocas comunitárias | 🔄 1ª entrega |
| 21 | Entregas entre vizinhos | 🔄 1ª entrega |
| 22 | Moeda territorial (carteira) | 🔄 1ª entrega |
| 51 | Bem-estar | ✅ Entregue |
| 52–53 | CI/CD e Arah Core | ✅ Completo |
| 54 | Piloto (IaC e 1ª instância) | 🟡 No ar; configuração pendente |
| 55 | Monetização (mercado, estorno, repasses, gestão financeira) | 🟡 Em progresso; provedor real desligado |
| 62 | Fiscal e KYC comercial | 🟡 62.0 e 62.a ✅ |

As 1ªs entregas da economia local funcionam com pagamento combinado entre as pessoas; cobrar pelo app nessas funções entra depois que o provedor de pagamento estiver ligado. Nada foi testado ao vivo além do teste de fumaça do piloto.

**Referências**: [Status das Fases](../STATUS_FASES.md) | [Backlog API Completo](../backlog-api/README.md)

---

## 🗺️ Roadmap Estratégico - Próximas Fases

O roadmap estratégico foi reorganizado com base em análise comparativa de mercado e padrões de investimento, priorizando funcionalidades que elevam o Arah ao nível de plataformas líderes. As fases foram reorganizadas em ondas estratégicas com foco em valor entregue e convergência de mercado.

### ✅ Onda 1: MVP Essencial (Mês 0-3) - COMPLETA

**Objetivo**: Completar funcionalidades essenciais para MVP completo.

| Fase | Título | Prioridade | Duração | Status |
|------|--------|------------|---------|--------|
| **Fase 9** | Perfil de Usuário Completo | 🔴 P0 | 21 dias | ✅ **100%** |
| **Fase 10** | Mídias Avançadas (Vídeos, Áudios) | 🔴 P0 | 25 dias | ✅ **~98%** |
| **Fase 11** | Edição e Gestão | 🟡 P1 | 15 dias | ✅ **100%** |
| **Fase 12** | Otimizações Finais | 🟡 P1 | 28 dias | ✅ **100%** (encerrada) |

**Resultado**: ✅ **MVP completo com todas as funcionalidades essenciais (100%, Fase 12 encerrada)**

---

### 🔴 Onda S: Sustentação Operacional (Semanas 1–24+) — PRIORIDADE ATUAL ⭐ NOVO

**Objetivo**: Sair do código para produção — CI/CD, Core, 1ª instância, monetização, cockpit e go-live piloto.

**Origem**: [Arquitetura C4](../handoff/README.md) · [Realinhamento](../backlog-api/REALINHAMENTO_SUSTENTACAO_OPERACIONAL.md)

| Sub-onda | Fases | Foco | Janela |
|----------|-------|------|--------|
| **S0 — Fundação técnica** | 52–54 | CI/CD, Arah Core, IaC, 1ª instância | semanas 1–8 |
| **S1 — Fundação de receita** | 55, 57 (MVP), 58 | Billing, split, payouts, cockpit núcleo | meses 2–4 |
| **S2 — Transparência** | 56, 57 (completo), 58 | Painel público, taxas, deploy/rollback | meses 3–6 |
| **S3 — Rede** | 59–61 | Federação, app implementador, patrocínios | meses 6–12 |
| **S4 — Capital** | 61 | Fundo territorial, escala regional | 12m+ |

**Marco**: Território-piloto (ex.: Camburi) no ar, comércios assinando, taxa/split visível, repasse liquidado.

**Bloqueador identificado**: a plataforma ainda **não roda em produção** — Onda S precede escala de funcionalidades comunitárias.

---

### ✅ Onda 2: Governança e Sustentabilidade (Fases 13-16) — COMPLETA

**Objetivo**: Base de governança participativa e sustentabilidade financeira (base comunitária).

| Fase | Título | Prioridade | Duração | Status |
|------|--------|------------|---------|--------|
| **Fase 13** | Conector de Envio de Emails | 🔴 P0 | 14 dias | ✅ Completo |
| **Fase 14** | Governança Comunitária e Votação | 🔴 P0 | 21 dias | ✅ Completo |
| **Fase 15** | Subscriptions & Recurring Payments | 🔴 P0 | 45 dias | ✅ Completo · [↗ F55 billing comercial](../backlog-api/FASE55.md) |
| **Fase 16** | Finalização Completa das Fases 1-15 | 🔴 P0 | 20 dias | ✅ Completo |

**Resultado**: ✅ Governança e base de assinaturas implementadas. **Próximo**: monetização open-core (F55) e operação (F52–61).

---

### Onda 3: Economia Local — 1ª entrega feita, próximas entregas 🟡 ALTA

**Objetivo**: aprofundar compra coletiva, hospedagem e demandas/ofertas, já no app numa primeira versão (2026-12-04).

| Fase | Título | Status | Próxima entrega |
|------|--------|--------|-----------------|
| **Fase 17** | Compra Coletiva | 🔄 1ª entrega | Catálogo de produtores, agenda recorrente, votação, pagamento pelo app |
| **Fase 18** | Hospedagem Territorial | 🔄 1ª entrega | Cobrança pela plataforma com liberação no check-in |
| **Fase 19** | Demandas e Ofertas | 🔄 1ª entrega | Pagamento com garantia e negociação na oferta |

**Justificativa**: a parte que depende de cobrança espera o provedor ligado no piloto (Onda S).

---

### Onda 7: Preparação Web3 (Mês 12+) 🟡 ALTA

**Objetivo**: Preparar infraestrutura técnica para integração blockchain quando houver demanda.

| Fase | Título | Prioridade | Duração | Status |
|------|--------|------------|---------|--------|
| **Fase 31** | Avaliação e Escolha de Blockchain | 🟡 P1 | 14 dias | ⏳ Novo ⬇️ **P0→P1** |
| **Fase 32** | Camada de Abstração Blockchain | 🟡 P1 | 30 dias | ⏳ Novo ⬇️ **P0→P1** |
| **Fase 33** | Integração Wallet (WalletConnect) | 🟡 P1 | 30 dias | ⏳ Novo ⬇️ **P0→P1** |
| **Fase 34** | Smart Contracts Básicos | 🟡 P1 | 45 dias | ⏳ Novo ⬇️ **P0→P1** |
| **Fase 35** | Suporte a Criptomoedas | 🟡 P1 | 28 dias | ⏳ Planejado |

**Resultado Esperado**: Base técnica sólida para Web3, permitindo implementação de DAO quando houver demanda real.

**Justificativa**: Adoção brasileira de blockchain ainda é baixa. Web3 pode ser adicionado depois quando houver demanda real, priorizando funcionalidades que geram valor imediato.

**Referência**: [Reavaliação Blockchain Prioridade](../REAVALIACAO_BLOCKCHAIN_PRIORIDADE.md)

---

### Onda 8: DAO e Tokenização (Mês 18+) 🟡 ALTA

**Objetivo**: Implementar DAO completa com tokens on-chain quando houver demanda.

| Fase | Título | Prioridade | Duração | Status |
|------|--------|------------|---------|--------|
| **Fase 36** | Tokens On-chain (ERC-20) | 🟡 P1 | 60 dias | ⏳ Novo ⬇️ **P0→P1** |
| **Fase 37** | Governança Tokenizada | 🟡 P1 | 30 dias | ⏳ Novo ⬇️ **P0→P1** |
| **Fase 38** | Proof of Presence On-chain | 🟡 P1 | 30 dias | ⏳ Novo |

**Resultado Esperado**: DAO completa e competitiva, alinhada com padrões de mercado, quando houver demanda real.

**Justificativa**: Adoção brasileira de blockchain ainda é baixa. DAO pode ser implementada depois quando houver demanda real, priorizando funcionalidades que geram valor imediato.

**Referência**: [Reavaliação Blockchain Prioridade](../REAVALIACAO_BLOCKCHAIN_PRIORIDADE.md)

---

### Onda 4: Economia Local Completa — 1ª entrega feita 🟡 ALTA

| Fase | Título | Status | Próxima entrega |
|------|--------|--------|-----------------|
| **Fase 20** | Trocas Comunitárias | 🔄 1ª entrega | Combinação automática, eventos de troca, complemento em moeda |
| **Fase 21** | Entregas entre Vizinhos | 🔄 1ª entrega | Rotas, rastreio, pagamento pelo app |
| **Fase 22** | Moeda Territorial | 🔄 1ª entrega | Compra com reais, fundos territoriais, emissão por atividade |

### Onda 6: Autonomia Digital (Mês 12-18) 🟡 ALTA

**Objetivo**: Implementar funcionalidades de autonomia digital e serviços.

| Fase | Título | Prioridade | Duração | Status |
|------|--------|------------|---------|--------|
| **Fase 26** | Hub de Serviços Digitais | 🟡 P1 | 21 dias | ⏳ Planejado ⭐ Renumerada (era 25) |
| **Fase 27** | Chat com IA | 🟡 P1 | 14 dias | ⏳ Planejado ⭐ Renumerada (era 26) |
| **Fase 28** | Negociação Territorial | 🟡 P1 | 28 dias | ⏳ Planejado ⭐ Renumerada (era 27) |
| **Fase 30** | Mobile Avançado | 🟡 P1 | 14 dias | ⏳ Planejado ⭐ Renumerada (era 29) |
| **Fase 48** | Banco de Sementes e Mudas | 🟢 P2 | 21 dias | ⏳ Planejado ⭐ Renumerada (era 28, 29) |

**Resultado Esperado**: Economia circular funcional com compras coletivas, hospedagem territorial, trocas, entregas e recursos compartilhados. Autonomia digital com serviços digitais integrados. Moeda territorial implementada após ecossistema robusto de serviços.

**Justificativa do Reposicionamento**: Priorizar serviços (Compra Coletiva, Hospedagem, Trocas, Entregas) que funcionam com pagamentos atuais, criando ecossistema robusto antes de implementar moeda territorial virtual.

**Referência**: [Análise de Inserção de Hospedagem](../ANALISE_INSERCAO_HOSPEDAGEM_ROADMAP.md) | [Proposta de Implementação](../PROPOSTA_IMPLEMENTACAO_HOSPEDAGEM.md) | [Análise de Coesão](../ANALISE_COESAO_FASES_15_FINAL.md) | [Análise Demandas/Ofertas e Reorganização](../ANALISE_DEMANDAS_OFERTAS_REORGANIZACAO.md)

---

### Onda 10: Extensões e Diferenciação (Mês 18+) 🟢 MÉDIA

**Objetivo**: Implementar funcionalidades que diferenciam o Arah no mercado.

| Fase | Título | Prioridade | Duração | Status |
|------|--------|------------|---------|--------|
| **Fase 44** | Integrações Externas | 🟢 P2 | 35 dias | ⏳ Planejado ⭐ Renumerada (era 22) |
| **Fase 45** | Learning Hub | 🟢 P2 | 60 dias | ⏳ Novo |
| **Fase 46** | Rental System | 🟢 P2 | 45 dias | ⏳ Novo |
| **Fase 48** | Banco de Sementes | 🟢 P2 | 21 dias | ⏳ Planejado ⭐ Renumerada (era 28, 29) |

**Resultado Esperado**: Plataforma completa e diferenciada, com funcionalidades avançadas.

**Referência**: [Estratégia de Convergência - Fase 5](./39_ESTRATEGIA_CONVERGENCIA_MERCADO.md#fase-5-diferenciação-mês-12-18)

---

### Onda 5: Conformidade e Soberania (Mês 6-12) 🟡 ALTA

**Objetivo**: Implementar funcionalidades de inteligência artificial, saúde territorial e métricas.

| Fase | Título | Prioridade | Duração | Status |
|------|--------|------------|---------|--------|
| **Fase 23** | Inteligência Artificial | 🟡 P1 | 28 dias | ⏳ Planejado ⭐ Renumerada (era 15) |
| **Fase 24** | Saúde Territorial e Monitoramento | 🟡 P1 | 35 dias | ⏳ Planejado ⭐ Renumerada (era 18) |
| **Fase 25** | Dashboard de Métricas | 🟡 P1 | 14 dias | ⏳ Novo |

**Nota**: Gamificação (Fase 42) foi movida para Onda 9, depois de funcionalidades core.

### Onda 9: Gamificação e Diferenciação (Mês 18+) 🟡 ALTA

**Objetivo**: Implementar gamificação e diferenciação (DEPOIS de funcionalidades core).

| Fase | Título | Prioridade | Duração | Status |
|------|--------|------------|---------|--------|
| **Fase 42** | Gamificação Harmoniosa | 🟡 P1 | 28 dias | ⏳ Planejado ⭐ Renumerada (era 17) |
| **Fase 43** | Arquitetura Modular | 🟡 P1 | 35 dias | ⏳ Planejado ⭐ Renumerada (era 19) |

**Resultado Esperado**: Gamificação implementada DEPOIS de funcionalidades que enriquecem o produto, servindo como incentivo para uso de funcionalidades já implementadas.

**Justificativa**: Gamificação é decoração/incentivo, não funcionalidade core. Deve vir depois de funcionalidades que geram valor real para usuários.

**Referência**: [Análise de Reorganização](../ANALISE_DEMANDAS_OFERTAS_REORGANIZACAO.md)

---

## 📊 Resumo Estratégico

### Priorização Atualizada

**Nota**: As fases estão organizadas em ordem sequencial de prioridade de implementação. O estado atual de cada fase está em [STATUS_FASES](../STATUS_FASES.md).

| Prioridade | Descrição | Timeline | Fases (Ordem Sequencial) |
|------------|-----------|----------|--------------------------|
| 🔴 **P0 - Crítico** | Piloto no ar e cobrança real | agora | 54, 55, 62.b–c |
| 🟡 **P1 - Alta** | Importante, incluindo Web3 quando houver demanda | 0-18 meses | 11-12, 20-30, 31-42 |
| 🟢 **P2 - Média** | Desejável, mas não bloqueante | 12-24 meses | 43-48 |

**Nota**: Blockchain (Fases 16-21) foi reposicionada de P0 para P1 considerando contexto brasileiro. Ver [Reavaliação Blockchain Prioridade](../REAVALIACAO_BLOCKCHAIN_PRIORIDADE.md)

**Referência**: [Mapeamento de Renumeração](../MAPEAMENTO_RENUMERACAO_FASES.md) | [Ordem de Fases por Prioridade](../ORDEM_FASES_POR_PRIORIDADE.md)

### Marcos Críticos

| Marco | Prazo | Funcionalidades | Impacto |
|-------|-------|-----------------|---------|
| **Governança Básica** | ✅ | Votação (Fase 14) + Subscriptions (Fase 15) + eleição de curadoria | Alto |
| **Economia Local** | ✅ 1ª entrega (2026-12) | Compra coletiva, hospedagem, demandas, trocas, entregas, moeda territorial | Crítico |
| **Sustentabilidade** | Mês 6 | Subscriptions (Fase 15) + Ticketing (Fase 39) | Médio-Alto |
| **Web3 Ready** | Mês 12+ | Blockchain (Fases 31-34) + Wallets (Fase 33) | Médio (quando houver demanda) |
| **DAO Completa** | Mês 18+ | Tokens (Fase 36) + Governança Tokenizada (Fase 37) | Médio (quando houver demanda) |
| **Diferenciação** | Mês 18+ | Learning Hub (Fase 46) + Rental System (Fase 47) + IA (Fase 23, 40) | Médio |

---

## 📚 Referências Estratégicas

- **[Estratégia de Convergência de Mercado](./39_ESTRATEGIA_CONVERGENCIA_MERCADO.md)** - Plano estratégico completo de convergência
- **[Mapa de Funcionalidades](./38_MAPA_FUNCIONALIDADES_MERCADO.md)** - Mapeamento completo de funcionalidades vs. mercado
- **[Backlog API Completo](../backlog-api/README.md)** - Detalhes completos de todas as fases
- **[Status das Fases](../STATUS_FASES.md)** - Status detalhado de implementação

---

**Última Atualização**: 2026-01-25  
**Versão**: 3.2 - Numeração Coerente  
**Status**: ✅ MVP Completo | 📊 Estratégia Atualizada | 🔄 Numeração Coerente

**Nota Importante**: As fases foram reorganizadas para garantir **coerência na numeração**: fases com números menores são implementadas antes de fases com números maiores. A **Fase 14.8** foi renumerada para **Fase 16** (depois de Fase 15), e todas as fases subsequentes foram renumeradas para manter a sequência coerente.

**Referências**: 
- [Mapa Completo das Fases](../backlog-api/MAPA_FASES.md) ⭐ NOVO - Mapa centralizado
- [Guia de Reorganização](../backlog-api/GUIA_REORGANIZACAO_FASES.md) ⭐ NOVO - Guia passo-a-passo
- [Reorganização Numeração Coerente](../REORGANIZACAO_NUMERACAO_COERENTE.md)
- [Ordem de Fases por Prioridade](../ORDEM_FASES_POR_PRIORIDADE.md)
- [Mapeamento de Renumeração](../MAPEAMENTO_RENUMERACAO_FASES.md)
