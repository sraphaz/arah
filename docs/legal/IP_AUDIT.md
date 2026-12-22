# Titularidade do código e licenças de terceiros

**Status:** titularidade definida. Pendentes apenas os itens sobre material de terceiros e a ativação da licença nova.  
**Atualizado em:** 2026-12-22.

## Titular

O Arah, isto é, o código, a documentação, o design e os demais materiais originais deste repositório, é de autoria e
titularidade de **Raphael de Souza Oliveira Silva**, conforme [COPYRIGHT.md](COPYRIGHT.md). É ele quem licencia o software, sob a
AGPL-3.0-only vigente e sob a licença comercial, e quem decide a licença das versões futuras. Materiais de terceiros incluídos no repositório (por exemplo, fontes
como Sora, sob SIL OFL 1.1, e dependências) continuam com seus autores e licenças; o inventário deles é o IP-03.

## Histórico de contribuições (levantado em 2026-12-22)

- Todas as contribuições humanas ao repositório são do titular (conta `sraphaz`).
- As demais identidades são ferramentas operadas por ele e a seu pedido: agentes de código (Claude, Cursor) e
  automações do projeto (`arah-docs-steward`, GitHub Actions).
- O Dependabot apenas atualiza versões de dependências de terceiros; essas dependências seguem as licenças delas.
- Contribuições futuras de terceiros seguem a licença ao titular descrita em
  [CONTRIBUTING.md](../../CONTRIBUTING.md#licença-das-contribuições) e o [processo de CLA](CONTRIBUTOR_AGREEMENT.md).

## Checklist de ativação

IP-03…IP-08 precisam estar concluídos para lançar a licença das versões futuras (onda L1 em
[COMMERCIAL_OPERATIONS](COMMERCIAL_OPERATIONS.md)). IP-09 vem antes de qualquer contrato ou cobrança (onda L3).

- [x] **IP-01** Levantar autores e contribuições do histórico. Feito em 2026-12-22 (seção acima).
- [x] **IP-02** Titularidade do código: Raphael de Souza Oliveira Silva.
- [ ] **IP-03** Inventário de dependências, fontes, imagens e demais ativos de terceiros (SBOM) e revisão de
  compatibilidade das licenças. Componentes de terceiros mantêm suas licenças; o que for incompatível com a licença
  nova fica sob a licença original ou é substituído.
- [ ] **IP-04** Listar as versões já publicadas sob AGPL e preservá-las com texto, histórico e avisos. Não reescrever
  histórico nem revogar direitos já concedidos.
- [ ] **IP-05** Revisão jurídica do texto da licença comunitária e do contrato comercial.
- [ ] **IP-06** Preparar LICENSE da versão nova, avisos SPDX, metadados de pacotes e políticas públicas; não chamar de
  "open source" (OSI) o que for source-available.
- [ ] **IP-07** Ativar o CLA para contribuições futuras de terceiros.
- [ ] **IP-08** O titular define a versão de corte (data, commit/digest) e a política comercial; release versionado,
  sem efeito retroativo.
- [ ] **IP-09** Antes de faturar: CNPJ, contrato, conta de recebimento, tributação, privacidade, reconciliação,
  contestação e encerramento.

Não publicar no Git contratos assinados, documentos pessoais ou dados fiscais; registrar aqui apenas o status.

## Saída

Até a conclusão de IP-03…IP-08, a versão vigente continua AGPL-3.0-only com licença comercial opcional.
