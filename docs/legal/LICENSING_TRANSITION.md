# Transição de licenciamento e sustentabilidade do Arah

**Status:** direção de produto autorizada em 2026-12-21; minuta não vigente.  
**ADR:** [ADR-028](../architecture/adrs/ADR-028-licenciamento-comunitario-comercial.md) · **Spec:** [commercial-licensing](../specs/features/commercial-licensing.spec.yaml).

## Política pretendida

O Arah deverá preservar acesso comunitário e a possibilidade de instalação autônoma, remunerando a exploração econômica do próprio software e da infraestrutura. Código disponível não equivale a Open Source na acepção da OSI quando houver restrição comercial. O regime pretendido é source-available/fair-code, com opção comercial contratual. Não é uma extensão da AGPL nem uma licença aprovada pela OSI.

**Regime vigente:** [AGPL-3.0-only](../../LICENSE) para todas as versões publicadas sob ela; a atual licença comercial alternativa voluntária continua disponível nos termos de [COPYRIGHT.md](COPYRIGHT.md). Nenhuma taxa obrigatória, bloqueio, alteração de termos existentes ou relicenciamento entra em vigor por este documento. Direitos legitimamente concedidos sob a AGPL permanecem, inclusive quanto a forks, desde que respeitadas suas condições.

## Matriz de enquadramento (para versões futuras somente após ativação)

| Uso | Regime pretendido |
|---|---|
| Moradores utilizando o app | Gratuito; sem publicidade, venda de dados ou boosts pagos |
| Comunidade, povo tradicional, coletivo, associação ou cooperativa operando a própria instância sem monetizar o software | Comunitário, gratuito |
| Ensino, pesquisa, testes, desenvolvimento, fork comunitário e redistribuição não comercial | Comunitário, gratuito |
| Agricultor, comerciante, profissional, cooperativa vendendo bens ou serviços próprios pela plataforma | Não exige licença de software individual; taxas transacionais da operação, se houver, são distintas |
| Organização usando internamente para suas próprias atividades, sem revender ou monetizar o software | Comunitário, ainda que a organização tenha fins lucrativos |
| Município ou instituição contratando hospedagem, suporte, painel ou integração da operação oficial | Contrato de serviços; sem duplicar cobrança pela mesma finalidade |
| Empresa oferecendo uma instância, fork, aplicativo white-label ou plataforma como SaaS remunerado | Comercial |
| Operador independente vendendo implantação, revenda ou acesso ao Arah como oferta comercial recorrente ou principal | Comercial |
| Técnico contratado pontualmente pela própria comunidade para instalação, atualização, segurança ou suporte, sem revender o software, acesso ou operar um SaaS próprio | A comunidade permanece gratuita; exceção para trabalho técnico acessório, a validar na minuta |
| Instância comunitária recebendo doações ou rateando custos comprovados de infraestrutura, sem gerar margem pela oferta do software | Comunitário, com prestação de contas |
| Operador em dúvida, modelo híbrido, patrocínio ou remuneração indireta | Análise documentada; não presumir dívida, não bloquear o núcleo comunitário |

O critério é a exploração econômica **do software**, e não o simples fato de movimentar dinheiro, ter CNPJ, oferecer trabalho técnico ou receber recursos para um projeto comunitário. Regras vinculadas ao titular/operador e à versão do software, não ao CPF de cada morador. Federação e exportação de dados permanecem independentes de exclusividade comercial.

## Minuta de condições comunitárias (NÃO É LICENÇA VIGENTE)

Texto-base para revisão jurídica, cuja publicação como licença dependerá da cadeia de titularidade e do checklist de ativação:

1. **Objeto e concessão.** O titular identificado na versão futura poderá conceder, sem royalties, autorização não exclusiva, mundial e não transferível por sublicença (redistribuição direta sob os mesmos termos), para copiar, executar, estudar, modificar e redistribuir o código abrangido por essa versão para os usos comunitários definidos acima. As versões anteriores e componentes de terceiros mantêm suas licenças.
2. **Redistribuição.** Preservar avisos de copyright, texto integral da licença daquela versão, alterações relevantes e atribuições de terceiros. Disponibilizar código-fonte correspondente das modificações abrangidas aos destinatários e aos usuários pela rede quando redistribuído ou operado como serviço comunitário, com os meios de compilação necessários. Nenhuma transferência de titularidade de dados ou direitos sobre a comunidade.
3. **Exploração comercial reservada.** Oferecer como produto remunerado, operar SaaS remunerado para terceiros, licenciar, revender ou comercializar soluções derivadas abrangidas, quando a vantagem econômica decorre da oferta do próprio Arah, requer autorização comercial específica. Uso interno, comércio de produtos próprios, assistência técnica acessória e recuperação transparente de custos comunitários não constituem por si só exploração reservada.
4. **Marca.** A concessão não autoriza uso de marca como identidade de produto ou afiliação oficial; referência factual e avisos obrigatórios permanecem permitidos conforme [TRADEMARKS.md](TRADEMARKS.md).
5. **Autonomia.** Sem telemetria compulsória, chave central obrigatória ou dependência de autenticação externa para instalar ou usar o núcleo comunitário. Exportação portável, atualização voluntária, dados privados sob governança aplicável.
6. **Prazo, descumprimento e reparação.** Definir direito aplicável, prazo, notificação, período de cura, término, limites de responsabilidade e garantias com assessoria jurídica. A eventual disputa deve seguir processo humano e proporcional; não autoriza perda de dados ou desativação remota. Sem aplicação retroativa.
7. **Direitos de terceiros.** A cláusula não se sobrepõe a direitos autorais ou licenças de terceiros. Componentes incompatíveis devem ser autorizados separadamente, substituídos ou separáveis; nunca simplesmente reetiquetados.

Não publicar este texto como LICENSE; ainda faltam cláusulas completas, revisão de compatibilidade, identificação do licenciante e aprovação jurídica.

## Minuta de termos comerciais (NÃO VIGENTE)

Contrato firmado com o titular ou pessoa jurídica comprovadamente autorizada. Prever:

- identificação do licenciante, operador, versão/artefatos licenciados, escopo de uso, territórios/instâncias autorizados e vigência;
- modalidades de remuneração negociadas: percentual sobre receita elegível da exploração do software, valor por território/instância ativa ou assinatura comercial anual. Escolher uma base contratual; não acumular automaticamente;
- exclusões expressas da base de royalties: GMV dos comerciantes, doações destinadas ao fundo/projetos comunitários, impostos destacados, estornos, receitas de mercadorias próprias do usuário e valores de terceiros em trânsito; definir serviços correlatos, moeda, períodos, mínimo/teto, ajustes, vencimento e documentação;
- direito de modificação, condições de redistribuição/white-label, marca e eventual dispensa da obrigação de publicar fontes conforme direitos efetivamente disponíveis; contratos não podem remover obrigações de terceiros;
- suporte/SLA, infraestrutura e serviços institucionais em itens separados; créditos/abatimentos se houver sobreposição contratual;
- auto declaração periódica com dados empresariais estritamente necessários, auditoria proporcional por documentação e confidencialidade, contestação com prazo de cura;
- suspensão apenas de serviços comerciais contratados conforme devido processo, nunca dados pessoais, alertas comunitários, federação ou direitos anteriores AGPL; portabilidade e exportação;
- proteção de dados, responsabilidade, garantias, término, foro e legislação aplicável, todos a revisar juridicamente.

Não há tabela de royalties aprovada. Não emitir cobrança nem contrato vinculante sem validar titularidade, CNPJ/recebedor, tributação, consentimento e publicação da licença aplicável à versão.

## Ativação e processo

Ver [IP_AUDIT.md](IP_AUDIT.md) para evidência e gates de ativação, [CONTRIBUTOR_AGREEMENT.md](CONTRIBUTOR_AGREEMENT.md) para processo de contribuição e [COMMERCIAL_OPERATIONS.md](COMMERCIAL_OPERATIONS.md) para operação/receita. O PR de proposta não altera `LICENSE` ou `LICENSE.pt-BR`.

Referências: [OSI — Open Source Definition](https://opensource.org/osd), [Fair-code](https://faircode.io/), [Lei 9.609/1998](https://www.planalto.gov.br/ccivil_03/leis/l9609.htm), [AGPL-3.0, §§ 2, 7, 10 e 13](../../LICENSE).
