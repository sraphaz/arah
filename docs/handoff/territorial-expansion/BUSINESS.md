# Modelo econômico e governança

Modalidades propostas, não preços ou contratos aprovados:

| Modalidade | Infra/suporte | Pagador | Saída |
|---|---|---|---|
| Community | Célula compartilhada gerenciada pelo Arah | Plataforma + receita comercial/subsídio acordado | Exportação e migração autorizadas |
| Dedicated | Célula exclusiva gerenciada, SLA/capacidade negociados | Associação, cooperativa, instituição, patrocinador ou operador | Custos explícitos, portabilidade |
| Sovereign | Infra da organização local, assistência opcional | Operador local | Gestão própria, federação voluntária, backup/patches sob responsabilidade contratual |

Núcleo comunitário gratuito para moradores (F55); receitas comerciais por assinatura Loja/Pro, taxa transacional, consumo, hospedagem dedicada e integrações. Patrocínios/doações separados. Sem venda de dados/atenção. Confirmar licença e termos antes de prometer modalidade open-source comercial.

## Licenciamento (ADR-028)

O Arah é open source (AGPL-3.0-only) com licença comercial opcional para quem não quer as obrigações da AGPL; a modalidade soberana usa a AGPL normalmente. Uma BSL 1.1 fica como [plano de contingência](../../legal/LICENSING_TRANSITION.md), não ativada. O novo modelo de preços e taxas da [ADR-027](../../architecture/adrs/ADR-027-modelo-economico-duas-camadas.md) (FASE66) ainda depende de implementação; até lá vale o que está no sistema. As seções abaixo descrevem a proposta anterior/seed histórico, não preço aprovado.

## Implementadores
Arah fornece tecnologia, segurança, distribuição e suporte. Implementador articula, forma, convida e acompanha, não é dono de dados ou da comunidade. Curadoria/governança decide regras e fundação F14. Operação infra/financeira segregada. Mandato com escopo, vigência, elegibilidade, formação, validação local, responsabilidades, remuneração, conflitos, prestação de contas, revogação/sucessão e recurso. Equipe de apoio com grants limitados; sem SystemAdmin ou residência automática. Contratos de suporte e SLA distintos por modalidade.

## Receita e custos
F55 FeeSplitRule tem seed transacional 40% implementador / 30% fundo / 30% plataforma; confirmar regra efetiva por território e tipo. Não aplicar automaticamente às assinaturas, patrocínio, hospedagem, bem-estar. Política versionada por revenueType, vigência, aprovação, moeda/arredondamento, quote/receipt auditáveis. PSP separado; KYC/F62, tributação, recebedor, ledger append-only, webhooks/idempotência, estorno/chargeback, payouts reconciliados. Asaas via IPaymentProvider, subconta e split reais a validar; sandbox primeiro. Aratá não implica autorização de custódia/moeda; avaliação jurídica/fiscal antes de dinheiro real.

Exemplo ilustrativo: 50 lojas x R$39 = R$1.950 assinatura; GMV R$40 mil x 3% = R$1.200 taxa; somente sobre taxa, seed 40/30/30 resulta em R$480 implementador, R$360 fundo, R$360 plataforma. Política de assinatura a decidir. R$3.150 brutos antes de custos, PSP, impostos, estornos. Não é previsão nem preço aprovado.

Custo direto + parcela de fixos alocada por uso/capacidade com regra versionada: DB, compute, backup, observabilidade, storage, egress, jobs, IA, notificações, pessoal/suporte, PSP e tributos. Diferenciar GMV, receita, saldo previsto/liquidado, contribuição líquida e subsídio. Medir por célula/tenant; alertas candidatos 70/90/100% do orçamento; preservar núcleo comunitário e alertas críticos. Dedicated quando obrigação técnica ou viabilidade comprovada. Definir financiamento, teto, inadimplência, incidente e revisão periódica antes do piloto.

## Governança e portabilidade
Definir controlador/operador e titular LGPD por modalidade, bases legais, retenção e minimização. Fundo e taxas com aprovação e transparência agregada; auditoria e segregação de repasses. Saída com mandato sucessor, exportação escopada (não DM/KYC alheios), IDs estáveis, reconciliação financeira e encerramento conforme retenção. Não reter dados como mecanismo de cobrança. Não afirmar SLA/soberania antes de testes e autonomia demonstrada.
