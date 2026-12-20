# ADR-026: Navegação "território vivo" (redesign B)

**Status**: Accepted
**Data**: 2026-12-20
**Autor**: Product Design (agente) · aprovado pelo humano
**Spec-Id**: app-ux-handoff
**Substitui**: decisão 4 do [ADR-021](./ADR-021-design-system-app-canonic.md) (bottom-nav)

---

## Contexto

A proposta `design/redesign-territorio-vivo/` (PR #664) comparou o app atual com três direções. A alternativa B (equilibrada) foi aprovada em 2026-12-20. O diagnóstico mostrou que o hub de Serviços funciona como catálogo (24 itens em grade, com selos de status e códigos de fase) e que o botão central só abre um formulário de post.

## Decisão

1. **Bottom-nav**: Feed · Explorar · **Criar** · **Território** · Perfil.
   - "Criar" (centro) abre uma folha de intenção: compartilhar, oferecer, pedir; depois organizar (evento, proposta) e trocar/vender. Cada opção leva a uma jornada existente.
   - "Território" abre **Meu Território** (título da aba): o que precisa de você (eventos e votações abertas), intenções (cooperar, trocar e comprar, cuidar, participar) e, no fim, o diretório completo (`/services`).
2. TopBar, tokens, tipografia e o restante do ADR-021 continuam valendo; o UI kit (`design-system/ui_kits/app/chrome.jsx`) acompanha os novos rótulos para manter a paridade visual.
3. Implementação em ondas (ver `design/redesign-territorio-vivo/PROPOSTA.md` §8). Esta ADR cobre a Onda 1–2 (shell, folha de intenção, hub). Projetos, observação ambiental e insights exigem specs próprias antes de código.

## Consequências

- Rótulo curto "Território" na barra (cabe na largura da aba); o título completo "Meu Território" fica na tela.
- O diretório de Serviços deixa de ser a tela da aba e passa a ser uma página (`/services`).
- Testes de widget e smoke do e2e passam a esperar "Criar" e "Território".

## Alternativas consideradas

- A (conservadora) e C (mapa como aba principal): ver avaliação em `design/redesign-territorio-vivo/PROPOSTA.md` §3–4.
