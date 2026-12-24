## Plano do agente

<!-- Preencha ao abrir PR como agente -->

- **Agente**: <!-- backend | flutter | web | docs-steward | release -->
- **Issue**: #
- **Skills usadas**: <!-- run-tests, sync-docs, ... -->
- **Consultas**: <!-- domain/specialist se houve -->

## Resumo

[O que mudou e por quê — 2–4 frases]

## Checklist agente

- [ ] Escopo respeitado (paths do manifest)
- [ ] `run-tests` passou na área alterada
- [ ] `sync-docs` aplicado (lista abaixo)
- [ ] Sem secrets no diff
- [ ] PR atômico (&lt; 40 arquivos salvo justificativa)

## Pareceres endereçados (se o PR toca código de domínio)

<!-- Itens de "Validar" em .agents/domain/<id>.agent.yaml. Sem código de domínio, escreva N/A. -->

| DomainId | Itens relevantes | Como foi atendido (commit / teste / N/A) |
|----------|------------------|------------------------------------------|
| <!-- ex.: monetizacao-split --> | <!-- 1–2 bullets do Validar no PR --> | <!-- ex.: AC-55-9 cobertos por MerchantsAndWalletsControllerTests --> |

- [ ] Li os pareceres de domínio aplicáveis ao diff (ignorei domínios fora do escopo, ex.: TI em PR só de billing)
- [ ] Checklists QA/Security revisados (gates automáticos + julgamento humano)
- [ ] Threads e corpo das revisões de CodeRabbit/Codex/Bugbot resolvidos ou respondidos

## Documentos atualizados

- 

## Testes

- [ ] dotnet test / flutter test / npm test conforme área

---

**Merge**: requer aprovação humana. Agente não faz merge, salvo exceção explícita em `AGENTS.md`.
**Fluxo**: ver [docs/ops/AGENT_PR_FLOW_INTEGRITY.md](../../docs/ops/AGENT_PR_FLOW_INTEGRITY.md).
