# Fase 21: Sistema de Entregas Territoriais

**Duração**: 4 semanas (28 dias úteis)  
**Prioridade**: 🟡 ALTA (Autonomia comunitária e otimização de recursos)  
**Depende de**: Fase 6 (Marketplace), Fase 7 (Payout)  
**Estimativa Total**: 160 horas  
**Status**: 🔄 Em andamento — 1ª entrega em 2026-12-04 (spec [`F21-entregas`](../specs/features/F21-entregas.spec.yaml)): entregadores do território, pedir, aceitar (um só, atômico), retirar, entregar, desistir, cancelar e avisos; pagamento combinado entre as partes. 2ª entrega (2026-12-31, só API): o entregador mostra onde está a quem pediu, durante a corrida. Rotas e pagamento pelo app ficam para as próximas entregas. Os itens abaixo são o plano original.  
**Nota**: Renumerada de Fase 16 para Fase 21 (Onda 4: Economia Local Completa)

---

## 🎯 Objetivo

Implementar sistema de **entregas territoriais** que permite:
- Usuários se cadastrarem como **entregadores** do território
- Otimização de rotas para economizar recursos naturais e tempo
- Integração com marketplace (entregas de pedidos)
- Rastreamento de entregas em tempo real
- Pagamento justo para entregadores
- Governança comunitária (entregadores verificados pela comunidade)

**Princípios**:
- ✅ **Autonomia Comunitária**: Entregadores são membros da comunidade
- ✅ **Otimização de Recursos**: Rotas otimizadas reduzem consumo de combustível/tempo
- ✅ **Economia Local**: Dinheiro circula dentro do território
- ✅ **Sustentabilidade**: Menos deslocamentos, mais eficiência

---

## 📋 Contexto e Requisitos

### Estado Atual
- ✅ Marketplace funcional (pedidos, checkout)
- ✅ Sistema de payout implementado
- ❌ Não existe sistema de entregas
- ❌ Pedidos precisam ser retirados presencialmente

### Requisitos Funcionais

#### 1. Papel de Entregador
- ✅ Usuário pode se cadastrar como entregador do território
- ✅ Verificação comunitária (entregadores verificados)
- ✅ Capacidades do entregador:
  - Modalidade de transporte (bicicleta, moto, carro, a pé)
  - Raio de atuação (km)
  - Disponibilidade (horários)
  - Taxa de entrega (configurável)
- ✅ Histórico de entregas e avaliações

#### 2. Sistema de Entregas
- ✅ Criar entrega para pedido do marketplace
- ✅ Atribuir entregador (automático ou manual)
- ✅ Otimização de rotas (múltiplas entregas)
- ✅ Rastreamento em tempo real
- ✅ Confirmação de entrega (assinatura digital, foto)
- ✅ Status da entrega (Pendente, Em Rota, Entregue, Cancelada)

#### 3. Otimização de Rotas
- ✅ Agrupar entregas próximas
- ✅ Calcular rota otimizada (menor distância/tempo)
- ✅ Considerar modalidade de transporte
- ✅ Reduzir deslocamentos (economia de recursos)
- ✅ Integração com mapas (Google Maps, OpenStreetMap)

#### 4. Pagamento para Entregadores
- ✅ Taxa de entrega configurável
- ✅ Pagamento proporcional à distância/complexidade
- ✅ Integração com sistema de payout (Fase 7)
- ✅ Histórico de pagamentos

#### 5. Governança Comunitária
- ✅ Entregadores verificados pela comunidade (votação)
- ✅ Avaliações de entregadores
- ✅ Sistema de reputação
- ✅ Suspensão/remoção de entregadores (se necessário)

---

**Nota**: Este arquivo foi criado para receber o conteúdo de Entregas que estava em FASE16.md. O conteúdo completo será movido posteriormente.

---

**Status**: ⏳ **FASE 21 PENDENTE**  
**Depende de**: Fases 6, 7 (Marketplace, Payout)  
**Crítico para**: Autonomia Comunitária e Otimização de Recursos

---

## 1ª entrega (2026-12-04)

Entregadores do território, pedidos de entrega com aceite atômico, retirada, entrega, desistência, cancelamento e avisos; app com as três abas do `DeliveryScreen`. Spec [`F21-entregas`](../specs/features/F21-entregas.spec.yaml). Ficam para depois: otimização de rotas, rastreamento ao vivo, pagamento pelo app (com o provedor e o "Receber pelo Arah") e verificação comunitária dos entregadores.

- [x] Concorrência coberta em teste: vários entregadores aceitando ao mesmo tempo, só um leva (2026-12-05)
