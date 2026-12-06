# Operação, deploy e provisionamento

## Topologia e infraestrutura
Primeira célula managed-shared, Core e data plane com bancos e credenciais separados (podem compartilhar serviço Postgres gerenciado inicialmente, avaliar blast radius). Dedicated por exigência regulatória, SLA, volume, latência, residência de dados, impacto em vizinhos ou contrato. Sovereign opcional, custeado pelo operador local. Capacidade derivada de testes/custos, não contagem de habitantes.

| Necessidade | Candidato GCP (validar, não decidido) |
|---|---|
| Runtime | Cloud Run API/BFF/Core; validar sockets/SignalR, timeouts, concurrency, pooling; workers/consumers via Jobs/Tasks/PubSub ou runtime adequado |
| Persistência | Cloud SQL PostgreSQL, TLS/private networking, roles, PITR/HA conforme SLO; comparar custo com alternativas |
| Mídia | Cloud Storage ou adapters atuais S3/Azure Blob; adapter GCS só se necessário, URLs assinadas e tenant scope |
| Secrets/IAM | Secret Manager, GitHub OIDC/WIF, service account por ambiente/célula, sem keys estáticas |
| Registry | GHCR + Artifact Registry, digest fixo, SBOM, assinatura e scanner |
| Telemetria | OTel + Cloud Monitoring, métricas e logs minimizados |
| DNS/TLS | HTTPS e domínio validado, banco não público, BFF público/API restrita |
| PSP/push | IPaymentProvider/Asaas atual + FCM; sandbox por ambiente, reconciliar scripts Stripe |

Ambientes dev, staging, production-core, production-cell-br-01 segregados por IAM/state. IaC modular core/cell/database/storage/network/secrets/observability; adapter fake/local/cloud; state remoto cifrado/restrito com locks, plan/approval/apply, drift detection. Sem Docker socket/terminal exposto na UI. Sem provisionamento pago sem autorização.

## Ativar território (não é deploy)
1. Implementador autenticado solicita mandato e ativação. Seleciona território existente ou utiliza proposta F14, aprovada pela curadoria do município-mãe ou fallback SystemAdmin. Fundação e residência seguem regras atuais.
2. Validar mandato, governança, modalidade, módulos/dependências, capacidade e termos/custos. Aprovação do gasto para dedicated; KYC apenas para atividades financeiras.
3. Persistir request idempotente, selecionar célula por saúde/capacidade/região/versão/isolamento/contrato; shared reaproveita infraestrutura, dedicated cria IaC autorizada.
4. Criar assignment pending, namespace de recursos, políticas, flags e convites expiráveis; manter Territory ID. Não conceder admin global.
5. Smoke API/BFF, auth, schema compatível, health, testes positivos/negativos de isolamento, readiness mídia/jobs, PSP sandbox/desativado e backup inicial.
6. Publicação somente após verificação e autorização; atualizar diretório/rota e convites. Progresso persistente, retry idempotente, compensação só de recursos vazios; erro sanitizado.
7. Operar, medir consumo/saúde e suportar sucessão de mandato sem perda de história.

Metas candidatas p95: shared <=5 min, dedicated <=60 min após aprovações/dependências; medir antes de compromisso. Quotas e limites de concorrência; bloquear duplicatas.

## Deploy de release
PR → CI/SDD/segurança → build imutável por digest → staging → migration rehearsal/E2E → release assinada → aprovação prod → canary → rollout por anéis → promoção/pausa/rollback. Mesmo artefato para todas células; sem latest em produção. Manifesto API/BFF/worker, versões schema, min app, SBOM, assinatura. Core guarda desired/observed; reconciliador verifica assinatura, backup e compatibilidade. App stores e clientes offline exigem janela de compatibilidade. Verificar se workflows atuais implantam cloud ou compose CI.

Migration expand/contract, job único com lock, testar snapshot sanitizado; sem migração destrutiva automática. Backup PITR recente e restore comprovado; smoke antes de tráfego. Falha: congelar rollout, reverter tráfego/revisão somente se schema compatível; caso contrário forward fix ou DR aprovado (possível perda de escritas). Não prometer zero downtime. Implementador acompanha estado, não recebe credenciais nem botão irrestrito.

## SLO e operação
| Métrica | Meta candidata |
|---|---|
| Disponibilidade managed | 99,9% mensal F58, definir SLI por jornada e orçamento de erro |
| Heartbeat | 30s nominal, stale >90s candidato; limiar offline configurável e jitter |
| Recuperação | RPO <=15 min, RTO <=4h, PITR e restore real de Core, célula, mídia, ledger/outbox |
| Desempenho | p95/p99 por jornada, load/noisy-neighbor, pool DB, quotas |
| Consumo | compute/memória/DB/storage/egress/PSP/IA/push, real x estimado |

Telemetria segregada por ambiente/célula, correlationId, instanceId e tenantId pseudonimizados; sem CPF, tokens, localização precisa, mensagens ou payload. Health/readiness, error rate, queue age, webhooks, backup, auth e custo; alertas severity, owner, ack, runbook. Core down: local continua com sessões válidas/políticas cacheadas; sem bypass e sem novos comandos privilegiados, outbox persistente. Instância soberana offline suspende federação, estado stale.

## Backup, encerramento e soberania
- Backup cifrado, retenção acordada, acesso restrito, PITR e versionamento de objetos. Restore de tenant/célula em sandbox, reconciliar PSP/mídia/jobs; RPO não comprovado apenas por agendamento pg_dump.
- Suspensão comercial restringe novas transações comerciais, não núcleo comunitário/exportação. Notificar, recurso, período de transição. Desativação aprovada: read-only, fechamento financeiro, exportação minimizada, retenção legal, revogar rota/chaves, deleção auditada sem afetar outros tenants.
- Arah Installer soberano: CLI/Compose oficial, preflight, digest fixo, chaves locais, HTTPS, bancos, backup/restore, admin via convite descartável, health; registro no Core opcional. Assistido cloud com grant revogável, plan/custo aprovado, sem segredo no navegador. Operador técnico responsável (pode contratar Arah); Helm só com demanda.
- Runbooks: incidente, vazamento, rotação, indisponibilidade Core/célula, backup atrasado, migração, PSP fora; escalonamento e responsável antes de go-live.
