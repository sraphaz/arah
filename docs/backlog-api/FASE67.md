# Fase 67: Melhorias para as personas

**Prioridade**: 🔴 P0 (ondas 1 e 2) · 🟡 P1/P2 (onda 3)  
**Depende de**: FASE14, FASE63  
**Status**: 🟡 Onda 1 entregue e onda 2 em entrega (2026-12-26); faltam MP-10 e parte da onda 3  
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
| MP-07 | Convidar vizinhos com link | 2 | P0 | P | ✅ |
| MP-08 | Compartilhar para fora do app | 2 | P0 | M | ✅ |
| MP-09 | Página pública, começando por projetos | 2 | P1 | G | ✅ |
| MP-10 | Vitrine com gente e lojas reais | 2 | P0 | M | ⏳ trabalho de campo |
| MP-11 | Busca acha os lugares do mapa | 2 | P0 | M | ✅ |
| MP-12 | Criar inclui perigo e compra coletiva | 2 | P1 | P | ✅ |
| MP-13 | Produto com foto | 2 | P1 | P | ✅ |
| MP-14 | Faixa "Hoje" no topo do feed | 3 | P1 | M | ✅ |
| MP-15 | Mapa agrupado e com fotos | 3 | P1 | M | ✅ grupos; falta foto enviada por morador |
| MP-16 | Aviso de pedido que combina | 3 | P1 | M | ✅ |
| MP-17 | Votação com participação e resumo | 3 | P2 | M | ⏳ junto do quórum da FASE56 |
| MP-18 | Letra maior e tema claro completo | 3 | P2 | G | ⏳ |
| MP-19 | Primeiro gesto e perfil acolhedor | 3 | P2 | P | ✅ |
| MP-20 | Números para quem vende ou hospeda | 3 | P2 | M | ✅ |
| MP-21 | Evolução do território no tempo | 3 | P2 | M | ✅ |

## Decisões do titular (2026-12-26)

- **Voto**: o app mostra só os totais e diz que o sistema registra quem votou.
- **Página pública**: quem não tem conta pode ler conteúdo público, começando por projetos, com convite para criar a conta. Sem participantes, comentários ou localização exata.
- **Nome**: "Votações" nos botões e menus. O nome interno (governance) não muda.
- **Links**: endereço do piloto por configuração, trocado quando o domínio definitivo sair.

## Onda 1 — entregue (2026-12-26)

- `GET /api/v1/territories/{id}/official-alerts`: os avisos oficiais em vigor, os mesmos posts do feed, com grau, prazo e fonte, e as fontes que não deu para conferir. Vale para visitantes.
- Alertas separa Oficiais e Da comunidade; Meu Território mostra o aviso oficial antes de tudo. "Nenhum alerta ativo" só quando todas as fontes responderam.
- O grau de risco fica guardado (`territory_source_alerts."Severity"`, migração `AddSourceAlertSeverity`). Perigo e grande perigo notificam os membros uma vez por alerta.

## Onda 2 — convite, link, busca, Criar e foto (2026-12-26)

- Todo link que sai do app é `/join?territoryId=&to=`: abre o território certo, pede para entrar quando a pessoa ainda não está nele e segue para o conteúdo. Quem precisa fazer login volta para o link depois.
- `to` só aceita caminhos do próprio app. Post só de moradores não oferece link.
- No celular abrem as opções de compartilhar do aparelho; no computador o link é copiado. O contador de compartilhamentos só sobe quando a pessoa compartilhou.
- O endereço vem de `APP_SITE_URL` (variável `ARAH_APP_SITE_URL` no build), com o piloto como padrão. Na web é o endereço aberto.
- A busca acha lugares do mapa pelo nome e por palavras do dia a dia ("remédio" acha farmácia), os de nome igual primeiro e os mais perto antes. Sem resultado, oferece pedir aos vizinhos ou ver o mapa.
- Produto novo sem foto pede uma, sem impedir. Produtos com foto aparecem primeiro no Mercado.

Limite conhecido: os links abrem no navegador. Abrir direto no app instalado depende dos arquivos de associação do domínio (App Links e Universal Links).

## Página pública do projeto (MP-09, 2026-12-26)

- Desligada por padrão. A organização liga no detalhe do projeto, depois de confirmar o que vai aparecer: título, objetivo, foto de capa, etapas e o que falta. Participantes, ofertas, comentários e local não aparecem.
- `GET /p/projects/{id}` devolve HTML pronto da API, sem script, com prévia (título, resumo e foto) nas conversas e "Participar no Arah", que leva ao `/join`. Não entra em buscador.
- `PUT` e `DELETE /api/v1/projects/{id}/public-page` ligam e desligam; `projects."IsPublic"` guarda (migração `AddProjectIsPublic`). Desligada, escondida pela moderação ou inexistente dão a mesma resposta 404. A página fica até 1 minuto em cache.
- Publicação: `deploy-web-hosting.py` encaminha `/p/**` para `arah-api`. É preciso rodar o script de novo depois de publicar a API; até lá, o link abre o app.

## Onda 3 — Hoje, mapa e chegada (2026-12-26)

- **Hoje**: `todayDigestProvider` junta o que o app já carrega (alertas oficiais, próximo evento em até sete dias, projeto que precisa de ajuda). A previsão do tempo fica de fora.
- **Mapa**: `clusterPins` agrupa na tela, a partir de três pontos que se cobrem, sem pacote novo. A partir do zoom 17 cada ponto aparece sozinho. O detalhe do lugar já mostra foto com crédito.
- **Chegada**: "Dizer oi" e "Contar de um lugar querido" abrem a publicação com um texto sugerido; o que a pessoa já escreveu não é trocado.

## Onda 3 — aviso que combina e evolução no tempo (2026-12-26)

- **Pedido que combina**: `TradeMatching.Answers` compara palavras de quatro letras ou mais do pedido e das ofertas abertas. Aviso `demand.match`, até três em 24 horas por pessoa, sem quem está bloqueado de um lado ou do outro. Desliga em "Mercado e pedidos que combinam com você".
- **Evolução**: a tarefa `insight-snapshots` guarda duas vezes por dia os números do mês em `territory_insight_snapshots` (só contagens). `GET territories/{id}/insights` devolve `previous` por número e `measuringSince`. A diferença só aparece para morador sem bloqueios, que vê o mesmo que o retrato mede.
- A primeira comparação aparece no mês seguinte ao da publicação.

## Onda 3 — números de quem vende ou hospeda (MP-20, 2027-01-01)

- `GET territories/{id}/my-numbers` devolve `store` (vendas pagas e soma dos produtos; null sem loja) e `stays` (estadias, noites, valor combinado e pedidos esperando resposta; null para quem não hospeda), do mês em curso e do mês passado.
- A venda conta no mês em que o pedido foi feito. A estadia e o valor combinado contam no mês da chegada; as noites, no mês em que acontecem.
- Visitas ao anúncio ficam de fora: o Arah não registra quem olhou.
- No app, o quadro "Este mês" fica em Minha loja e em Hospedagem → Hospedar, com o mês passado embaixo de cada número. Sem porcentagem de alta ou queda: o mês em curso ainda não acabou.
