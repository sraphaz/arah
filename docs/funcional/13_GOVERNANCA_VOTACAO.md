# Governança e Votação - Documentação Funcional

**Versão**: 1.0  
**Data**: 2026-12-05  
**Status**: Funcionalidade Implementada  
**Parte de**: [Documentação Funcional da Plataforma](./00_PLATAFORMA_ARAPONGA.md)

---

## 🆕 Atualizações de dezembro de 2026

- **Eleição de curadoria**: novo tipo de votação com candidatos moradores; ao fechar, os mais votados (até o número de vagas configurado) viram curadores. Num território em fundação, a eleição encerra a curadoria provisória ([spec](../specs/features/F14-eleicao-curadoria.spec.yaml)).
- **Gestão financeira**: a curadoria nomeia e tira quem cuida das finanças do território ([doc](./26_GESTAO_FINANCEIRA_TERRITORIO.md)).
- **Denúncias**: posts, pessoas e conteúdo das funções da comunidade, com o que e o porquê na fila da curadoria ([spec](../specs/features/F14-denuncia-conteudo.spec.yaml)).

---

## 🎯 Visão Geral

A **Governança e Votação** permite que comunidades tomem decisões coletivas de forma transparente e auditável. Suporta diferentes tipos de votações e caracterização do território.

### Objetivo

Permitir que usuários:
- **Criem votações** comunitárias
- **Votem** em propostas
- **Visualizem resultados** de votações
- **Definam interesses** pessoais
- **Caracterizem território** através de tags

---

## 💼 Função de Negócio

### Para o Usuário

**Interesses**:
- Definir até 10 interesses pessoais
- Filtrar feed por interesses (opcional)

**Votações**:
- Votar em propostas comunitárias
- Visualizar resultados
- Ver histórico de participação

### Para a Comunidade

- **Decisões Coletivas**: Votações sobre temas importantes
- **Caracterização**: Tags que definem o território
- **Transparência**: Todas as votações são auditáveis
- **Democracia**: Processo participativo

---

## 🏗️ Elementos da Arquitetura

### Entidades Principais

#### Voting
- **Propósito**: Votação comunitária
- **Tipos**: ThemePrioritization, ModerationRule, TerritoryCharacterization, FeatureFlag, CommunityPolicy
- **Visibilidade**: AllMembers, ResidentsOnly, CuratorsOnly

#### Vote
- **Propósito**: Voto individual
- **Atributos**: Opção escolhida, data/hora

#### UserInterest
- **Propósito**: Interesse do usuário
- **Características**: Máximo 10, normalizado (lowercase)

---

## 🔄 Fluxos Funcionais

### Fluxo 1: Criar e Votar

```
Curador → Cria Votação → Define Tipo/Opções/Visibilidade → 
Votação Ativa → Moradores Votam → 
Período Encerra → Sistema Calcula Resultado → 
Resultado Publicado → Ação Executada (se aplicável)
```

### Fluxo 2: Caracterização do Território

```
Votação TerritoryCharacterization → 
Moradores Votam em Tags → 
Tags Mais Votadas → 
Território Caracterizado → 
Tags Aparecem no Território
```

### Fluxo 3: Interesses do Usuário

```
Usuário → Adiciona Interesse → 
Sistema Normaliza (lowercase) → 
Interesse Salvo → 
Feed Pode Filtrar por Interesses
```

---

## ⚙️ Regras de Negócio

1. **Tipos de Votação**:
   - ThemePrioritization: Priorização de temas
   - ModerationRule: Regras de moderação
   - TerritoryCharacterization: Tags do território
   - FeatureFlag: Habilitar/desabilitar funcionalidades
   - CommunityPolicy: Políticas comunitárias

2. **Visibilidade**:
   - AllMembers: Todos os membros
   - ResidentsOnly: Apenas moradores
   - CuratorsOnly: Apenas curadores

3. **Interesses**:
   - Máximo 10 por usuário
   - Normalizados (trim, lowercase)
   - Máximo 50 caracteres cada

4. **Votos**:
   - Um voto por usuário por votação
   - Auditável (histórico completo)

---

## 📚 Documentação Relacionada

- **[Plataforma Arah](./00_PLATAFORMA_ARAPONGA.md)** - Visão geral
- **[Moderação](./10_MODERACAO.md)** - Regras via votações
- **[Territórios e Memberships](./02_TERRITORIOS_MEMBERSHIPS.md)** - Caracterização do território
- **[API - Governança](../api/60_19_API_GOVERNANCA.md)** - Documentação técnica

---

**Última Atualização**: 2026-01-28  
**Versão**: 1.0  
**Status**: Funcionalidade Implementada

## Ciclo da votação

- Sem início marcado, ou com início já passado: a votação abre ao ser criada.
- Com início no futuro: fica em rascunho e abre no primeiro voto a partir do início.
- Fecha pelo criador ou pela curadoria; depois de fechada não aceita votos.
