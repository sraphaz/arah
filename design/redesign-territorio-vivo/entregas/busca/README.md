# Busca do território (prints)

Capturas reais da build web da release `main-73baf50` (PR #683), com o BFF simulado pelos helpers
do e2e. **Pessoas, pedidos, eventos e produtos são fictícios.**

| Arquivo | Tela |
|---|---|
| `01-feed-lupa.png` | Lupa na barra do território (Feed). |
| `02-territorio-lupa.png` | Lupa no topo de Território (também em Explorar). |
| `03-busca-diretorio.png` | Sem texto: diretório de todas as funções. |
| `04-busca-carona.png` | "carona": o pedido no território e a função Entregas (por palavra próxima). |
| `05-busca-mel.png` | "mel": produto do mercado, com a loja. |
| `06-busca-mutirao-sem-acento.png` | "mutirao" sem acento acha "Mutirão…" e a função Projetos. |

Limite atual: projetos, pedidos e eventos são filtrados no app (até 3 páginas por fonte); uma rota
única de busca no BFF é o próximo passo se o volume crescer.
