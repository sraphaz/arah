# Backlog executável — expansão territorial

Proposta de subtarefas TE dentro das fases atuais, não nova numeração de fases. Todos pending; TE-00 deduplica issues/PRs e associa ao Project existente. AC-TE-* na spec transversal. Agentes sugeridos, não atribuições formais.

| ID | Fase/prioridade/dono | Dependências | Entrega e aceite verificável |
|---|---|---|---|
| TE-00 | F52–62 P0 arquitetura/docs | — | Auditar HEAD, PRs, issues, pipeline, API/BFF/app, ambientes autorizados; matriz path/teste/estado/gap, incluir F14, PSP, KYC, mídia, jobs |
| TE-01 | F53/54 P0 arquitetura/release | 00 | Revisar ADR, threat model, tenancy, provider, custo/SLO, mandato e limite de gasto; aceite humano |
| TE-02 | F53 P0 backend | 01 | Core Postgres separado, registries/catálogo/diretório/identidade/operações persistidos; migrations/DI; restart e duas réplicas; falhar prod InMemory |
| TE-03 | F53 P0 security/backend | 02 | Enrollment único, chaves locais, workload auth, rotação/revogação, transição token hash; spoof/replay/expiry, sem segredo em log/resposta |
| TE-04 | F54/58 P0 domínio/backend | 01 | Inventário por módulo, dados globais/locais/PII, permissões, storage/cache/filas/PSP; migração/backfill e pareceres |
| TE-05 | F54/58 P0 backend/QA | 04 | Tenant context server-side, query/command/auth, RLS se adequada, storage/cache/jobs; Postgres duas comunidades, membro dual, IDs indiretos e nenhum vazamento |
| TE-06 | F54 P0 release | 01,02 | IaC core/cell, IAM OIDC, secrets refs, TLS/private DB, digest, fake/local/cloud adapter; plan/sandbox reproduzível, API+BFF+workers |
| TE-07 | F54 P0 release/QA | 03,05,06,16-min,17-min | Piloto health/auth/telemetry/restore, PSP sandbox ou desativado; evidência real antes de fechar #389; atualizar scripts legados |
| TE-08 | F54/57 P0 backend | 02,03,05,06 | ProvisioningRequest/Operation, outbox/lease, retry/cancel/compensação, aprovação F14/mandato, shared reuse, quotas, flags e publicação; crash/replay não duplica |
| TE-09 | F53/58 P0 backend/flutter | 02,03,05,08 | Diretório/routingEpoch, token audience, BFF runtime, TTL/allowlist, troca/deep links e Core down; compatibilidade app antigo, SSRF/token leak tests |
| TE-10 | F57/58 P0 web | 02,08 | G01–G05/G09 cockpit global MVP; dados reais, stale, approvals, retry, RBAC/auditoria e UI evidence |
| TE-11 | F57 P0 web/backend | 08,09 | I01–I06/I09–I11 MVP; mandato, wizard F14, progresso, convite, configs e suporte; sem shell/secrets, testes papéis/mobile |
| TE-12 | F54/57/58 P0 QA/release | 07,09,10,11 | Segundo território fixture/staging no mesmo digest/célula, sem terminal, isolamento, restart/down/revogação, idempotência, evidência tempo/custo; go-live autorizado |
| TE-13 | F55/62 P0 backend/finance | 00,01,04 | Checkout/refund/ledger/recebimento, IPaymentProvider/Asaas e KYC; quote/split por revenueType, webhook idempotente, estorno real sandbox e conciliação |
| TE-14 | F55/58 P1 backend/ops | 02,05,13 | ConsumptionMeter writers, quotas, budget e custo direto/alocado versionado, dedup, real vs estimado, export; preservar núcleo/alertas |
| TE-15 | F56/57 P1 web/finance | 11,13,14 | I07/I08/I13/G08: planos, repasses próprios e transparência agregada/fundo, estorno refletido e autorização granular |
| TE-16 | F52/58 P0 mínimo/P1 frota release | 02,03,06 | Manifesto assinado, digest, backup gate, migration lock, canary/waves, G06; falha de smoke/schema bloqueia ou reverte revisão compatível |
| TE-17 | F54/58 P0 mínimo/P1 frota release/QA | 02,05,06 | PITR Core/célula, restore sandbox, mídia/ledger/jobs, RPO/RTO medidos, incidentes G07, alertas backup |
| TE-18 | F58 P1 release/backend | 12,16,17 | Dedicated com IaC/orçamento, placement/quotas, DB/storage exclusivos; segunda célula mesmo release, rollout independente e load/noisy-neighbor |
| TE-19 | F58 P1 backend/security | 05,09,17,18 | G10/I12 migração tenant, inventory/checksum, PSP, IDs, atomic route swap, rollback e retenção; sem vazamento/duplicação |
| TE-20 | F59 P2 release/security | 18,19 | Installer soberano CLI/Compose preflight, digests/TLS, chaves locais, backup, suporte; enrollment opcional e operação sem Core |
| TE-21 | F59 P2 backend/security | 03,09,20 | G11 diretório/identidade opt-in, trust/scopes/consentimento, revogação, login local e cross-instance audience |
| TE-22 | F59 P2 backend/domínio | 21,13 | Envelope assinado, outbox/inbox, dedup/replay/DLQ, eventos públicos opt-in; comércio/DM somente policy/consentimento, desligamento local seguro |
| TE-23 | F60 P1 flutter | 11,09 | M02/M03 papel implementador, link portal, convites/receita/suporte, tokens/l10n/acessibilidade, sem operações globais |
| TE-24 | F58/55/56 P1 ops/produto | 12,14,15,16,17 | Capacidade, unit economics, SLO e orçamento medidos; critério placement/dedicated, subsídio e continuidade |
| TE-25 | F54 P0 release/backend | 00 | Piloto custo zero ([detalhe](FREE_TIER_PILOT.md)): GCP gratuito (Cloud Run + e2-micro Postgres + Scheduler), guard InMemory em produção (#579), tarefas por agendador (#580), deploy por OIDC, backup/restore medido, isolamento 2–3 territórios, lembrete sem duplicidade |
| TE-26 | F57 P0 domínio/backend | 01,04 | ImplementerAssignment: mandato, escopo, vigência, aprovação/revogação, auditoria; não implica curadoria nem SystemAdmin; pré-requisito de TE-11/23 |

Dependências numéricas são TE-XX. 16-min/17-min são rollout/restore mínimos antes do piloto, sem exigir maturidade completa de frota. TE-13 pode ocorrer paralelo à infra; dinheiro real depende F62, sandbox e aceite. Não bloquear aprovação geográfica por billing.

## Marcos
- M-1 Piloto custo zero (proposto em [REVIEW](REVIEW.md)): 00, 01, 25 + mínimos 05/17; uma célula, 1–3 territórios, sem Core separado.
- M0 Fundação: 00–07 + mínimos 16/17; piloto comprovado, F53 lógica não equivale a durabilidade.
- M1 Ativação replicável: 08–12; segunda comunidade, mesmo artefato, sem terminal, isolamento e governança.
- M2 Sustentabilidade: 13–15 + 24, F62 aplicável; receita real somente com aprovação.
- M3 Frota: 16–19 completos, dedicated/migração/restore comprovados.
- M4 Rede: 20–22, soberania e federação incremental; 23 em paralelo após M1.

## Execução por PR
Uma fatia vertical por PR: spec/contrato → domínio → persistência → HTTP/BFF → UI quando aplicável → testes/docs. Reutilizar classes/jornadas existentes; baseline migrada antes de segunda comunidade. Spec-Id: territorial-expansion + spec fase conforme harness; AC-TE-* rastreável a teste/evidência. .NET Release, testes unit/HTTP/Postgres, frontend/E2E/screenshots, harness e runbooks sandbox. Atualizar CHANGELOG, STATUS_FASES, fase e spec. Pareceres de domínio e bots resolvidos, revisão humana, nunca merge automático. Não mudar PHASE_QUEUE nem fechar fase por documentação.

## Riscos e decisões pendentes
Tenancy/dados globais (01/04), isolamento (05), identidade (03/09), schema/rollback (16), ledger/PSP/KYC (13/19), região/custo/runtime (01/06/24), governança/mandato (01/11), soberania (20/21). Não preencher lacunas com mocks em produção. GCP, nomes comerciais, metas p95/SLO e candidatos Camburi/Socorro requerem validação. 
