# Fase 67: Melhorias para as personas

**Prioridade**: 🔴 P0 (ondas 1 e 2) · 🟡 P1/P2 (onda 3)  
**Depende de**: FASE14, FASE63  
**Status**: 🟡 Onda 1 entregue (2026-12-26); ondas 2 e 3 pendentes  
**Spec**: [F67-melhorias-personas](../specs/features/F67-melhorias-personas.spec.yaml)

---

## Objetivo

Atender o que 16 personas simuladas apontaram no app. Ordem: primeiro a confiança, depois trazer gente, por fim dar motivo para voltar.

As personas são simulação, não pesquisa. Se um vizinho de verdade contradisser uma delas, vale o vizinho.

## Itens

| Item | Melhoria | Onda | Prioridade | Tamanho | Situação |
|---|---|---|---|---|---|
| MP-01 | Alerta igual em todas as telas | 1 | P0 | M | ✅ |
| MP-02 | Aviso oficial curto no feed | 1 | P0 | P | ✅ |
| MP-03 | Perigo grave avisa no celular | 1 | P1 | M | ✅ no app; push depende da configuração do FCM (FASE12) |
| MP-04 | Textos que não se contradizem | 1 | P0 | P | ✅ |
| MP-05 | Palavras inteiras e selo só quando informa | 1 | P1 | P | ✅ |
| MP-06 | Votação diz quem vê o voto | 1 | P0 | P | ✅ |
| MP-07 | Convidar vizinhos com link | 2 | P0 | P | ⏳ |
| MP-08 | Compartilhar para fora do app | 2 | P0 | M | ⏳ |
| MP-09 | Página pública, começando por projetos | 2 | P1 | G | ⏳ |
| MP-10 | Vitrine com gente e lojas reais | 2 | P0 | M | ⏳ trabalho de campo |
| MP-11 | Busca acha os lugares do mapa | 2 | P0 | M | ⏳ |
| MP-12 | Criar inclui perigo e compra coletiva | 2 | P1 | P | ⏳ |
| MP-13 | Produto com foto | 2 | P1 | P | ⏳ |
| MP-14 | Faixa "Hoje" no topo do feed | 3 | P1 | M | ⏳ |
| MP-15 | Mapa agrupado e com fotos | 3 | P1 | M | ⏳ |
| MP-16 | Aviso de pedido que combina | 3 | P1 | M | ⏳ |
| MP-17 | Votação com participação e resumo | 3 | P2 | M | ⏳ junto do quórum da FASE56 |
| MP-18 | Letra maior e tema claro completo | 3 | P2 | G | ⏳ |
| MP-19 | Primeiro gesto e perfil acolhedor | 3 | P2 | P | ⏳ |
| MP-20 | Números para quem vende ou hospeda | 3 | P2 | M | ⏳ |
| MP-21 | Evolução do território no tempo | 3 | P2 | M | ⏳ |

## Decisões do titular (2026-12-26)

- **Voto**: o app mostra só os totais e diz que o sistema registra quem votou.
- **Página pública**: quem não tem conta pode ler conteúdo público, começando por projetos, com convite para criar a conta. Sem participantes, comentários ou localização exata.
- **Nome**: "Votações" nos botões e menus. O nome interno (governance) não muda.
- **Links**: endereço do piloto por configuração, trocado quando o domínio definitivo sair.

## Onda 1 — entregue (2026-12-26)

- `GET /api/v1/territories/{id}/official-alerts`: os avisos oficiais em vigor, os mesmos posts do feed, com grau, prazo e fonte, e as fontes que não deu para conferir. Vale para visitantes.
- Alertas separa Oficiais e Da comunidade; Meu Território mostra o aviso oficial antes de tudo. "Nenhum alerta ativo" só quando todas as fontes responderam.
- O grau de risco fica guardado (`territory_source_alerts."Severity"`, migração `AddSourceAlertSeverity`). Perigo e grande perigo notificam os membros uma vez por alerta.
