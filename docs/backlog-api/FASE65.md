# Fase 65: Recursos, capacidades e oportunidades de cooperação (Onda 3)

> **Reconciliação (21/12/2026):** entra nesta etapa o modo e as condições das ofertas, sobre a main. Substitui o PR #665.

**Prioridade**: 🟢 P1 (ciclo territorial — Perceber e Realizar)  
**Depende de**: [FASE19](./FASE19.md) (ofertas), [FASE63](./FASE63.md), [FASE64](./FASE64.md)  
**Spec**: [F65-cooperacao-recursos](../specs/features/F65-cooperacao-recursos.spec.yaml) · **ADR**: [ADR-026](../architecture/adrs/ADR-026-navegacao-territorio-vivo.md)  
**Status**: 🔄 1ª entrega

---

## Decisão: o inventário é a oferta que já existe

O "ofereço" da FASE19 já é a forma voluntária de a pessoa dizer o que tem para o território. Em vez de um cadastro de
patrimônio (que viraria vigilância), a oferta ganha **modo** e **condições**, guardados ao lado do pedido
(`demand_offer_terms`, sem mudar o modelo do pedido):

| Modo | Significa | Preço |
|---|---|---|
| Vender | troca por dinheiro | sim |
| Compartilhar | uso junto, sem sair de quem tem | não |
| Emprestar | sai e volta | não |
| Doar | sai e não volta | não |
| Bem comum | não é de ninguém (trilha, nascente, biblioteca comunitária) | não, nunca |

Retirar a oferta é cancelar o pedido (fluxo existente). Habilidades e voluntariado entram como oferta de serviço em modo
doar ou compartilhar.

## Motor de oportunidades (1ª entrega)

- Regra nova `project-need-meets-offer`: necessidade em aberto de projeto ativo ↔ oferta do território com a mesma
  palavra principal, ainda não ligada ao projeto. Ação: ver o projeto (quem cuida liga a oferta).
- Toda sugestão tem **chave estável** (regra + evidências). A pessoa dispensa e ela não volta para ela
  (`insight_dismissals`).
- A curadoria eleita liga ou desliga cada regra no território (`territory_insight_rules`).
- Sem IA nesta entrega. Quando entrar (TI), sugere com a mesma forma (evidência, confiança, limitação) e as mesmas
  chaves de dispensa e regra.

## Dias e horários das ofertas de serviço

- Opcional, só em oferta de serviço: até 14 horários que se repetem toda semana, na hora local do território, sem cruzar
  no mesmo dia. Dá para mudar ou tirar com a oferta no ar.
- Quem vê a oferta vê os horários. Eles informam, não reservam: combinar continua entre as duas pessoas. Agenda com vagas
  é a do Bem-estar.
- No app: a pessoa escolhe os dias ao publicar e os muda em "Dias e horários", na oferta. Para quem tem interesse,
  tocar num horário preenche o "quando".
- Guardados em `demand_offer_terms` (`WeeklySlots`).

## Aviso a quem oferece

- Necessidade nova de um projeto aberto ↔ ofertas abertas do território (as 200 mais recentes), pela mesma comparação de
  palavras dos pedidos que combinam. Avisa até 20 pessoas; cada uma decide se contribui.
- Fica de fora quem organiza, quem já tem ajuda no projeto, quem saiu do território e bloqueios nos dois sentidos.
- Limites na entrega (`MatchNotices`): um aviso por projeto enquanto não for lido e 3 por dia somados aos de pedidos.
- Só vale para necessidade nova. Oferta publicada depois dela continua aparecendo na Visão do território.

## Próximas entregas

- Bens comuns no mapa (ligar a oferta "bem comum" a um lugar ou recurso natural).

## Critérios de aceite

Ver AC-F65-1…8 na spec.
