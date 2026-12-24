# Integridade do fluxo de agentes no PR

**Versão**: 2.0  
**Data**: 2026-12-24  
**Público**: produto, engenharia, operação por agentes

---

## 1. O que roda em um PR

| Peça | O que faz | Fica vermelho? |
|------|-----------|----------------|
| `ci.yml` | Compila e testa .NET, Flutter e Playwright | Sim |
| `agents-gates.yml` | Dependências vulneráveis, segredos, design, jornada BFF, formato de spec, build | Sim |
| `spec-harness.yml` | Valida specs e roda os testes que elas citam (quando specs, harness, backend ou agentes mudam) | Sim |
| `agents-validate.yml` | Manifests, grafo e testes das ferramentas de agentes | Sim |
| CodeRabbit, Codex, Bugbot | Revisão do código por IA, em serviço externo | Não: cada apontamento precisa de correção ou resposta |

Nenhum robô marca o PR como pronto. Quem confere é a pessoa ou o agente que cuida do PR.

## 2. O que saiu em 2026-12-24, e por quê

A auditoria de 26/10 a 24/12 (199 PRs) mostrou:

- **PR Steward e etiqueta `ready-for-merge`**: rodava sem credencial, não lia nada e etiquetou os 199 PRs
  como prontos, em geral 21 segundos após a abertura. Removidos.
- **Orquestrador, pareceres de domínio e grafo no PR**: textos fixos dos manifests, cerca de 12 comentários
  por PR, sem nenhum commit que citasse um deles. O `agents.yml` passa a rodar só em issues.
- **`next-phase` após o merge**: 197 execuções e nenhuma issue criada. Continua como comando manual.

## 3. Antes do merge

1. CI verde no último commit. Check pendente não é check verde.
2. Ler **as threads inline e o corpo de cada revisão**: parte dos apontamentos vem só no corpo.
3. Corrigir ou responder cada apontamento e reler as réplicas antes de resolver a thread.
4. Se o PR toca código de domínio, seguir os itens de "Validar" do agente em `.agents/domain/`.
5. Merge humano, salvo [exceção explícita](../../AGENTS.md#exceções-ao-merge-humano).

```powershell
./scripts/agents/arah-agents.ps1 bot-review -PrNumber <N>   # threads abertas e checks
./scripts/agents/arah-agents.ps1 pr-ready -PrNumber <N>     # o mesmo + gates locais de QA
```

Os dois comandos falham se o GitHub não responder ou se algum check ainda estiver rodando. Eles não leem o corpo
das revisões: esse passo continua manual.

## 4. Pareceres de domínio

- **Local (Cursor)**: o hook `stop` grava os pareceres em `.cursor/domain-review.md`.
- **Qualquer agente**: `./scripts/agents/post-domain-consult.ps1 -DomainId <id> -ChangedFiles <arquivos>`.
- **Origem**: listas fixas em `.agents/domain/*.agent.yaml`. Servem de lembrete; não são revisão do diff.

## 5. Agent Graph

`./scripts/agents/arah-agents.ps1 export-graph` gera `docs/_meta/agent-graph.generated.json`. Ver
[AGENT_GRAPH.md](AGENT_GRAPH.md). O recorte de um PR sai com `pr-graph -PrNumber <N> -DryRun`.

---

### Changelog

- **2.0** (2026-12-24): PR Steward, etiqueta e comentários do orquestrador saem do PR.
- **1.1** (2026-08-15): filtro do steward, pareceres no template, pr-graph, checklist dinâmico.
- **1.0** (2026-08-15): diagnóstico do fluxo.
