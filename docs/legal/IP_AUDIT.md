# Auditoria de titularidade e compatibilidade de licenças

**Status:** preliminar, incompleta — bloqueia publicação da futura licença restritiva.  
**Base observada:** commit `49365b3e3d4160a309a76bcc3b9e010aa8636847`, branch main, consultado em 2026-12-21.

## Evidências já observadas

- [LICENSE](../../LICENSE) — AGPL-3.0-only; §2 direitos irrevogáveis se cumpridas condições, §10 proíbe impor royalties ou restrições adicionais sobre direitos concedidos.
- [COPYRIGHT.md](COPYRIGHT.md) identifica Raphael de Souza Oliveira Silva como titular declarado e informa pedido de registro de software em andamento. Isso não equivale a comprovação independente de cadeia de titularidade de cada contribuição, registro concedido ou autorização para relicenciar.
- [TRADEMARKS.md](TRADEMARKS.md) já distingue marca de licença do código; estado de registro declarado precisa ser confirmado.
- Uma amostra de 100 commits recentes via API exibiu autores/identidades `sraphaz`, `arah-docs-steward`, `dependabot[bot]` e `claude`. Identidade Git não comprova titularidade; bots não são titulares autônomos. O histórico completo, coautores, patches externos e vínculos não foram inspecionados. Endpoint de contribuidores não estava disponível pela conexão.
- Há releases públicos anteriores (por exemplo `main-f142da9`, `main-c66ff98`, `main-c4b8904`); preservar seus artefatos, commit e licença. A lista é amostral, não um inventário completo.
- [CONTRIBUTING.md](../../CONTRIBUTING.md) não apresentava procedimento de CLA assinado no trecho verificado; não presumir cessão de direitos pelo envio de PR.
- Manifestos e lockfiles de NuGet em `backend/`, npm em `frontend/` e raiz, Flutter em `frontend/arah.app/`; inventário de dependências e compatibilidade transitive ainda pendentes. Incluir assets, fontes, imagens, design, dados, ícones, snippets, SDKs, conteúdo e integrações.

## Matriz de evidência privada (titular ou responsável jurídico)

| Campo | Evidência esperada |
|---|---|
| Componente/arquivo e commits | Inventário com SHA, origem, licença e intervalo de versões |
| Titular real e autorização | Instrumento escrito, cadeia de direitos, escopo de relicenciamento |
| Contribuições de terceiros | CLA/autorização válida ou substituição independente documentada |
| Ativos e dependências | SBOM, licenças de fontes, imagens, bibliotecas, licenças transitivas e avisos |
| Direitos trabalhistas/contratuais | Revisão do vínculo e das condições da Lei 9.609/98, art. 4; separação de recursos e projetos |
| Marca/registro do software | Protocolo, status, titular, classes e eventual instrumento de transferência |
| Versões legadas | Tag, digest/commit, data, licença exata, link/download e avisos |
| Decisão jurídica | Parecer privado, data, responsável, versão autorizada, pendências e solução |

Não adicionar à planilha pública CPF, contratos assinados, documentos pessoais, termos de trabalho ou informações empresariais sigilosas. Registrar no Git apenas status e identificadores opacos de evidências.

## Roteiro e gates

IP-01…IP-08 são obrigatórios para lançar a licença das versões futuras (onda L1 em [COMMERCIAL_OPERATIONS](COMMERCIAL_OPERATIONS.md)). IP-09 é obrigatório antes de qualquer contrato ou cobrança (onda L3). A ativação comercial completa exige os nove.

- [ ] **IP-01** inventariar todos os commits, branches/releases, contribuições e titulares, inclusive coautoria e conteúdo gerado com ferramentas externas; revisar permissões de uso de outputs e material incorporado.
- [ ] **IP-02** comprovar titularidade de todo código a relicenciar; obter anuência expressa de titulares que faltarem ou substituir/segregar o material; revisar contratos de trabalho e prestação de serviços. Não inferir titularidade por CODEOWNERS, login ou registro unilateral.
- [ ] **IP-03** emitir SBOM/inventário reproduzível, revisar compatibilidade recursiva e cumprir avisos. Código AGPL de terceiros não pode ser oferecido sob condições incompatíveis sem permissão separada; se necessário manter parte sob AGPL ou reescrever. Não exigir licença comercial de componentes que continuam AGPL.
- [ ] **IP-04** consolidar lista de releases e versões AGPL, preservar texto original, histórico e avisos. Não reescrever histórico Git nem revogar autorizações anteriores.
- [ ] **IP-05** parecer jurídico sobre licença comunitária e contrato comercial, direitos dos contribuidores e marcas, termos internacionais e aplicabilidade; confirmar licenciante com poderes.
- [ ] **IP-06** revisar versão candidata de LICENSE, tradução de referência, avisos SPDX/metadata, políticas públicas, pacotes, imagens, docs e distribuição; não declarar OSI Open Source onde for source-available.
- [ ] **IP-07** adotar processo de CLA com consentimento explícito e verificável para contribuições futuras; definir monitoramento e exceptions; comunicar contribuição já aceita e respeitar suas licenças.
- [ ] **IP-08** titular autoriza por escrito versão de corte, data UTC, commit/digest, licenciante e tabela política comercial; revisão de PR e CI, comunicação e release versionado. Ativação separada, sem retroatividade.
- [ ] **IP-09** antes de faturar: validar CNPJ, contrato, prestador, conta, tributação, privacidade, reconciliação, atendimento à contestação e processo de encerramento.

## Saída

Neste momento, nenhum gate está marcado como concluído. A decisão econômica não substitui prova jurídica. Sem evidência suficiente, manter AGPL e oferta comercial opcional; jamais tratar a aprovação do PR preparatório como troca de licença ou autorização para cobrar.
