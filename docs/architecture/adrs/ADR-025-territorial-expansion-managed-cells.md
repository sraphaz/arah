# ADR-025 — Expansão territorial por células gerenciadas e federação progressiva

**Status:** proposed  
**Data:** 2026-12-05  
**Spec-Id:** territorial-expansion  
**Complementa:** [ADR-020](ADR-020-arah-core-como-control-plane-separado.md).

## Contexto
Ativar territórios não pode exigir builds, conta cloud ou sysadmin. Preservar Territory neutro, governança local, privacidade, portabilidade. Core usa registries InMemory, F54 compose piloto; não são evidência de frota durável. F14 já oferece aprovação, fundação e curadoria; implementador é outro papel.

## Decisão proposta
1. Distinguir Territory, tenant/operação comunitária, Instance/célula e réplica. Assignment versionado, MVP uma operação ativa por território, N territórios por célula; revisar recursos globais e sobreposições.
2. Começar managed-shared e Core persistente; separar processos/DB/credenciais do Core para frota. Monólito modular por célula; app único BFF-only, diretório validado e token escopado.
3. Dedicated por necessidade/contrato mensurável, sovereign depois, federação voluntária. Mesmo digest, flags/config por escopo, sem forks.
4. Ativação declarativa assíncrona, idempotente, aprovação F14, mandato, verificação e publicação; sem terminal/secrets para implementador.
5. Isolamento server-side, RLS complementar se adequada, testes Postgres e exportação compatível com LGPD. Core minimiza dados, não replica conteúdo/PII.
6. GCP Cloud Run + PostgreSQL gerenciado candidato, não decisão definitiva. Validar custo, região, workers/SignalR, conexões, IAM, backup e alternativas; abstrair runtime, storage, filas, PSP.
7. Federação por etapas, chaves locais, escopos revogáveis e política explícita; degradação local sem bypass.

## Alternativas
- Stack por território desde início: isolamento forte, custo/fragmentação prematuros.
- App/banco central para sempre: simples, mas blast radius e lock-in.
- P2P integral no dia 1: complexidade de identidade, trust, moderação, pagamentos e descoberta antes de validar demanda.
- Kubernetes/microserviços imediatos: custo operacional desproporcional.
- Células progressivas: equilíbrio custo/portabilidade; exige isolamento, roteamento, reconciliação e migração.

## Consequências
SLO/custo são metas a medir. Core down não garante login novo. Rollback de revisão não reverte schema destrutivo. Não declarar soberania com dependência central obrigatória. Aprovação humana após TE-00/01 e pareceres domínio/segurança; não marcar accepted neste PR.

[Handoff](../../handoff/territorial-expansion/README.md) · [Backlog](../../handoff/territorial-expansion/BACKLOG.md) · [Spec](../../specs/platform/territorial-expansion.spec.yaml)
