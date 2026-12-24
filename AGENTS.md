# AGENTS.md — Manual de operação por agentes

**Versão**: 2.1
**Data**: 2026-12-24
**Repo**: `sraphaz/arah`

Fonte de verdade para agentes (Cursor, CI, `arah-agents`). Este arquivo contém o
essencial; procedimentos executáveis vivem em `.skills/` e `.cursor/skills/`,
regras detalhadas em `.cursor/rules/` (escopadas por path), e a operação
completa em `docs/ops/AGENT_OPERATION.md`.

---

## Princípios

1. **Humano comanda, agente executa** — intenção e merge são humanos, salvo [exceção explícita](#exceções-ao-merge-humano); agentes propõem PRs.
2. **Tudo via Pull Request** — sem commit direto em `main`.
3. **Escopo mínimo** — cada agente só toca paths permitidos (`.agents/*.agent.yaml`).
4. **Doc como código** — `sync-docs` no mesmo PR; doc desatualizada = bug.
5. **Spec-before-code** — fases S0+ exigem spec em `docs/specs/` e `Spec-Id:` no PR.
6. **Contexto sob demanda** — regras/skills carregadas apenas quando relevantes; comunicação entre agentes é passiva (arquivo + CI), sem turnos extras de modelo.

## Fluxo

```
Intenção (humano) → Agente + skills → PR → CI + gates + revisores → apontamentos respondidos → Merge (humano, salvo exceção)
```

**Regra obrigatória — bots**: todo apontamento de bot (CodeRabbit, Codex, Dependabot, CodeQL, etc.) deve ser resolvido ou respondido antes do merge, inclusive os que vêm só no corpo da revisão. Nenhum robô marca o PR como pronto: confira com `arah-agents.ps1 pr-ready` e leia as revisões.

## Catálogo de agentes

Operacionais (abrem PR): `orchestrator`, `planner`, `docs-steward`, `backend`, `flutter`, `web`, `qa`, `pr-steward`, `spec-steward`, `solutions-architect`, `release`, `security`. Manifests em [`.agents/`](.agents/), checklists em [`.agents/checklists/`](.agents/checklists/).

Consultivos (parecer, não codam): domain agents em [`.agents/domain/`](.agents/domain/) — `control-plane`, `territorio-membership`, `mercado-economia`, `monetizacao-split`, `carteira-arata`, `governanca-transparencia`, `design-ux`, `feed-conteudo`, `mapa-lugares`, `comunidade-conexoes`, `identidade-privacidade`, e multiagente TI (`signal-scout`, `territorial-analyst`, `source-steward`, `community-brief-writer`, `response-orchestrator`, `intelligence-governance-steward`) — e specialists em [`.agents/specialists/`](.agents/specialists/).

Roteamento e co-ativação: [`.agents/orchestrator.agent.yaml`](.agents/orchestrator.agent.yaml) + [`.agents/choreography.yaml`](.agents/choreography.yaml).

**Agent Graph**: o grafo operacional (agentes ↔ skills ↔ rules ↔ paths ↔ domínios ↔ specs ↔ harnesses ↔ guardrails ↔ workflows ↔ gates) é formalizado em [`docs/ops/AGENT_GRAPH.md`](docs/ops/AGENT_GRAPH.md), com schema em [`.agents/agent-graph.schema.yaml`](.agents/agent-graph.schema.yaml) e artefato gerado em [`docs/_meta/agent-graph.generated.json`](docs/_meta/agent-graph.generated.json) (`./scripts/agents/arah-agents.ps1 export-graph` / `validate-graph`). Serve para auditar e explicar "por que este agente/skill/harness foi acionado"; não substitui o orquestrador.

## Skills

Catálogo executável em [`.skills/`](.skills/) (24 skills: run-tests, open-pr, sync-docs, spec-validate, harness-run, register-adr, architecture-review, craft-review, next-phase, address-bot-review, etc.), invocáveis via:

```powershell
./scripts/agents/invoke-skill.ps1 -Skill <nome> [args]
./scripts/agents/arah-agents.ps1 <comando>
```

Skills do Cursor (descoberta sob demanda) em [`.cursor/skills/`](.cursor/skills/): `arah-run-tests`, `arah-sync-docs`, `arah-open-pr`, `arah-domain-consult`, `arah-craft`.

## Comunicação entre agentes (modelo passivo)

- **Local (Cursor)**: hook `stop` ([.cursor/hooks.json](.cursor/hooks.json)) grava pareceres de domínio em `.cursor/domain-review.md` — sem `followup_message`, sem turnos extras de modelo. A rule escopada [.cursor/rules/domain-agents-autonomy.mdc](.cursor/rules/domain-agents-autonomy.mdc) instrui o agente a ler o parecer quando tocar código de domínio.
- **Issues**: [agents.yml](.github/workflows/agents.yml) roteia a issue e publica o checklist do agente. Em PR ele não roda; ver [AGENT_PR_FLOW_INTEGRITY.md](docs/ops/AGENT_PR_FLOW_INTEGRITY.md).
- **Definition of Done**: [docs/governance/DEFINITION_OF_DONE.md](docs/governance/DEFINITION_OF_DONE.md).

## Cursor Cloud — instruções específicas

### Backend
- Use **`Arah.sln`** (não `Araponga.sln`); namespaces `Arah.*`; `backend/Arah.Core/` é o control plane.
- JWT obrigatório: `JWT__SIGNINGKEY=dev-only-change-me` (dev). Default InMemory; Postgres via `Persistence__Provider=Postgres`.
- API: `dotnet run --project backend/Arah.Api` → `:5178`. BFF: `backend/Arah.Api.Bff` → `:5005` (`Bff__ApiBaseUrl=http://localhost:5178`).
- Testes: `dotnet test backend/Tests/Arah.Tests/Arah.Tests.csproj`.
- PRs de fase: corpo com `Spec-Id: <id-da-spec>`.

### Web
- `next lint` quebrado no wiki/portal — use `npm test` e `type-check`. Wiki: porta **3001**, base **`/wiki`**.

### Flutter
- BFF only: `--dart-define=BFF_BASE_URL=...`; l10n: `flutter gen-l10n` + cópia para `lib/l10n/`; `flutter_map` 8.x: taps via `MapOptions.onTap`; jornadas via `BffJourneyRegistry`.
- Sem Flutter/PowerShell na máquina: `python3 tool/gen_design_tokens.py --check`, `python3 tool/check_material_symbols.py` (em `frontend/arah.app`) e `python3 scripts/agents/design_gate_check.py` antes do push. PRs de UX do app: `Spec-Id: app-ux-handoff`.

### Documentação (obrigatório em todo PR)
- `docs/CHANGELOG.md`, `docs/STATUS_FASES.md`, fases em `docs/backlog-api/`, specs em `docs/specs/` quando aplicável.

### Guardrails
- **Nunca** merge automático em `main`, salvo [exceção explícita](#exceções-ao-merge-humano). **Nunca** em prod. **Nunca** secrets no diff.
- CI verde **e** apontamentos de bots resolvidos antes de merge.

### Exceções ao merge humano

O merge em `main` é humano, salvo exceção que o titular (`@sraphaz`) tenha explicitado por escrito, dizendo quem mergeia e quais PRs. Sem exceção que cubra o PR, o agente deixa o PR pronto e avisa o titular. Exceção não dispensa CI verde nem apontamentos resolvidos ou respondidos, e não vale para produção.

Nenhuma exceção cobre PR que mude as regras de merge ou as permissões de agentes (`AGENTS.md`, `.cursorrules`, `.agents/`, `docs/ops/AGENT_*`): esse merge é sempre do titular.

Exceções em vigor:

| Quem | O que pode mergear (squash) | Desde |
|------|-----------------------------|-------|
| Claude, na tarefa agendada de entrega do Ará | Os próprios PRs; Dependabot patch ou minor. Major, não | 2026-12-23 |

## Referências

- [docs/ops/AGENT_QUICKSTART.md](docs/ops/AGENT_QUICKSTART.md) — guia de operação para novos devs
- [docs/ops/AGENT_OPERATION.md](docs/ops/AGENT_OPERATION.md) — operação completa (workflows, CLI, visibilidade)
- [docs/_meta/SDD_AND_HARNESS.md](docs/_meta/SDD_AND_HARNESS.md) · [docs/specs/README.md](docs/specs/README.md)
- [docs/ops/PLATFORM_STATE.md](docs/ops/PLATFORM_STATE.md) · [docs/_meta/PHASE_QUEUE.yaml](docs/_meta/PHASE_QUEUE.yaml)
- [docs/ops/GITHUB_PROJECT_MANAGEMENT.md](docs/ops/GITHUB_PROJECT_MANAGEMENT.md)

---

### Changelog

- **2.1** (2026-12-24): Merge em `main` continua humano, salvo exceções explicitadas pelo titular, listadas em "Exceções ao merge humano".
- **2.0** (2026-07-02): Enxugado para reduzir consumo de contexto (de ~15 KB para ~5 KB). Tabelas de SDD, coreografia, skills e visibilidade movidas para `docs/ops/AGENT_OPERATION.md`. Comunicação entre agentes passa a ser passiva (arquivo + CI), sem followups interativos.
- **1.5** (2026-07-01): versão anterior completa.
