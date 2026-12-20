# Ciclo territorial — da percepção ao aprendizado

**Data**: 2026-12-20  
**Status**: Onda 0 (discovery) ✅ · Onda 1 (Projetos) ✅ em PR · Onda 2 (Insights) 🔄 1ª entrega em PR · Ondas 3–5 ⏳  
**Specs**: [F63-projetos-territorio](../specs/features/F63-projetos-territorio.spec.yaml) · [F64-insights-territorio](../specs/features/F64-insights-territorio.spec.yaml)  
**ADR**: [ADR-026](../architecture/adrs/ADR-026-ciclo-territorial-projetos-insights.md)  
**Fases**: [FASE63 — Projetos do Território](../backlog-api/FASE63.md) · [FASE64 — Insights do Território](../backlog-api/FASE64.md)

O Ará já tem as peças de uma comunidade que se organiza: pedidos e ofertas, compras coletivas, trocas,
mercado, eventos, votações, recursos naturais, alertas e inteligência territorial. O que falta é o fio que
liga essas peças num ciclo:

```
Perceber → Compreender → Decidir → Realizar → Avaliar → Aprender → (Perceber)
```

Esta página registra a Onda 0: o que já existe, o que falta, onde cada coisa vai morar e em que ordem.
Não é um plano para cumprir de uma vez. Cada onda entrega uma jornada completa e utilizável.

---

## 1. Princípios aplicados às decisões

- **Território neutro**: `Territory` continua só geografia. Projetos, insights, recursos e memória ficam em
  domínios próprios que apontam para o território por `TerritoryId`.
- **Reutilizar antes de criar**: evento é evento (o mutirão é um `TerritoryEvent`), pedido é `Demand`,
  votação é `Voting`. O projeto **referencia** essas entidades; não as copia.
- **Sem dinheiro paralelo**: nenhum ledger, carteira ou provedor novo. Financiamento pelo fundo territorial
  depende da FASE61 e fica desligado; o projeto só registra o pedido e a decisão da governança.
- **Governança proporcional**: projeto pessoal ou de organização começa sem votação. Projeto comunitário
  que pede recursos do fundo precisa de aprovação da curadoria (e pode citar a votação que o sustenta).
- **Dado desconhecido é desconhecido**: Insights mostram "sem dados suficientes" em vez de número
  inventado. Nenhum placar universal de saúde do território.
- **IA sugere, gente decide**: regras determinísticas primeiro. Nenhuma sugestão age sozinha.
- **Sem métricas de vício**: o sucesso é cooperação realizada, não tempo de tela.

---

## 2. Matriz de capacidades — existentes × necessárias

Legenda: ✅ pronto · 🔄 parcial · ⏳ planejado em outra fase · ❌ não existe

| Etapa do ciclo | Capacidade necessária | O que existe hoje (domínio / API / app) | Situação | Onde entra |
|---|---|---|---|---|
| Perceber | Recursos naturais e corpos d'água | `NaturalAsset` + `WaterPointDetails` (Assets), curadoria WA-E1…E4, `MapEntity` colaborativo | 🔄 ponto sim, rio como linha não | Onda 4 (FASE24) |
| Perceber | Observações ambientais da comunidade | `HealthAlert` simples; confirmação comunitária prevista em TI-4 | 🔄 | Onda 4 (TI-4, FASE24) |
| Perceber | Sinais externos | TI-1…TI-3 (`ExternalSignal`, `SignalReview`, publicação de alerta) | ✅ | Insights leem |
| Perceber | Necessidades | `Demand` (Need/Offer/Trade), `GroupBuy` | ✅ 1ª entrega | Insights e Projetos referenciam |
| Perceber | Capacidades e recursos das pessoas | `Demand` direção Offer, lojas/itens do Mercado, `TerritoryAsset` | 🔄 sem inventário voluntário único | Onda 3 |
| Compreender | Painel consolidado | `metrics` (30 dias: membros, posts, eventos, vendas) | 🔄 só contagens | **Onda 2 (FASE64)** |
| Compreender | Insights com evidência, confiança e ação | — | ❌ | **Onda 2 (FASE64)** |
| Compreender | Oportunidades de cooperação | — | ❌ | Onda 3 (motor determinístico) |
| Decidir | Votações e eleições | `Voting`, `Vote`, `VotingCandidate`, governança no app | ✅ | Projetos referenciam |
| Decidir | Aprovação proporcional de projetos | curadoria eleita (`HasFullCapabilityAsync`) | 🔄 mecanismo existe, falta o objeto | **Onda 1** |
| Decidir | Planos e prioridades comunitárias | votação `ThemePrioritization` | 🔄 | Onda 5 |
| Realizar | Projetos do território | — (FASE24 previa `TERRITORY_ACTION`, nunca implementado) | ❌ | **Onda 1 (FASE63)** — absorve `TERRITORY_ACTION` |
| Realizar | Etapas, tarefas, marcos | — | ❌ | **Onda 1** |
| Realizar | Necessidades do projeto e contribuições voluntárias | — | ❌ | **Onda 1** |
| Realizar | Mutirão | `TerritoryEvent` + participação | ✅ | Projeto vincula evento |
| Realizar | Recursos financeiros | Asaas, split, fundo (`FeeSplitRule.TerritoryFundSharePercent`), gestão financeira | 🔄 fundo sem uso (FASE61) | Projetos só registram o pedido |
| Avaliar | Evidências e resultados | — | ❌ | **Onda 1** (linha do tempo com evidências e resultado) |
| Avaliar | Indicadores de impacto | — | ❌ | Onda 4 |
| Aprender | Memória territorial | TI-6 planejado (read model de memória) | ⏳ | Onda 5 — projeto concluído já gera registro estruturado (Onda 1) |
| Aprender | Conhecimento comunitário com consentimento | — | ❌ | Onda 5 |

### Sobreposições encontradas

- **FASE24 `TERRITORY_ACTION`** (planejado, nunca implementado) e o projeto territorial descrevem a mesma
  coisa. Decisão: a ação territorial **é** um projeto de categoria `Regeneration`/`Care`; FASE24 passa a
  apontar para FASE63.
- **TI-5** (mutirão/votação a partir de alerta) e **Projetos** (vínculo com evento/votação/alerta) se
  complementam: o vínculo do projeto aceita `Alert` como origem; TI-5 continua dono do `originAlertId`.
- **TI-6** (memória) e o "registro de aprendizado" do projeto: o projeto concluído grava o resultado e o
  aprendizado no próprio projeto (fonte de verdade); a memória da TI-6 lê dali.
- **`metrics`** e **Insights**: Insights não recalcula as métricas de 30 dias; reutiliza as fontes e acrescenta
  as dimensões que faltam.

---

## 3. Arquitetura-alvo

```
                ┌─────────────── App (Flutter) ───────────────┐
                │ Serviços → "Seu território": Visão do       │
                │ território (Insights) · Projetos · (Onda 3+) │
                └───────────────────────┬─────────────────────┘
                                        │ BFF (proxy por prefixo + cache de GET)
                ┌───────────────────────▼─────────────────────┐
                │ API                                          │
                │  ProjectsController  TerritoryInsightsController
                └──────┬───────────────────────────┬──────────┘
                       │                           │ leitura (read model, sem cópia)
          ┌────────────▼──────────┐   ┌────────────▼──────────────────────────────┐
          │ TerritoryProjectService│   │ TerritoryInsightsService                  │
          │ (escrita, regras)      │   │ Demands · GroupBuys · Stores · Events ·   │
          │ ITerritoryProjectStore │   │ Votings · NaturalAssets · HealthAlerts ·  │
          └────────────┬──────────┘   │ Projects                                  │
                       │               └───────────────────────────────────────────┘
          ┌────────────▼──────────┐
          │ Postgres (SQL) / memória│  tabelas territory_project_*
          └───────────────────────┘
```

- **Escrita**: um serviço por domínio (`TerritoryProjectService`), store por SQL no padrão do
  `PostgresPlaceClaimStore` (migração SQL, sem mudar o modelo do EF; agregado em `jsonb` com versão) e versão
  em memória para testes e dev.
- **Leitura agregada**: `TerritoryInsightsService` monta um read model na hora, a partir dos repositórios
  existentes, com cache curto do BFF. Sem banco especializado, sem fila, sem microserviço. Se o custo crescer,
  o próximo passo é materializar por evento de domínio (outbox já existe), não antes.
- **Vínculos**: `ProjectLink(kind, targetId)` com validação de existência e de território no momento do
  vínculo. A fonte de verdade continua no domínio de origem.

---

## 4. Modelo de domínio — Projetos (Onda 1)

| Conceito | Papel | Observações |
|---|---|---|
| `TerritoryProject` | a iniciativa | título, objetivo, justificativa, categoria, origem (pessoal, organização, comunidade), pedido ao fundo (sim/não), visibilidade, lugar (ponto ou `MapEntity`), situação, resultado, aprendizado, versão (concorrência) |
| `ProjectParticipant` | quem faz | papel: responsável, colaborador, participante; entrar e sair por conta própria; responsável promove ou retira |
| `ProjectStep` | etapas e tarefas | tipo marco ou tarefa, ordem, depende de outra etapa (opcional), responsável (opcional), prazo, situação |
| `ProjectNeed` | o que falta | tipo: material, ferramenta, serviço, conhecimento, transporte, voluntários; quantidade e unidade; situação |
| `ProjectContribution` | oferta voluntária | pessoa oferece para uma necessidade (ou em geral); responsável confirma ou recusa; quem ofereceu retira |
| `ProjectLink` | ligação com o resto do Ará | evento, pedido/oferta/troca (`Demand`), compra coletiva, votação, recurso natural, lugar do mapa, alerta |
| `ProjectUpdate` | linha do tempo | nota, evidência, mudança de situação, etapa concluída, contribuição confirmada — nunca apagada |

Situações do projeto: `Proposed` (aguarda curadoria, só para comunitário com fundo) → `Active` →
`Completed` | `Cancelled`; qualquer encerrado pode ir para `Archived`.

Quem pode o quê:

| Ação | Quem |
|---|---|
| Criar | morador verificado do território |
| Ver projeto público | qualquer pessoa com acesso ao território |
| Ver projeto "só moradores" | moradores |
| Entrar, oferecer contribuição | membro do território (não bloqueado pelo responsável) |
| Editar, etapas, necessidades, vínculos, confirmar contribuição, concluir, cancelar | responsáveis |
| Atualizar tarefa atribuída a si | quem recebeu a tarefa |
| Aprovar ou recusar projeto comunitário com fundo; arquivar | curadoria eleita ou administração |

---

## 5. Insights do Território (Onda 2)

Quatro dimensões — Economia local, Comunidade, Natureza e regeneração, Governança — com contagens reais das
fontes e **insights** gerados por regras determinísticas e públicas (catálogo na [FASE64](../backlog-api/FASE64.md)).

Cada insight traz: o que foi identificado, por que importa, evidências (contagens e referências às
entidades de origem), data de atualização, confiança (`alta` quando vem de contagem direta; `média` quando
depende de texto parecido) e limitações, e uma ação recomendada com destino no app.

Exemplos de regras da 1ª entrega:

- **Pedidos parecidos** (pedidos abertos de 3+ pessoas diferentes com a mesma palavra principal no título) →
  "Organizar uma compra coletiva" ou "Criar um projeto".
- **Pedido com oferta compatível** (pedido aberto e oferta ativa com a mesma palavra principal) → "Responder
  ao pedido".
- **Projeto com necessidades em aberto** → "Contribuir com o projeto".
- **Alertas recorrentes no mesmo lugar** (2+ alertas ativos no território) → "Criar projeto de cuidado".
- **Votação aberta** → "Participar da decisão".

Sem dado na fonte, a dimensão aparece como "sem dados suficientes".

---

## 6. Experiência — um hub, não uma aba por capacidade

- A aba **Serviços** ganha no topo a seção **"Seu território"** com **Visão do território** (Insights) e
  **Projetos**. Ondas 3–5 entram nessa mesma seção (Recursos e capacidades, Saúde e regeneração, Memória).
- Navegação contextual: insight → projeto/pedido/evento/votação; projeto → evento, pedido, lugar no mapa,
  votação; necessidade → contribuição.
- Design system do app (`ArahPage`, tokens), textos em `app_pt.arb`/`app_en.arb`, estados vazios e de erro.

---

## 7. Ondas — revisadas com as dependências reais

| Onda | Entrega | Depende de | Fase / spec |
|---|---|---|---|
| 0 | Esta página, ADR-026, specs F63/F64, fases, issues | — | ✅ |
| 1 | Projetos: criar, descobrir, participar, etapas e tarefas, necessidades e contribuições, vínculos (evento, pedido, compra coletiva, votação, recurso natural, lugar, alerta), linha do tempo com evidências, concluir com resultado e aprendizado, aprovação proporcional | Demands, Events, Votings, Assets, Map | FASE63 / F63 |
| 2 | Insights: painel por dimensão, insights determinísticos com evidência e ação, navegação contextual | Onda 1 (projetos como fonte) | FASE64 / F64 |
| 3 | Recursos e capacidades: disponibilidade voluntária (comercializável, compartilhável, emprestável, doável, bem comum), retirada da oferta, motor de oportunidades configurável e contestável | Demands (Offer), Mercado, Assets | [FASE65](../backlog-api/FASE65.md) / F65 — 1ª entrega |
| 4 | Regeneração e impacto: observações ambientais (TI-4/FASE24), histórico por recurso natural, projetos regenerativos ligados ao recurso, indicadores de resultado | TI-4, FASE24 24.0 | FASE24 + TI-4 |
| 5 | Memória e governança: memória territorial (TI-6) alimentada pelos projetos, conhecimento com consentimento, planos e prioridades, decisão → execução, prestação de contas | TI-6, FASE61 (fundo) | TI-6 + FASE61 |

Mudança em relação ao pedido original: a Onda 4 não cria um domínio de "observação" novo — ela entra pela
TI-4 (verificação comunitária) e pela tarefa 24.1 da FASE24, que já estão especificadas.

---

## 8. Cenário Socorro (Rio do Peixe) — o que cada onda cobre

| Passo | Onda |
|---|---|
| 1–2 Observações e confirmações do Rio do Peixe | 4 (TI-4) — hoje, alerta publicado pela TI-3 |
| 3 Insight identifica oportunidade | 2 |
| 4 Projeto de regeneração | 1 |
| 5 Necessidades: mudas, ferramentas, transporte | 1 |
| 6 Recursos existentes como possíveis contribuições | 1 (ofertas de vizinhos vinculadas) → 3 (sugestão automática) |
| 7 Moradores manifestam interesse | 1 |
| 8 Mutirão pelo sistema de eventos | 1 (vínculo com `TerritoryEvent`) |
| 9 Proposta de financiamento à governança | 1 (aprovação da curadoria; dinheiro desligado até FASE61) |
| 10 Atividades e evidências | 1 |
| 11 Resultados atualizam indicadores | 2 (contagens) → 4 (indicadores de impacto) |
| 12 Conhecimento na memória territorial | 1 (aprendizado no projeto) → 5 (memória) |

Dados fictícios sempre marcados "(demonstração)".

---

## 9. Riscos

| Risco | Mitigação |
|---|---|
| Superapp confuso | uma seção "Seu território" no hub existente; nada de abas novas |
| Insight errado vira verdade | regra pública, evidência e confiança em cada insight; "sem dados" em vez de número inventado |
| Inventário vira vigilância de patrimônio (Onda 3) | só o que a pessoa oferece, com visibilidade e retirada |
| Localização sensível (nascentes) | vínculo do projeto respeita a sensibilidade do recurso natural; projeto só mostra o lugar que a pessoa marcou |
| Dinheiro sem controle | fundo desligado até FASE61; projeto registra pedido e decisão, não movimenta valor |
| Custo de leitura dos insights | read model sob demanda com cache do BFF; materializar só quando medido |
