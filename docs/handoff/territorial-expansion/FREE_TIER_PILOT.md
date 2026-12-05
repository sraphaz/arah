# Piloto custo zero — 1 a 3 territórios (proposta TE-25)

Data: 2026-12-05. Estado: proposta para decisão humana. Limites de planos gratuitos foram consultados em 2026-12-05 e **mudam sem aviso** (a Oracle reduziu o Always Free pela metade em junho de 2026); revalidar antes de contratar.

## Ideia central

Para 1–3 territórios **não é preciso** Core separado, diretório de rotas, provisionamento automático nem célula por território. O Arah já é multi-território numa instalação só (território-first, flags por território, F14 para proposta e curadoria). O piloto gratuito é **uma célula compartilhada** com os territórios dentro, rodando a mesma imagem que rodará no futuro. O que ele precisa é ser durável, ter backup testado e isolamento comprovado entre territórios.

## Opções avaliadas

| | A. VM Always Free (recomendada) | B. Serverless (Cloud Run + Neon) |
|---|---|---|
| Computação | Oracle Ampere A1: 1.500 OCPU-h e 9.000 GB-h/mês ≈ 2 OCPU + 12 GB contínuos, ARM | Cloud Run: 180 mil vCPU-s e 2 M requisições/mês grátis, escala a zero |
| Banco | Postgres 16 no próprio disco (200 GB de block storage grátis) | Neon Free: 100 CU-h/mês por projeto, 1 GB, dorme após 5 min ocioso |
| Workers em processo | Rodam sempre | Param quando não há requisição |
| Funciona sem mudar código? | Quase (falta imagem ARM e compose com BFF) | **Não**: o outbox consulta o banco a cada 5 s; 0,25 CU acordado o mês todo ≈ 182 CU-h > 100, e o Neon suspende até o mês seguinte |
| Riscos | Oracle pode reter capacidade, mudar limites ou recuperar VM ociosa; uma VM = sem alta disponibilidade | Cold start .NET, latência de notificações, exige conta de faturamento |
| Saída | Mesmo compose roda em qualquer VPS barato | Migrar para Cloud SQL/Cloud Run pago |

**Recomendação:** opção A para o piloto, com o compose portátil como plano de fuga (se a VM sumir, o mesmo arquivo sobe num VPS pago em minutos, restaurando o backup do R2). A opção B vira caminho futuro e depende de TE-25.4.

## Pilha gratuita proposta (opção A)

| Necessidade | Serviço | Faixa gratuita |
|---|---|---|
| API + BFF + Postgres + proxy TLS | 1 VM Ampere A1 (2 OCPU / 12 GB) com Docker Compose | Always Free |
| HTTPS | Caddy com Let's Encrypt | grátis; precisa de um nome de domínio |
| Mídia (fotos, documentos) | Cloudflare R2 via `S3FileStorage` (`ServiceUrl` já suportado) | 10 GB-mês, 1 M escritas, 10 M leituras, saída grátis |
| Backup externo | `pg_dump` cifrado para outro bucket R2 | dentro dos 10 GB enquanto o banco for pequeno |
| Push | Firebase Cloud Messaging (provider já existe) | grátis |
| E-mail | SMTP de provedor com faixa gratuita (`SmtpEmailSender`) | a escolher |
| Pagamentos | Asaas **sandbox** ou desligado (`UnavailablePaymentGateway`) | sem dinheiro real no piloto |
| Monitoramento | health check externo gratuito + logs Serilog na VM | — |

Custos que **não** são zero e precisam de decisão: domínio próprio (anual, baixo) ou subdomínio gratuito; publicação nas lojas (Apple cobra anuidade de desenvolvedor, Google uma taxa única) — no piloto dá para usar a versão **web** do Flutter e APK Android de teste; cadastro na Oracle exige cartão para verificação mesmo no plano gratuito.

Capacidade estimada (a medir em TE-24): a API .NET, o BFF e o Postgres cabem com folga em 12 GB para centenas de usuários ativos. Não é meta de SLO: uma VM única não sustenta 99,9 %.

## Ajustes necessários no Arah (TE-25)

| ID | Ajuste | Por quê | Tamanho |
|---|---|---|---|
| TE-25.1 | Produção recusa subir com persistência InMemory | Hoje o default é InMemory e a perda de dados seria silenciosa | P — **PR aberto** |
| TE-25.2 | Imagens `linux/amd64` + `linux/arm64` no `cd.yml` | A VM gratuita é ARM | P |
| TE-25.3 | `infrastructure/free-cell/`: compose com API, **BFF**, Postgres, Caddy (Let's Encrypt), sidecar de backup para R2, `.env.example` sem segredos | O compose piloto não tem BFF nem backup externo | M |
| TE-25.4 | Intervalos dos workers configuráveis + loop do outbox resiliente a exceção + `Maximum Pool Size` documentado | Prepara opção B e evita que uma falha de banco derrube o processo | M |
| TE-25.5 | Runbook "subir do zero / restaurar do R2" executado de verdade, com tempo medido | Sem restore comprovado não há piloto (TE-17 mínimo) | M |
| TE-25.6 | Suíte de isolamento em Postgres com 2–3 territórios (visitante, membro duplo, IDs forjados) | É o risco real de ter vários territórios no mesmo banco (TE-05 mínimo) | M/G |
| TE-25.7 | Ativar território = proposta F14 + aprovação + flags + convites, sem terminal, pelo app/admin existente | Para célula compartilhada, "ativar" não cria infraestrutura | P (verificar) |

Fora do piloto gratuito (só quando houver 2ª célula ou implementadores externos): Core em Postgres separado (TE-02 completo), enrollment com chave local (TE-03), IaC em nuvem paga (TE-06), pipeline de provisionamento (TE-08), diretório/rota no app (TE-09), cockpits (TE-10/11).

## Critério de pronto do piloto

1. Instância sobe do zero na VM com um comando e a imagem por digest.
2. Dois territórios reais ativados sem terminal; testes de isolamento verdes em Postgres.
3. Backup automático no R2 e restore em máquina limpa com tempo medido.
4. Pagamento desligado ou sandbox; nenhum segredo no repositório.
5. Custo mensal em dinheiro = R$ 0 (exceto domínio/lojas, se escolhidos), registrado.
