# ADR-026: Ciclo territorial — Projetos como domínio próprio e Insights como read model

**Status**: proposed  
**Data**: 2026-12-20  
**Autor**: Solutions Architect (agente)  
**Spec-Id**: F63-projetos-territorio, F64-insights-territorio  
**LikeC4 view**: —

---

## Contexto

O Ará tem pedidos e ofertas, compras coletivas, trocas, mercado, eventos, votações, recursos naturais,
alertas e inteligência territorial, mas nada que una essas peças numa iniciativa com começo, meio e fim, nem
uma visão que diga à comunidade o que está acontecendo e o que dá para fazer. A FASE24 previa
`TERRITORY_ACTION` (nunca implementado) e a TI-5/TI-6 preveem ação e memória a partir de alertas.
Ver [ciclo territorial](../../territorial-cycle/README.md).

## Decisão

1. **Projetos do Território** é um domínio novo (`TerritoryProject` e filhos), com serviço próprio e store por
   SQL (padrão `PostgresPlaceClaimStore`: migração SQL, sem mudar o modelo do EF; versão em memória para
   testes). Ele **absorve** o `TERRITORY_ACTION` da FASE24: ação territorial = projeto de categoria
   regeneração/cuidado.
2. **O projeto referencia, não copia**: `ProjectLink(kind, targetId)` para evento, `Demand` (pedido, oferta,
   troca), compra coletiva, votação, recurso natural, lugar do mapa e alerta. Existência e território são
   conferidos ao vincular. O mutirão continua sendo um `TerritoryEvent`.
3. **Governança proporcional**: só projeto comunitário que pede recursos do fundo passa por aprovação
   (curadoria eleita ou administração). Nenhum valor é movimentado até a FASE61 ligar o fundo; não há
   ledger nem carteira nova.
4. **Insights do Território** é um read model calculado sob demanda sobre os repositórios existentes, com
   cache curto do BFF. Regras determinísticas, públicas e testáveis; cada insight carrega evidência,
   confiança e limitação. Sem placar universal de saúde.
5. **Experiência**: uma seção "Seu território" no hub Serviços, não abas novas.

## Consequências

- Uma tabela, `territory_projects`: o agregado (pessoas, etapas, necessidades, contribuições, vínculos,
  linha do tempo) vai num documento `jsonb`; situação, categoria, visibilidade, datas, versão e ids dos
  participantes ficam em colunas para filtrar. Toda mudança grava com a versão lida (concorrência otimista,
  nova tentativa automática nas ações que não dependem do que a pessoa viu). Limites por projeto (500
  pessoas, 200 etapas, 100 necessidades, 1000 entradas na linha do tempo) mantêm o documento pequeno; se
  algum crescer além disso, a parte sai para tabela própria sem mudar o contrato.
- Vínculo pode ficar apontando para algo removido depois; a leitura trata o alvo ausente como indisponível.
- Insights custam N consultas por pedido; aceitável no tamanho do piloto. Se medir lentidão, materializar
  por evento de domínio (outbox existente), não antes.
- FASE24, TI-5 e TI-6 passam a referenciar FASE63/FASE64.

## Alternativas consideradas

- **Projeto como tipo de `Demand` ou `TerritoryEvent`**: reaproveita tabelas, mas mistura ciclos de vida
  (pedido acaba ao ser atendido; projeto tem etapas, pessoas e resultado). Rejeitado.
- **Insights materializados com fila e banco analítico**: prematuro para o volume atual. Rejeitado por ora.
- **Placar de saúde do território**: sem metodologia validada; induz competição e falsa precisão. Rejeitado.

## Referências

- [ADR Registry](../ADR-REGISTRY.yaml)
- [FASE63](../../backlog-api/FASE63.md) · [FASE64](../../backlog-api/FASE64.md)
