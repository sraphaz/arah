# Documentação Funcional da Plataforma Arah

**Versão**: 1.0  
**Data**: 2026-12-05  
**Status**: Documentação Completa e Indexada

---

## 📋 Índice Completo

### Documento Central
- **[00 - Plataforma Arah](./00_PLATAFORMA_ARAPONGA.md)** - Visão geral, domínios, funções, motivação

### Documentação por Funcionalidade

#### Identidade e Vínculos
- **[01 - Autenticação e Identidade](./01_AUTENTICACAO_IDENTIDADE.md)** - Cadastro, login, verificação de identidade
- **[02 - Territórios e Memberships](./02_TERRITORIOS_MEMBERSHIPS.md)** - Territórios, vínculos, papéis, verificação de residência

#### Conteúdo e Interação
- **[03 - Feed Comunitário](./03_FEED_COMUNITARIO.md)** - Posts, timeline, interações
- **[04 - Eventos](./04_EVENTOS.md)** - Eventos comunitários, participação
- **[05 - Mapa Territorial](./05_MAPA_TERRITORIAL.md)** - Visualização geográfica, entidades

#### Economia e Comunicação
- **[06 - Marketplace](./06_MARKETPLACE.md)** - Lojas, produtos, compras, vendas
- **[07 - Chat](./07_CHAT.md)** - Canais, grupos, mensagens diretas
- **[08 - Alertas](./08_ALERTAS.md)** - Alertas de saúde pública, comunicação emergencial

#### Recursos e Gestão
- **[09 - Assets](./09_ASSETS.md)** - Recursos territoriais (não vendáveis)
- **[10 - Moderação](./10_MODERACAO.md)** - Reports, sanções, regras comunitárias
- **[11 - Notificações](./11_NOTIFICACOES.md)** - Sistema de notificações in-app

#### Sustentabilidade e Governança
- **[12 - Subscriptions](./12_SUBSCRIPTIONS.md)** - Assinaturas, pagamentos recorrentes
- **[13 - Governança e Votação](./13_GOVERNANCA_VOTACAO.md)** - Votações comunitárias, caracterização do território
- **[14 - Admin](./14_ADMIN.md)** - Administração do sistema, configurações globais

### Economia local e funções da comunidade (1ª entrega no app)

Já estão no app numa primeira versão; cada documento diz o que existe hoje e o que vem nas próximas entregas.

- **[15 - Compra Coletiva](./15_COMPRA_COLETIVA.md)** 🔄 - Rodadas com meta, faixas de preço e prazo
- **[16 - Hospedagem Territorial](./16_HOSPEDAGEM_TERRITORIAL.md)** 🔄 - Anúncios, reservas em três passos, check-in e check-out
- **[17 - Demandas e Ofertas](./17_DEMANDAS_OFERTAS.md)** 🔄 - Pedidos ao território e ofertas dos vizinhos
- **[18 - Trocas Comunitárias](./18_TROCAS_COMUNITARIAS.md)** 🔄 - Trocas sem dinheiro
- **[19 - Moeda Territorial](./19_MOEDA_TERRITORIAL.md)** 🔄 - Carteira, créditos da curadoria e envios
- **[24 - Entregas entre Vizinhos](./24_ENTREGAS.md)** 🔄 - Entregadores do território, pedir, aceitar, retirar, entregar
- **[25 - Bem-estar](./25_BEM_ESTAR.md)** ✅ - Espaços, profissionais, agenda, reservas e pagamento
- **[26 - Gestão Financeira do Território](./26_GESTAO_FINANCEIRA_TERRITORIO.md)** ✅ - Finanças do território nomeadas pela curadoria

### Funcionalidades Futuras (Planejadas)

> **⚠️ Nota**: As funcionalidades abaixo estão **planejadas** mas **ainda não implementadas**. Detalhes podem mudar durante o desenvolvimento.

#### Web3 e DAO
- **[20 - Web3 e Blockchain](./20_WEB3_BLOCKCHAIN.md)** ⏳ Planejada - Infraestrutura Web3 e integração blockchain
- **[21 - DAO e Tokenização](./21_DAO_TOKENIZACAO.md)** ⏳ Planejada - Governança descentralizada com tokens on-chain

#### Extensões
- **[22 - Learning Hub](./22_LEARNING_HUB.md)** ⏳ Planejada - Plataforma de cursos e conhecimento territorial

---

## 🎯 Como Usar Esta Documentação

### Para Entender a Plataforma
1. Comece pelo **[documento central](./00_PLATAFORMA_ARAPONGA.md)** para visão geral
2. Explore funcionalidades específicas conforme necessidade
3. Use os links entre documentos para navegação

### Para Desenvolvedores
- Cada documento funcional referencia a documentação técnica da API
- Fluxos funcionais mostram como elementos técnicos se refletem em funções de negócio
- Regras de negócio explicam validações e comportamentos

### Para Stakeholders
- Funções de negócio explicam valor para usuários e comunidade
- Casos de uso mostram jornadas reais
- Fluxos funcionais ilustram processos completos

---

## 📊 Estrutura dos Documentos

Cada documento funcional contém:

1. **Visão Geral**: Objetivo e propósito da funcionalidade
2. **Função de Negócio**: Valor para usuários e comunidade
3. **Elementos da Arquitetura**: Entidades, serviços, interfaces
4. **Fluxos Funcionais**: Diagramas e descrições de processos
5. **Casos de Uso**: Cenários detalhados
6. **Regras de Negócio**: Validações e comportamentos
7. **Integrações**: Relacionamentos com outros domínios
8. **Documentação Relacionada**: Links para documentos técnicos

---

## 🔗 Documentação Técnica Relacionada

### API e Arquitetura
- **[API - Lógica de Negócio](../api/60_API_LÓGICA_NEGÓCIO_INDEX.md)** - Documentação técnica completa da API
- **[Modelo de Domínio](../backend/12_DOMAIN_MODEL.md)** - Entidades e relacionamentos
- **[Arquitetura](../architecture/10_ARCHITECTURE_DECISIONS.md)** - Decisões arquiteturais
- **[Roadmap](../product/02_ROADMAP.md)** - Planejamento de desenvolvimento

### Fases Técnicas
- **[Índice de Documentação Técnica](../TECNICO_INDEX.md)** ⭐ - Índice completo de todas as fases técnicas
- **[Instalador Visual](../TECNICO_INSTALADOR_VISUAL.md)** 🛠️ - Sistema de instalação e configuração
- **[Modularização](../TECNICO_MODULARIZACAO.md)** 🧩 - Arquitetura modular e organização por domínios
- **[Backend for Frontend (BFF)](../AVALIACAO_BFF_BACKEND_FOR_FRONTEND.md)** 🔌 - Camada de abstração para interfaces
- **[Frontend Flutter](../24_FLUTTER_FRONTEND_PLAN.md)** 📱 - Planejamento completo do app mobile

---

**Última Atualização**: 2026-01-28  
**Versão**: 1.0  
**Status**: Documentação Completa e Indexada
