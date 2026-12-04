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

## Receber pelo Arah (contas de quem recebe)

Quem vende, hospeda ou organiza compra coletiva cadastra nome do titular, CPF ou CNPJ e a chave Pix
em **Configurações → Receber pelo Arah** (API `GET/PUT api/v1/users/me/receiving-account`). O Arah
pede a conta ao provedor pela interface neutra `IReceivingAccountProvider`, e os repasses só saem
para conta ativa.

- Fora de produção, sem provedor: conta simulada e ativa na hora (`MockReceivingAccountProvider`).
- Em produção sem provedor, ou com `Payments__Provider=asaas`: os dados ficam guardados e a conta
  fica **em análise** (`PendingReceivingAccountProvider`) até a subconta do Asaas ser ligada.
- **Pendente**: implementar `AsaasReceivingAccountProvider` (POST `/accounts`). O Asaas pede ainda
  e-mail, celular, data de nascimento (pessoa física), renda ou faturamento mensal e endereço. O
  formulário do app precisa desses campos antes de ligar. Guarde a `apiKey` de cada subconta de
  forma cifrada: ela movimenta a conta da pessoa.

## Próximas entregas

- Split na cobrança com as regras por território (vendedor, fundo do território, plataforma).
- Hospedagem com pagamento (reserva automática, escrow até o check-in, taxa de limpeza) e
  compra coletiva (cobrança por participante ao fechar).
