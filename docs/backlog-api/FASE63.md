# Fase 63: Projetos do Território

**Prioridade**: 🟢 P1 (ciclo territorial — Realizar)  
**Depende de**: FASE19 (demandas), eventos, governança, FASE24 24.0 (recursos naturais), mapa  
**Spec**: [F63-projetos-territorio](../specs/features/F63-projetos-territorio.spec.yaml) · **ADR**: [ADR-026](../architecture/adrs/ADR-026-ciclo-territorial-projetos-insights.md)  
**Status**: 🔄 Em andamento (Onda 1)  
**Absorve**: `TERRITORY_ACTION` da [FASE24](./FASE24.md)

---

## Objetivo

Uma iniciativa pessoal, de organização ou comunitária que produz resultado concreto no território, com
pessoas, etapas, necessidades, contribuições voluntárias, vínculos com o que já existe e registro do
resultado e do aprendizado. Contexto: [ciclo territorial](../territorial-cycle/README.md).

## Entregas da Onda 1

| # | Entrega | Status |
|---|---|---|
| 63.1 | Domínio, store SQL + memória, migração | ✅ |
| 63.2 | Serviço com regras de acesso, governança proporcional e concorrência | ✅ |
| 63.3 | API `api/v1/territories/{id}/projects` + BFF | ✅ |
| 63.4 | App: Seu território → Projetos (lista, criar, detalhe, etapas, necessidades, contribuições, pessoas, vínculos, linha do tempo, encerrar) | ✅ |
| 63.6 | Exportação e exclusão de conta (LGPD) levam os projetos da pessoa | ✅ |
| 63.5 | Demonstração em Socorro (Rio do Peixe) com dados marcados "(demonstração)" | ✅ (`POST territories/{id}/cycle-demo`, botão da administração na Visão do território) |

## Fora desta fase

- Dinheiro do fundo (FASE61). O projeto registra o pedido e a decisão; não movimenta valor.
- Sugestão automática de contribuições (Onda 3).
- Memória territorial consultável (TI-6 / Onda 5) — o projeto já guarda resultado e aprendizado.

## Critérios de aceite

Ver AC-F63-1…9 na spec.
