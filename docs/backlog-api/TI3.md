# TI-3: Publicação territorial

**Duração**: ~5 semanas  
**Prioridade**: 🔴 P0  
**Trilha**: Inteligência Territorial  
**Depende de**: [TI2](./TI2.md)  
**Ancora fases**: [FASE24](./FASE24.md) (saúde/alertas), alertas/feed/mapa existentes  
**Status**: ✅ Entregue (2026-12-18) — alerta no feed e no mapa com bloco de fonte, notificação por preferência, linha do tempo e encerramento; spec [TI-301](../specs/features/TI-301-publicacao-alerta.spec.yaml)

---

## Objetivo

O ciclo chega à comunidade: brief territorial, alerta enriquecido, mapa, feed e notificações por preferência — com **bloco de fonte obrigatório**.

---

## Entregas

- Editor de brief (`territorial_briefs`)
- `TerritorialAlert` + `alert_updates` (timeline append-only)
- Jornada BFF `intelligence` (alerts, detail, preferences)
- Camada de sinais no mapa Flutter + detalhe do alerta
- Notificações `kind: intelligence` respeitando preferências
- Specs TI-301 / TI-302 / TI-303
- Seed cenário Socorro-SP (passos 1–7)

---

## Critérios de aceite

- [x] Publicar gera alerta + post ALERT + notificação por preferência
- [x] Bloco de fonte em 100% dos alertas derivados de provedor
- [x] Publicar sem validade → bloqueio; stale bloqueia publicação
- [x] Timeline registra updates (não edita in-place)
- [x] Cenário Socorro de ponta a ponta (teste `SignalReviewHttpIntegrationTests`: sinal → fila → ajuste → alerta no feed/mapa → notificação → atualização → encerramento)
- [x] Push FCM pendente: in-app + feed aceitos como entrega

---

## O que entrou (2026-12-18)

- **Publicação** (`IntelligencePublisher`): post `Alert` no feed com âncora no mapa (centro da área do sinal), tags `alerta` e `inteligencia`, título e gravidade ajustados pela curadoria, validade e o **bloco de fonte** (`Fonte: {atribuição} — {link}`). Sem validade não publica.
- **Notificação** `intelligence.alert` para as pessoas do território; o despacho respeita a preferência "alertas".
- **Linha do tempo** (`alert_updates`): só acrescenta (`Published`, `Update`, `Resolved`, `Expired`).
- **Jornada BFF** `intelligence`: `GET {territoryId}/intelligence/alerts`, `GET .../alerts/{id}` (com a linha do tempo) e `POST .../alerts/{id}/updates` (curadoria; `resolved` encerra).
- **Encerramento**: o alerta sai do feed e do mapa quando a curadoria encerra ou quando vence (varredura).
- **Publicação segura**: o post do alerta tem o mesmo id do alerta e é gravado (com mapa, auditoria e notificação) antes de o alerta virar "publicado"; se algo parar no meio, a varredura retoma sem duplicar. O post do alerta não se edita nem se apaga pelo feed (só pela linha do tempo). O app abre o alerta pelo post com `GET .../alerts/by-post/{postId}`.
- **Allowlist** `Intelligence:AutoPublishCategories` (vazia por padrão): publica sem revisão, com selo "Publicado automaticamente".
- **App**: tela do alerta (gravidade, validade, resumo, bloco de fonte, linha do tempo; curadoria adiciona atualização e encerra), aberta pelo post do feed ("Ver alerta, fonte e atualizações").

O "editor de brief" é o ajuste na decisão (título, resumo, gravidade, validade); não há entidade `territorial_briefs` separada. Preferências: usa a de alertas que já existe.

## Cenário de demonstração e alertas verificados (2026-12-18)

- `POST /api/v1/territories/{id}/intelligence/scenario` (só administração): três sinais fictícios (chuva forte com 6 h, enchente com 12 h, deslizamento sem validade) em cima do território, com a fonte "dados fictícios de demonstração · fonte: Arah", passam pela correlação, pela política e pela fila. Cobre os passos 1–7 do cenário Socorro no piloto sem depender do fornecedor: sinal → fila → decisão (inclusive informar validade) → alerta no feed e no mapa → aviso → atualização → encerramento.
- A notificação respeita a gravidade mínima da política do território; abaixo dela o alerta vai só ao feed e ao mapa.
- App: a tela **Alertas** mostra os alertas verificados (ativos e encerrados) do território, para todo mundo.

## Telas (2026-12-19)

Painel do alerta no cartão do feed; detalhe com mapa da área e "Ver no mapa"; encerrar com confirmação, separado de atualizar; datas relativas. A resposta do alerta traz `area` (oeste, sul, leste, norte e o centro).

## Referências

- [REALINHAMENTO_INTELIGENCIA_TERRITORIAL](./REALINHAMENTO_INTELIGENCIA_TERRITORIAL.md)
- [Protótipos](../handoff/inteligencia-territorial/Inteligencia%20Territorial%20-%20Prototipos.dc.html)
- [TI4](./TI4.md)
