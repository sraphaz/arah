# Trocas Comunitárias - Documentação Funcional

**Versão**: 1.0  
**Data**: 2026-12-05  
**Status**: 🔄 **1ª entrega no app** (2026-12-04) — spec [`F20-trocas`](../specs/features/F20-trocas.spec.yaml), fase [FASE20](../backlog-api/FASE20.md)  
**Fase**: 20  
**Prioridade**: 🟡 Alta (Economia Local)  
**Parte de**: [Documentação Funcional da Plataforma](./00_PLATAFORMA_ARAPONGA.md)

---

## ✅ O que está no app hoje

- Moradores publicam o que dão e o que querem em troca (campo obrigatório, sem valor em dinheiro), com fotos e vídeo.
- Vizinhos propõem o que oferecem; quem publicou escolhe a proposta e combina pela mensagem. Usa o mesmo fluxo das Demandas, com lista própria (abertas e minhas).
- **Próximas entregas**: combinação automática entre o que um dá e o outro quer, eventos de troca, complemento em moeda territorial e gamificação.

O restante deste documento descreve a visão completa da funcionalidade; o que ainda não está no app aparece em **Próximas entregas** acima.

---

## 🎯 Visão Geral

O sistema de **Trocas Comunitárias** permite troca direta de itens e serviços entre membros da comunidade, sem necessariamente usar moeda.

### Objetivo

Permitir que:
- **Moradores** troquem itens e serviços diretamente
- **Economia circular** seja facilitada
- **Recursos** sejam compartilhados e reutilizados
- **Comunidade** fortaleça vínculos através de trocas

---

## 💼 Função de Negócio

### Para Usuários

- Cadastrar itens/serviços para troca
- Buscar itens/serviços disponíveis para troca
- Propor trocas
- Negociar termos da troca
- Confirmar troca realizada

### Para a Comunidade

- **Economia Circular**: Reutilização de recursos
- **Sustentabilidade**: Reduz consumo e desperdício
- **Vínculos**: Fortalece relações comunitárias

---

## 🏗️ Elementos da Arquitetura (Planejados)

### Entidades Principais

#### TradeItem (Item para Troca)
- **Propósito**: Item ou serviço disponível para troca
- **Tipos**: ITEM, SERVICE
- **Status**: AVAILABLE, TRADED, CANCELLED

#### TradeProposal (Proposta de Troca)
- **Propósito**: Proposta de troca entre usuários
- **Status**: PENDING, ACCEPTED, REJECTED, CANCELLED

#### Trade (Troca)
- **Propósito**: Troca confirmada
- **Status**: PENDING, COMPLETED, CANCELLED

---

## 🔄 Fluxos Funcionais (Planejados)

### Fluxo: Realizar Troca

```
Usuário A → Cadastra Item para Troca → 
Usuário B → Visualiza Item → Propoe Troca → 
Usuário A → Aceita Proposta → Troca Confirmada → 
Troca Realizada → Ambos Confirmam → Troca Completa
```

---

## ⚙️ Regras de Negócio (Planejadas)

1. **Permissões**: Apenas moradores verificados podem criar trocas
2. **Negociação**: Termos podem ser negociados antes de confirmar
3. **Confirmação**: Ambos devem confirmar para completar troca
4. **Avaliação**: Sistema de avaliação opcional após troca

---

## 📚 Documentação Relacionada

- **[Plataforma Arah](./00_PLATAFORMA_ARAPONGA.md)** - Visão geral
- **[Marketplace](./06_MARKETPLACE.md)** - Sistema complementar
- **[Demandas e Ofertas](./17_DEMANDAS_OFERTAS.md)** - Sistema relacionado

---

**Última Atualização**: 2026-01-28  
**Versão**: 1.0  
**Status**: ⏳ Planejada - Não Implementada
