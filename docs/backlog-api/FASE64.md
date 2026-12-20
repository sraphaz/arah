# Fase 64: Insights do Território

**Prioridade**: 🟢 P1 (ciclo territorial — Compreender)  
**Depende de**: [FASE63](./FASE63.md) (projetos como fonte), FASE17, FASE19, FASE25 (métricas), TI-3  
**Spec**: [F64-insights-territorio](../specs/features/F64-insights-territorio.spec.yaml) · **ADR**: [ADR-026](../architecture/adrs/ADR-026-ciclo-territorial-projetos-insights.md)  
**Status**: ⏳ Pendente (Onda 2)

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
| `pending-project-approval` | projeto comunitário aguardando decisão (só para a curadoria) | Decidir o projeto | alta |

Regras novas entram no catálogo com teste. Nenhuma regra age sozinha.

## Critérios de aceite

Ver AC-F64-1…6 na spec.
