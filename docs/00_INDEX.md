# Índice da Documentação

**Atualizado**: 2026-12-05

Mapa dos documentos vivos do Arah, por área. O inventário completo, gerado automaticamente, está em [INDEX.generated.md](./INDEX.generated.md). Documentos de etapas anteriores ficam em [_archive/](./_archive/README.md); na raiz, o nome antigo é só um aviso que aponta para lá.

## Estado e entregas

- **[Status das fases](./STATUS_FASES.md)** ⭐ — o que está no app hoje, por área e por fase, e o que falta para ir ao ar
- **[Changelog](./CHANGELOG.md)** — o que mudou em cada entrega
- [Estado da plataforma](./ops/PLATFORM_STATE.md) · [Canvas executivo](./ops/EXECUTIVE_CANVAS.md)
- [Matriz API × BFF × App](./FEATURE_MATRIX_API_BFF_APP.md) — cada jornada por camada
- [Specs (SDD)](./specs/README.md) — critérios de aceite de cada entrega · [Definition of Done](./governance/DEFINITION_OF_DONE.md)

## Produto e funcionalidades

- [Visão do produto](./product/01_PRODUCT_VISION.md) · [Roadmap](./product/02_ROADMAP.md) · [Backlog](./product/03_BACKLOG.md) · [User stories](./product/04_USER_STORIES.md) · [Glossário](./05_GLOSSARY.md)
- [Mapa de jornadas do usuário](./product/27_USER_JOURNEYS_MAP.md) · [Mapa de funcionalidades do mercado](./product/38_MAPA_FUNCIONALIDADES_MERCADO.md)
- **[Documentação funcional](./funcional/README.md)** ⭐ — como cada funcionalidade funciona, incluindo as funções da comunidade (compra coletiva, hospedagem, demandas, trocas, entregas, moeda territorial, bem-estar, gestão financeira)
- [Backlog de fases da API](./backlog-api/README.md) — fases 1–62 e trilhas (Inteligência Territorial, corpos d'água)
- [Handoff de design e arquitetura](./handoff/README.md) · [Expansão territorial](./handoff/territorial-expansion/README.md)

## Arquitetura e backend

- [Decisões arquiteturais (ADRs)](./architecture/10_ARCHITECTURE_DECISIONS.md) · [Serviços](./architecture/11_ARCHITECTURE_SERVICES.md) · [C4](./architecture/14_C4_ARCHITECTURE.md)
- [Modelo de domínio](./backend/12_DOMAIN_MODEL.md) · [Roteamento de domínios](./backend/13_DOMAIN_ROUTING.md)
- [API — lógica de negócio](./backend/60_API_LÓGICA_NEGÓCIO.md) e [subdocumentos por domínio](./api/60_API_LÓGICA_NEGÓCIO_INDEX.md) · [Visão geral da API](./API.md)
- [Padrão Result](./RESULT_PATTERN.md) · [Tratamento de exceções](./EXCEPTION_HANDLING_PATTERN.md) · [Índices do banco](./DATABASE_INDEXES.md)
- [Mídia](./MEDIA_SYSTEM.md) · [Mídia em conteúdo](./MEDIA_IN_CONTENT.md) · [E-mail](./EMAIL_SYSTEM.md) · [Notificações avançadas](./NOTIFICATION_CONFIG_ADVANCED.md)
- [Governança](./GOVERNANCE_SYSTEM.md) · [Votação](./VOTING_SYSTEM.md) · [Moderação comunitária](./COMMUNITY_MODERATION.md) · [Moderação e denúncias](./governance/30_MODERATION.md)

## BFF e app Flutter

- [Contrato do BFF](./BFF_CONTRACT_SUMMARY.md) · [OpenAPI do BFF](./BFF_API_CONTRACT.yaml) · [Guia de implementação](./BFF_FRONTEND_IMPLEMENTATION_GUIDE.md) · [Postman](./BFF_POSTMAN_README.md)
- [App Flutter: plano](./frontend/flutter/24_FLUTTER_FRONTEND_PLAN.md) · [diretrizes de design](./frontend/flutter/26_FLUTTER_DESIGN_GUIDELINES.md) · [design system do app](./frontend/flutter/DESIGN_SYSTEM_APP.md) · [testes](./frontend/flutter/30_FLUTTER_TESTING_STRATEGY.md) · [acessibilidade](./frontend/flutter/31_FLUTTER_ACCESSIBILITY_GUIDE.md) · [i18n](./frontend/flutter/32_FLUTTER_I18N_GUIDE.md)
- [Identidade visual](./DESIGN_SYSTEM_IDENTIDADE_VISUAL.md) · [Tokens](./DESIGN_SYSTEM_TOKENS.md)

## Desenvolvimento

- [Guia de desenvolvimento](./DEVELOPMENT.md) · [Setup](./SETUP.md) · [Ambiente Docker](./DOCKER_DEV_ENVIRONMENT.md) · [Estrutura do projeto](./PROJECT_STRUCTURE.md)
- [Contribuindo](./governance/41_CONTRIBUTING.md) · [Revisão de código](./governance/21_CODE_REVIEW.md) · [Coesão e testes](./governance/22_COHESION_AND_TESTS.md)
- [Onboarding de devs](./ONBOARDING_DEVELOPERS.md) · [Onboarding funcional](./ONBOARDING_ANALISTAS_FUNCIONAIS.md) · [FAQ](./ONBOARDING_FAQ.md) · [Público](./ONBOARDING_PUBLICO.md)
- [Lições aprendidas](./LICOES_APRENDIDAS.md)

## Operação, segurança e LGPD

- **[Configuração do piloto](./ops/PILOT_STAGING_CONFIG_TODO.md)** ⭐ — o que falta configurar para ir ao ar
- [Pagamentos (Asaas)](./ops/PAGAMENTOS_PROVEDOR.md) · [Push (Firebase)](./ops/PUSH_FIREBASE.md) · [App Links e Universal Links](./ops/APP_LINKS.md)
- [CI/CD](./ops/CI_CD_PIPELINE.md) · [Observabilidade](./ops/OBSERVABILITY_BASELINE.md) · [Monitoramento](./MONITORING.md) · [Métricas](./METRICS.md) · [Logs](./LOGS_MONITORAMENTO_ARQUITETURA.md)
- [Runbook](./RUNBOOK.md) · [Manual de operações](./OPERATIONS_MANUAL.md) · [Incidentes](./INCIDENT_PLAYBOOK.md) · [Resposta a incidentes](./INCIDENT_RESPONSE.md) · [Troubleshooting](./TROUBLESHOOTING.md) · [Multi-instância](./DEPLOYMENT_MULTI_INSTANCE.md)
- [Configuração de segurança](./SECURITY_CONFIGURATION.md) · [Auditoria de segurança](./SECURITY_AUDIT.md) · [LGPD](./LGPD_COMPLIANCE.md)
- [Conformidade fiscal BR](./compliance/ANALISE_FISCAL_BR.md) · [Pacotes fiscais por território](./compliance/PACOTES_FISCAIS_POR_TERRITORIO.md)

## Agentes e processo

- [AGENTS.md](../AGENTS.md) · [Operação por agentes](./ops/AGENT_OPERATION.md) · [Início rápido](./ops/AGENT_QUICKSTART.md) · [Grafo operacional](./ops/AGENT_GRAPH.md)
- [SDD + Harness](./_meta/SDD_AND_HARNESS.md) · [Fila de fases](./_meta/PHASE_QUEUE.yaml) · [Taxonomia da documentação](./_meta/DOC_TAXONOMY.md) · [Plano de desinflação](./_meta/DOC_DEFLATION_PLAN.md)
- [Gestão no GitHub Project](./ops/GITHUB_PROJECT_MANAGEMENT.md)

## Comunidade

- [Cartilha](./CARTILHA_COMPLETA.md) · [Mentoria](./MENTORIA.md) · [Discord](./DISCORD_SETUP.md)
- [Wiki](../frontend/wiki) · [Developer Portal](../frontend/devportal)
