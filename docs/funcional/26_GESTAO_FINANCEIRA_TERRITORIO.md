# Gestão Financeira do Território - Documentação Funcional

**Versão**: 1.0  
**Data**: 2026-12-05  
**Status**: ✅ **No app** — spec [`F55-gestao-financeira`](../specs/features/F55-gestao-financeira.spec.yaml), fase [FASE55](../backlog-api/FASE55.md)  
**Parte de**: [Documentação Funcional da Plataforma](./00_PLATAFORMA_ARAPONGA.md)

---

## 🎯 Visão Geral

O território cuida das próprias finanças sem depender do administrador do sistema. A curadoria nomeia moradores para a gestão financeira; quem é nomeado vê os números do território e ajusta os repasses.

## ✅ O que está no app hoje

- **Quem nomeia**: a curadoria escolhe moradores verificados (busca pelo nome), até `TerritoryFinance__MaxManagers` pessoas (padrão 3). O limite vale mesmo com nomeações ao mesmo tempo.
- **Quem vê**: só a gestão financeira (e o administrador do sistema) vê vendas pagas, valor vendido, taxa, divisão da taxa, saldo da plataforma no território e a configuração de repasses. A curadoria nomeia e tira, mas não vê os números.
- **Sair**: a curadoria tira alguém da gestão, e a própria pessoa também pode sair.
- **Período**: 7, 30 ou 90 dias no app (padrão `TerritoryFinance__OverviewDays`, máximo `TerritoryFinance__MaxOverviewDays`).
- **No app**: Serviços → Governança → Finanças do território, visível só para a curadoria e a gestão.

## 📚 Documentação Relacionada

- [Governança e votação](./13_GOVERNANCA_VOTACAO.md) · [Mercado](./06_MARKETPLACE.md) · [FASE55](../backlog-api/FASE55.md)
