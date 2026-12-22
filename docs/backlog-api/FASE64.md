# Fase 64: Insights do Território

> **Reconciliação (21/12/2026):** os Insights passam a ler os projetos da main (`Project`, FASE63) pelo `IProjectRepository`. A regra `pending-project-approval` sai (a main não tem aprovação de projeto pela curadoria); o indicador `proposed_projects` passa a contar projetos em formação. A demonstração do ciclo (`cycle-demo`) não foi trazida. Substitui o PR #662.

**Prioridade**: 🟢 P1 (ciclo territorial — Compreender)  
**Depende de**: [FASE63](./FASE63.md) (projetos como fonte), FASE17, FASE19, FASE25 (métricas), TI-3  
**Spec**: [F64-insights-territorio](../specs/features/F64-insights-territorio.spec.yaml) · **ADR**: [ADR-026](../architecture/adrs/ADR-026-navegacao-territorio-vivo.md)  
**Status**: 🔄 1ª entrega (Onda 2): painel, regras do catálogo, API `territories/{id}/insights`, BFF e app

---

## Objetivo

Visão consolidada e acionável do território, calculada sobre os módulos existentes, sem copiar dados.

## Dimensões e fontes

| Dimensão | Fontes |
|---|---|
| Economia local | pedidos e ofertas (`Demand`), trocas, compras coletivas, lojas ativas |
| Comunidade | projetos, eventos próximos, necessidades de projetos |
| Natureza e regeneração | recursos naturais, alertas ativos, projetos de regeneração |
| Governança | votações abertas, projetos propostos aguardando decisão |

## Catálogo de regras (1ª entrega)

| Regra | Gatilho | Ação | Confiança |
|---|---|---|---|
| `similar-needs` | pedidos abertos de 3+ pessoas diferentes com a mesma palavra principal no título (sem janela de tempo: só os abertos contam) | Organizar compra coletiva / criar projeto | média (texto) |
| `need-meets-offer` | pedido aberto e oferta ativa com a mesma palavra principal | Responder ao pedido | média (texto) |
| `project-needs-help` | projeto ativo com necessidade em aberto | Contribuir com o projeto | alta |
| `alerts-call-for-care` | 2+ alertas ativos | Criar projeto de cuidado | média |
| `open-decision` | votação aberta | Participar da decisão | alta |

Regras novas entram no catálogo com teste. Nenhuma regra age sozinha.

## Primeira entrega

- `TerritoryInsightsService` lê na hora pedidos/ofertas/trocas, compras coletivas, lojas, eventos dos próximos 30 dias, projetos, recursos naturais publicados, alertas confirmados e votações abertas, só do território e só o que quem vê pode ver.
- Fonte que falha vira indicador indisponível (`value: null`); leitura limitada a 200 linhas por fonte (`capped`).
- "Pedidos parecidos" exige 3+ pessoas diferentes (uma pessoa repetindo não é padrão).
- App: Serviços → Seu território → Visão do território, com sugestões (evidência, confiança, limitação, ação) e números por dimensão.

## Próximas entregas

- Tendências por período quando houver histórico suficiente.
- Agrupar alertas por lugar (depende de geolocalização dos alertas, TI-4).
- Regras configuráveis por território e "não mostrar esta sugestão" (Onda 3, motor de oportunidades).

## Critérios de aceite

Ver AC-F64-1…6 na spec.
