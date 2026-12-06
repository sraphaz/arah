# Entregas entre Vizinhos - Documentação Funcional

**Versão**: 1.0  
**Data**: 2026-12-05  
**Status**: 🔄 **1ª entrega no app** (2026-12-04) — spec [`F21-entregas`](../specs/features/F21-entregas.spec.yaml), fase [FASE21](../backlog-api/FASE21.md)  
**Parte de**: [Documentação Funcional da Plataforma](./00_PLATAFORMA_ARAPONGA.md)

---

## 🎯 Visão Geral

Moradores levam coisas uns para os outros dentro do território. Quem precisa pede; quem tem veículo e tempo entrega. O dinheiro, por enquanto, é combinado entre as duas pessoas.

## ✅ O que está no app hoje

- **Entregadores**: só moradores se cadastram, com o veículo (a pé, bicicleta, moto, carro) e a disponibilidade. Coisa grande só vai de carro.
- **Pedir**: qualquer membro pede uma entrega com onde buscar, onde entregar, o que é, o tamanho e quanto paga (ou "a combinar").
- **Avisos**: os entregadores disponíveis que conseguem levar são avisados, menos quem pediu e quem foi bloqueado. A residência é conferida de novo ao avisar e ao aceitar.
- **Aceitar**: só um entregador leva. O aceite é atômico no banco: com vários aceitando ao mesmo tempo, os outros recebem conflito.
- **Retirar e entregar**: só quem aceitou, nesta ordem. Quem pediu é avisado a cada passo e conversa pela mensagem direta.
- **Desistir e cancelar**: o entregador desiste antes de retirar (o pedido volta a ficar aberto); quem pediu cancela antes da retirada.
- **No app**: Serviços → Entregas, com as abas Pedidos, Entregar e Corridas.

## 🔜 Próximas entregas

Rotas otimizadas, rastreio ao vivo, pagamento pelo app e governança dos entregadores pela curadoria.

## 📚 Documentação Relacionada

- [FASE21](../backlog-api/FASE21.md) · [Mensagens (Chat)](./07_CHAT.md) · [Territórios e vínculos](./02_TERRITORIOS_MEMBERSHIPS.md)
