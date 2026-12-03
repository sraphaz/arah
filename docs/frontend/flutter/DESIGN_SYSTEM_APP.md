# Design system do app Flutter

**Status**: ativo · **Atualizado**: 2026-12-03 (onda 2) · **Decisão de origem**: [ADR-021](../../architecture/adrs/ADR-021-design-system-app-canonic.md)

O app segue o UI kit do handoff (`design-system/ui_kits/app`), mas por um sistema, não tela a tela. Uma tela nova junta peças prontas; uma troca de visual muda tokens, tema e componentes, sem tocar nas telas.

## Camadas

| Camada | Onde | O que faz |
| --- | --- | --- |
| Tokens | `design-system/tokens/app.tokens.json` → `lib/core/theme/arah_tokens.g.dart` | Cores, degradês, sombras, raios, espaçamentos e escala de tipo do objeto `T` do UI kit. Gerado por `tool/gen_design_tokens.py`; o CI falha se o arquivo estiver desatualizado ou se uma cor divergir de `colors_and_type.css`. |
| Tema | `lib/core/theme/app_theme.dart` | Aplica os tokens aos widgets do Material: botões, campos, chips, abas, botão flutuante, diálogos, folhas, snackbars, listas. Um `FilledButton` ou `TextField` comum já sai no visual do kit. |
| Componentes | `lib/core/widgets/*`, exportados por `lib/core/design_system.dart` | Equivalentes do kit: `ArahCard` (`Card`), `ArahButton` (`Btn`), `ArahChip` (`Chip`), `ArahEyebrow`, `ArahIconButton`, `ArahIconTile`, `ArahListItem`, `ArahField` (`JField`), `ArahDateBadge`, `ArahMetaRow`, `ArahContextLine`, `ArahSectionLabel`, `ArahBadge`, `ArahToolTile`, `ArahServiceTile`, `ArahGrid`, `ArahStatCard`, `ArahNotice`, `ArahSegmented`, `ArahMediaButton`, `ArahAvatar`, estados vazio/erro. |
| Moldes | `ArahPage`, `ArahPageList`, `ArahPageMessage` | Estrutura de uma tela fora das abas: fundo, cabeçalho de voltar, linha de contexto, lista com margens e puxar para atualizar. |
| Telas | `lib/features/**` | Só composição e dados. Não escrevem cor, tamanho de fonte nem estilo do handoff. |

## Regras

- **Um import:** `import '.../core/design_system.dart';`.
- **Nada à mão nas telas:** o `design-gate` recusa em `lib/features` `Color(0x…)`, `Colors.*`, `TextStyle(`, `fontSize:`, `hSans/hDisplay/handoffText` e `HandoffSurface/HandoffColors`. Exceção pontual: `// design-gate: ok <motivo>` na linha.
- **Faltou uma peça?** Crie o componente em `lib/core/widgets`, exporte no barrel e mostre na galeria. Não resolva na tela.
- **Novo valor visual?** Mude `app.tokens.json` e rode `python3 tool/gen_design_tokens.py` (na pasta `frontend/arah.app`).
- **Cores de texto:** use `context.type.*` (segue o tema claro/escuro); `ArahType.*` é a paleta escura fixa.
- **Ícones:** Material Symbols Rounded por nome (`symbol: 'event'`). A fonte é um subconjunto: `python3 tool/check_material_symbols.py` acusa nome fora dele (roda no CI antes dos testes). Para incluir um nome novo, rode `tool/gen_material_symbols.py` com a fonte completa.

## Checks sem Flutter nem PowerShell

Rodam só com Python e pegam a maior parte dos erros antes do CI (os dois primeiros e os testes do gate juntos em `scripts/harness/app-ux-checks.sh`, que o Spec Harness roda para a spec `app-ux-handoff`):

```bash
python3 frontend/arah.app/tool/gen_design_tokens.py --check   # tokens em dia
python3 frontend/arah.app/tool/check_material_symbols.py      # ícones no subconjunto
python3 scripts/agents/design_gate_check.py --base origin/main # design-gate (mesmas regras do .ps1)
```

Spec: [`app-ux-handoff`](../../specs/features/app-ux-handoff.spec.yaml) (`Spec-Id: app-ux-handoff` nos PRs de UX do app).

## Conversa

`ArahComposer` (campo arredondado + enviar com o gradiente verde), `ArahCommentRow` (avatar 34, nome em `commentName`, hora e texto), `ArahMessageBubble` (minhas em verde com o canto de baixo à direita fechado; dos outros no gradiente do card) e `ArahSettingsGroup`/`ArahSettingsRow` (rótulo em maiúsculas, card com linhas de ícone, rótulo, detalhe e seta). Comentários do post, chat e Configurações usam só estes.

## Mapa

`ArahMapCanvas` (mapa fixo do onboarding e do Explorar) e o mapa interativo da tela Mapa usam as mesmas peças: `ArahMapStyle.darken` (filtro escuro do CSS do handoff aplicado aos tiles OSM), `ArahMapVignette`, `ArahMapUserDot`, `ArahMapPinMarker` (gota com ícone) e, por cima do mapa, `ArahMapGlass` / `ArahMapControl`.

## Galeria

A rota `/design-system` mostra cada token e componente (ativa em debug ou com `--dart-define=DS_GALLERY=true`). Serve para revisar o visual sem navegar pelo app e para as capturas da auditoria de UX.

## Telas do primeiro alinhamento

Login, onboarding, feed e a MainShell foram alinhados pixel a pixel antes deste sistema. Desde 2026-12-03 também usam só tokens: os estilos medidos viraram tipos nomeados em `app.tokens.json` (`postTitle`, `postBody`, `hero`, `navLabel`, `loginTitle`…), com os mesmos valores, e o pixel parity continua passando. Nenhuma tela fica fora do `design-gate`.
