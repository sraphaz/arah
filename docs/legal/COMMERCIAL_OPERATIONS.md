# Operação comercial, classificação de instâncias e modelo de receita (proposta)

**Status:** desenho aprovado como direção; novas taxas, contratos e cobrança não ativados.  
Complementa a expansão territorial [ADR-025](../architecture/adrs/ADR-025-territorial-expansion-managed-cells.md) e a proposta de duas camadas/partner local (PR [#679](https://github.com/sraphaz/arah/pull/679), ADR-027/F66, ainda em discussão). Não altera o split em produção.

## Modalidades e separação de responsabilidades

| Operação | Licença do software | Fonte de receita |
|---|---|---|
| Managed-shared oficial (Arah Cloud) | Versão oficial; uso do app grátis | Taxas transacionais e assinaturas/serviços |
| Managed-dedicated (Arah Dedicado) | Escopo do contrato oficial | Operação dedicada, SLA, integrações e serviços institucionais |
| Sovereign comunitária | Futura licença comunitária; na versão AGPL atual, direitos AGPL | Sem royalty obrigatório; assistência opcional, custos locais |
| Sovereign comercial / white-label / SaaS independente | Futura licença comercial para a exploração reservada das versões abrangidas | Royalty contratual, por receita elegível, território ativo ou anualidade; não sobre GMV |
| Qualquer versão previamente distribuída sob AGPL | AGPL-3.0-only conforme a versão, ou oferta comercial alternativa voluntária quando cabível | Serviços contratados; sem cobrança pelo exercício dos direitos AGPL |

Contrato de suporte/hospedagem não equivale a licença de software. Lojista usuário não é operador de plataforma. Licença não dá poderes de curadoria, acesso a DM, KYC ou propriedade de territórios.

## Política econômica para conciliar no PR #679

- Registrar direção preferida de **4% plataforma + 3% território** como cenário recomendado para operação oficial, sem transformar em tarifa vigente. Comparar cenário 3% + 4%, manter curadoria com capacidade de parametrizar o componente local e publicar taxa efetiva; total de 7% é padrão ilustrativo, não universal.
- Parceiro local não exclusivo: metade da camada territorial dos negócios vinculados e confirmados, durante 12 meses, restante fundo; sem vínculo válido ou vencido, parcela inteira para fundo. Trabalho de implantação/formação pode ter contrato separado e metas verificáveis. Não gerar direito permanente à receita de todo o território.
- Loja+: oferecer estoque, pedidos, catálogo e relatórios; descontos econômicos opcionais limitados/validados por margem, não prioridade no feed. Se mensalidade plataforma = M e redução de taxa = d, desconto monetário mensal = min(GMV elegível × d, teto). O plano não pode depender de perda estrutural não orçada; por exemplo, M=30 e d=1,5 p.p. tornam GMV de equilíbrio da plataforma R$2.000 ao mês. Não aprovar preço/desconto automaticamente.
- Institucional: chamar de **assinatura de serviços institucionais**, com painéis agregados, indicadores, projetos, formação e integrações conforme LGPD. Não licencia usuários do código, não vende dados, não concede privilégios políticos. Valores e distribuição contratual são hipóteses.
- Microprodutores e compras coletivas sem finalidade de lucro: possibilidade de redução/isenção transparente, testar custo por ticket e separar PSP ao custo efetivo contratado. Não estimar por tabela promocional fixa.
- Separar doações e patrocínios destinados aos projetos/fundos, com identificação de beneficiário; não contar como receita da plataforma.
- Fundo: ledger discriminando alocação bruta, parceiro, fundo líquido, repasses adicionais de assinaturas/instituições conforme contrato, estornos, reserva e saldo liquidado. Painel comunitário agregado com projetos, prestação de contas, data/vigência e sem PII.
- A nova receita comercial de operadores independentes é adicional a assinaturas, não uma segunda taxa automática por cada loja ou território já contratado. Plataforma e fundo devem estar contabilmente segregados.

## Simulador: novos parâmetros e fórmulas

Usar valores editáveis e mutuamente exclusivos por contrato, sem tratar projeção como receita comprovada:

- `g_t`: GMV da operação oficial no mês t; `p_t`: taxa da plataforma antes do desconto Loja+; `q_t`: taxa efetiva do território; `gplus_t`: parte do GMV coberta por Loja+;
- `a_t`: assinaturas líquidas destinadas à plataforma; `s_t`: serviços institucionais/infra/uso adicional líquidos de pass-through; `c_t`: receita de licenciamento comercial.
- `licenca_j(t)` = **uma** modalidade por contrato ativo e versão elegível: `max(0, receita_elegivel_j − estornos_j) × royalty_j`, ou `territorios_ativos_j × preco_territorio_j`, ou `anuidade_j / 12` para competência (caixa conforme cronograma de pagamentos). Descontar créditos contratados; sem faturar AGPL.
- `receita_plataforma_t = g_t × p_t − descontos_loja_t + a_t + s_t + soma(licenca_j(t))`. `descontos_loja_t` = soma, por contrato Loja+, de `min(gplus_contrato_t × reducao_pp, teto_mensal_contrato)` (o teto é aplicado em cada contrato antes de somar); não usar `p_t` já descontado nesta fórmula, para não contar o desconto duas vezes. Subtrair impostos/infra/moderação/segurança/suporte/estornos provisionados para resultado operacional. Contabilizar caixa recebido separadamente de competência.
- `alocacao_local_bruta_t = g_t × q_t` (por transação com regra vigente); `parceiro_t = soma(parcela_local_elegivel × 0,5)` por vínculo válido nos 12 meses; `fundo_liquido_t = alocacao_local_bruta_t − parceiro_t + repasses_institucionais/Loja+_ao_fundo + doacoes_fundo − estornos/ajustes`. Mostrar saldo liquidado e valores a repassar separadamente.
- Defaults para novo licenciamento: **zero operadores e zero receita**, pois ainda não há contratos. Comparar base sem licenças, adesão lenta, churn, crescimento inferior, tickets pequenos/tarifa real, receita institucional zero, e capacidade de suporte. Adicionar inadimplência, contratação escalonada, cancelamentos e capital de giro.
- Não presumir tabela tributária única, classificação contábil ou taxa PSP. Validar com contrato/contabilidade, inclusive faturamento de royalties e repasses de terceiros; não publicar hipóteses privadas dos fundadores.

## Cadastro e processo comercial (após gate jurídico)

Entidades propostas no control plane: Operator (identidade empresarial/contato), Instance (operador e modo), ReleaseLicense (identificador imutável, commit/digest, regime, vigência), CommercialAgreement (versão e escopo, base contratual única, preço, moeda, período, estados draft/active/expired/disputed/terminated), Statement/Invoice (período, base, regra/versionamento, créditos, estornos, estado, referência externa), LicenseDecision (enquadramento e justificativa auditável). Separar config transacional por território.

1. Emissão de release com metadados de licença; registro voluntário de instância soberana, obrigatório apenas para contrato comercial oficial.
2. Enquadramento humano com evidência e recurso; instâncias AGPL anteriores continuam livres sob a AGPL. Assinatura digital do contrato, KYC empresarial e aceite explícito quando necessário.
3. Contrato comercial vigente → demonstrativo de receita elegível/instâncias ativas; conciliação, aprovação e emissão de cobrança fiscal pelo sistema autorizado. Webhook idempotente, reversões/estorno, auditoria e contestação.
4. Sem inadimplência automática, chave de desligamento, chamada central para boot ou bloqueio de dados/moradores. Para serviços gerenciados, política contratual de término com prazo de cura, exportação e transição. A cobrança jamais substitui a governança territorial.
5. Revisão periódica de margem, transparência de taxas e sustentabilidade comunitária. A diretoria do titular aprova condições comerciais, não a curadoria do território.

## Ondas de entrega

- L0 **este PR**: política futura, auditoria, minuta, spec, ADR, integração documental.
- L1 **gates IP-01…IP-08** (lançar a licença nova das versões futuras): resolver titularidade/terceiros, revisão de contrato, decidir licenciante e versão de corte, comunicar política e aprovar PR final com LICENSE e metadados.
- L2 **sandbox**: registry de versões/classes/operadores, painel administrativo e state machine; sem cobrança; testes de autorização, autonomia offline, direitos legados e privacidade.
- L3 **contratos e faturamento**: emitir só após IP-09 (ativação comercial) e aceite humano; preço/base configuráveis e versionados; reconciliação financeira, documentos fiscais, telemetria opt-in, revisão de segurança e testes E2E.
- L4 **expandir**: validação real de receita e custo em Socorro/Camburi; acompanhamento de conversões, churn, fundo líquido, contribuição por operador, sem publicar dados sensíveis.

Spec: [commercial-licensing](../specs/features/commercial-licensing.spec.yaml).
