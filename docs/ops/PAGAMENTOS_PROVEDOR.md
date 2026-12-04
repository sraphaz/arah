# Pagamentos — provedor (PSP) e como ligar o Asaas

O Arah não depende de um provedor específico. Toda cobrança passa por `IPaymentProvider`
(`backend/Arah.Application/Interfaces/Platform/IPaymentProvider.cs`): cobrar, consultar, estornar e
ler o aviso (webhook). O provedor ativo é escolhido por `Payments:Provider`.

| Valor de `Payments:Provider` | O que acontece |
|---|---|
| (vazio) | Como antes: pagamento simulado fora de produção; em produção, "não configurado". |
| `asaas` | Cobrança real pelo Asaas (`backend/Arah.Infrastructure/Payments/Asaas/`). |

## Ligar o Asaas (sandbox primeiro)

1. Crie a conta no Asaas e, no sandbox (`https://sandbox.asaas.com`), gere a **chave de API**
   (Integrações → Chaves de API).
2. Escolha um **token de webhook** longo e aleatório (não use a chave de API) e cadastre o webhook de
   cobranças no painel apontando para:
   `https://<sua-api>/api/v1/webhooks/payments/asaas`
   com o token no campo de autenticação. O Asaas manda o token no cabeçalho `asaas-access-token`.
3. No deploy da API, defina as variáveis de ambiente (segredos — nunca no repositório nem no app):

   ```
   Payments__Provider=asaas
   Payments__Asaas__ApiKey=<chave de API>
   Payments__Asaas__WebhookToken=<token do webhook>
   # produção (o padrão é o sandbox):
   # Payments__Asaas__BaseUrl=https://api.asaas.com/v3/
   ```

   Com `Payments__Provider=asaas` e sem chave ou token, a API não sobe (erro explícito na partida).
4. Para pagar, a pessoa precisa ter CPF no perfil (o Asaas exige CPF/CNPJ de quem paga).

## Trocar de provedor

1. Escreva `XxxPaymentProvider : IPaymentProvider` em `backend/Arah.Infrastructure/Payments/Xxx/`,
   traduzindo status e webhook para os tipos neutros (`ChargeStatus`, `PaymentWebhookEvent`).
2. Registre em `AddArahPaymentGateway` para `Payments:Provider=xxx`.
3. Configure o webhook do novo provedor para `/api/v1/webhooks/payments/xxx`.

Nada mais muda: checkout, serviços, tabelas e app só conhecem os tipos neutros. O id da cobrança no
provedor fica guardado como texto opaco; a referência do Arah (checkout, reserva) vai e volta em
cada cobrança.

## Próximas entregas

- Cadastro de recebedores ("Receber pelo Arah"): subconta no provedor para quem vende ou hospeda.
- Split na cobrança com as regras por território (vendedor, fundo do território, plataforma).
- Hospedagem com pagamento (reserva automática, escrow até o check-in, taxa de limpeza) e
  compra coletiva (cobrança por participante ao fechar).
