# Fase 63: Projetos do território

**Spec**: [`F63-projetos-territorio`](../specs/features/F63-projetos-territorio.spec.yaml) (active — decisões D1–D5 confirmadas em 2026-12-20)
**Origem**: alternativa B aprovada em 2026-12-20 ([ADR-026](../architecture/adrs/ADR-026-navegacao-territorio-vivo.md), [proposta](../../design/redesign-territorio-vivo/PROPOSTA.md) §8, onda 3)
**Depende de**: F14 (membros e moderação), F10 (mídia), eventos, F19 (demandas — padrão de implementação)
**Relaciona-se com**: FASE56 (transparência), FASE61 (capital territorial — dinheiro fica lá), F24 (saúde do território — observações que viram projeto)
**Status**: 🔄 Em implementação

---

## Objetivo

Dar ao território um jeito simples de transformar uma vontade ou um problema observado em ação coletiva: quem propõe diz o objetivo, do que precisa e quais são as etapas; vizinhos oferecem ajuda e assumem compromissos; todos acompanham o que foi feito.

Teste de clareza: qualquer morador, sem familiaridade com tecnologia, entende o projeto em 10 segundos (o quê, por quê, quanto falta, como ajudar).

## Fora do escopo

- Pagamento, doação, custódia de dinheiro (FASE61).
- Tarefas com prazo e responsável, dependências, Gantt, quadro kanban.
- Indicadores calculados automaticamente (Insights — onda 5).
- Observação ambiental como tipo próprio (F24 — onda 4); nesta fase, a origem é uma publicação comum.

## Modelo de domínio

```
Project (agregado, por território)
├─ Id, TerritoryId, Title, Goal, Area (Regeneração, Alimentação, Cuidado, Cultura, Conhecimento, Infraestrutura, Outro)
├─ Status: Forming → Active → Completed | Closed (moderação) ; Forming → Closed
├─ CoverMediaId?, Location? (ponto), OriginPostId?, OriginAssetId?
├─ CreatedBy, CreatedAtUtc, UpdatedAtUtc, HiddenByModeration
├─ Participants[] (UserId, Role: Organizer | Participant, JoinedAtUtc)
├─ Followers[] (UserId)            — inclui visitantes
├─ Steps[] (Order, Title, Status: Planned | Now | Done, DoneAtUtc?)
├─ Needs[] (Id, Title, Kind, Requested, Unit, Committed*)   *derivado
│   └─ Commitments[] (Id, UserId, Quantity, Note?, Status: Offered | Confirmed | Fulfilled | Withdrawn)
├─ Budget: Items[] (Label, Amount), Expenses[] (Label, Amount, ReceiptMediaId), RaisedDeclared
├─ Evidence[] (MediaId, Caption, TakenAtUtc)
├─ Indicators[] (Name, Value, Unit, Method)
├─ Learnings[] (Title, Body?, LinkedPostId?)
└─ History[] (At, ActorId, Change)  — auditoria das edições de organizadores

TerritoryEvent.ProjectId?  (novo, opcional)
CommunityPost.ProjectId?   (novo, opcional — "ligada ao projeto")
```

Regras-chave: ativa com 3 participantes (D1); compromisso único em aberto por pessoa e necessidade; compromissos privados entre quem ofereceu e organizadores; o último organizador não sai.

## API (`api/v1/projects`)

| Método | Rota | Quem |
|---|---|---|
| GET | `/territories/{tid}/projects?filter=near\|featured\|mine&page=` | membro ou visitante |
| POST | `/territories/{tid}/projects` | morador verificado |
| GET | `/projects/{id}` | membro ou visitante (oculto → 404) |
| PATCH | `/projects/{id}` (título, objetivo, área, capa, local) | organizador |
| POST/DELETE | `/projects/{id}/participants/me` | morador |
| POST/DELETE | `/projects/{id}/followers/me` | qualquer membro |
| PUT | `/projects/{id}/steps` · `/needs` · `/budget` · `/indicators` · `/learnings` | organizador |
| POST | `/projects/{id}/evidence` | organizador |
| POST | `/projects/{id}/needs/{needId}/commitments` | membro (inclui visitante) |
| POST | `/projects/{id}/commitments/{cid}/confirm` · `/fulfill` | organizador |
| POST | `/projects/{id}/commitments/{cid}/withdraw` | quem ofereceu |
| GET | `/projects/{id}/commitments` | organizador (todos) · demais (só os seus) |
| POST | `/projects/{id}/links/event/{eventId}` · `/post/{postId}` · `/asset/{assetId}` | organizador |

Avisos (padrão `DemandNotificationEvent`): ativação, novo compromisso, compromisso confirmado/cumprido/retirado, nova etapa concluída (seguidores).

## BFF

`BffJourneyRegistry.Projects = "projects"` → `api/v1/projects`. O item do feed (`territory-feed`) não muda nesta fase: o app compõe o cartão Projeto como faz com eventos e votações (PR #667).

## App (Flutter)

- `features/projects/`: `ProjectsScreen` (Perto · Em destaque · Participo), `ProjectDetailScreen`, `OfferHelpSheet`, `CreateProjectSheet`, `ProjectCard`.
- Meu Território: seção "Projeto em destaque" + entrada "Projetos"; intenção "Projeto" na folha Criar.
- Feed: `FeedContextKind.project` e `FeedContextKind.result`.
- Mapa: camada "Projetos".
- Estados: vazio (com "Propor o primeiro"), carregando, erro, visitante (oferece, não adere), Forming ("faltam N pessoas").

## Ondas de entrega (PRs)

1. **Backend núcleo**: agregado, participantes, etapas, necessidades e compromissos; InMemory + Postgres + migração; controller; testes de serviço e API (AC 1–8, 13).
2. **Integrações e transparência**: ligações com evento/post/asset, orçamento, evidências, indicadores, aprendizados, histórico, avisos (AC 9–12).
3. **BFF + matriz** (AC 14).
4. **App**: lista, detalhe, oferecer, criar, Meu Território, feed, mapa; testes de widget e smoke (AC 15–19), com as telas da jornada no PR.

Cada onda é um PR com `Spec-Id: F63-projetos-territorio`.
