# Plano de contingência de licenciamento (BSL 1.1)

**Status:** não ativado. O Arah é open source sob AGPL-3.0-only, com licença comercial opcional
([COPYRIGHT.md](COPYRIGHT.md)). Decisão: [ADR-028](../architecture/adrs/ADR-028-licenciamento-comunitario-comercial.md).

## Quando ativar

Só por decisão do titular, diante de um gatilho concreto:

- uma empresa revendendo o Arah como serviço sem contratar licença comercial;
- investidor ou parceiro estratégico exigindo essa proteção;
- proposta comercial que dependa dela.

## Como ficaria

Versões novas publicadas sob a [Business Source License 1.1](https://mariadb.com/bsl11/), com os parâmetros:

| Campo | Valor |
|---|---|
| Licensor | Raphael de Souza Oliveira Silva |
| Licensed Work | Arah, a versão publicada e posteriores enquanto o plano estiver ativo |
| Additional Use Grant | Uso livre, inclusive em produção, exceto oferecer o Arah a terceiros como serviço ou produto remunerado (SaaS, white-label, revenda) |
| Change Date | 4 anos após a publicação de cada versão |
| Change License | AGPL-3.0-only |

O "Additional Use Grant" deixa claro que continuam livres:

- moradores usando o app;
- comunidades, coletivos, associações e cooperativas operando a própria instância;
- quem vende bens ou serviços próprios pela plataforma;
- uso interno por qualquer organização, ensino, pesquisa e testes;
- técnico contratado pela comunidade para instalar ou manter a instância dela;
- instância comunitária que rateia custos de infraestrutura.

Precisa de licença comercial: quem oferece o Arah a terceiros como serviço ou produto pago.

Enquanto a BSL estiver ativa, as versões novas são "código disponível" (source-available), não open source; cada uma
volta a ser open source na Change Date. Versões já publicadas sob AGPL continuam AGPL.

## Checklist de ativação

Ver [IP_AUDIT.md](IP_AUDIT.md).
