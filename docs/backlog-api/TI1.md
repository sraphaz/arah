# TI-1: Fundação — domínio + adapter World Monitor

**Duração**: ~4 semanas  
**Prioridade**: 🔴 P0  
**Trilha**: Inteligência Territorial  
**Depende de**: TI-0 (fixtures; jurídico pode seguir em paralelo)  
**Ancora fases**: [FASE44](./FASE44.md) (integrações), baseline [FASE4](./FASE4.md)  
**Status**: ✅ Entregue (1ª entrega 2026-12-17; flag por território 2026-12-18) — ingestão, normalização, dedup, cota, emergência e adaptador World Monitor (fixtures; REST opcional); specs [TI-101](../specs/features/TI-101-ingestao-sinais.spec.yaml), [TI-102](../specs/features/TI-102-cota-emergencia.spec.yaml), [TI-103](../specs/features/TI-103-adapter-world-monitor.spec.yaml)  
**Handoff**: [Handoff de Desenvolvimento](../handoff/inteligencia-territorial/Inteligencia%20Territorial%20-%20Handoff%20de%20Desenvolvimento.dc.html) · [Integração WM](../handoff/inteligencia-territorial/Inteligencia%20Territorial%20-%20Integracao%20World%20Monitor.dc.html)

---

## Objetivo

Domínio + adapter + persistência **sem UI**: a plataforma passa a receber, normalizar e deduplicar sinais externos. World Monitor é o 1º `SignalProvider` (só em Infrastructure).

---

## Entregas

- Namespace `Domain` / `Application` Intelligence (ports agnósticos de provedor)
- Adapter REST `Infrastructure/Intelligence/Providers/WorldMonitor/`
- Migrations: `signal_providers`, `external_signals`, `intelligence_policies`, `provider_quota_ledger`
- Flags: `INTELLIGENCE`, `INTELLIGENCE_CATEGORY_*`
- Quota ledger + health probe + `emergencyOff`
- Specs TI-101 / TI-102 / TI-103
- Jobs: `IngestSignalsJob` (dry-run), `ProviderHealthProbeJob`, `QuotaLedgerRollupJob`

---

## Critérios de aceite

- [x] Sinal do mock persiste normalizado e deduplicado (geometria válida, hash estável) — TI-101
- [x] Quota conta; bloqueio preventivo no teto; alarme 80% — TI-102
- [x] `emergencyOff` corta ingestão em menos de 1 min (na hora, antes do próximo sinal) — TI-102
- [x] Zero chamada real ao WM em CI (fixtures por padrão; REST só com modo, URL e chave) — TI-103
- [x] Territory permanece sem lógica social/de inteligência

---

## O que entrou na 1ª entrega (2026-12-17)

- **Núcleo agnóstico**: `Arah.Domain/Intelligence` (`ExternalSignal`, área, saúde) e as portas `ISignalProvider` e `IIntelligenceStore` em `Arah.Application/Interfaces/Intelligence`.
- **Normalização** (`SignalNormalizer`): área válida, título e id obrigatórios, tamanhos limitados, severidade na escala comum (`info`, `watch`, `warning`, `emergency`), datas em UTC, atribuição de cada sinal e hash SHA-256 estável do conteúdo.
- **Ingestão** (`SignalIngestionService`): dedup por provedor+id e por hash; cota diária por provedor com alarme e bloqueio preventivo; desligamento de emergência gravado (com o Postgres vale para todas as instâncias; em memória, só para o processo) ou pela configuração; a cota é reservada antes de buscar numa operação só, então instâncias concorrentes não passam do teto; saúde dos provedores.
- **World Monitor** (`Infrastructure/Intelligence/Providers/WorldMonitor`): respostas gravadas da TI-0 (vão no build; teste confere que são iguais às de `docs/contracts`) ou REST com `X-WorldMonitor-Key`.
- **Postgres** (migração `AddIntelligenceFoundation`): `external_signals`, `provider_quota_ledger`, `intelligence_policies`, `signal_providers`.
- **Rotina** `IntelligenceIngestionWorker` (a cada `Intelligence:IngestMinutes`) e **admin** `GET /api/v1/admin/intelligence` e `POST /api/v1/admin/intelligence/emergency-off` (SystemAdmin; `off` obrigatório; auditado com commit).

Configuração (tudo desligado por padrão):

```
Intelligence__Enabled=true
Intelligence__Providers__world-monitor__Enabled=true
Intelligence__Providers__world-monitor__Mode=fixture   # ou rest (com BaseUrl e ApiKey em segredo)
Intelligence__DefaultDailyQuota=200
Intelligence__QuotaAlarmRatio=0.8
```

**Complemento (2026-12-18)**: a flag por território entrou como `INTELLIGENCEENABLED` (Funções do território), junto com a TI-2. Categorias por território entraram na política do território ([TI-202](../specs/features/TI-202-politica-territorio.spec.yaml), tela "Política da inteligência"), em vez de uma flag por categoria. O ledger já é por dia (sem rollup necessário).

**TI-701 (2026-12-18)** — [spec](../specs/features/TI-701-contrato-provedor.spec.yaml): o CI confere as respostas gravadas contra o formato que o adaptador lê e o pin de versão (`WorldMonitorApi.ContractVersion` = `info.version` do snapshot). Cada busca grava um resumo (`signal_provider_runs`); resposta sem as listas combinadas, ou com metade ou mais dos itens ilegível, vira aviso de quebra de contrato no painel da administração (app: Política da inteligência → Operação), com log e auditoria. A comparação com a OpenAPI completa do fornecedor continua manual, quando houver contrato e rede autorizada.

## Referências

- [REALINHAMENTO_INTELIGENCIA_TERRITORIAL](./REALINHAMENTO_INTELIGENCIA_TERRITORIAL.md)
- [TI0](./TI0.md) · [TI2](./TI2.md) · ADR-TI-01/02 (handoff)
