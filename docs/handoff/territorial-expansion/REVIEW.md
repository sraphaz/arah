# Revisão arquitetural do pacote (TE-01, insumo)

Data: 2026-12-05. Revisa README, ARCHITECTURE, OPERATIONS, INTERFACES, BUSINESS, BACKLOG, ADR-025 e `territorial-expansion.spec.yaml` contra o código ([matriz TE-00](EVIDENCE_MATRIX.md)). Não substitui pareceres dos agentes de domínio nem aceite humano.

## 1. O que está certo e deve ser mantido
- Distinguir Território (geografia neutra), operação comunitária, célula e réplica; não embutir deploy ou billing em `Territory`.
- Começar managed-shared, um único digest para todas as células, sem forks; federação opt-in depois.
- "Ativar território não é deploy": ativação é dado e governança, não infraestrutura.
- Não declarar F53 durável, SLO ou soberania sem evidência; nada de dinheiro real sem sandbox e F62.
- Reaproveitar F14, `IPaymentProvider`/Asaas, FCM, KYC e jornadas existentes.

## 2. Lacunas e inconsistências

| # | Achado | Impacto | Proposta |
|---|---|---|---|
| R1 | O marco inicial (README §6) exige Core Postgres, provisionamento, isolamento adversarial, reinício e restore **antes** do primeiro piloto. Para 1–3 territórios numa célula, Core/diretório/provisionamento não têm função operacional | Atrasa o piloto em meses e encarece | Criar **M-1 Piloto custo zero** ([FREE_TIER_PILOT](FREE_TIER_PILOT.md)) antes de M0; M0 passa a ser "2ª célula" |
| R2 | `Tenant/CommunityOperation` é proposto como entidade nova, mas o código não tem tenant e o escopo real de dados é `TerritoryId` | Risco de criar uma 2ª chave de escopo paralela | MVP: a "operação" é o par Território + ImplementerAssignment + flags. Só criar Tenant se TE-04 mostrar dados que atravessam territórios (perfil, chat, loja multiterritório) |
| R3 | Custos tratam só GCP (Cloud Run + Cloud SQL). Cloud SQL não tem faixa gratuita | Contradiz o objetivo de custo zero | ADR-025 item 6: no piloto, Cloud Run + Postgres em e2-micro gratuita + Cloud Scheduler ([detalhe](FREE_TIER_PILOT.md)); Cloud SQL fica para dedicated |
| R4 | Workers rodam dentro da API e consultam o banco em intervalos curtos (outbox 5 s) | Incompatível com escalar a zero e com Postgres serverless gratuito; a proposta não menciona | Novo item TE-25.4; até lá, runtime sempre ligado |
| R5 | `deploy-production.yml` só testa no runner e registra um deployment | A "produção" registrada não existe; TE-07/16 não podem partir dela | Renomear para "release gate" ou documentar; deploy real fica em TE-25.3/TE-06 |
| R6 | Compose piloto não tem BFF, e o app é BFF-only | O "piloto F54" não atende o app | TE-25.3 |
| R7 | `Persistence:Provider` default InMemory sem trava em produção | Perda silenciosa de dados | TE-25.1 (PR aberto) |
| R8 | Papel implementador não existe no domínio (só percentual de split) | I01–I13 e TE-11 dependem dele; o backlog não tem item de domínio para isso | Criar **TE-26 ImplementerAssignment** (mandato, escopo, vigência, revogação, auditoria) em F57, antes de TE-11 |
| R9 | Contratos HTTP usam `/implementers/me/...` e `/core/...` mas o Core vive na API de cada instalação | Ambiguidade de quem serve o quê | Até haver Core separado, rotas de implementador ficam na API da célula; `/core/*` permanece SystemAdmin |
| R10 | Chave privada da instância é gerada no servidor e devolvida (`CoreController`) | Viola o próprio princípio "sem segredo em resposta" | TE-03 continua P0, mas só quando houver 2ª instância; enquanto isso, desabilitar registro em produção |
| R11 | Identidade: JWT da instalação; sem issuer/audience por célula | Com 2+ células, token de uma vale na outra se a chave for igual | Regra já: chave JWT distinta por célula; OIDC fica em TE-09/21 |
| R12 | Épico #373 (Fase 43 "Deploy dual") sobrepõe TE-18/20 | Duplicação de backlog | Fechar #373 como absorvido por F58/F59 (decisão humana) |
| R13 | ACs da spec são frases curtas sem dado/ação/medida | Difíceis de provar | Refino em §4 |
| R14 | Metas p95 de ativação (≤5 min) e 99,9 % aparecem antes de qualquer medição | Viram promessa | Mantê-las como "a medir" e fora de material comercial |

## 3. Arquitetura — veredito por eixo

| Eixo | Veredito | Observação |
|---|---|---|
| Provisionamento | Adequado para M1+, excessivo para M-1 | Para shared, ativar = máquina de estados sobre dados existentes; IaC só para dedicated |
| Multi-tenancy | Correto no princípio, mas falta prova | Isolamento é só aplicativo; RLS como defesa extra depois de TE-04 |
| Segurança | Boa lista de controles | Priorizar R7, R10, R11 e testes adversariais; o resto entra com a 2ª célula |
| Identidade | Adiar OIDC/diretório | Uma célula = um emissor; app com URL fixa basta |
| Persistência | Correto separar Core | Só necessário com frota; M-1 usa o Postgres da célula |
| Roteamento | Adiar TE-09 | Só faz sentido com 2+ células |
| Operação | Bom desenho de releases/backup | Começar por backup + restore real e imagem por digest |

## 4. Critérios de aceite refinados (proposta)

| AC | Refino verificável |
|---|---|
| AC-TE-00 | Matriz versionada com path, teste e lacuna por item; cada épico F53–F60 com sub-issues TE sem duplicata (lista conferida) |
| AC-TE-02 | Teste de integração: registrar instância, reiniciar host, `GET /core/instances` devolve o mesmo registro; com 2 hosts no mesmo banco, heartbeat em um aparece no outro; host em `Production` com InMemory falha na subida |
| AC-TE-03 | Registro aceita **chave pública** e nunca devolve chave privada; token rotacionável com expiração; heartbeat repetido com mesmo nonce → 401; nenhum segredo em log (teste de captura de log) |
| AC-TE-05 | Em Postgres: para cada endpoint de leitura/escrita escopado, usuário do território A com ID de recurso de B recebe 404; job e cache não misturam A e B; membro de A e B vê só o território ativo |
| AC-TE-25 | API+BFF no Cloud Run e Postgres na e2-micro sobem por runbook com imagem por digest; restore do backup externo em máquina limpa, tempo registrado; custo mensal registrado |
| AC-TE-26 | Implementador com mandato ativo vê só territórios do mandato (404 fora); mandato revogado perde acesso na próxima requisição; implementador nunca vira curador ou SystemAdmin |

Demais ACs mantêm o texto e ganham, ao ser implementados, o teste/evidência correspondente.

## 5. Interfaces

- Nenhuma tela de cockpit existe; `frontend/portal` é site institucional. Para M-1 bastam as telas de admin já usadas para F14 e flags.
- Ordem sugerida quando houver implementadores: I01/I02/I06 (candidatura, visão geral, convites) → I03/I04 (wizard e progresso) → G01/G04/G09 (visão, fila, acessos). G06–G11 só com frota.
- Cockpit global e do implementador podem ser **uma** aplicação web autenticada com papéis, no `frontend/portal` (Next.js já existe), em vez de duas superfícies.
- No Flutter, M02 (visão leve do implementador) depende de TE-26; M01 (seletor com rota) só com 2+ células.

## 6. Backlog — reconciliação e nova ordem

Nova ordem proposta (dependências preservadas):

1. **M-1 Piloto custo zero:** TE-00, TE-01 (esta revisão + pareceres), TE-25.1…25.7, TE-05-mín., TE-17-mín.
2. **M0 Fundação de frota:** TE-02, TE-03, TE-04, TE-05 completo, TE-06, TE-07, TE-16-mín.
3. **M1 Ativação replicável:** TE-26, TE-08, TE-09, TE-10, TE-11, TE-12.
4. M2–M4 inalterados (TE-13…24).

Mapeamento em sub-issues: TE-25 e TE-26 entram em #389 (F54) e #398 (F57) respectivamente; demais conforme a tabela do BACKLOG. Criar as issues só após aceite desta revisão.

## 7. Pareceres pendentes
solutions-architect, control-plane, territorio-membership, identidade-privacidade, security, release, monetizacao-split, governanca-transparencia — publicados pelo CI no PR.
