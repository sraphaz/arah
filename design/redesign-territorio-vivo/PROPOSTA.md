# Ará — familiar na interação, revolucionário no que permite realizar

Proposta de redesign da experiência mobile. Recomendação: **Alternativa B (equilibrada), entregue em ondas que começam pela A**. Nada aqui foi implementado no app.

Legenda de evidência usada em todo o documento:

- **Observado** — visto nas capturas reais ou no código.
- **Heurística** — avaliação do time de design (Nielsen, carga cognitiva, contagem de toques no protótipo).
- **Hipótese** — precisa de teste com moradores. Não houve teste com usuários.

---

## 1. Diagnóstico

**O app já faz muito; a interface ainda apresenta isso como um catálogo.** A matriz API × BFF × App (`docs/FEATURE_MATRIX_API_BFF_APP.md`) tem 32 jornadas no app. O problema não é falta de função, é como as funções chegam às pessoas.

### Investigação feita

- `AGENTS.md`, ADR-021 (`docs/architecture/adrs/ADR-021-design-system-app-canonic.md`), `design-system/` (README, tokens `--premium-*`, handoff, UI kit).
- `MainShellScreen`, `ServicesHubScreen`, `ExploreScreen`, `FeedScreen` e cartões (`feed_item_card.dart`, `feed_post_card.dart`), `ProfileScreen`, `CreatePostScreen`, `app_router.dart` (≈90 rotas).
- `docs/STATUS_FASES.md` e specs em `docs/specs/` para o que está implementado, parcial e planejado.
- 19 capturas reais da build web (ver README).

### Achados

| # | Achado | Evidência |
|---|---|---|
| 1 | O feed só conhece dois tipos de publicação (Geral e Alerta). Evento, oferta, compra coletiva, votação e recurso vivem fora dele. | Observado: `CreatePostScreen` (segmented General/Alert), `FeedPostCard.typeFromString`, captura 01 |
| 2 | Serviços é uma grade de 24 ícones iguais em 5 categorias, cada um com selo “No ar” ou “Em breve” + código da fase (E10, F46, F26). | Observado: `ServicesHubScreen`, capturas 05–06c |
| 3 | Explorar repete 6 atalhos que também estão em Serviços (Mapa, Eventos, Alertas, Governança, Mercado, Recursos). | Observado: `ExploreScreen`, captura 03 |
| 4 | Três abas seguidas (Explorar, Serviços, Perfil) usam a mesma grade 2 colunas de ícone + rótulo: monotonia e pouca hierarquia. | Observado: capturas 03, 05, 07 |
| 5 | Publicar é um formulário único; não há como dizer “quero oferecer”, “quero organizar” ou “vi algo no rio”. | Observado: captura 04 |
| 6 | As jornadas econômicas (F17–F22) só são alcançáveis pelo hub; nada no feed leva a elas. | Observado: código do feed |
| 7 | Um alerta, uma demanda e um evento sobre o mesmo rio não se ligam entre si. | Observado: não há referência cruzada entre entidades no feed |
| 8 | O perfil é um menu de conta; não mostra saberes nem participação. | Observado: captura 07 |
| 9 | O que funciona bem e deve ficar: tokens premium e tipografia (ADR-021), TopBar com território, chips de filtro, cartão de post, estados vazios bem escritos, aviso de visitante, mapa com contorno e pins por tipo, painel de fonte dos alertas (TI-3). | Observado |

### Funcionalidades por situação

| Situação | Itens |
|---|---|
| No app | Auth, onboarding por bairro, feed (geral/alerta, mídia, carrossel), eventos, mapa e pins, chat, notificações, conexões, recursos do território, mercado e loja, compra coletiva, hospedagem, demandas/ofertas, trocas, entregas, carteira, bem-estar, governança/votações, moderação, assinaturas, métricas 30 dias, alertas da inteligência territorial, fundação e finanças do território |
| Parcial | Métricas (F25: painel completo pendente), corpos d’água (24.0), economia F17–F22 em 1ª entrega, monetização F55 |
| Não existe / planejado | Projetos do território, observação ambiental, Saúde do território (F24), memória (TI-6), participação comunitária na inteligência (TI-4), sementes (F48), aprendizado (F45), babás, aluguéis, hub digital, IA (F23/F27) |

---

## 2. Arquitetura de informação

Proposta para a alternativa recomendada (B). A TopBar continua: território + Mensagens + Notificações.

| Aba | Pergunta | Contém | Vem de |
|---|---|---|---|
| **Feed** | O que está acontecendo? | Publicações + 16 variantes de cartão contextual | Feed |
| **Explorar** | O que existe ao meu redor? | Busca, mapa, “perto de você agora”, quem sabe fazer, troca de território | Explorar + Mapa |
| **Criar** (centro) | O que quero compartilhar ou realizar? | Folha de intenção → formulário curto | Publicar + criar evento/demanda/votação |
| **Meu Território** | Como está nossa comunidade e como contribuir? | Pulso, “precisa de você”, intenções, projetos, insights, economia, memória, diretório completo | Serviços |
| **Perfil** | Quem sou e como participo? | Identidade, saberes, contribuições, publicações, conta | Perfil |

Intenções (segundo nível de Meu Território): **Cooperar · Trocar e comprar · Cuidar · Aprender · Participar**. Elas são portas de entrada, não um novo catálogo: cada uma abre uma tela que junta entidades de domínios diferentes (ex.: Cooperar junta Demand, Offer, Trade, necessidades de Project e empréstimo de Asset).

O diretório completo continua, **pesquisável e no fim** do hub, com os itens “Em breve” por último e sem código de fase.

**Impacto no ADR-021:** a decisão 4 (bottom-nav “Feed · Explorar · Publicar · Serviços · Perfil”) muda os rótulos de duas abas. Se a direção for aprovada, registrar um ADR novo que substitui essa decisão.

### Feed como superfície de integração

Cada cartão tem quatro partes, sempre na mesma ordem: autor → contexto (tipo e lugar) → conteúdo e mídia → **bloco de domínio** → ações sociais.

As ações sociais (curtir, comentar, compartilhar, salvar) são ícones iguais em todos os tipos. A ação de participar fica no bloco de domínio, com verbo próprio:

| Variante | Entidade | Ação de participação |
|---|---|---|
| Publicação, Foto/vídeo | Post | — |
| Produto local | StoreItem | Comprar |
| Oferta | Offer (Demands) | Tenho interesse |
| Pedido | Demand | Contribuir |
| Troca | Trade | Propor troca |
| Compra coletiva | GroupBuy | Entrar na compra |
| Evento | Event | Participar |
| Projeto | Project (novo) | Conhecer · Contribuir |
| Observação ambiental | Observation (novo) → NaturalAsset | Também vi · Ver no mapa · Propor projeto |
| Alerta | Alert (TI-3) | Ver detalhes |
| Votação | Voting | Votar |
| Cooperação | Project need / Offer | Assumir compromisso |
| Recurso disponível | Asset (empréstimo) | Pedir emprestado |
| Conhecimento | Knowledge (novo) | Ler guia |
| Resultado | Project evidence | Ver evidências |

O cartão não duplica a responsabilidade da entidade: ele lê um resumo (o BFF já devolve o item do feed; um campo `context` com tipo, id e resumo da entidade bastaria) e navega para a jornada que já existe.

---

## 3. Três alternativas

| | A · Conservadora | B · Equilibrada | C · Transformadora |
|---|---|---|---|
| Ideia | Mesmas 5 abas e o mesmo visual. Serviços vira “Território” organizado por intenção; o feed ganha cartões contextuais. | Feed visual e editorial, criação por intenção, “Meu Território” como capa viva, Projetos e Insights como destinos. | O território é um mapa vivo com lentes; a 4ª aba vira “Participação” (compromissos e acompanhamento). |
| Navegação | Feed · Explorar · Criar · Território · Perfil | Feed · Explorar · Criar · Meu Território · Perfil | Feed · Território (mapa) · Criar · Participação · Perfil |
| Benefícios | Menor risco; reaproveita quase tudo; reduz a monotonia do hub. | Familiar para quem usa redes sociais; hierarquia clara; integra domínios pelo feed sem esconder o diretório. | A mais fiel ao propósito territorial; forte para cooperação local e leitura espacial. |
| Limitações | Ainda parece um catálogo; insights e projetos ficam um nível abaixo. | Exige o agregado Projeto e um serviço de Insights; editorial pede curadoria. | Mapa como tela principal pesa em aparelhos simples e redes lentas; menos familiar. |
| Risco de adoção | Baixo | Baixo a médio (rótulos novos) | Alto: muda o modelo mental |
| Complexidade | Baixa | Média | Alta (mapa pesado, lentes, sincronia mapa↔lista, acessibilidade do mapa) |

---

## 4. Avaliação

**Heurística**, notas de 1 a 5. Não há teste com usuários; cada nota é hipótese.

| Critério | Antes | A | B | C |
|---|---|---|---|---|
| Familiaridade para novos usuários | 3 | 4 | 5 | 3 |
| Facilidade de navegação | 3 | 4 | 4 | 3 |
| Descoberta de funcionalidades | 2 | 3 | 4 | 4 |
| Hierarquia visual | 2 | 3 | 5 | 4 |
| Carga cognitiva (5 = mais leve) | 3 | 4 | 4 | 2 |
| Interações no fluxo Rio do Peixe (5 = menos) | 1 | 4 | 5 | 4 |
| Acessibilidade | 3 | 4 | 4 | 3 |
| Coerência com o propósito do Ará | 2 | 3 | 5 | 5 |
| Escalabilidade da arquitetura de informação | 2 | 4 | 5 | 4 |
| Consistência com o design system | 5 | 5 | 4 | 3 |
| Complexidade de implementação (5 = mais simples) | 5 | 4 | 3 | 1 |
| Capacidade de promover cooperação real | 1 | 3 | 4 | 5 |
| **Total (60)** | **32** | **45** | **52** | **41** |

Fluxo Rio do Peixe, contado no protótipo: Antes não completa (1 de 10 passos); A ≈ 9 toques; B ≈ 7; C ≈ 8.

---

## 5. Fluxo Rio do Peixe

| # | Passo | Antes (limitação real) | Depois (A/B/C) |
|---|---|---|---|
| 1 | Abre o Ará | Feed de Socorro | Igual |
| 2 | Vê a publicação do rio | Post Geral, sem lugar nem tipo | Cartão “Observação ambiental” com lugar, confirmações e projeto ligado |
| 3 | Acessa a observação | Post e comentários | Trilha observação → projeto → mutirão → conhecimento |
| 4 | Descobre o projeto | **Não existe Projeto**; só um post fixado | Um toque abre o projeto |
| 5 | Conhece as necessidades | **Não existe**; lista no texto | Necessidades com quanto falta e “Oferecer” |
| 6 | Oferece ferramentas, mudas ou tempo | Oferta solta em Demandas (só moradores) ou chat | Folha “Como você pode ajudar?” → “Assumir compromisso” |
| 7 | Confirma o mutirão | **Existe**: Participar no evento | Junto do compromisso |
| 8 | Acompanha o projeto | Não há etapas nem evidências | Etapas, evidências; em C, aba Participação |
| 9 | Vê resultados nos insights | Não há painel; Métricas 30 dias | Leitura com fonte, método e link às evidências |
| 10 | Consulta o conhecimento | “Aprendizado” Em breve | Guia na Memória do território |

---

## 6. Inventário de componentes

Tudo no protótipo usa os tokens `--premium-*` (`design-system/colors_and_type.css`), Sora + Geist e Material Symbols Rounded, como manda o ADR-021.

| Componente | Base no DS atual (`frontend/arah.app/lib/core/`) | Situação |
|---|---|---|
| Cartão de feed com slot de domínio | `FeedPostCard` · `ArahCard` · `ArahAvatar` · `ArahRoleBadge` | Evoluir |
| Bloco de domínio: data, enquete, números | `ArahDateBadge` · `ArahPollOption` · `ArahStatCard` | Existem; compor |
| Bloco de domínio: progresso, preço, troca | `ArahCard` · `ArahMetaRow` | Novo: barra de progresso |
| Botão de participação | `ArahButton` | Padronizar verbos |
| Folha de intenção (Criar) | `ArahGlassCard` · `ArahComposer` | Novo |
| Hub por intenção + diretório | `ArahSectionHeader` · `ArahGrid` · `ArahServiceTile` · `ArahField` | Recompor |
| Oportunidade (“precisa de você”) | `ArahListItem` · `ArahIconTile` | Evoluir |
| Insight com “Como sabemos” | `ArahCard` · `IntelligenceAlertPanel` · `ArahNotice` | Novo |
| Projeto (capa, etapas, necessidades, orçamento, evidências) | `ArahCard` · `ArahChip` · `ArahListItem` · `ArahStatCard` | Novo |
| Linha do tempo | — | Novo |
| Camadas do mapa por intenção | `ArahMapCanvas` · `ArahMapPinMarker` · `ArahMapGlass` | Evoluir |
| Faixa de mapa no cartão (C) | `ArahMapCanvas` · `ArahMapVignette` | Novo |
| Saberes e contribuições no perfil | `ArahChip` · `ArahListItem` | Novo |
| Estados vazio/carregando/erro/sem permissão | `ArahEmptyState` · `ArahErrorState` · `ArahListSkeleton` · `ArahNotice` | Existem |

Tokens novos usados: violeta (governança, conhecimento) e rosa (pedidos). Precisam entrar em `design-system/tokens/app.tokens.json` e passar pelo `tool/gen_design_tokens.py`.

---

## 7. Recomendação

**B, construída em ondas que começam por A.**

- B dá ao Ará a interação que as pessoas já conhecem (feed visual, botão central de criar, perfil com publicações) e põe a cooperação no centro sem pedir uma nova forma de navegar (heurística).
- A é o primeiro passo natural de B: os cartões contextuais e o hub por intenção reaproveitam entidades que já existem e entregam valor antes de qualquer API nova.
- C é a direção de longo prazo para o mapa. Recomendo levar só as **camadas por intenção** para o Mapa agora e testar a aba Território-mapa com moradores antes de trocar a navegação (hipótese de risco alto).

Princípios mantidos em todas as alternativas: sem rolagem infinita como meta, sem contadores de sequência, sem pontos ou rankings, sem publicidade comportamental. Contribuições aparecem como registros factuais, visíveis só para moradores.

---

## 8. Estratégia incremental

Cada onda é um PR com `Spec-Id: app-ux-handoff` (ou spec própria), atrás de flag por território, com as telas da jornada anexadas.

1. **Onda 1 — fundação (A).** `FeedPostCard` com slot de domínio e registro de variantes por entidade; cartões de Evento, Oferta/Pedido, Compra coletiva e Votação no feed (entidades já existem; o BFF passa a devolver `context` no item do feed). Renomear a 4ª aba e reorganizar o hub por intenções, diretório no fim.
2. **Onda 2 — criação unificada.** Folha de intenção no botão central, roteando para os formulários que já existem.
3. **Onda 3 — Projetos.** Spec do agregado `Project` (objetivo, etapas, necessidades, participantes, orçamento, evidências) na API → BFF (`journeys/projects`) → app; ligações com Event, Demand, Asset e Post.
4. **Onda 4 — Observação e Saúde (F24).** Tipo “observação” ligado a NaturalAsset, confirmação por moradores e sugestão de projeto.
5. **Onda 5 — Insights.** Leituras com fonte e método a partir de Analytics (F25) e da inteligência territorial (TI-3/TI-6), sempre com “Como sabemos” e sem números quando há pouco dado.
6. **Onda 6 — Memória e camadas do mapa (de C).** Biblioteca de conhecimento; teste de usabilidade da aba Território-mapa.

## Próxima decisão

Escolher a direção (A, B, C ou combinação). Depois da aprovação: ADR substituindo a decisão 4 do ADR-021, spec da Onda 1 e o primeiro PR de app.
