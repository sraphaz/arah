# TE-00 — Matriz de evidência (código × proposta)

Data: 2026-12-05. Base: `docs/territorial-expansion-handoff` @ `0948a8b` (sobre `main` `144bfc5`).
Método: leitura estática do repositório e da API do GitHub. **Nenhum build, teste, deploy ou conta cloud foi executado** nesta auditoria; "existe" significa "o código está lá", não "funciona em produção".

Legenda: ✅ existe e há teste no repo · 🟡 existe parcialmente / sem prova operacional · ❌ não existe · ⚠️ existe e contradiz a proposta.

## 1. Plataforma e Core (F53)

| Item | Estado | Evidência (path) | Lacuna |
|---|---|---|---|
| Core como control plane | ⚠️ | `backend/Arah.Core/CoreServiceCollectionExtensions.cs` registra `InMemoryCoreInstanceRegistry`, `InMemoryCoreReleaseCatalog`, `InMemoryCoreDirectoryRegistry`, `InMemoryFederationIdentityRegistry` | Tudo some no reinício; não há duas réplicas possíveis. F53 está "✅ Completo" em `STATUS_FASES.md`, o que só vale como separação lógica (TE-02) |
| Core no mesmo processo da API | ⚠️ | `backend/Arah.Api/Program.cs` chama `AddArahCore()` | A proposta fala em processo/DB/credenciais separados; hoje Core = módulo da API de cada instalação |
| Registro de instância | ⚠️ | `CoreController.cs` `POST /api/v1/core/instances` devolve `PrivateKeyPem` e `InstanceAuthToken` | Chave privada gerada no servidor e devolvida na resposta (TE-03) |
| Heartbeat | 🟡 | `POST /core/instances/{id}/heartbeat` com header `X-Arah-Instance-Token` | Sem replay protection, sem rotação, sem expiração; token em memória |
| Releases / diretório | 🟡 | `GET/POST /core/releases`, `/core/directory/territories` (SystemAdmin) | InMemory + seed (`CoreReleaseSeedHostedService`); sem assinatura de manifesto |
| Falha se produção sem banco durável | ❌ | `appsettings.json` → `Persistence:Provider = InMemory`; `AddInfrastructure` cai para InMemory sem aviso | Uma subida de produção mal configurada perde dados silenciosamente. **Endereçado pelo PR TE-25.1** (`PersistenceGuard`) |

## 2. Instância, deploy e IaC (F52/F54)

| Item | Estado | Evidência | Lacuna |
|---|---|---|---|
| Imagens API/BFF | ✅ | `.github/workflows/cd.yml` (GHCR, push em `main`) | Só `linux/amd64` (sem `platforms:`); VM ARM gratuita exige multi-arch |
| Deploy de produção | ⚠️ | `deploy-production.yml` sobe `docker-compose.staging.yml` **no runner do GitHub**, faz curl e derruba; registra um "deployment" | Não existe deploy em nuvem real; o histórico de deployments do GitHub sugere o contrário |
| Piloto compose | 🟡 | `infrastructure/pilot/docker-compose.pilot.yml` (Postgres 16 + API + Caddy opcional) | Sem BFF (o app é BFF-only), sem storage de mídia, Caddy com certificado interno, senhas fixas de exemplo |
| Scripts de provisionamento | 🟡 | `scripts/provision/*.ps1` | PowerShell; `verify-stripe-sandbox.ps1` ainda Stripe enquanto o provedor decidido é Asaas |
| IaC (Terraform/Pulumi) | ❌ | — | Nada em `infrastructure/` além do compose |
| Backup | 🟡 | `backup-pilot-db.ps1` (pg_dump) | Sem agendamento, sem destino externo, sem restore testado |

## 3. Dados, tenancy e isolamento (TE-04/05)

| Item | Estado | Evidência | Lacuna |
|---|---|---|---|
| Escopo por território | 🟡 | 26 arquivos de domínio com `TerritoryId`; `TerritoryFeatureFlagGuard`; `MembershipAccessRules` | Isolamento só na aplicação; 0 `HasQueryFilter`, 0 RLS |
| Conceito Tenant/CommunityOperation | ❌ | 0 ocorrências de `TenantId` | Ver crítica §2 em `REVIEW.md`: pode não ser necessário no MVP |
| Testes de isolamento entre territórios | 🟡 | 7 arquivos de teste citam outro território | Não há suíte adversarial em Postgres real (dois territórios, membro duplo, IDs forjados) |
| DbContexts | 🟡 | 13 contextos (`ArahDbContext`, Feed, Map, Chat, Events, Marketplace, …) com `EnableRetryOnFailure` | Mesmo connection string → um pool Npgsql; limitar `Maximum Pool Size` em bancos gratuitos |
| Mídia | ✅ | `S3FileStorage` com `ServiceUrl`/`ForcePathStyle` | Compatível com Cloudflare R2/MinIO sem código novo |
| Cache | ✅ | Redis opcional, cai para `IMemoryCache` | — |
| Workers em processo | ⚠️ | `OutboxDispatcherWorker` (poll 5 s), `EmailQueueWorker` (30 s), `PayoutProcessingWorker` (5 min), `AsyncMediaProcessing` (5 s), `SubscriptionRenewal`, `EventReminder`, `WellnessRefund` | Polling constante impede o banco serverless de dormir; plataformas que "escalam a zero" param os workers. Exceção em `ProcessBatchAsync` do outbox não é capturada no loop |

## 4. Papéis, governança e implementador

| Item | Estado | Evidência | Lacuna |
|---|---|---|---|
| Proposta/curadoria de território (F14) | ✅ | `TerritoryProposalService` (`ProposeAsync`, `DecideByCuratorAsync`, `ReviewAsync`) | — reaproveitar como passo 1 da ativação |
| Feature flags por território | ✅ | `TerritoryFeatureFlagGuard` | É o "seleção de módulos" do wizard para célula compartilhada |
| Papéis globais | 🟡 | `SystemPermissionType`: `SystemAdmin`, `SupportAgent`, `TerritoryAdmin`, `RemoteAccessToTerritory` | Não há operador/release, auditor financeiro nem implementador |
| Implementador como entidade | ❌ | Só `FeeSplitCalculator.Implementer` e `FeeSplitRule.ImplementerSharePercent` | Não há `ImplementerAssignment`, mandato, vigência ou revogação |

## 5. Pagamentos, KYC, notificações

| Item | Estado | Evidência | Lacuna |
|---|---|---|---|
| `IPaymentProvider` + Asaas | ✅ | `AddArahPaymentGateway`; `PaymentProviderWiringTests` | Subcontas Asaas não ligadas (`PendingReceivingAccountProvider`) |
| Produção sem provedor | ✅ | `UnavailablePaymentGateway` em Production | Bom padrão — replicado no guard de persistência |
| Split 40/30/30 | 🟡 | `FeeSplitRule`, `FeeSplitCalculator` | Seed, não política aprovada |
| ConsumptionMeter | 🟡 | 7 arquivos | Sem `ConsumptionRecord`, sem custo real |
| KYC comercial (F62.a) | ✅ (doc) | `STATUS_FASES.md` | — |
| Push FCM / e-mail SMTP | ✅ | `FcmPushNotificationProvider`, `SmtpEmailSender` | Ambos têm faixas gratuitas |

## 6. Interfaces

| Item | Estado | Evidência | Lacuna |
|---|---|---|---|
| Cockpit global (G01–G11) | ❌ | `frontend/portal/app` tem só `layout.tsx` e `page.tsx` (site institucional) | Nenhuma tela de operação existe |
| Cockpit implementador (I01–I13) | ❌ | idem | idem |
| App Flutter BFF-only | ✅ | `frontend/arah.app/lib/core/config/app_config.dart` lê `BFF_BASE_URL` em build | URL fixa — suficiente para 1 célula; diretório/rota só a partir de 2 células |
| Handoff C4 | ✅ (mock) | `docs/handoff/` | Não é UI funcional |

## 7. Backlog × GitHub (deduplicação)

| Épico | Estado no GitHub | Sub-issues | Relação TE |
|---|---|---|---|
| #389 F54 | open, `status/blocked` | nenhuma | TE-00, 02, 03, 06, 07 (+ perfil gratuito TE-25) |
| #393 F55 | open | nenhuma | TE-13, 14 |
| #395 F56 | open | nenhuma | TE-15 |
| #398 F57 | open | nenhuma | TE-10, 11 |
| #402 F58 | open | nenhuma | TE-16…19, 24 |
| #406 F59 | open | nenhuma | TE-20…22 |
| #410 F60 | open | nenhuma | TE-23 |
| #473 F62 | open | — | dependência de TE-13 |
| #373 Fase 43 (deploy dual) | open | — | **sobreposição** com TE-18/20; decidir fechar como absorvido |

Nenhuma issue `TE-*` existe ainda: não há duplicação a desfazer. As épicas só têm checklist genérico de DoD; os itens TE devem entrar como **sub-issues** desses épicos, não como novos épicos. Criação das issues fica para aprovação humana (não foi feita nesta auditoria).

## 8. PR #575

Draft, CI verde (build-test, gates, harness, CodeQL, Trivy, Flutter), CodeRabbit não revisou por ser draft. Antes do merge: sair de draft para disparar o review do bot e responder os apontamentos (regra do `pr-steward`).
