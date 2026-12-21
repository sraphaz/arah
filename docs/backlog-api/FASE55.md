# Fase 55: Monetização Open-Core — Billing, Carteira Aratá, Split e Payouts

**Duração**: 6 semanas (45 dias úteis)  
**Prioridade**: 🔴 P0  
**Onda**: S1 — Fundação de receita  
**Depende de**: FASE6, FASE7, FASE15, FASE54  
**Estimativa Total**: 180 horas  
**Status**: 🟡 Em progresso (quote/receipt/gate/refund/payout + merchants/wallets/consumption v0)  
**Spec SDD**: [docs/specs/phases/FASE55-monetization.spec.yaml](../specs/phases/FASE55-monetization.spec.yaml)
**Handoff**: [Adendo Monetização](../handoff/arquitetura-c4/Adendo%20de%20Monetizacao%20-%20Handoff%20Arah.dc.html)

---

## Objetivo

Implementar o modelo de receita **open-core**: morador nunca paga; vender não exige assinatura — a Arah fica com uma taxa só sobre a venda confirmada pelo app, descontada no repasse; planos pagos são extras opcionais; split transparente; payouts automáticos via Carteira Aratá.

> **Mudança 2026-12-19 — cobrança só depois de vender**: o gate comercial (`CommercialStoreGateService`, exigência de `MarketplaceAdvanced` para ligar "receber pelo app") foi removido. Continua o gate fiscal (`MerchantFiscalGate`). Taxas públicas em `GET api/v1/territories/{id}/market-fees` (sem login; BFF `territories/{id}/market-fees`, fora do cache). Proposta completa: repasse só após venda confirmada (prazo de 7 dias sem reclamação ou confirmação do comprador) e plano Loja+ opcional (taxa menor, cobrado só em mês com venda).

**Amplia**: FASE15 (reposicionada como billing comercial), FASE6/7 (checkout + payout), FASE22 (moeda/carteira).

---

## Princípios

1. Morador nunca paga pelo app comunitário
2. Comércio não paga para começar: taxa só sobre venda confirmada, sem mensalidade obrigatória
3. Núcleo aberto — receita por operação, não paywall
4. Transparência: taxa e split antes e depois do pagamento
5. ~~Split prioriza implementador local e fundo do território~~ — substituído pela [ADR-027](../architecture/adrs/ADR-027-modelo-economico-duas-camadas.md) (aceita em 2026-12-21): camada da plataforma garantida (3%) + camada do território (0–10%), com parceiro local no lugar do implementador ([FASE66](./FASE66.md))

---

## Domínios novos/estendidos

| Entidade | Descrição |
|----------|-----------|
| `CommercialPlan` | Planos Loja/Pro por território |
| `Subscription` | Assinatura ativa do comércio |
| `Wallet (Aratá)` | Saldo, titular, payoutMethod |
| `Transaction` | grossAmount, feeAmount, splitId |
| `FeeSplitRule` | Percentuais versionados por revenueType |
| `Payout` | Repasse liquidado por período |
| `ConsumptionMeter` | IA, mídia, notificações medidos |

---

## Regras de billing

1. Toda transação chama `POST /transactions/{id}/quote` antes do pagamento
2. `feeAmount = grossAmount × feeRate` (banker's rounding)
3. Vendedor recebe `grossAmount − feeAmount`; fee dividido pela `FeeSplitRule`
4. Custos PSP/PIX fora do split, linha separada
5. Alteração de taxa exige nova `FeeSplitRule` com `effectiveFrom` — nunca edita vigente

---

## Endpoints principais

| Método | Rota | Status FASE55 |
|--------|------|---------------|
| `GET` | `/api/v1/territories/{id}/plans` | ✅ v0 — planos comerciais (`MarketplaceAdvanced`) |
| `POST` | `/api/v1/subscriptions` | ✅ existente — assinatura por usuário (mock Stripe sem secret) |
| `POST` | `/api/v1/transactions/{id}/quote` | ✅ v0 — `checkout.Id` como `transactionId` |
| `GET` | `/api/v1/transactions/{id}/receipt` | ✅ v0 — requer `CheckoutStatus.Paid` |
| `POST` | `/api/v1/transactions/{id}/refund` | ✅ v0 — estorno idempotente; reverte fee/split (AC-55-6) |
| `GET` | `/api/v1/territories/{id}/payouts/consolidated` | ✅ v0 — payout consolidado por período (AC-55-5) |
| `POST` | `/merchants/{id}/subscription` | ✅ v0 — alias de `/subscriptions` (AC-55-9) |
| `GET` | `/wallets/{id}` | ✅ v0 — Aratá + projeção SellerBalance (AC-55-10) |
| `GET` | `/implementers/{id}/payouts` | ⏳ FASE57 |
| `GET` | `/merchants/{id}/consumption` | ✅ v0 — meters zerados até writers (AC-55-11) |

### Quote (resposta v0)

```json
{
  "transactionId": "uuid",
  "grossAmount": 100.00,
  "feeAmount": 10.00,
  "netToSeller": 90.00,
  "split": [
    { "recipient": "implementer", "amount": 4.00 },
    { "recipient": "territory_fund", "amount": 3.00 },
    { "recipient": "platform", "amount": 3.00 }
  ],
  "feeSplitRuleId": "uuid"
}
```

---

## Venda confirmada e repasse (2026-12-19)

- **Venda confirmada** = pedido pago e (a) passou o prazo de reclamação do território (`TerritoryPayoutConfig.RetentionPeriodDays`, proposta 7 dias) sem estorno, ou (b) quem comprou tocou "Recebi o pedido" (`POST api/v1/transactions/{id}/confirm-received`, só o comprador, idempotente; BFF `marketplace-v1/transactions/{id}/confirm-received`).
- `SellerPayoutService.ReleaseMaturedSalesAsync` move as vendas vencidas para "pronto para repasse"; o `PayoutProcessingWorker` roda a cada ciclo para todo território com configuração ativa (antes uma venda que ficava pendente na hora do pagamento nunca era reavaliada).
- **Taxa uma vez só**: o total do pedido é o preço dos itens; a taxa sai do líquido de quem vende (antes também era somada ao total pago pelo comprador).
- `GET api/v1/users/me/purchases` traz `storeId`, `storeName` e `awaitingReceipt` (BFF `me/purchases`, fora do cache); app "Minhas compras" no Perfil.

## Entrada de loja e lugar do mapa (2026-12-19)

- Jornada "Abrir minha loja" (app `/open-store-journey`): começo (do zero ou lugar do mapa), dados, como receber, revisão.
- `PlaceClaimService` + `IPlaceClaimStore` (`place_claims`): quem tem loja pede um lugar; a curadoria confirma (`approve`) ou recusa; índice único garante um dono confirmado por lugar. Rotas em `PlaceClaimsController`.

## Demonstração do Mercado (2026-12-19)

- `MarketDemoScenarioService` (`POST territories/{id}/market-demo`, administração): Mercado ligado, taxa 8% e retenção de 7 dias se faltarem, 4 lojas/11 itens/feira/votação fictícios com "(demonstração)". Idempotente pelo nome.

## Taxa e divisão por território (2026-12-19)

- `FeeSplitConfigService`: curadoria eleita (`HasFullCapabilityAsync`) ou administração muda a divisão; nova `FeeSplitRule` com `effectiveFrom = agora` e a anterior com `supersededAt = agora` (trava por território). Piso `FeeSplit:MinPlatformSharePercent` (padrão 20) só para a curadoria.
- `FeeSplitRule.IsActiveAt` passou a considerar a data de substituição (vale para o passado); `RefundService` usa a regra da hora do pagamento.
- Rotas: `PUT territories/{id}/market-fees/split`, `PUT territories/{id}/market-fees/rates` (0 a 50%).
- Votação da mudança pela comunidade (FASE56) continua pendente.

## Implementação v0 (código)

| Componente | Caminho |
|------------|---------|
| `FeeSplitRule` | `backend/Arah.Domain/Financial/FeeSplitRule.cs` |
| Quote / receipt | `TransactionQuoteService`, `TransactionsController` |
| Taxas públicas | `MarketFeeTransparencyService`, `MarketFeesController` (`GET territories/{id}/market-fees`); gate comercial removido em 2026-12-19 |
| Seed split | `FeeSplitRuleBootstrapHostedService` (40/30/30 por território) |
| Plano LOJA (InMemory) | `InMemoryDataStore` — território B |

---

## Telas (app)

- **Ativar loja** — seleção de plano + PIX
- **Pagamento transparente** — checkout com split visível
- **Minha loja** — bloqueada sem assinatura ativa

---

## Critérios de aceite

- [x] Comércio não vende sem plano ativo — gate em `SetPaymentsEnabled` (v0)
- [x] Quote exibe taxa e split antes do PIX — `POST /transactions/{id}/quote` (v0)
- [x] Comprovante auditável com split aplicado — `GET /transactions/{id}/receipt` (v0, requer Paid)
- [x] Payout consolidado por período — `GET /territories/{id}/payouts/consolidated?from=&to=` (v0, read-model sobre checkouts pagos)
- [x] Estorno reverte fee e splits proporcionalmente — `POST /transactions/{id}/refund` (ledger append-only via `ReversePaidCheckoutAsync`; idempotente)
- [x] Morador usa feed/mapa/eventos sem cobrança — plano FREE inalterado
- [x] Rotas de transação exigem login; só comprador, loja ou administrador veem o pedido; só a loja (ou o administrador) estorna — 2026-12-05
- [x] Estorno devolve o dinheiro no provedor (cobrança guardada no pedido) antes de reverter o ledger; provedor recusou = nada muda — 2026-12-05
- [x] Consolidado de repasses só para administrador do sistema — 2026-12-05
- [x] Estoque opcional por item; pedido não pago segura unidades por `Marketplace:CheckoutHoldMinutes`; pagamento baixa, estorno devolve — 2026-12-05
- [x] E-mail de pedido confirmado só após o pagamento, pela fila; links pelo `BaseUrl` configurável — 2026-12-05
- [x] Dinheiro sem corrida: estorno, estorno de Pix atrasado e repasse travam a cobrança/o pedido (trava no Postgres entre instâncias); confirmar e cancelar o pedido são transições condicionais — 2026-12-05
- [x] Gestão financeira do território: curadoria nomeia moradores (`FinancialManager`) que veem as finanças e ajustam os repasses; tela no app — 2026-12-05

---

## Referências

- [FASE56](./FASE56.md) · [FASE15](./FASE15.md) · [REALINHAMENTO](./REALINHAMENTO_SUSTENTACAO_OPERACIONAL.md)

## Adendo — sustentabilidade por território (2026-12-05)

[TE-13–15/24](../handoff/territorial-expansion/BACKLOG.md) detalham custo por célula/tenant, consumo, split versionado por tipo de receita, conciliação, IPaymentProvider/Asaas e F62. Seed 40/30/30 não é regra aprovada para todas receitas. [Modelo econômico](../handoff/territorial-expansion/BUSINESS.md). Não alterar status nem ativar dinheiro real sem evidência/aceite.
