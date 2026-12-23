# Fase 66: Modelo econômico em duas camadas e parceiro local

**Prioridade**: 🔴 P0 (onda 1) · 🟡 P1 (ondas 2 e 3)  
**Depende de**: FASE55, FASE62  
**Status**: 🟡 Onda 1 entregue (2026-12-23); ondas 2 e 3 pendentes · ADR-027 `accepted`, 2026-12-21  
**Spec**: [F66-modelo-economico](../specs/features/F66-modelo-economico.spec.yaml) · **ADR**: [ADR-027](../architecture/adrs/ADR-027-modelo-economico-duas-camadas.md)

---

## Objetivo

Garantir a receita mínima da plataforma em todo território, separar a camada do território e trocar o implementador por parceiros locais, com todas as fontes de receita e a divisão de cada uma públicas.

## Regra

- **Plataforma**: 4% da venda, global, só a administração altera (aviso de 60 dias).
- **Território**: 0% a 10% (padrão 3%), curadoria eleita.
- **Parceiro local**: metade da camada do território dos negócios que trouxe, por 12 meses; sem parceiro, tudo ao fundo.
- **Custo do pagamento**: à parte, a preço de custo, pago por quem vende.

## Ondas

| Onda | Entrega | ACs |
|---|---|---|
| 1 | Duas camadas, padrões sem configuração, curadoria limitada a 0–10%, fim da linha `implementer` (vai ao fundo), migração sem efeito retroativo | AC-1 a AC-6 |
| 2 | Parceiro (cadastro, convite, vínculo confirmado pela loja, 12 meses, lista pública), razão do fundo, painel de transparência | AC-7 a AC-10 |
| 3 | Hospedagem, bem-estar e compra coletiva na mesma regra; Loja+; assinatura institucional, patrocínio e doação | AC-11 a AC-13 |

## Achados que motivam a fase (2026-12-21)

- Território sem `PlatformFeeConfig` cobra 0% (`CartService`).
- Curadoria muda a taxa entre 0% e 50%; o piso de 20% é sobre a taxa, então pode zerar a plataforma.
- 40% de cada taxa reservados ao implementador, sem entidade nem conta.

## Decisões pendentes

D1 valores · D2 CNPJ da plataforma · D3 guarda do fundo · D4 período sem taxa da plataforma para lojas novas (ver spec).

## Onda 1 — entregue (2026-12-23)

- Camada da plataforma em `platform_layer_rates` (4% a partir da migração), com vigência; `GET/POST api/v1/market-fees/platform` (POST só administração, aviso mínimo de 60 dias).
- Camada do território = configuração percentual do território (0 a 10%, padrão 3% sem configuração). A migração converte a taxa antiga (que era a total) tirando os 4% e limitando a 0–10%, para manter a taxa total quando possível.
- Pedido criado a partir da migração: taxa = plataforma + território; divisão = plataforma (4% da venda) + fundo do território (o resto). Sem linha de implementador. Pedidos anteriores continuam com a divisão por regra.
- `PUT market-fees/split` responde 403 (`split_replaced_by_layers`); `GET market-fees` traz `platformPercent`, `territoryPercent`, `territoryMaxPercent`, `partnerShareOfTerritoryPercent`, `lastChangedAtUtc` e a mudança agendada.
- App: tela "Taxa e divisão" e explicação da taxa na loja mostram as duas camadas; a curadoria edita só a parte do território.

