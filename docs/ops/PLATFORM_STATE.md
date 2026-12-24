# Estado da Plataforma e Operabilidade

**Versão**: 1.2  
**Atualizado**: 2026-12-05  
**Fases totais**: ver [PROJECT_PHASES_CONFIG.md](../PROJECT_PHASES_CONFIG.md) (61 fases: 1–51 comunitárias + 52–61 sustentação)

Este documento é a **fonte de verdade** para o README e para agentes. Níveis de operabilidade do Arah hoje.

**Canvas executivo** (visão de produto + instâncias + pipeline): [EXECUTIVE_CANVAS.md](./EXECUTIVE_CANVAS.md).

---

## Nível 1 — Produto e território

| Aspecto | Estado | Spec / doc |
|---------|--------|------------|
| Território: escolher, fundar, propor, residência | ✅ App + API | [F14-fundacao-territorio](../specs/features/F14-fundacao-territorio.spec.yaml) |
| Conta: e-mail e senha, Google, 2FA, nova senha, sessões no banco, LGPD | ✅ App + API | [F13-recuperacao-senha](../specs/features/F13-recuperacao-senha.spec.yaml) · [F16-lgpd-comunidade](../specs/features/F16-lgpd-comunidade.spec.yaml) |
| Feed, eventos, mapa, alertas, mensagens, notificações e push | ✅ App + API (push liga com o Firebase no deploy) | [FEATURE_MATRIX_API_BFF_APP.md](../FEATURE_MATRIX_API_BFF_APP.md) |
| Mercado: lojas, estoque, Pix, estorno, repasse, KYC da loja | ✅ App + API (provedor real desligado) | [F55-dinheiro-robusto](../specs/features/F55-dinheiro-robusto.spec.yaml) |
| Compras coletivas, hospedagem, demandas, trocas, entregas, carteira | 🔄 1ª entrega no app | [STATUS_FASES.md](../STATUS_FASES.md#funções-da-comunidade) |
| Bem-estar e gestão financeira do território | ✅ App + API | [F51-bem-estar](../specs/features/F51-bem-estar.spec.yaml) · [F55-gestao-financeira](../specs/features/F55-gestao-financeira.spec.yaml) |
| Piloto (`arah-piloto`, Google Cloud) | 🟡 Essencial no ar; pagamentos, push, mídia em nuvem e App Links dependem de configuração | [PILOT_STAGING_CONFIG_TODO.md](./PILOT_STAGING_CONFIG_TODO.md) |
| Multi-instância / federação | ⏳ FASE58–59 (sessões e travas já valem entre instâncias) | [FASE59.md](../backlog-api/FASE59.md) |

> Nada aqui foi testado ao vivo além do teste de fumaça do piloto: o que está ✅ passou por testes automáticos e revisão.

---

## Nível 2 — Arquitetura e domínio

| Aspecto | Estado | Spec / doc |
|---------|--------|------------|
| Clean Architecture (.NET) | ✅ | [architecture/10_ARCHITECTURE_DECISIONS.md](../architecture/10_ARCHITECTURE_DECISIONS.md) |
| BFF jornadas (Flutter-only API) | ✅ | [backend/60_API_LÓGICA_NEGÓCIO.md](../backend/60_API_LÓGICA_NEGÓCIO.md) |
| Arah Core (control plane) | ✅ FASE53 | [specs/phases/FASE53-arah-core.spec.yaml](../specs/phases/FASE53-arah-core.spec.yaml) |
| C4 / sustentação | 📋 Handoff | [handoff/arquitetura-c4/](../handoff/arquitetura-c4/) |

---

## Nível 3 — Desenvolvimento e qualidade

| Aspecto | Estado | Harness |
|---------|--------|---------|
| CI build + testes | ✅ | `ci.yml` |
| Cobertura >90% camadas negócio | ✅ | `dotnet test` + Codecov |
| Agents Gates (QA/Security) | ✅ | `agents-gates.yml` |
| Spec-Driven Design | ✅ | `spec-harness.yml` |
| Flutter / Wiki / DevPortal | ✅ | `ci.yml` jobs |

---

## Nível 4 — CI/CD e deploy (FASE52)

| Aspecto | Estado | Spec / doc |
|---------|--------|------------|
| PR → CI bloqueante | ✅ | [specs/phases/FASE52-cicd.spec.yaml](../specs/phases/FASE52-cicd.spec.yaml) |
| Imagens GHCR (api, bff) | ✅ | [CI_CD_PIPELINE.md](./CI_CD_PIPELINE.md) |
| Deploy staging automático | ✅ | `deploy-staging.yml` |
| Gate produção manual | ✅ | `deploy-production.yml` |
| Health `/health` API + BFF | ✅ | smoke + staging |
| Observabilidade baseline prod | 🟡 | FASE52 em progresso |
| GitHub Project (board F52–61) | 🟡 | bootstrap via `github-sync.yml` |
| Piloto gratuito no GCP | 🟡 Implantado (API e BFF saudáveis) | `deploy-gcp-free.yml` · [infrastructure/gcp-free](../../infrastructure/gcp-free/README.md) |
| CD do app (APK, iOS, site web com App Links) | ✅ | `cd.yml` · [APP_LINKS.md](./APP_LINKS.md) |

---

## Nível 5 — Operação por agentes

| Aspecto | Estado | Doc |
|---------|--------|-----|
| 29 agentes + 24 skills (contagem via `arah-agents.ps1 validate`) | ✅ | [AGENTS.md](../../AGENTS.md) |
| Contexto Cursor em camadas (PR 14: `.cursorrules` ~4 KB + rules escopadas) | ✅ | [AGENT_OPERATION.md](./AGENT_OPERATION.md#pr-14--contexto-em-camadas--comunicação-passiva-otimização-de-consumo-de-api-2026-07-02) |
| Comunicação passiva entre agentes (hook local sem followup) | ✅ | `.cursor/hooks/domain-review.ps1` |
| Orquestrador + checklists conduta | ✅ | [AGENT_OPERATION.md](./AGENT_OPERATION.md) |
| Conferência de PR (`bot-review`, `pr-ready`; manual, sem etiqueta) | ✅ | [AGENT_PR_FLOW_INTEGRITY.md](./AGENT_PR_FLOW_INTEGRITY.md) |
| next-phase (fila PHASE_QUEUE, manual) | ✅ | [PHASE_QUEUE.yaml](../_meta/PHASE_QUEUE.yaml) |
| GitHub Project v2 (board ondas) | 🟡 | `github-project bootstrap` · [GITHUB_PROJECT_MANAGEMENT.md](./GITHUB_PROJECT_MANAGEMENT.md) |
| Harness agentes | ✅ | [specs/harness/agent-operation.spec.yaml](../specs/harness/agent-operation.spec.yaml) |

---

## Nível 6 — Sustentação operacional (52–61)

| Fase | Nome | Status | Onda |
|------|------|--------|------|
| 52 | CI/CD | ✅ | S0 |
| 53 | Arah Core | ✅ | S0 |
| 54 | IaC 1ª instância | 🟡 Piloto implantado · configuração do deploy pendente | S0 |
| 55 | Monetização open-core | 🟡 Mercado, estorno, estoque, repasses e gestão financeira prontos; provedor real desligado | S1 |
| 62 | Fiscal e KYC comercial (BR) | 🟡 62.0 e 62.a ✅ · 62.b–c pendentes | S1 |
| 56–61 | Transparência, cockpit, federação… | ⏳ | S1–S4 |

Detalhe: [STATUS_FASES.md](../STATUS_FASES.md) · [REALINHAMENTO_SUSTENTACAO_OPERACIONAL.md](../backlog-api/REALINHAMENTO_SUSTENTACAO_OPERACIONAL.md)

---

## Nível 7 — Governança documental

| Aspecto | Estado |
|---------|--------|
| Docs taxonomia + `_archive/` | ✅ Wave 1–2 |
| Specs machine-readable | ✅ `docs/specs/` |
| Índice gerado | ✅ `INDEX.generated.md` |
| Wiki / DevPortal | ✅ GitHub Pages |

---

## Quick commands (operabilidade)

```powershell
# Stack local
.\scripts\run-local-stack.ps1

# Agentes
.\scripts\agents\arah-agents.ps1 validate
.\scripts\agents\arah-agents.ps1 harness

# Specs
.\scripts\harness\validate-specs.ps1

# Fases
./scripts/agents/next-phase.ps1 -DryRun
./scripts/agents/arah-agents.ps1 github-project -Skill bootstrap
```

---

## Prioridade atual

**Onda S0**: FASE52 ✅ → FASE53 ✅ → **FASE54** (config ops: [PILOT_STAGING_CONFIG_TODO.md](./PILOT_STAGING_CONFIG_TODO.md)).
**Onda S1**: **FASE55** (ligar o provedor de pagamento e as subcontas) e **FASE62.b–c** → FASE56–57 (transparência + cockpit).

**Provisionamento piloto**: `./scripts/provision/provision-pilot-instance.ps1` · [infrastructure/pilot/README.md](../../infrastructure/pilot/README.md)

**Leitura executiva**: [EXECUTIVE_CANVAS.md](./EXECUTIVE_CANVAS.md)
