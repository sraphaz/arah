## Apontamentos de revisores — conferência antes do merge

- [ ] CI verde no último commit, sem check pendente
- [ ] Threads inline de CodeRabbit, Codex e Bugbot corrigidas ou respondidas
- [ ] Corpo de cada revisão lido: parte dos apontamentos não vira thread
- [ ] Réplicas relidas antes de resolver a thread
- [ ] Dependabot / CVE (se aplicável) resolvido ou justificado
- [ ] Corpo do PR preenchido e documentação no mesmo PR

```powershell
./scripts/agents/arah-agents.ps1 bot-review -PrNumber <N>
./scripts/agents/arah-agents.ps1 pr-ready -PrNumber <N>
```

O merge é humano. Nenhum robô marca o PR como pronto.
