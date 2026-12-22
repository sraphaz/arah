# ADR-029: Ciclo territorial sobre o `Project` existente — Insights como read model e termos de oferta ao lado do pedido

**Status**: accepted  
**Data**: 2026-12-22  
**Autor**: Solutions Architect (agente) · decisão humana: reconciliação aprovada pelo fundador em 2026-12-21 (ponto 9 do benchmark)  
**Spec-Id**: F63-projetos-territorio, F64-insights-territorio, F65-cooperacao-recursos  
**LikeC4 view**: —  
**Substitui**: a proposta de domínio paralelo `TerritoryProject` dos PRs #659–#665 (fechados sem merge)

---

## Contexto

Os PRs #659 a #665 propunham o ciclo territorial (perceber → decidir → realizar → aprender) com um domínio novo,
`TerritoryProject`, com sete tabelas próprias. Enquanto isso a `main` já tinha recebido `Project`
(#669, #670, #672, #677), com etapas, necessidades, compromissos, fotos e lugar no mapa, e no mesmo
namespace `Arah.Domain.Projects`. Manter os dois criaria dois conceitos de projeto, enums duplicados e duas
jornadas no app.

## Decisão

1. **Um só domínio de projetos.** O `Project` da `main` é o projeto do território. Nada de `TerritoryProject`.
   LGPD (exportação e retirada de conta) foi levada para ele (#681).
2. **Insights do Território são um read model** calculado sob demanda sobre `IProjectRepository` e os
   repositórios já existentes (pedidos, eventos, votações, mercado, recursos naturais, alertas). O BFF
   não guarda cache dessa rota (`/insights` está entre os segmentos nunca cacheados), porque a resposta
   depende do usuário e das preferências dele. Regras determinísticas e públicas; cada insight traz evidência, confiança e limitação. Leituras
   com falha ou amostradas são declaradas, nunca preenchidas com zero. Sem placar de saúde do território (#690).
3. **Preferências de insight** (dispensar uma sugestão, desligar uma regra) ficam num store próprio
   (`IInsightPreferenceStore`, tabela por SQL, sem mudar o modelo do EF), apagado na retirada de conta.
4. **Modos de cooperação são termos do pedido, não um domínio novo.** Vender, compartilhar, emprestar, doar
   e bem comum, com condições em texto, ficam em `IDemandOfferTermsStore`, ao lado de `Demand` e com a mesma
   chave. Se gravar os termos falhar, o pedido criado é cancelado (#691).
5. **Mesmo padrão de persistência das stores laterais:** migração SQL, versão em memória para testes,
   inclusão na exportação de dados e na retirada de conta.

## Consequências

- Uma jornada de projeto no app; Insights e Cooperação a reutilizam (cartões, mapa, busca, Meu Território).
- Cada abertura da Visão do território recalcula o read model (algumas consultas, amostradas por página); aceitável no piloto. Se medir lentidão, materializar por evento
  de domínio (outbox existente).
- Termos de oferta podem faltar para pedidos antigos; a leitura trata ausência como "sem modo informado".
- A demonstração do Rio do Peixe dos PRs antigos não foi portada; as capturas usam dados fictícios marcados.

## Alternativas consideradas

- **Manter `TerritoryProject` e migrar `Project` para ele**: retrabalho em API, app e dados já publicados. Rejeitado.
- **Colunas novas em `Demand` para os termos**: muda o modelo do EF e a tabela mais usada. Rejeitado.
- **Insights materializados com fila**: prematuro para o volume atual.

## Referências

- [ADR-026 — Navegação território vivo](./ADR-026-navegacao-territorio-vivo.md)
- [FASE63](../../backlog-api/FASE63.md) · [FASE64](../../backlog-api/FASE64.md) · [FASE65](../../backlog-api/FASE65.md)
- [Refinamentos do benchmark](../../../design/redesign-territorio-vivo/entregas/refinamentos-benchmark/README.md)
