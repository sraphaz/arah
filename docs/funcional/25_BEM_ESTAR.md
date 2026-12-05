# Bem-estar (Espaços, Profissionais e Agenda) - Documentação Funcional

**Versão**: 1.0  
**Data**: 2026-12-05  
**Status**: ✅ **Entregue** — spec [`F51-bem-estar`](../specs/features/F51-bem-estar.spec.yaml), fase [FASE51](../backlog-api/FASE51.md)  
**Parte de**: [Documentação Funcional da Plataforma](./00_PLATAFORMA_ARAPONGA.md)

---

## 🎯 Visão Geral

Espaços de bem-estar (estúdio, sala, casa holística) publicam a agenda; profissionais oferecem aulas, sessões e vivências; moradores, e visitantes quando o serviço é aberto a eles, agendam e pagam pelo app.

## ✅ O que está no app hoje

- **Espaços**: quem cuida do espaço aceita ou recusa cada profissional antes de ele abrir horários ali (configurável).
- **Serviços**: preço, vagas, público (moradores ou também visitantes), duração e forma de pagamento; horários avulsos ou que se repetem toda semana (até 12 semanas, pulando conflitos).
- **Agendar**: a vaga fica guardada até o Pix cair; vagas e horários são travados no banco, então não há vaga vendida duas vezes nem horário sobreposto.
- **Dinheiro**: o profissional recebe o valor menos a taxa da plataforma depois do atendimento. Cancelamento devolve o dinheiro dentro do prazo de cada serviço; o profissional cancelando sempre devolve. Cada estorno trava a cobrança, então nunca devolve duas vezes.
- **Depois da sessão**: avaliação (uma por reserva, até 30 dias), com fotos.
- **LGPD**: excluir a conta cancela horários e reservas abertos e devolve o que foi pago; os dados entram na exportação.
- **Configuração**: taxa, prazos, tetos, visitantes e categorias vêm de `Wellness__*`, validados na partida.

## 📚 Documentação Relacionada

- [FASE51](../backlog-api/FASE51.md) · [Pagamentos](../ops/PAGAMENTOS_PROVEDOR.md)
