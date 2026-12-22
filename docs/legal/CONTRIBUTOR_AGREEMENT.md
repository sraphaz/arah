# Processo de contribuição e autorização de relicenciamento (CLA)

**Status:** proposta de processo e minuta, não acordo vigente.

Enquanto a AGPL for vigente, as contribuições seguem os termos atuais, incluindo a licença ao titular descrita em [CONTRIBUTING.md](../../CONTRIBUTING.md#licença-das-contribuições) (uso, sublicenciamento e distribuição inclusive sob outras licenças, registrada com `git commit -s`). **Ponto em aberto para a revisão jurídica:** se essa declaração basta para relicenciamento comercial de cada contribuição já recebida, ou se é preciso autorização específica. Até o parecer, cada contribuição de terceiros fica como pendente no inventário IP-01/IP-02, sem presumir nem negar a autorização.

## Fluxo prospectivo

1. Antes de enviar novo código/doc/asset, apresentar licença efetiva da versão, política de direitos e finalidade de licenciamento comunitário/comercial ao contribuinte; permitir contribuir sob termos conhecidos ou recusar.
2. Contribuinte individual confirma autoria, direitos ou autorização, proveniência de código/artefatos, componentes de terceiros, e declara eventual necessidade de autorização do empregador/contratante.
3. Para pessoa jurídica, obter assinatura do representante com poderes que identifique contribuintes autorizados e escopo. Para alterações em material anterior, autorização separada que referencie os commits/arquivos.
4. CLA não exclusivo, sem cessão automática de autoria: permitir que titular/projeto licencie, modifique, distribua e sublicencie a contribuição sob termos comunitários e comerciais aprovados; manter direito do autor de utilizar a própria obra. Incluir tratamento de patentes quando aplicável, limites de representação, aviso de terceiros e resolução de controvérsias. Revisão jurídica antes de apresentar para aceite.
5. Registrar evidência em sistema privado com identidade verificada, versão/hash do texto, data UTC, escopo e prova de manifestação. CI consulta apenas estado aprovado/pendente e identificador opaco; excluir CPF, endereço, assinatura e contrato do Git.
6. Antes de merge, revisor verifica estado de todos os titulares humanos/jurídicos pertinentes e dependências. Bot/IA não é titular substituto; responsável humano valida origem e direitos. Não aplicar um novo CLA implicitamente a contribuições antigas.
7. Se contribuinte recusar, não reclassificar unilateralmente: manter contribuição em versão/regime compatível, negociar autorização ou não incorporar na versão restritiva. Preservar atribuições. 
8. Processo de recurso humano, revalidação ante alterações de texto/escopo, acesso privado e retenção compatível com LGPD.

## Minuta de cláusulas a validar

- Identificação das partes e dos contribuintes autorizados; definição de contribuição e exclusões.
- Concessão não exclusiva, mundial e pelo período de proteção legal, com autorização explícita de relicenciar e sublicenciar sob a licença comunitária e a licença comercial, nos limites da titularidade, sem remuneração obrigatória pelo ato de contribuir (eventual contrato remunerado é separado).
- Autoria permanece com o contribuinte, respeitados direitos morais e terceiros. Declaração de direitos limitados ao que de fato possui; não exigir que atribua direito que não possui.
- Regras de patente, garantias, responsabilidade, tratamento de dados, vigência, direito aplicável e aceitação eletrônica a definir com assessoria jurídica.

A assinatura do CLA só será exigida após política publicada e mecanismo aprovado; não ativar check obrigatório nesta PR. A verificação de titularidade de código legado é gate independente. Referência: [IP_AUDIT.md](IP_AUDIT.md).
