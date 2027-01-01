# API

> Visão rápida das rotas principais. A lista completa e sempre atualizada está no **Swagger** da API (`/swagger` em desenvolvimento). Detalhes por área: [api/60_API_LÓGICA_NEGÓCIO_INDEX.md](./api/60_API_LÓGICA_NEGÓCIO_INDEX.md). Estado de cada função no app: [FEATURE_MATRIX_API_BFF_APP.md](./FEATURE_MATRIX_API_BFF_APP.md).
>
> O app não chama a API direto: passa pelo **BFF** (`/api/v2/journeys/...`), que agrega as chamadas por jornada.

**Atualizado**: 2026-12-05

## Endpoints Principais

### Autenticação (`/api/v1/auth`)

- `POST /api/v1/auth/check-email` - Verificar se o e-mail já tem conta
- `POST /api/v1/auth/signup` - Criar conta (e-mail e senha)
- `POST /api/v1/auth/login` - Entrar (e-mail e senha)
- `POST /api/v1/auth/social` - Entrar com Google/Apple
- `POST /api/v1/auth/refresh` - Renovar sessão (refresh token de uso único; revogado → 401)
- `POST /api/v1/auth/forgot-password` - Pedir link de nova senha (resposta igual exista ou não a conta)
- `POST /api/v1/auth/reset-password` - Trocar a senha com o link assinado (uso único)
- `POST /api/v1/auth/2fa/setup` · `2fa/confirm` · `2fa/verify` · `2fa/recover` · `2fa/disable` - Verificação em duas etapas

### Conta e LGPD (`/api/v1/users/me`)

- `GET /api/v1/users/me/export` - Exportar todos os dados da pessoa (JSON)
- `DELETE /api/v1/users/me` - Excluir a conta (anonimização) — ver [LGPD_COMPLIANCE.md](./LGPD_COMPLIANCE.md)

### Feed (`/api/v1/feed`)

- `GET /api/v1/feed` · `GET /api/v1/feed/paged` - Posts do território
- `GET /api/v1/feed/me` · `GET /api/v1/feed/me/paged` - Posts da própria pessoa
- `POST /api/v1/feed` - Criar post
- `PATCH /api/v1/feed/{postId}` - Editar post
- `DELETE /api/v1/feed/{id}` - Apagar post
- `POST /api/v1/feed/{postId}/likes` · `/comments` · `/shares` - Curtir, comentar, compartilhar

### Territórios

- `GET /api/v1/territories` - Listar territórios
- `GET /api/v1/territories/{id}` - Obter território
- `POST /api/v1/territories` - Criar território
- `/api/v1/territories/{territoryId}/membership` - Vínculo da pessoa com o território
- `/api/v1/territories/{territoryId}/founding` - Fundação de território (1ª entrega)
- `/api/v1/territories/{territoryId}/finance` - Equipe financeira do território (papel FinancialManager)
- `/api/v1/territories/{territoryId}/data-sources` - Fontes de dados abertos do território (OpenStreetMap, alertas oficiais, IBGE...): ligar/desligar, frequência e "atualizar agora" (curadoria). Lugares entram no mapa como sugestão

### Governança (`/api/v1/territories/{territoryId}/votings`)

- `GET` · `POST` - Listar e criar votações
- `GET /{votingId}` · `GET /{votingId}/results` - Ver votação e resultado
- `POST /{votingId}/vote` · `POST /{votingId}/close` - Votar e encerrar

### Funções da comunidade (1ª entrega)

| Área | Rota base |
|------|-----------|
| Demandas e ofertas (lista com filtros `kind`, `direction`, `category`, `neededWithinDays`, `minBudgetCents`, `maxBudgetCents`; contraproposta em `{demandId}/offers/{offerId}/counter`, com `/{counterId}/accept` e `/{counterId}/decline`; dias e horários de uma oferta de serviço em `PUT {demandId}/weekly-slots`) | `/api/v1/demands` |
| Projetos do território (FASE63) | `/api/v1/projects` |
| Compras coletivas | `/api/v1/group-buys` |
| Hospedagem | `/api/v1/stays` |
| Entregas entre vizinhos | `/api/v1/deliveries` |
| Carteira territorial | `/api/v1/community-wallet` |
| Bem-estar | `/api/v1/wellness` |
| Cupons | `/api/v1/coupons` |
| Métricas do território | `/api/v1/analytics` |

### Outras áreas

| Área | Rota base |
|------|-----------|
| Eventos | `/api/v1/events` |
| Mapa | `/api/v1/map` |
| Alertas | `/api/v1/alerts` |
| Conversas | `/api/v1/chat` · `/api/v1/territories/{territoryId}/chat` |
| Notificações | `/api/v1/notifications` |
| Mídias | `/api/v1/media` |
| Mercado | `/api/v1/stores` · `/api/v1/items` · `/api/v1/cart` · `/api/v1/merchants` |
| Termos e privacidade | `/api/v1/terms` · `/api/v1/privacy` |
| Conexões | `/api/v1/connections` |
| Corpos d'água e bens naturais | `/api/v1/territories/{territoryId}/natural-assets` |

### Arah Core (FASE53)

- `POST /api/v1/core/instances` - Registrar instância (SystemAdmin)
- `GET /api/v1/core/instances` - Listar instâncias
- `POST /api/v1/core/instances/{id}/heartbeat` - Telemetria (header `X-Arah-Instance-Token`)
- `GET /api/v1/core/releases` - Catálogo de releases
- `POST /api/v1/core/directory/territories` - Publicar território no diretório
- `GET /api/v1/federation/identity/{globalUserId}` - Identidade federada

### Monetização / transações (FASE55 v0)

- `GET /api/v1/territories/{id}/plans` - Planos comerciais do território
- `POST /api/v1/transactions/{id}/quote` - Cotação com taxa e split (`id` = checkout)
- `GET /api/v1/transactions/{id}/receipt` - Comprovante (checkout `Paid`)
- `POST /api/v1/transactions/{id}/refund` - Estorno idempotente (reverte fee/split; AC-55-6)
- `GET /api/v1/territories/{id}/payouts/consolidated?from=&to=` - Payout consolidado por período (AC-55-5)

### Fiscal / meios de pagamento (FASE62.0)

- `GET /api/v1/fiscal-packs` - Catálogo de packs (MVP: `brazil.v1`)
- `GET /api/v1/territories/{id}/fiscal-pack` - Binding fiscal (Off legado se ausente)
- `PUT /api/v1/territories/{id}/fiscal-pack` - Ativar/desligar pack (SystemAdmin)
- `GET /api/v1/territories/{id}/payment-methods` - Meios ativos (checkout; público)
- `PUT /api/v1/territories/{id}/payment-methods` - Configurar meios (SystemAdmin)

### Assinaturas (FASE15 — base FASE55)

- `GET /api/v1/subscription-plans` - Planos globais
- `GET /api/v1/territories/{id}/subscription-plans` - Planos do território
- `POST /api/v1/subscriptions` - Criar assinatura (mock Stripe sem secret em dev)

## Padrões de Resposta

### Sucesso (200-201)

```json
{
  "data": { /* objeto ou array */ },
  "message": "Operação realizada com sucesso"
}
```

### Erro (400-500)

```json
{
  "error": "Descrição do erro",
  "code": "ERROR_CODE",
  "details": { /* detalhes opcionais */ }
}
```

## Autenticação

Headers necessários:

```
Authorization: Bearer {token}
Content-Type: application/json
```

## Rate Limiting

- 100 requisições por minuto por usuário
- 1000 requisições por hora por IP

## Documentação Interativa

Swagger UI disponível em `/swagger/ui`
