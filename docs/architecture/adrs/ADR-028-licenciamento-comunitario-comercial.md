# ADR-028: Licenciamento comunitário e comercial das versões futuras

**Status**: accepted (direção aprovada pelo fundador em 2026-12-22; ativação depende dos itens pendentes IP-03…IP-09 do [checklist](../../legal/IP_AUDIT.md))  
**Data**: 2026-12-21  
**Autor**: proposta de arquitetura para revisão humana  
**Spec-Id**: commercial-licensing

## Contexto

A licença AGPL-3.0-only atual permite exploração comercial mediante suas condições; não garante royalties ao titular. O Arah deseja preservar comunidade autônoma, código acessível e colaboração, e remunerar quem cria e mantém a tecnologia quando terceiros monetizam o próprio software. ADR-025 separa operação managed-shared, dedicated e sovereign; o PR #679 (ADR-027) propõe duas camadas da economia oficial. A nova fonte de receita é separada do GMV e dos fundos.

## Decisão

1. Para versões futuras, preparar regime **source-available/fair-code** com licença comunitária gratuita e contrato/licença comercial alternativa para exploração econômica do software. Acesso ao app e comércio de bens/serviços próprios não constituem licenciamento comercial do operador.
2. Não modificar ou adicionar restrições à AGPL; preservar todos os direitos de versões anteriores. O titular, autor do código, licencia as versões futuras; componentes de terceiros mantêm suas licenças, após revisão de compatibilidade e revisão jurídica do texto.
3. Registrar versão/regime imutável, modalidade de implantação, operador e contrato no Core para serviços contratados. Classificação, aceite e eventual cobrança são contratuais e auditáveis; não acoplar a autorização de licença ao login, boot, dados, governança do território, ou federação. Instalações comunitárias não exigem contato obrigatório.
4. Separar licenciamento, serviço de hospedagem, assinatura institucional, taxas do marketplace e repasses/fundos; sem incidência dupla automática. Política de marca permanece distinta (referência factual permitida).
5. Adotar CLA prospectivo explícito e processo de evidência de autorizações privadas. Não presumir cessão em commits anteriores. Não declarar restrição comercial como Open Source OSI.
6. L0 é documentação e spec. L1 é aprovação de novo release/licença após gates; L2/L3 estabelecem registry e cobrança em PRs separados, primeiro em sandbox. Não ativar licença, alterar tarifa vigente ou emitir cobrança neste PR.

## Consequências

+ Preserva autonomia e potencial de contribuição comunitária; receita contratual por operadores de versões futuras.  
+ Limites claros entre comércio local, exploração da plataforma e marca.  
− Mudança deixa de ser Open Source OSI no material restrito; pode reduzir adesão, contribuições e compatibilidade. Forks de versões AGPL podem competir legalmente. Não há receita garantida.  
− Necessidade de inventariar licenças de terceiros, contratos, processo de cobrança e revisão fiscal. Componentes de terceiros incompatíveis ficam sob a licença original ou são substituídos.

## Alternativas

- Manter AGPL e comercializar serviços/dupla licença apenas para dispensar obrigações: é o fallback compatível, mas não tem royalty obrigatório para uso comercial conforme AGPL.
- Anexar cláusula de royalties à AGPL: rejeitado (incompatível com AGPL §§7/10).
- BSL com conversão automática para Open Source: candidata avaliada; não escolhida como padrão por liberar versões antigas após prazo, embora possa ser revista.
- Fechar código ou exigir chave remota: rejeitado por contrariar transparência/autonomia. A opção comercial não exige restringir dados ou impedir auto-hospedagem comunitária.

## Diagrama

```mermaid
flowchart TD
  R[Release identificado por versão, digest e regime] --> A[Versão AGPL legada]
  R --> N[Versão futura: licença comunitária ou comercial]
  A --> F[Direitos AGPL preservados]
  N --> C[Uso comunitário gratuito]
  N --> O[Operador comercial]
  O --> K[Contrato e cobrança separada]
  C --> T[Territórios autônomos]
  K --> T
```

## Referências

- [Política e minutas](../../legal/LICENSING_TRANSITION.md)
- [Titularidade e licenças de terceiros](../../legal/IP_AUDIT.md)
- [CLA](../../legal/CONTRIBUTOR_AGREEMENT.md)
- [Operação comercial](../../legal/COMMERCIAL_OPERATIONS.md)
- [Spec](../../specs/features/commercial-licensing.spec.yaml)
- [ADR Registry](../ADR-REGISTRY.yaml)
