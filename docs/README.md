# Documentação do Arah

Esta pasta guarda a documentação do projeto. A apresentação do produto, o que o app faz hoje e como testar o piloto estão no [README da raiz](../README.md).

## Por onde começar

| Quero saber… | Documento |
|--------------|-----------|
| O que está pronto, por área e por fase | [STATUS_FASES.md](./STATUS_FASES.md) |
| O que mudou em cada entrega | [CHANGELOG.md](./CHANGELOG.md) |
| Como cada funcionalidade funciona | [Documentação funcional](./funcional/README.md) |
| O que a API, o BFF e o app expõem | [Matriz API × BFF × App](./FEATURE_MATRIX_API_BFF_APP.md) · [API](./API.md) · [Contrato do BFF](./BFF_CONTRACT_SUMMARY.md) |
| O que falta configurar para ir ao ar | [ops/PILOT_STAGING_CONFIG_TODO.md](./ops/PILOT_STAGING_CONFIG_TODO.md) · [ops/PLATFORM_STATE.md](./ops/PLATFORM_STATE.md) |
| Critérios de aceite de cada entrega | [specs/](./specs/README.md) |
| Fases e trilhas planejadas | [backlog-api/](./backlog-api/README.md) · [Roadmap](./product/02_ROADMAP.md) |
| Todos os documentos | [00_INDEX.md](./00_INDEX.md) · [INDEX.generated.md](./INDEX.generated.md) |

Documentos de etapas anteriores (análises, planos, resumos e relatórios já concluídos) ficam em [_archive/](./_archive/README.md). Na raiz, o nome antigo vira um aviso que aponta para o arquivo.

## Regras desta pasta

- Todo PR atualiza [CHANGELOG.md](./CHANGELOG.md), [STATUS_FASES.md](./STATUS_FASES.md), a fase em `backlog-api/` e, quando há critério novo, a spec em `specs/` (ver [AGENTS.md](../AGENTS.md)).
- Documento que só registra uma etapa já concluída vai para `_archive/` com um aviso no nome antigo.
- Antes do push, rode `bash scripts/harness/docs-links-check.sh`: confere os links relativos do README e das pastas principais de `docs/`.

---

## Referência rápida para desenvolvimento

### 🧩 Feature flags (MVP)
- `GET /api/v1/territories/{territoryId}/features`
- `PUT /api/v1/territories/{territoryId}/features` (curadoria)

### 🔗 Endpoints MVP (parâmetros principais)
- `GET /api/v1/territories/nearby?lat=-23.37&lng=-45.02&radiusKm=25&limit=20`
- `GET /api/v1/map/pins?territoryId={territoryId}`
- `GET /api/v1/reports?territoryId={territoryId}&targetType=POST&status=OPEN`
- `GET /api/v1/notifications?skip=0&take=50`
- `POST /api/v1/notifications/{id}/read`
- `GET /api/v1/territories/{territoryId}/chat/channels`
- `GET /api/v1/territories/{territoryId}/chat/groups`

---

### 🛠️ Como rodar localmente

#### Pré-requisitos
- .NET SDK 8.x
- Git
- Docker (para Postgres via compose)

#### InMemory (padrão)
```bash
git clone https://github.com/sraphaz/Arah.git
cd Arah
dotnet restore
dotnet build
dotnet test
dotnet run --project backend/Arah.Api
```

#### Postgres (docker compose)
```bash
docker compose up --build
```

Para rodar localmente com Postgres sem compose, defina:
```
Persistence__Provider=Postgres
ConnectionStrings__Postgres=Host=localhost;Port=5432;Database=Arah;Username=Arah;Password=Arah
```

#### Migrations (Postgres)
Aplicar migrations manualmente (recomendado quando não usar auto-migrate):
```bash
dotnet ef database update \
  --project backend/Arah.Infrastructure \
  --startup-project backend/Arah.Api
```

Auto-migrate (opcional, desligado por padrão): defina `Persistence__ApplyMigrations=true`.

---

### 🔐 Autenticação (JWT)

A autenticação usa JWT assinado (HS256) com refresh token de uso único (no Postgres, quando `Persistence__Provider=Postgres`). Rotas em `POST /api/v1/auth/…`:

- `check-email`, `signup`, `login` — e-mail e senha.
- `social` — login com Google: com `Auth__Firebase__ProjectId` configurado, a identidade vem do `idToken` do Firebase; sem projeto, fica desligado em produção.
- `refresh` — troca o refresh token por um novo par (sessão encerrada, vencida ou já usada: 401).
- `2fa/setup`, `2fa/confirm`, `2fa/verify`, `2fa/recover`, `2fa/disable` (exige código).
- `forgot-password`, `reset-password` — link assinado de uso único (`Auth__PasswordReset__*`).

Use `Authorization: Bearer <token>` nos endpoints protegidos. Exemplo em desenvolvimento (memória, sem Firebase):
```bash
curl -s -X POST http://localhost:8080/api/v1/auth/signup \
  -H "Content-Type: application/json" \
  -d '{"email":"demo@example.com","displayName":"Demo","password":"senha-demo"}' | jq
```

Configuração JWT (via `appsettings`/env):
```
Jwt__Issuer, Jwt__Audience, Jwt__SigningKey, Jwt__ExpirationMinutes
```
> A chave padrão é **apenas para DEV**. Troque em produção.

---

### 👥 Membership (visitor → resident)

- Declaração: `POST /api/v1/territories/{territoryId}/membership`
- Status atual: `GET /api/v1/territories/{territoryId}/membership/me`

Regras:
- Se já existe `VISITOR` e o usuário pede `RESIDENT`, o vínculo é atualizado para `RESIDENT` com status `PENDING`.
- Se já é `RESIDENT` e pede `VISITOR`, mantém `RESIDENT` (sem downgrade).
- Se já é o mesmo papel, a operação é idempotente.

---

### 📍 PresencePolicy (geo headers)

Configuração: `PresencePolicy:Policy` (`None | ResidentOnly | VisitorAndResident`).

Padrão: `ResidentOnly` (somente `RESIDENT` exige geo).
- `VisitorAndResident`: visitor também exige `X-Geo-Latitude` / `X-Geo-Longitude`.
- `None`: nenhum vínculo exige geo.

---

### 🧾 Headers e contexto (MVP)

- **X-Session-Id**: identifica a sessão do cliente e permite selecionar o território ativo.
  - Usado para `POST /api/v1/territories/selection` e como fallback de `territoryId` em feed/mapa.
  - Também sustenta ações anônimas (ex.: likes com `session:{id}`).
- **X-Geo-Latitude / X-Geo-Longitude**: presença física mínima.
  - Obrigatório conforme `PresencePolicy` (default: somente para `RESIDENT`).
  - Não é obrigatório para criar posts (GeoAnchors vêm de mídia quando disponíveis).

#### Portal de autosserviço

A página inicial da API (`/`) serve um portal estático com explicação do produto,
domínios, fluxos e quickstart. Em desenvolvimento, acesse também:

- `/swagger` (documentação da API)
- `/health` (status simples)

Quando a API está rodando localmente em ambiente de desenvolvimento, o portal
exibe um preview do Swagger para navegação e testes rápidos.

Para publicação como site estático, o portal também está disponível em `docs/` e
pode ser hospedado via GitHub Pages (basta apontar a origem para a pasta `docs`).
A versão do GitHub Pages inclui links diretos para documentação, user stories e changelog.

