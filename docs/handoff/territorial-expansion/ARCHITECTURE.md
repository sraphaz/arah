# Arquitetura e contratos

## C4 — topologia proposta
```mermaid
flowchart TD
 U[App Flutter único] --> D[Diretório e identidade]
 I[Implementador / curadoria] --> P[Portal autenticado]
 O[Operador] --> G[Cockpit global]
 P --> C[Arah Core]
 G --> C
 D --> C
 C --> DB[(Postgres Core)]
 C --> Q[Fila / reconciliador]
 Q --> A[Adapter IaC]
 U -->|BFF resolvido| B1
 subgraph S1[Célula compartilhada]
 B1[BFF] --> API1[API .NET modular]
 API1 --> PG1[(Postgres escopado)]
 API1 --> ST1[Storage / cache / workers]
 end
 subgraph S2[Célula dedicada]
 B2[BFF] --> API2[API] --> PG2[(Dados exclusivos)]
 end
 subgraph S3[Instalação soberana futura]
 B3[BFF] --> API3[API] --> PG3[(Dados locais)]
 end
 A --> S1
 A --> S2
 S1 -->|heartbeat| C
 S2 -->|heartbeat| C
 S3 -.->|registro voluntário| C
 S1 -.->|federação opt-in| S3
```
Core: metadados, catálogo assinado, diretório, políticas e operação. Data plane: feed/mapa/membership, eventos, alertas, chat, mercado, bem-estar, hospedagem, compras coletivas e demais módulos. Não replicar PII, conteúdo ou credenciais para Core. Flutter BFF-only. F53 separação lógica hoje; processo/DB/credenciais independentes são entregas. Monólito modular por célula; réplica stateless não é território.

## Domínio e invariantes
| Entidade | Escopo e campos candidatos |
|---|---|
| Territory existente | Geografia neutra, ID estável, contorno, proposta/aprovação F14; sem deploy ou billing embutidos |
| Tenant/CommunityOperation | id, governanceRef, legalOperatorRef, policyVersion, lifecycle; MVP uma operação ativa por território; auditar recursos globais antes de adicionar tabela |
| TerritoryAssignment | territoryId, tenantId, instanceId, routingEpoch, vigência, state; unicidade ativa, histórico, swap atômico |
| ImplementerAssignment | implementerId, território, scope, mandato, vigência, aprovação/revogação; não implica curadoria, residência ou SystemAdmin |
| CoreInstance | id, mode, region, BFF URL, desired/observed version, schema, status, publicKey, heartbeat, capacity |
| ProvisioningRequest/Operation | idempotencyKey, ator, escopo, plano aprovado, step, attempts, lease, revision, correlationId, errorCode |
| Release/Deployment | digests API/BFF/worker, assinatura, canal, schema range, min client, anel, estado, evidência |
| Backup/Incident | instanceId, retention, verifiedAt, restore evidence, severity, ack, resolução |
| ConsumptionRecord | tenantId, period, metric, unit, source, policyVersion, dedup |
| FederationLink | pares, escopos, consentimento, política, versões, trust, revogação |
| TerritoryMigration | origem/destino, inventory, manifest, checkpoint, epoch, rollback window |

Separar status geográfico, fundação/governança, operação, comércio e saúde. Território não desaparece por suspensão. IDs estáveis, referências com issuer quando necessário. Pessoa pode ter vários vínculos; inventariar perfil, chat, contatos, geometrias e PSP globais. Não impor tenantId arbitrário em Territory.

## Contratos propostos — reconciliar OpenAPI/BFF existentes
Prefixo /api/v1; preservar rotas atuais e contratos de jornadas.
| Método/recurso | Semântica |
|---|---|
| POST /implementers/me/territory-activations | Solicitar sobre proposta F14; Idempotency-Key, 202 + operationId |
| GET /implementers/me/operations/{id} | Progresso sanitizado, 404 fora do mandato |
| GET /implementers/me/territories | Assignments, módulos, convites, saúde escopada |
| POST /core/operations/{id}/approve, /retry, /cancel | Operador, optimistic concurrency e auditoria |
| GET /core/instances, /instances/{id} | Evoluir existente: paginação, health, capacidade, desired/observed sem tokens |
| POST /core/instances/{id}/heartbeat | Workload auth, replay protection, observed digest/schema |
| GET /core/releases?channel=stable | Existente admin; consulta escopada de instância, manifesto assinado |
| POST /core/instances/{id}/deployments, /backups | Assíncrono, gates, step-up |
| GET /directory/territories/{id}/routing | Projeção pública opt-in ou autorizada, HTTPS BFF URL, issuer, audience, epoch, expiry |
| POST /core/territory-migrations | Plano + aprovação governança/operador |
| POST /federation/links, /events | F59, versionado, assinado, scopes/dedup |

Resposta proposta: operationId, territoryId, state=Provisioning, step=validate-isolation, progress={completed:3,total:6}, nextAction, updatedAt, correlationId. Estados Draft → AwaitingTerritoryApproval → Approved → Queued → Provisioning → Verifying → ReadyForPublication → Published; FailedRetryable/FailedTerminal/Cancelled. Cancelamento não destrói tenant com dados. 409 conflito/idempotência, 422 validação, 403 papel, 404 fora do escopo; problem details sem segredo. Outbox transacional, fila at-least-once, lease/fencing token, retry limitado, compensação e timeout; desired/observed persistidos.

## Identidade, isolamento e segurança
- Inventariar auth/JWT/social login; OIDC ou equivalente, issuer/audience, rotação JWKS, tokens curtos escopados à célula, autorização local por recurso. Troca de território reavalia membership/sessão, limpa cache/realtime. Deep links com IDs, nunca URL arbitrária. Diretório assinado/validado, HTTPS e origens confiáveis, TTL/epoch; prevenir SSRF/DNS rebinding/open redirect e encaminhamento de token a host não aprovado. BFF_BASE_URL fixo vira bootstrap/fallback seguro. Compatibilidade app antigo.
- Core down: sessão local válida até expiração; novas operações centrais indisponíveis ou identidade local explicitamente suportada, nunca bypass. Cache TTL/stale e fila persistente.
- RBAC distinto para SystemAdmin, operador/release, auditor financeiro, implementador e curadoria. Least privilege, step-up, dupla aprovação migração/destruição/produção, break-glass auditado.
- Inventariar consultas/joins, IDs indiretos, SQL raw, FKs/índices, policies, storage ACL, cache, jobs, webhooks, notificações, busca, export, logs e analytics. RLS onde adequada como defesa complementar com role não-owner/sem bypass; pool sem contexto residual. Não confiar em tenant header. Testes Postgres com visitante, membro dual, IDs forjados, jobs, URLs, reuso de conexão e concorrência.
- Enrollment com convite único/expirável, chaves geradas localmente, workload auth mTLS/OIDC ou token hash/rotacionável de transição; revogação/quarentena. Migrar contrato que retorna private key; nenhum segredo em logs/respostas. Postgres Core para registries, catálogo, diretório, identidade e operações; teste reinício/múltiplas réplicas.
- LGPD: controlador/operador, bases legais, minimização, retenção, DSAR, auditoria. Exportação comunitária não dá acesso a DM, KYC ou dados privados de terceiros.

## Migração e federação
Inventário por módulo, snapshot + mídias + manifest/checksum, replay incremental, reconciliação de vínculos/ledger/PSP, pausa de escrita ou dual-write somente comprovado, swap atômico routingEpoch, observação e rollback com escritas reconciliadas. Uma autoridade de escrita por operação. Webhooks por cobrança/provedor e rota correta. Expirar cópia conforme retenção; migração irreversível exige aprovação. IDs estáveis e RPO/RTO explícitos.

F59: diretório → identidade → conteúdo público opt-in → comércio/mensagens por acordo. Envelope eventId, issuer, audience, scope, schema, timestamp, keyId, assinatura; outbox/inbox, DLQ, dedup, rate limits, replay, revogação, moderação. Não replicar PII, conversas, KYC, finanças/governança por padrão. Preservar bloqueios/consentimento/exclusão. Governança desliga vínculo sem desligar território; avaliar protocolo aberto e múltiplos diretórios. Não anunciar soberania enquanto dependência central obrigatória existir.
