# Fase 60: App — Papel do Implementador

**Duração**: 2 semanas (14 dias úteis)  
**Prioridade**: 🟡 P1  
**Onda**: S3  
**Depende de**: FASE55, FASE57  
**Estimativa Total**: 56 horas  
**Status**: ⏳ Pendente  
**Handoff**: [Adendo A5, A12](../handoff/arquitetura-c4/Adendo%20de%20Monetizacao%20-%20Handoff%20Arah.dc.html)

---

> **Revisão (2026-12-21)**: a [ADR-027](../architecture/adrs/ADR-027-modelo-economico-duas-camadas.md) (aceita em 2026-12-21) substitui o implementador por **parceiros locais**. Com a aprovação, esta fase vira a visão leve do **painel do parceiro** no app. Ver [FASE66](./FASE66.md).


## Objetivo

Visão **leve** no app mobile para implementadores: repasse do mês, alertas de onboarding, atalho ao painel de transparência e saúde básica da rede — sem replicar o cockpit web.

---

## Funcionalidades

1. **Dashboard implementador** — KPIs resumidos (receita, repasse, comércios ativos)
2. **Alertas** — onboarding pendente, payout processado, health degradado
3. **Atalhos** — abrir cockpit web, painel transparência, convidar comércio
4. **Notificações push** — eventos operacionais críticos

---

## Princípio UX

- Mobile-first; informação densa evitada
- Ações complexas redirecionam ao cockpit web
- Mesmo design system e tokens do app morador

---

## Critérios de aceite

- [ ] Papel implementador ativável após verificação (Programa Implementadores)
- [ ] Próximo repasse visível no app
- [ ] Push para payout e alertas de onboarding
- [ ] Deep link para cockpit e transparência
- [ ] Morador comum não vê UI de implementador

---

## Referências

- [FASE57](./FASE57.md) · [Programa Implementadores](../handoff/arquitetura-c4/Programa%20de%20Implementadores%20Arah.dc.html)

## Adendo — cliente único e papel implementador (2026-12-05)

[TE-09/23](../handoff/territorial-expansion/BACKLOG.md) e [interfaces M01–M04](../handoff/territorial-expansion/INTERFACES.md): manter BFF-only, descoberta segura de célula, troca de contexto e token audience; preservar jornadas atuais. Visão leve implementador, wizard no portal web inicialmente.
