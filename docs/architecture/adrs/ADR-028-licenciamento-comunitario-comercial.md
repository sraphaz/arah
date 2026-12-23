# ADR-028: Licenciamento — open source (AGPL-3.0) com licença comercial; BSL como plano de contingência

**Status**: accepted  
**Data**: 2026-12-21 · revisada em 2026-12-23  
**Autor**: Raphael de Souza Oliveira Silva (titular), com apoio de agentes  
**Spec-Id**: commercial-licensing

## Contexto

O Arah é de autoria e titularidade de Raphael de Souza Oliveira Silva ([IP_AUDIT](../../legal/IP_AUDIT.md)) e é
publicado sob AGPL-3.0-only. Em 2026-12-21 foi proposta uma licença própria de "código disponível" (fair-code) para
versões futuras, com royalties para operadores comerciais. Na revisão de 2026-12-23 o titular decidiu manter o Arah
open source:

- a AGPL já obriga quem oferece uma versão modificada do Arah como serviço a disponibilizar o código dessas
  alterações aos usuários que a acessam pela rede, e o titular já pode vender licença
  comercial a quem não quer essa obrigação;
- ser open source pesa para o público do Arah (comunidades, povos tradicionais, prefeituras, universidades, editais);
- hoje não há terceiro explorando o Arah comercialmente, e a receita esperada vem da operação oficial (ADR-027);
- uma licença escrita do zero é cara de revisar e cria zonas cinzentas que afastam comunidades.

## Decisão

1. **Regime vigente: dupla licença.** O Arah é open source sob AGPL-3.0-only. Quem quiser usar o Arah sem as
   obrigações da AGPL (versão modificada fechada, inclusive com marca própria, ou integração sem abrir o código) contrata uma licença comercial com
   o titular. Ver [COPYRIGHT.md](../../legal/COPYRIGHT.md).
2. Moradores, comunidades, comerciantes e instituições que usam a operação oficial não precisam de licença; pagam,
   quando houver, serviços e taxas da ADR-027. Licença, serviços, taxas e fundo continuam separados.
3. **Plano de contingência: BSL 1.1**, só ativado por decisão do titular diante de um gatilho concreto: empresa
   revendendo o Arah como serviço sem contratar licença, exigência de investidor/parceiro, ou proposta comercial que
   dependa disso. Parâmetros em [LICENSING_TRANSITION.md](../../legal/LICENSING_TRANSITION.md): uso comunitário e
   interno liberados, venda do Arah como serviço/produto para terceiros exige licença comercial, e cada versão volta a
   AGPL-3.0 quatro anos após publicada.
4. Versões já publicadas sob AGPL continuam AGPL para sempre. Nenhuma versão terá trava remota, chave obrigatória ou
   telemetria compulsória.
5. Contribuições de terceiros seguem a licença ao titular do [CONTRIBUTING.md](../../../CONTRIBUTING.md), que já
   permite a dupla licença.

## Consequências

+ O Arah pode se apresentar como open source; nenhuma barreira para comunidades e instituições.  
+ Licença comercial disponível desde já, sem depender de etapas jurídicas novas.  
+ Proteção extra pronta, com licença conhecida, se o risco aparecer.  
− A AGPL permite exploração comercial por quem cumpre suas condições; não há royalty obrigatório.  
− Se a BSL for ativada, as versões novas deixam de ser open source até a data de mudança.

## Alternativas

- **Licença própria fair-code com royalties** (versão de 2026-12-21 desta ADR): substituída por esta revisão.
- **Elastic License 2.0 / Sustainable Use License**: sem retorno ao open source; preterida pela BSL.
- **Cláusula de royalties dentro da AGPL**: incompatível com a AGPL (§§ 7 e 10).
- **Fechar o código ou exigir chave remota**: contraria a autonomia das comunidades.

## Referências

- [COPYRIGHT.md](../../legal/COPYRIGHT.md) · [LICENSING_TRANSITION.md](../../legal/LICENSING_TRANSITION.md) · [IP_AUDIT.md](../../legal/IP_AUDIT.md)
- [ADR-027 — Modelo econômico](./ADR-027-modelo-economico-duas-camadas.md)
- [OSI — Open Source Definition](https://opensource.org/osd) · [BSL 1.1](https://mariadb.com/bsl11/)
