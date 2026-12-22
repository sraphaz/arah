# Refinamentos da alternativa B após o benchmark (dez/2026)

Origem: benchmark independente (Hoplr, Nextdoor, Olio, Karrot, Go Vocal, Decidim e outros)
confrontado com as capturas e o código da `main`. A direção B continua; estes são
refinamentos incrementais sobre o que já está integrado, sem trocar o design system.

**Situação: aprovado e entregue (ver "Situação final" no fim).**

Cada quadro mostra, à esquerda, prints reais da `main` (entregas anteriores) e, à direita,
a maquete do refinamento. **Pessoas, números, produtos e imagens das maquetes são fictícios**;
as imagens são ilustrações e não fotos de Socorro.

| Quadro | Pontos | O que muda |
|---|---|---|
| `A-meu-territorio.png` | 1, 2, 5, 6, 8 | Meu Território deixa de ser catálogo por intenção e passa a mostrar o território vivo: projeto que precisa de ajuda (foto, autor, o que falta), semana (evento, votação), oportunidades com pessoa, mercado local, avisos e atividades. Formatos diferentes por tipo no lugar das grades. |
| `B-diretorio.png` | 5 | As funções viram um diretório pesquisável, acesso secundário (ícone no topo e linha no fim de Meu Território), que acha funções e também o que está acontecendo. |
| `C-criar.png` | 3 | Cada intenção de Criar abre direto o formulário certo. |
| `D-feed.png` | 4, 6 | Cartões contextuais mostram quem organiza/pede e abrem a entidade (evento, votação, projeto), não a lista. |
| `E-projeto.png` | 6, 7 | No projeto, colaboradores no topo e "O que falta" antes das etapas, com progresso e ação por necessidade. |

## Achados no código (main)

- **Criar → formulário (ponto 3).** Em `create_intent_sheet.dart`, só Projeto (`/projects?create=1`) e
  Proposta (`/governance/new`) abrem formulário. Oferecer e Pedir abrem `/demands`, Evento abre `/events`,
  Troca abre `/trades` e Vender abre `/marketplace`. Os formulários já existem
  (`showCreateDemandSheet`, `showCreateDemandSheet(trade: true)`, `CreateEventScreen`, `/add-product-journey`).
- **Cartões → entidade (ponto 4).** Em `feed_context_provider.dart` e em "Precisa de você"
  (`my_territory_screen.dart`), evento vai para `/events` e votação para `/governance`.
  Compra coletiva, pedido e projeto já abrem a entidade. Falta rota por id para evento e votação
  (`EventDetailScreen` hoje recebe o objeto, não o id).
- **Autoria (ponto 6).** Só a compra coletiva mostra quem organiza; evento, votação, pedido e projeto
  nos cartões não mostram pessoa.
- **Contraste (ponto 8).** `fg3` (#6B7164) sobre `card` (#191B17) dá 3,45:1, abaixo do AA (4,5:1)
  para texto pequeno; é usado em metadados. Proposta: #7E8577 (4,55:1). `fg2` passa (7,45:1).
- **Ícone de busca.** O subconjunto de Material Symbols não tem `search` (hoje a busca usa `Icons.search`
  do Material Icons); a maquete usa `travel_explore`. Na implementação, entra `search` no subconjunto
  (`tool/gen_material_symbols.py`) para manter um só estilo de ícone.
- **Fotos reais (ponto 8).** O app já aceita fotos em projetos, eventos, produtos e chat; o que falta é
  conteúdo real. As capturas continuam marcando ilustração como ilustração.

## Reconciliação de PRs paralelos (ponto 9)

Os PRs #659 → #660 → #661 → #662 → #663 → #665 são uma pilha aberta em paralelo, com conflito com a `main`.
Eles criam um segundo domínio de projetos (`TerritoryProject`, `TerritoryProjectService`,
`ITerritoryProjectStore`, `api/.../TerritoryProjectsController`, migração `AddTerritoryProjects`) que duplica
o `Project` já integrado (#669, #670, #672, #677), inclusive com enums de mesmo nome
(`ProjectStatus`, `ProjectRole`…) no mesmo namespace `Arah.Domain.Projects`.

Resultado (aprovado e concluído em 2026-12-21/22, ver [ADR-029](../../../../docs/architecture/adrs/ADR-029-ciclo-territorial-sobre-projetos.md)):

1. **Projetos (#660, #661, #663):** fechar como substituídos pelo `Project` da `main`. Levar para a `main`
   só o que ela não tem: exportação LGPD e retirada de conteúdo dos projetos
   (`CommunityDataExporter`, `AccountContentRetirement`) e, se ainda fizer sentido, a demonstração do Rio do Peixe.
2. **Insights (#662):** refazer sobre a `main`, trocando `TerritoryProjectService` por `IProjectRepository`;
   manter o serviço de insights, as preferências (`IInsightPreferenceStore`) e os testes.
3. **Cooperação (#665):** refazer sobre a `main` sem os arquivos de projetos; manter modos de oferta
   (`IDemandOfferTermsStore`), oportunidades e regras por território.
4. **Docs (#659):** a `main` já tem `ADR-026-navegacao-territorio-vivo`; o ciclo territorial ficou
   registrado na ADR-029. A spec F63 da `main` prevalece; F64 e F65 entram.

## Ordem seguida

1. Sem mudança estrutural: intenções → formulários; cartões → entidade (rota por id de evento e votação);
   autoria nos cartões; `fg3` com contraste AA.
2. Projeto: "O que falta" e colaboradores antes das etapas.
3. Estrutural: Meu Território vivo e diretório pesquisável.
4. Reconciliação dos PRs paralelos, um PR por domínio.

## Situação final

Todos os pontos foram entregues: #680 e #682 (parte 1), #688 (parte 2), #683/#685 (busca), #689 (Meu Território vivo),
#681 (LGPD de projetos), #690 (Insights), #691 (Cooperação). #659, #660, #661, #662, #663 e #665 foram fechados como
substituídos. Fotos reais (ponto 8) dependem de conteúdo do piloto. Prints em `../refino-parte-1`, `../busca` e
`../parte-2-territorio-insights-cooperacao`.
