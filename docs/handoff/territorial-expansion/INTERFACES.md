# Interfaces e jornadas

Não transformar app cidadão em console DevOps. Reutilizar design system e shell; avaliar frontend/portal ou superfície autenticada dedicada, nunca wiki/DevPortal estático para operações. Mockups C4 não são evidência de UI implementada; inventariar TE-00.

## Papéis
| Papel | Permitido | Proibido por padrão |
|---|---|---|
| Morador/visitante | Jornadas autorizadas e seus dados | Administração e outros dados privados |
| Curadoria/governança | F14, moderação, políticas, consentimento de federação | Infra, chaves, faturamento privado, admin global |
| Implementador | Mandatos, onboarding, convites, módulos autorizados, KPIs agregados, repasses próprios, suporte | Curadoria automática, segredos, DM/KYC, deploy direto |
| Operador Arah | Fleet, provisionamento, release, incidentes, custos agregados | Conteúdo/PII salvo break-glass auditado |
| Financeiro/auditoria | Ledger e conciliação escopados | Conteúdo e chaves |
| Operador soberano | Sua instalação | Administração global e instalações alheias |

Grants cumulativos distintos e revogáveis; server-side checks, testes negativos por ação.

## Cockpit global (F57/F58)
| ID | Tela conceitual | Dados/ações e aceite |
|---|---|---|
| G01 | /ops/overview | Instâncias, territórios, operações, incidentes, custos, SLO; filtros região/ambiente, timestamp e stale |
| G02 | /ops/instances | Lista paginada, modo/região/health, capacidade, digest, desired/observed; nunca mostrar tokens |
| G03 | /ops/instances/:id | Topologia, tenants, jobs, backups, releases e histórico; solicitar manutenção/backup/deploy com gates |
| G04 | /ops/provisioning | Fila, steps, approvals, retry/cancel; idempotência e compensação não destrutiva |
| G05 | /ops/territories | Diretório, assignments, governança, implementadores, mapa; conflitos F14, estados separados |
| G06 | /ops/releases | Manifestos, canal, compatibilidade, canary/anéis, pause/resume; backup e aprovação |
| G07 | /ops/incidents | Severidade, ack, runbook, restore evidence; timeline e status sanitizado |
| G08 | /ops/costs | Custo célula/território, previsão, quota/alertas; estimativa ≠ real, ausente ≠ zero |
| G09 | /ops/access | Mandatos, convites, revogação, trilha auditável; step-up |
| G10 | /ops/migrations | Plano, checks, janela, swap, rollback; dupla aprovação, preservar origem |
| G11 | /ops/federation | Links, scopes, trust, incidentes, revogação; somente F59 |

## Cockpit implementador (F57)
| ID | Tela conceitual | Dados/ações e aceite |
|---|---|---|
| I01 | /implementer/apply | Candidatura, formação, termos, identidade, proposta; draft/awaiting/approved/rejected; sem conta cloud |
| I02 | /implementer/overview | Territórios atribuídos, KPIs, comércio, convites, receita própria, saúde; grants válidos |
| I03 | /implementer/territories/new | Wizard seleção/território F14, mandato, módulos, plano, revisão; conflito/aprovação/custo |
| I04 | /implementer/territories/:id/activation | Progresso, dependências, etapa, correlationId, publicação autorizada; reload/retry |
| I05 | /implementer/territories/:id | Config local, flags/dependências, governança/dados públicos; versionamento, validação |
| I06 | /implementer/onboarding | Convites moradores/comércio/equipe, QR/deep link, status, expiração/revogação |
| I07 | /implementer/merchants | Adesão, planos e recebimento agregado; KYC próprio, sem CPF/chave Pix |
| I08 | /implementer/revenue | Split por tipo, repasse próprio, extrato/export, moeda, estorno; ledger reconciliado |
| I09 | /implementer/operations | Saúde sanitizada, incidentes, manutenção, backup status, suporte; sem botão deploy global |
| I10 | /implementer/formation | Formação, boas práticas, ajuda; onboarding reproduzível |
| I11 | /implementer/governance | Encaminhar à curadoria, mandato sucessor, políticas; governança decide |
| I12 | /implementer/portability | Solicitar exportação/migração/encerramento; aprovação e download temporário escopado |
| I13 | /implementer/transparency | Taxas, repasses agregados e fundo territorial (F56), granularidade segura |

## Wizard de ativação
1. Selecionar território ou encaminhar proposta F14 com mapa e território-mãe. Mostrar aprovação/fundação separadas; não autoeleger curador.
2. Explicar mandato, responsáveis e políticas, validar elegibilidade e duplicidade.
3. Selecionar módulos com dependências e defaults; disponíveis/planejados/indisponíveis; pagamentos desativados até autorização.
4. Hospedagem: shared recomendado; dedicated com orçamento/aprovação; sovereign quando disponível. Mostrar custo estimado, responsabilidades e limitações; sem chaves.
5. Revisar termos, privacidade e escopo; enviar com idempotency key; 202 + operationId.
6. Acompanhar aguardando curadoria/provisionando/verificando/pronto/ativo/erro; timestamp, próximo passo, retry controlado, polling com backoff ou stream.
7. Publicar após verificação/autoridade; QR/link, guia, convites e suporte. Erro preserva rascunho/decisões.

## App Flutter (F60)
- M01: selector/onboarding, resolver rota validada, token audience, fallback/cache TTL, troca de território, deep links e estados stale/offline/migrando/sem permissão.
- M02: visão leve implementador (saúde, convites, receita própria, suporte); link seguro para portal, não replicar wizard completo.
- M03: transparência pública e status operacional sem dados privados.
- M04: preservar curadoria/fundação F14, login, FCM, LGPD e jornadas existentes; BffJourneyRegistry, contratos, l10n e testes atualizados.

## UX e integração
Tokens canônicos, responsive/mobile-first, teclado/leitor de tela, labels, pt/en, loading/empty/stale/unauthorized/failed/retry; sem dados mock como reais, cores hardcoded ou erros de infraestrutura brutos. API/BFF tipados, paginação/filtros, optimistic concurrency, idempotência, correlationId, problem details, reautenticação. Testes unitários, HTTP, component/E2E, screenshots, gates de design e spec. Cada tela tem AC TE correspondente; confirmar implementação real antes de duplicar.
