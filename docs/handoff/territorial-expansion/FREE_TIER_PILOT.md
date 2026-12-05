# Piloto custo zero — 1 a 3 territórios (proposta TE-25)

Data: 2026-12-05. Estado: proposta para decisão humana. Limites de planos gratuitos foram consultados em 2026-12-05 e **mudam sem aviso** (a Oracle reduziu o Always Free pela metade em junho de 2026); revalidar antes de contratar.

**Situação (2026-12-05):** implantado no projeto `arah-piloto` (us-east1) com [`infrastructure/gcp-free/bootstrap.sh`](../../../infrastructure/gcp-free/README.md): API e BFF no Cloud Run, Postgres na e2-micro, agendador ativo, orçamento de alerta. Mídia no próprio Cloud Storage (interoperabilidade S3), em vez de R2. Instruções de teste no [README](../../../README.md).

## Ideia central

Para 1–3 territórios **não é preciso** Core separado, diretório de rotas, provisionamento automático nem célula por território. O Arah já é multi-território numa instalação só (território-first, flags por território, F14 para proposta e curadoria). O piloto gratuito é **uma célula compartilhada** com os territórios dentro, rodando a mesma imagem que rodará no futuro. O que ele precisa é ser durável, ter backup testado e isolamento comprovado entre territórios.

## Decisão proposta: Google Cloud (conta já existente)

Arquitetura gratuita dentro do GCP, toda na região **us-east1** (a mais próxima do Brasil entre as três com VM gratuita; tudo na mesma região para o banco ficar a poucos milissegundos da API e o tráfego interno não ser cobrado):

| Peça | Serviço GCP | Faixa gratuita (revalidar) | Observação |
|---|---|---|---|
| API e BFF | Cloud Run, cobrança por requisição, `min-instances=0`, `max-instances=1` | 180 mil vCPU-s, 360 mil GiB-s e 2 M requisições/mês | HTTPS grátis em `*.run.app`, sem domínio próprio |
| Postgres 16 | Container numa VM **e2-micro** (Compute Engine) | 1 e2-micro/mês + 30 GB de disco padrão; IP externo sem custo | Só IP interno para o banco; Cloud Run chega por Direct VPC egress; `max_connections` baixo e `Maximum Pool Size=10` na API |
| Tarefas periódicas | Cloud Scheduler → `POST /api/v1/internal/jobs/run` a cada 2 min | 3 jobs/mês por conta de faturamento | Exige TE-25.4 (**PR #580**) |
| Backup | `pg_dump` diário/horário da VM para Cloud Storage us-east1 | 5 GB-mês | Restore testado em TE-25.5 |
| Mídia | Cloudflare R2 via `S3FileStorage` | 10 GB, saída grátis | A saída do Cloud Storage para a internet é cobrada fora da cota; R2 evita isso |
| Segredos | Secret Manager | 6 versões ativas | JWT, senha do banco, token do agendador |
| Imagens | Artifact Registry | 0,5 GB | Política de limpeza mantendo só a última versão |
| Push | FCM | grátis | já integrado |

Por que não as outras opções do GCP: Cloud SQL não tem faixa gratuita; Cloud Run + Neon falha porque o agendador a cada 2 min impede o Neon de dormir (5 min) e estoura as 100 CU-h; tudo numa e2-micro não cabe (1 GB de RAM para API .NET, BFF e Postgres).

**Cuidados**
- A cota gratuita é **por conta de faturamento**, não por projeto: outros apps com Cloud Run na mesma conta dividem os 180 mil vCPU-s, e só uma e2-micro é grátis por conta. Conferir o uso atual ou usar uma conta de faturamento separada.
- Saída de dados do Cloud Run para usuários fora da América do Norte passa de 1 GB/mês com pouco uso; respostas JSON são pequenas e a mídia vai pelo R2, mas o custo pode não ser exatamente zero. Criar alerta de orçamento em US$ 1.
- Latência extra de ~100–150 ms por estar nos EUA, aceitável no piloto. Partida a frio da API .NET (alguns segundos) após ociosidade.
- VM única para o banco = sem alta disponibilidade; RPO igual à frequência do backup.

Custos fora da nuvem que podem não ser zero: publicação nas lojas (Apple cobra anuidade de desenvolvedor, Google uma taxa única). No piloto dá para usar a versão **web** do Flutter e APK Android de teste. Domínio próprio é opcional com `*.run.app`.

## Alternativa fora do GCP

Oracle Always Free (ARM, ≈2 OCPU / 12 GB desde junho de 2026) rodando API, BFF e Postgres juntos com Docker Compose. Mais folga de memória e nenhuma mudança de código, porém conta nova, limites que já mudaram sem aviso e necessidade de domínio para HTTPS.

## Ajustes necessários no Arah (TE-25)

| ID | Ajuste | Por quê | Tamanho |
|---|---|---|---|
| TE-25.1 | Produção recusa subir com persistência InMemory | Hoje o default é InMemory e a perda de dados seria silenciosa | P — **PR #579** |
| TE-25.2 | ~~Imagens arm64~~ | Desnecessário no GCP (x86); só se escolher Oracle | — |
| TE-25.3 | `infrastructure/gcp-free/`: script de inicialização da e2-micro (Postgres + backup), workflow manual de deploy no Cloud Run via GitHub OIDC/WIF (sem chave estática), runbook passo a passo | Hoje não existe deploy em nuvem | M |
| TE-25.4 | Tarefas periódicas acionáveis por agendador + outbox resiliente | Cloud Run não roda laços em background | M — **PR #580** |
| TE-25.5 | Runbook "subir do zero / restaurar do R2" executado de verdade, com tempo medido | Sem restore comprovado não há piloto (TE-17 mínimo) | M |
| TE-25.6 | Suíte de isolamento em Postgres com 2–3 territórios (visitante, membro duplo, IDs forjados) | É o risco real de ter vários territórios no mesmo banco (TE-05 mínimo) | M/G |
| TE-25.8 | Lembrete de evento sem duplicidade (marcador persistido) | Hoje a janela de 2 h com execução horária pode mandar o mesmo lembrete duas vezes | P |
| TE-25.7 | Ativar território = proposta F14 + aprovação + flags + convites, sem terminal, pelo app/admin existente | Para célula compartilhada, "ativar" não cria infraestrutura | P (verificar) |

Fora do piloto gratuito (só quando houver 2ª célula ou implementadores externos): Core em Postgres separado (TE-02 completo), enrollment com chave local (TE-03), IaC em nuvem paga (TE-06), pipeline de provisionamento (TE-08), diretório/rota no app (TE-09), cockpits (TE-10/11).

## Critério de pronto do piloto

1. API e BFF no Cloud Run e Postgres na e2-micro sobem do zero pelo runbook, com imagem por digest.
2. Dois territórios reais ativados sem terminal; testes de isolamento verdes em Postgres.
3. Backup automático no R2 e restore em máquina limpa com tempo medido.
4. Pagamento desligado ou sandbox; nenhum segredo no repositório.
5. Custo mensal em dinheiro = R$ 0 (exceto domínio/lojas, se escolhidos), registrado.
