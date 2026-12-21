# Redesign do território vivo — protótipo comparativo

> Proposta de design para aprovação. **Nada nesta pasta altera o app Flutter** (`frontend/arah.app/`).
> A implementação só começa depois da aprovação explícita da direção visual.

**Spec-Id:** `app-ux-handoff` · **Status:** proposta, aguardando decisão · **Data:** 2026-12-20

## Como abrir

- **Online:** o link do protótipo foi enviado no chat (artefato privado no claude.ai).
- **Local:** a pasta `prototipo/` é estática (HTML, CSS e JS sem build).

  ```bash
  cd design/redesign-territorio-vivo/prototipo
  python3 -m http.server 4310
  # abra http://localhost:4310
  ```

No protótipo:

| Controle | O que faz |
|---|---|
| **Tela** | As 15 telas pedidas (feed, detalhe, explorar, mapa, criação, Meu Território, insights, projetos, detalhe de projeto, cooperação, economia, saúde, governança, memória, perfil) |
| **Versão** | Antes (capturas reais) · A · B · C |
| **Comparar → Lado a lado** | Duas versões, mesma tela, mesmo cenário |
| **Território** | Recém-fundado · Em desenvolvimento · Maduro |
| **Estado** | Normal · Carregando · Erro · Visitante (permissões) |
| **Marcar o que ainda não existe** | Contorno tracejado laranja em tudo que não existe no app hoje |
| **Fluxo Rio do Peixe** | Os 10 passos do fluxo demonstrativo em Antes, A, B e C, lado a lado |
| **Avaliação** | Notas por critério, alternativas, recomendação, estratégia incremental, inventário de componentes |
| **Diagnóstico** | Achados com capturas reais, status das funcionalidades, arquitetura de informação proposta |

Dentro de cada celular tudo é tocável: abas, cartões, “Oferecer”, “Assumir compromisso”, votar, curtir, salvar, filtros, camadas do mapa e a folha de criação.

## Entregáveis

| Pedido | Onde |
|---|---|
| Diagnóstico da experiência atual | [PROPOSTA.md §1](./PROPOSTA.md#1-diagnóstico) · aba Diagnóstico |
| Capturas do app existente | `prototipo/captures/` (19 telas) · versão “Antes” |
| Arquitetura de informação proposta | [PROPOSTA.md §2](./PROPOSTA.md#2-arquitetura-de-informação) |
| Protótipo navegável de alta fidelidade | `prototipo/` |
| Comparação Antes e Depois | Versão + Lado a lado, em todas as telas |
| As três alternativas | [PROPOSTA.md §3](./PROPOSTA.md#3-três-alternativas) |
| Fluxos demonstrativos | Aba “Fluxo Rio do Peixe” · [PROPOSTA.md §5](./PROPOSTA.md#5-fluxo-rio-do-peixe) |
| Inventário de componentes e correspondência com o DS | [PROPOSTA.md §6](./PROPOSTA.md#6-inventário-de-componentes) |
| Avaliação das alternativas | [PROPOSTA.md §4](./PROPOSTA.md#4-avaliação) |
| Recomendação fundamentada | [PROPOSTA.md §7](./PROPOSTA.md#7-recomendação) |
| Estratégia preliminar de implementação incremental | [PROPOSTA.md §8](./PROPOSTA.md#8-estratégia-incremental) |

## Como as capturas “Antes” foram feitas

Não há Flutter nesta máquina de trabalho, então as capturas vêm da **build web real** publicada na release `main-36b5e9d` (`arah-web.zip`), rodando num Chromium com o perfil de iPhone do e2e (390×844 @2x). O BFF foi simulado pelos mesmos helpers de `frontend/arah.app/e2e/tests/support/onboarding_helpers.js`, com o território e o feed trocados por um cenário fictício de Socorro. Script: [`ferramentas/capturar-antes.js`](./ferramentas/capturar-antes.js).

Limites: a tela de Métricas e o detalhe de alerta da inteligência não foram capturados; telas que dependem de rotas com parâmetros foram abertas tocando na interface.

## Dados

Todos os nomes de pessoas, organizações, bairros, números e indicadores são **fictícios**. Socorro/SP e o Rio do Peixe são as únicas referências reais. As imagens das alternativas são ilustrações em SVG (não fotografias) no espírito da aquarela da marca; em produção, seriam fotos dos moradores.
