# ADR-027: Modelo econômico em duas camadas (plataforma garantida + território) e parceiro local no lugar do implementador

**Status**: accepted  
**Data**: 2026-12-21  
**Autor**: Solutions Architect (agente) · decisão humana: aprovada pelo fundador em 2026-12-21 (plataforma 4% + território 3%)  
**Spec-Id**: F66-modelo-economico  
**LikeC4 view**: —  
**Substitui**: princípio 5 da [FASE55](../../backlog-api/FASE55.md) ("split prioriza implementador local") e o papel de implementador das [FASE57](../../backlog-api/FASE57.md) e [FASE60](../../backlog-api/FASE60.md)

---

## Contexto

A divisão da taxa de venda hoje (FeeSplitRule) reparte a **taxa** entre implementador (40%), fundo do território (30%) e plataforma (30%), com piso de 20% para a plataforma quando a curadoria muda a divisão. A revisão de 2026-12-21 encontrou quatro problemas:

1. **Território sem `PlatformFeeConfig` cobra 0%** (`CartService` devolve 0 sem configuração). A plataforma não recebe nada.
2. **A curadoria muda a taxa entre 0% e 50%** (`MarketFeesController.UpdateRates`). O piso de 20% vale sobre a taxa: com taxa 0 a plataforma recebe 0; com 1% recebe 0,2% da venda.
3. **40% de cada taxa vão para o implementador**, papel sem entidade, sem conta e sem fluxo (FASE57 e FASE60 pendentes).
4. **Hospedagem, bem-estar e compra coletiva** não passam pela regra de taxa.

O implementador do programa original era o operador de um território (abria, operava a instância, fazia onboarding de comércios, recebia sobre toda a receita local, com override regional). Desde então, a abertura passou aos moradores (F14, fundação), a governança à curadoria eleita, a operação técnica à plataforma (ADR-025) e a cobrança deixou de ser assinatura obrigatória (FASE55). O que resta de valor é a ponte com o comércio local — que não precisa de exclusividade nem de renda sobre todo o território.

Benchmark (detalhes no documento "Arah — Modelo econômico"): marketplaces brasileiros cobram de 10% a 19% (Mercado Livre), 14% + R$ 4 (Shopee), 12% + pagamento + mensalidade (iFood Básico). O Open Food Network separa uma taxa pequena da plataforma (2,4% no Reino Unido) da taxa local definida por quem opera o polo. O Hoplr licencia a governos e não cobra morador. O Olio mostra o risco de receita insuficiente (cerca de 30% dos custos).

## Decisão

1. **Toda receita tem duas camadas públicas:**
   - **Plataforma**: percentual global, padrão **4%** sobre a venda, alterado só pela administração da plataforma, com aviso público de 60 dias; a curadoria não tem acesso a ele.
   - **Território**: percentual por território, **0% a 10%**, padrão **3%**, definido pela curadoria eleita.
2. **Território sem configuração usa os padrões** (4% + 3%). Nenhuma venda paga fora da regra sai com taxa zero, salvo as exceções explícitas da tabela de fontes.
3. **Parceiro local substitui o implementador.** Vários por território, sem exclusividade. Recebe **metade da camada do território** dos negócios que trouxe, por **12 meses** a partir do vínculo; o lojista confirma e pode desfazer o vínculo. Sem override sobre outros parceiros. Sem parceiro, a camada do território vai **inteira para o fundo**.
4. **Fundo do território** com razão próprio por território; uso proposto pela curadoria e votado por moradores. Até o território ter pessoa jurídica própria, a plataforma guarda o saldo em conta separada (sujeito a validação jurídica e contábil).
5. **Custo do pagamento** (Pix, cartão) é cobrado a preço de custo, separado das duas camadas, pago por quem vende.
6. **Fontes de receita e divisão** (tabela pública):

   | Fonte | Plataforma | Território |
   | --- | --- | --- |
   | Venda no mercado, hospedagem, bem-estar, compra coletiva por loja | 4% | 0–10% (padrão 3%) |
   | Compra coletiva entre moradores sem lucro | 0% | 0% |
   | Assinatura Loja+ (R$ 40/mês; plataforma cai para a metade, 2%, nas vendas da loja; formato em revisão, ver D5 da spec) | R$ 30 | R$ 10 |
   | Assinatura institucional (prefeituras, empresas, órgãos; contrato de serviço) | 80% | 20% |
   | Uso extra (IA, mídia acima da cota) | 100% | 0% |
   | Instância dedicada (contrato) | 100% | 0% |
   | Patrocínio de projeto / doação ao território | 0% | 100% |
   | Apoio ao Arah (Sponsors, Pix) | 100% | 0% |
   | Licença comercial do software para operadores (versões futuras; ADR-028, não vigente) | contrato próprio | 0% |

7. **Nunca**: anúncio pago, destaque pago, venda de dados, cobrança do morador.
8. **Transições**: transações já registradas mantêm a regra vigente na data; a nova vale a partir da migração.
9. **Separação em relação ao ADR-028** (licenciamento comunitário e comercial, PR #684): licença do software, assinatura institucional, taxas do marketplace e fundos dos territórios são fontes distintas, sem dupla incidência. A eventual base de royalties de operadores comerciais exclui o GMV dos comerciantes, as camadas deste ADR e os valores dos fundos. O nome "assinatura institucional" evita confusão com a licença do software.

## Por que 4% + 3%

A projeção de viabilidade comparou 3% + 4% com 4% + 3%, com o mesmo total de 7% para a loja. Com 4%, a plataforma cobre custos e retirada com cerca de 13 territórios maduros, em vez de 17, e aguenta melhor um ritmo de expansão mais lento. Cada território maduro recebe menos (3% em vez de 4%), mas passa a contar com uma plataforma sustentável. Projeções são hipóteses de planejamento; os pilotos ainda não geram receita.

## Consequências

- **Positivas**: receita mínima da plataforma garantida em todo território; fim da parte sem destinatário; incentivo a quem traz comércio sem criar pedágio territorial nem pirâmide; taxa total padrão (7%) abaixo dos marketplaces de referência; tudo auditável por território.
- **Negativas / custos**: migração de `FeeSplitRule` e dos contratos `market-fees` (campos `implementerPercent` saem); FASE57 e FASE60 encolhem e mudam de nome; exige CNPJ da plataforma, conta de recebimento e parecer sobre guarda do fundo antes de dinheiro real.
- **Riscos**: tarifa do Pix pesa em vendas pequenas (R$ 1,99 numa venda de R$ 50); território que zere a própria camada fica sem fundo (aceitável: decisão local).

## Alternativas consideradas

- **Manter a divisão percentual da taxa com piso maior** — não resolve taxa zero nem a parte sem destinatário.
- **Implementador único por território com mandato** — concentra renda e conflita com a curadoria eleita; rejeitada.
- **Assinatura obrigatória para lojas** (programa original, R$ 29/R$ 79) — contraria "não paga para começar"; mantida só como opção (Loja+).
- **Anúncios locais** (Nextdoor, Karrot) — contraria o princípio de não vender atenção; rejeitada.

## Diagrama

```
Venda R$ 100 (padrão)
├── Plataforma 4% ............................ R$ 4,00 (garantido)
├── Território 3% ............................ R$ 3,00
│   ├── com parceiro: parceiro R$ 1,50 + fundo R$ 1,50 (12 meses)
│   └── sem parceiro: fundo R$ 3,00
├── Custo do pagamento (Pix/cartão, a custo) . separado
└── Loja recebe o restante
```

## Referências

- [Spec F66-modelo-economico](../../specs/features/F66-modelo-economico.spec.yaml) · [FASE66](../../backlog-api/FASE66.md)
- [FASE55](../../backlog-api/FASE55.md) · [FASE56](../../backlog-api/FASE56.md) · [FASE57](../../backlog-api/FASE57.md) · [FASE60](../../backlog-api/FASE60.md)
- [ADR-025](./ADR-025-territorial-expansion-managed-cells.md)
- ADR-028 — licenciamento comunitário e comercial (PR #684, proposta)
- [ADR Registry](../ADR-REGISTRY.yaml)
