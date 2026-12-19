# TI-2: Intelligence Inbox

**Duração**: ~4 semanas  
**Prioridade**: 🔴 P0  
**Trilha**: Inteligência Territorial  
**Depende de**: [TI1](./TI1.md)  
**Ancora fases**: [FASE23](./FASE23.md) (assistência), moderação/WorkItem existente  
**Status**: ✅ Entregue (2026-12-18) — correlação, nota em parcelas, fila SignalReview, decisão com justificativa e 409, varredura de validade e prazo  
**Spec**: [TI-201](../specs/features/TI-201-signal-review.spec.yaml)

---

## Objetivo

Curadores enxergam e decidem: correlação geográfica, score de relevância explicável, impacto e revisão via **WorkItem** `SignalReview` (reuso da fila existente).

---

## Entregas

- Geo-correlação PostGIS (`signal_territory_matches`)
- Score determinístico com parcelas visíveis
- `TerritorialImpactAssessment`
- WorkItem tipo `SignalReview` + Inbox web admin
- Spec TI-201 / TI-202
- Job `ReviewSlaWatchdogJob` + `FreshnessSweepJob`

---

## Critérios de aceite

- [x] Sinal relevante (≥ corte da política) abre WorkItem
- [x] Decisão auditada (`approve` | `adjust` | `reject`); justificativa em reject/adjust
- [x] Sinal stale ou expired não pode ser aprovado
- [x] Idempotência: segunda decisão → 409
- [x] Nada publica sem `PublicationDecision` (exceto allowlist — desligada por padrão)

---

## O que entrou (2026-12-18)

- **Correlação** (`SignalAssessmentService`): cada sinal novo é comparado com os territórios ativos que têm a flag `INTELLIGENCEENABLED` (fronteira do território, ou raio em volta do centro). Sem PostGIS: retângulos, suficiente para a escala do piloto. Grava em `signal_territory_matches`.
- **Nota determinística em parcelas** (`SignalReviewRules.Score`): gravidade (até 60), confiança da fonte (até 20) e área no território (até 20). Abre item `SignalReview` na fila quando a nota ≥ `Intelligence:ReviewThreshold` (40) e o sinal ainda vale.
- **Decisão** (`POST /api/v1/territories/{id}/intelligence/reviews/{workItemId}/decide`): `APPROVE`, `ADJUST` (título, resumo, gravidade, validade) ou `REJECT`; justificativa obrigatória em ajustar e recusar; vencido ou velho demais não aprova; segunda decisão 409 `already_reviewed`; auditoria com o retrato da política. Aprovar/ajustar é a decisão de publicar (TI-3).
- **Varredura** (na rotina da inteligência): item cujo sinal venceu sai da fila (cancelado); item sem decisão depois de `Intelligence:ReviewSlaHours` (6) é marcado como atrasado (log e auditoria).
- **Recuperação**: o sinal só é marcado como avaliado depois que os itens da fila são gravados; avaliação interrompida é refeita pela rotina (a correlação não duplica e o item que faltou é recriado com o mesmo id). Decisão repetida em item cuja primeira decisão parou no meio fecha o item e retoma a publicação. O "concluir" genérico da fila recusa itens de sinal. A varredura percorre a fila por páginas.
- **App**: o item aparece na tela de Moderação (fonte, gravidade, nota em parcelas, validade) com a folha de decisão; a flag fica em Funções do território.

`TerritorialImpactAssessment` como entidade própria não entrou: a nota em parcelas e a correlação cumprem o papel no MVP.

## Política do território (2026-12-18)

- Spec [TI-202](../specs/features/TI-202-politica-territorio.spec.yaml). Tabela `territory_intelligence_policies` e histórico `territory_intelligence_policy_changes` (antes e depois, só acrescentado).
- `GET/PUT /api/v1/territories/{id}/intelligence/policy`: categorias ligadas, nota mínima, prazo da curadoria (15 min a 24 h), gravidade mínima para avisar, categorias que publicam sem revisão. Sem política gravada vale o modelo do piloto (clima e desastre, nota 40, 60 min, avisa a partir de "alerta", sem publicação automática).
- Categorias sensíveis (deslocamento, saúde, notícias, outros) nunca publicam sozinhas; ligar publicação automática exige curadoria confirmada (não a provisória da fundação).
- A correlação, a varredura (prazo) e a publicação (aviso) leem a política do território; a decisão guarda o retrato dela.
- App: tela **Política da inteligência** (Funções do território → Inteligência), com o histórico; quem não é da curadoria vê sem mudar.
- 2026-12-19: rótulos das linhas de ajuste não quebram mais no meio da palavra; a validade na decisão do sinal virou fichas ("Manter" não corta). Sem mudança de comportamento.

## Referências

- [REALINHAMENTO_INTELIGENCIA_TERRITORIAL](./REALINHAMENTO_INTELIGENCIA_TERRITORIAL.md)
- [Handoff](../handoff/inteligencia-territorial/Inteligencia%20Territorial%20-%20Handoff%20de%20Desenvolvimento.dc.html)
- [TI3](./TI3.md)
