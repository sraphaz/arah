# Arah — expansão territorial como serviço

Data: 2026-12-05. Estado: proposta para revisão, não evidência de produção.
Baseline: main 1bee9af018a0400425a3009204b63b77ca7dae6a.

## Norte
Um produto, um código, um app Flutter, múltiplas governanças e instalações. O implementador ativa a operação comunitária, não administra servidores. Começar managed-shared, evoluir a dedicated e sovereign; federação opt-in, não bloqueadora do piloto.

| Documento | Uso |
|---|---|
| [Arquitetura](ARCHITECTURE.md) | Topologia, domínio, isolamento, identidade, contratos e migração |
| [Operação](OPERATIONS.md) | IaC, ativação, releases, SLO, backups e self-host |
| [Interfaces](INTERFACES.md) | Cockpits, jornadas, papéis e app |
| [Negócio](BUSINESS.md) | Implementadores, sustentabilidade, custos e governança |
| [Backlog](BACKLOG.md) | TE-00…24, dependências, aceites e marcos |
| [Spec SDD](../../specs/platform/territorial-expansion.spec.yaml) | Critérios de aceite pendentes |
| [ADR-025](../../architecture/adrs/ADR-025-territorial-expansion-managed-cells.md) | Decisão proposta e alternativas |
| [Matriz TE-00](EVIDENCE_MATRIX.md) | Evidência código × proposta, dedup de issues |
| [Revisão TE-01](REVIEW.md) | Lacunas, ACs refinados, nova ordem do backlog |
| [Piloto custo zero](FREE_TIER_PILOT.md) | TE-25: 1–3 territórios em infraestrutura gratuita |

## Baseline: não reimplementar
- [README](../../../README.md): Clean Architecture, API .NET, BFF, Flutter, território geográfico neutro.
- [Core DI](../../../backend/Arah.Core/CoreServiceCollectionExtensions.cs): registries/cache InMemory; [CoreController](../../../backend/Arah.Api/Controllers/Platform/CoreController.cs): /api/v1/core com SystemAdmin e heartbeat por token. Base lógica F53, não control plane durável.
- [F54](../../backlog-api/FASE54.md): compose piloto e scripts de provisionamento/verificação; CI não comprova cloud real.
- [Status](../../STATUS_FASES.md) e [changelog](../../CHANGELOG.md), dezembro: proposta territorial pela curadoria do município ativo, fallback SystemAdmin, fundação por morador e eleição posterior; IPaymentProvider/Asaas, KYC, Firebase push, bem-estar, LGPD e segurança transacional. Integrar, não substituir.
- [PSP atual](../../ops/PAGAMENTOS_PROVEDOR.md): reconciliar scripts/documentos Stripe legados com provedor configurável.
- [Instalador visual](../../TECNICO_INSTALADOR_VISUAL.md): planejamento para sysadmin; não confundir com ativação simples.
- [Handoff C4](../README.md): referência visual, não evidência de UI funcional.
- Épicos: [F54 #389](https://github.com/sraphaz/arah/issues/389), [F55 #393](https://github.com/sraphaz/arah/issues/393), [F57 #398](https://github.com/sraphaz/arah/issues/398), [F58 #402](https://github.com/sraphaz/arah/issues/402), [F59 #406](https://github.com/sraphaz/arah/issues/406), [F60 #410](https://github.com/sraphaz/arah/issues/410).
- Não foram executados builds, testes ou auditoria de contas cloud nesta análise.

## Handoff para Claude Code
1. Ler AGENTS.md, DoD, specs de fase, ADR e este pacote; conferir HEAD, PRs/issues e código real.
2. Começar TE-00/01: matriz de evidência por path/teste/ambiente/lacuna. Revisar ADR com solutions-architect, control-plane, territorio-membership, identidade-privacidade, security, release, monetizacao-split e governanca-transparencia.
3. Particionar PRs verticais pequenos. Spec-before-code: Spec-Id: territorial-expansion e spec de fase conforme harness; atualizar CHANGELOG, STATUS_FASES, fase e spec. AC pending até teste/evidência; não mudar PHASE_QUEUE ou status automaticamente.
4. Usar épicos existentes, criar subtarefas TE-* somente após deduplicação. Preservar desenvolvimento comunitário paralelo.
5. Sem deploy pago, IAM, DNS, produção, secrets ou dinheiro real sem autorização; sandbox primeiro; merge humano, CI verde e bots resolvidos.
6. Marco inicial: duas comunidades em uma célula, mesmo digest, ativação idempotente pelo cockpit sem terminal, isolamento adversarial em Postgres, reinício Core e restore comprovados.
