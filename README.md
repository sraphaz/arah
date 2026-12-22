# Arah

**Arah** é uma plataforma digital comunitária orientada ao território. Tecnologia que serve à vida local, à convivência e à autonomia das comunidades.

Não é uma rede social genérica. É uma **extensão digital do território vivo**.

---

## 📱 Testar o app (piloto)

O piloto roda num ambiente gratuito no Google Cloud, com 1 a 3 territórios. Por enquanto o app de teste é só para **Android**.

1. **Baixe o app** no celular: [**app-release.apk** (versão mais recente)](https://github.com/sraphaz/arah/releases/latest/download/app-release.apk). Todas as versões ficam em [Releases](https://github.com/sraphaz/arah/releases).
2. **Instale**: abra o arquivo baixado. Se o Android pedir, permita instalar apps desta fonte (Configurações → *Instalar apps desconhecidos* → o navegador que você usou) e confirme.
3. **Crie sua conta** em *Criar conta*, com e-mail e senha. O login com Google ainda não está ativo no piloto.
4. **Escolha ou proponha o seu território.** Se ele ainda não existir, proponha pelo app: a curadoria (ou a administração do piloto) aprova.
5. **Explore e conte o que achou**: feed, mapa, eventos, mercado, trocas, hospedagem e bem-estar. Problemas e sugestões: [abra uma issue](https://github.com/sraphaz/arah/issues/new) com o modelo do celular e o que aconteceu.

> **O que esperar do piloto**
> - Ambiente de teste: os dados podem ser apagados. Não use informações sensíveis.
> - Pagamentos estão desligados; nenhuma cobrança é feita.
> - O primeiro acesso depois de um tempo parado pode levar alguns segundos (o servidor dorme para não gerar custo).
> - iPhone: ainda não há versão de teste.

Para quem opera o piloto: [infrastructure/gcp-free](infrastructure/gcp-free/README.md) (servidores) e [estratégia de expansão territorial](docs/handoff/territorial-expansion/README.md).

---

## Propósito

Plataformas digitais capturam atenção, desorganizam comunidades e desconectam pessoas do lugar onde vivem.

O Arah é um contraponto consciente a esse modelo.

**Território como referência. Comunidade como prioridade. Tecnologia como ferramenta — não como fim.**

---

## O que é o Arah

Plataforma que permite:

- **Descobrir, fundar e propor territórios reais**, com residência verificada e curadoria eleita pelos moradores
- **Organizar a comunidade local**: feed do território, eventos, mapa colaborativo, alertas, mensagens e votações
- **Diferenciar moradores e visitantes com respeito**
- **Movimentar a economia local**: mercado com lojas, carrinho e Pix; compras coletivas; demandas e ofertas; trocas sem dinheiro; hospedagem; entregas entre vizinhos; carteira na moeda do território
- **Cuidar de quem cuida**: espaços e profissionais de bem-estar com agenda, reservas e pagamento
- **Governar o próprio território**: curadoria, moderação, gestão financeira nomeada pela curadoria e transparência dos números
- Entidades do território podem ser estabelecimentos, órgãos do governo, espaços públicos ou espaços naturais.

Sem algoritmos de manipulação, feed global infinito ou extração de dados para publicidade.

---

## Princípios Fundamentais

### 1. Território é geográfico (e neutro)

No Arah, `territory` representa **apenas um lugar físico real**:

- nome
- localização
- fronteira geográfica

Ele **não contém lógica social**.

> O território existe antes do app  
> e continua existindo mesmo sem usuários.

Essa decisão arquitetural evita:
- centralização indevida
- conflitos de poder
- confusão entre espaço físico e relações sociais

---

### 2. Vida social acontece em camadas separadas

Relações humanas como:
- moradores
- visitantes
- visibilidade de conteúdo
- regras de convivência
- moderação

**não pertencem ao território**.

Elas pertencem a **camadas sociais que referenciam o território**.

Isso torna o sistema:
- mais claro
- mais justo
- mais adaptável ao tempo

---

### 3. Tecnologia a serviço do território

O Arah **não é**:
- um marketplace agressivo
- uma rede de engajamento infinito
- um produto de vigilância

Ele é uma **infraestrutura digital comunitária**, pensada para:

- autonomia local
- cuidado coletivo
- continuidade da vida no território
- fortalecimento do vínculo entre pessoas e lugar

---

## Arquitetura

Três camadas: o **app Flutter** fala só com o **BFF** (jornadas por tela), que chama a **API .NET** (Clean Architecture, módulos por domínio). Postgres em produção; memória para desenvolvimento e testes.

```
frontend/
├── arah.app                  # App Flutter (Android, iOS e web)
├── wiki · devportal · portal # Documentação web e portal público
backend/
├── Arah.Api                  # API HTTP (controllers, middlewares, workers)
├── Arah.Api.Bff              # BFF de jornadas usado pelo app
├── Arah.Application          # Casos de uso e regras
├── Arah.Domain               # Modelo de domínio
├── Arah.Infrastructure(.Shared) # Postgres, provedores (pagamento, e-mail, push, mídia), travas
├── Arah.Modules.*            # Módulos: Feed, Events, Map, Chat, Marketplace, Moderation, Notifications, Subscriptions…
├── Arah.Core                 # Control plane (FASE53): registro de instâncias e releases
└── Tests                     # Testes automatizados (unitários, API, BFF)
```

### Conceitos centrais do domínio

- **Território** — lugar físico real, neutro e persistente; fundado ou proposto dentro do contorno do município.
- **Vínculo (membership)** — morador ou visitante, com residência verificada pela localização ou por comprovante; papéis de curadoria, moderação e gestão financeira.
- **Feed, eventos, mapa e alertas** — informação sempre ligada a um território.
- **Mercado** — lojas, produtos com estoque opcional, carrinho, pagamento Pix, estorno e repasse para a loja.
- **Funções da comunidade** — compras coletivas, demandas e ofertas, trocas, hospedagem, entregas, carteira territorial e bem-estar.
- **Governança** — votações, eleições de curadoria, moderação, denúncias e bloqueios.

---

## Quick start (app + stack local)

Para rodar **API, BFF, seeds e app Flutter** do zero:

1. **Subir a stack**: `.\scripts\run-local-stack.ps1` (PowerShell na raiz do repositório).
   Use `-ResetDatabase` para recriar o banco e aplicar migrações.
2. **Rodar o app**: em outro terminal, `cd frontend\arah.app` e `flutter run --dart-define=BFF_BASE_URL=http://localhost:5005`.

Guia de desenvolvimento: **[docs/DEVELOPMENT.md](./docs/DEVELOPMENT.md)** · comandos para agentes e CI: **[AGENTS.md](./AGENTS.md)**.

---

## O que o app faz hoje

Resumo por área. O detalhe, com o que está pronto e o que vem a seguir, está em **[docs/STATUS_FASES.md](./docs/STATUS_FASES.md)**.

| Área | No app hoje |
|------|-------------|
| Conta e segurança | Cadastro com e-mail e senha, login com Google (quando configurado), verificação em duas etapas, "Esqueci minha senha" com link de uso único, sessões que sobrevivem ao deploy, termos e privacidade, exportar dados e excluir conta |
| Território e governança | Escolher, fundar ou propor território; residência pela localização ou por comprovante; curadoria eleita; votações; moderação, denúncias e bloqueios; gestão financeira nomeada pela curadoria |
| Comunidade | Feed com fotos e vídeos, eventos com presença e lembrete, mapa colaborativo, alertas, mensagens diretas, conexões, notificações e push |
| Mercado | Lojas, produtos com estoque opcional, carrinho, Pix, estorno e repasse para a loja; cadastro fiscal da loja quando o território exige; assinaturas e apoio ao território |
| Funções da comunidade | Compras coletivas, demandas e ofertas, trocas, hospedagem, entregas entre vizinhos, carteira na moeda do território e bem-estar (espaços, profissionais, agenda e reservas) |

> **Ainda não testado ao vivo.** Tudo acima passou por testes automáticos e revisão; o piloto roda o essencial. Para ligar tudo em produção faltam contas e variáveis do deploy (nada disso é código):
> pagamentos (Asaas), push (Firebase), armazenamento de mídia, `BaseUrl` e App Links. Lista completa: [docs/ops/PILOT_STAGING_CONFIG_TODO.md](./docs/ops/PILOT_STAGING_CONFIG_TODO.md).

---

## Estado da plataforma e operabilidade

**Fonte de verdade**: **[docs/ops/PLATFORM_STATE.md](./docs/ops/PLATFORM_STATE.md)** — operabilidade em 7 níveis (produto, arquitetura, qualidade, CI/CD, agentes, sustentação 52–61, governança documental). **Canvas executivo**: [docs/ops/EXECUTIVE_CANVAS.md](./docs/ops/EXECUTIVE_CANVAS.md).

| Nível | Resumo (2026-12) |
|-------|------------------|
| Produto | App com as áreas acima; piloto no Google Cloud (`arah-piloto`) com APK de teste para Android |
| Arquitetura | Clean Architecture com módulos por domínio; BFF de jornadas; Arah Core (FASE53) ✅ |
| Dinheiro e concorrência | Travas por cobrança e pedido no Postgres, transições condicionais, idempotência na carteira, estorno no provedor antes do livro-caixa |
| Qualidade | Testes automáticos (API, BFF, app), Spec Harness (SDD) e revisão automática obrigatória antes do merge |
| CI/CD | CI em todo PR; CD gera imagens da API e do BFF, APK, build iOS e site web (FASE52 ✅) |
| Sustentação | FASE52 e FASE53 ✅; FASE54 (piloto) com configuração pendente; FASE55 e FASE62 em progresso |

**Specs (SDD)**: [docs/specs/](./docs/specs/) · **Agentes**: [AGENTS.md](./AGENTS.md) · **CI/CD**: [docs/ops/CI_CD_PIPELINE.md](./docs/ops/CI_CD_PIPELINE.md)

```powershell
.\scripts\run-local-stack.ps1
.\scripts\agents\arah-agents.ps1 harness
.\scripts\harness\validate-specs.ps1
```

---

## Documentação

**[Índice da documentação](./docs/00_INDEX.md)** — por onde começar.

### Estado e fases
- [**Status das fases**](./docs/STATUS_FASES.md) — o que está pronto, por área e por fase
- [**Changelog**](./docs/CHANGELOG.md) — o que mudou em cada entrega
- [Backlog de fases](./docs/backlog-api/README.md) · [Specs SDD](./docs/specs/)
- [Roadmap](./docs/product/02_ROADMAP.md) · [Backlog de produto](./docs/product/03_BACKLOG.md)

### Visão e produto
- [Visão do produto](./docs/product/01_PRODUCT_VISION.md) · [Glossário](./docs/05_GLOSSARY.md)
- [Matriz API × BFF × App](./docs/FEATURE_MATRIX_API_BFF_APP.md) — cada funcionalidade por camada

### Arquitetura e desenvolvimento
- [Decisões arquiteturais (ADRs)](./docs/10_ARCHITECTURE_DECISIONS.md) · [Modelo de domínio](./docs/12_DOMAIN_MODEL.md)
- [Guia de desenvolvimento](./docs/DEVELOPMENT.md) · [Setup](./docs/SETUP.md) · [API](./docs/API.md)
- [Contrato do BFF](./docs/BFF_CONTRACT_SUMMARY.md) · [App Flutter](./docs/frontend/) · [Design system do app](./docs/frontend/flutter/DESIGN_SYSTEM_APP.md)

### Operação, segurança e LGPD
- [Estado da plataforma](./docs/ops/PLATFORM_STATE.md) · [Configuração do piloto](./docs/ops/PILOT_STAGING_CONFIG_TODO.md)
- [Pagamentos](./docs/ops/PAGAMENTOS_PROVEDOR.md) · [Push](./docs/ops/PUSH_FIREBASE.md) · [App Links](./docs/ops/APP_LINKS.md)
- [Configuração de segurança](./docs/SECURITY_CONFIGURATION.md) · [LGPD](./docs/LGPD_COMPLIANCE.md) · [Runbook](./docs/RUNBOOK.md)
- [Governança](./docs/GOVERNANCE_SYSTEM.md) · [Moderação](./docs/COMMUNITY_MODERATION.md) · [Votação](./docs/VOTING_SYSTEM.md)
- [SDD + Harness](./docs/_meta/SDD_AND_HARNESS.md) · [Operação por agentes](./docs/ops/AGENT_OPERATION.md)

### Web
- [Wiki](./frontend/wiki) · [Developer Portal](./frontend/devportal) (GitHub Pages)

Documentos de etapas anteriores (análises, planos e resumos já concluídos) ficam em [docs/_archive/](./docs/_archive/README.md).

---

## Como Rodar Localmente

> A documentação canônica de operação está em [`docs/README.md`](docs/README.md).

### Pré-requisitos

- .NET 8 SDK
- Docker (opcional, para Postgres)
- Git

### InMemory (padrão, para desenvolvimento)

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project backend/Arah.Api
```

**Testes com cobertura**: `./scripts/run-coverage.ps1` (ou `pwsh scripts/run-coverage.ps1`). O CI (GitHub Actions) também roda coverage e envia ao Codecov.

A API estará disponível em `http://localhost:5000` (ou porta configurada).

### Postgres (docker compose, básico)

```bash
docker compose up --build
```

Isso sobe a API e o PostgreSQL em containers Docker.

### Ambiente Completo Docker (desenvolvimento/pré-produção, recomendado)

Para um ambiente completo com PostgreSQL, Redis, MinIO e API:

```powershell
# 1. Configurar variáveis de ambiente
cp .env.example .env
# Edite .env e configure JWT_SIGNINGKEY (obrigatório!)

# 2. Iniciar ambiente completo
.\scripts\docker-dev.ps1 up -Build

# Ou usando docker-compose diretamente:
docker-compose -f docker-compose.dev.yml up -d --build
```

**Serviços incluídos:**
- PostgreSQL 16 com PostGIS
- Redis 7 (cache distribuído)
- MinIO (storage S3-compatible)
- API Arah

**Endpoints:**
- API: http://localhost:8080
- Swagger: http://localhost:8080/swagger
- MinIO Console: http://localhost:9001 (minioadmin/minioadmin)

Veja a [documentação completa do ambiente Docker](./docs/DOCKER_DEV_ENVIRONMENT.md) para mais detalhes.

### Migrations (Postgres)

```bash
dotnet ef database update \
  --project backend/Arah.Infrastructure \
  --startup-project backend/Arah.Api
```

### Configuração (Produção)

Para rodar em produção, configure as variáveis de ambiente:

**Obrigatório**:
```bash
# JWT Secret - Mínimo 32 caracteres
# Gere com: openssl rand -base64 32
JWT__SIGNINGKEY=<secret-forte-de-pelo-menos-32-caracteres>

# CORS Origins - Não pode ser wildcard (*) em produção
Cors__AllowedOrigins__0=https://app.arah.com
Cors__AllowedOrigins__1=https://www.arah.com
```

**Opcional** (se usar Postgres):
```bash
ConnectionStrings__Postgres=<connection-string>
Persistence__Provider=Postgres
Persistence__ApplyMigrations=true
```

**Opcional** (ajustar rate limiting):
```json
{
  "RateLimiting": {
    "PermitLimit": 60,
    "WindowSeconds": 60,
    "QueueLimit": 0
  }
}
```

**Documentação Completa**:
- [Configuração de Segurança](./docs/SECURITY_CONFIGURATION.md) - Guia completo de configuração
- [Avaliação para Produção](./docs/50_PRODUCAO_AVALIACAO_COMPLETA.md) - Checklist completo
- [Política de Segurança](./SECURITY.md) - Medidas de segurança implementadas

### Portal de autosserviço

A página inicial da API (`/`) serve um portal estático com explicação do produto,
domínios, fluxos e quickstart. Em desenvolvimento, acesse também:

- `/swagger` (documentação interativa da API)
- `/health` (health check de liveness)
- `/health/ready` (health check de readiness, verifica dependências)

Quando a API está rodando localmente em ambiente de desenvolvimento, o portal
exibe um preview do Swagger para navegação e testes rápidos.

Para publicação como site estático, o portal também está disponível em `docs/` e
pode ser hospedado via GitHub Pages (basta apontar a origem para a pasta `docs`).
A versão do GitHub Pages inclui links diretos para documentação, user stories e changelog.

---

## 🤝 Contribuindo

Consulte o guia em [`docs/41_CONTRIBUTING.md`](./docs/41_CONTRIBUTING.md).

O Arah é aberto à colaboração, especialmente de pessoas interessadas em:

- tecnologia com impacto social
- comunidades locais
- território, cultura e soberania
- arquitetura de software consciente
- regeneração e autonomia

Formas de contribuir:

- código
- testes
- documentação
- ideias
- feedback conceitual

Antes de abrir PRs grandes, abra uma issue para alinharmos a direção.

---

## Visão de Futuro

Direções possíveis (não promessas fechadas). Moeda territorial, trocas e governança local já têm uma primeira versão no app; o próximo passo é aprofundá-las:

- Economias e moedas locais mais completas
- Trocas de serviços comunitários com combinação automática
- Governança distribuída e transparência das taxas
- Integração com iniciativas regenerativas
- Tecnologia como guardiã do território, não como exploradora

O Arah não quer crescer rápido. Quer criar raízes profundas.

---

## Uma Nota

Este projeto nasce de uma escuta atenta da vida, do território, das comunidades e dos limites do modelo digital atual.

Se você chegou até aqui e sentiu que isso faz sentido, você já faz parte da conversa.

---

## Developer Portal (GitHub Pages)

O conteúdo estático do Developer Portal vive em `frontend/devportal` e é publicado automaticamente via GitHub Actions na branch `gh-pages` quando há push em `main` ou `master`.

---

## Licença

Copyright (C) 2025-2026 Raphael de Souza Oliveira Silva.

O código do Arah é software livre, distribuído sob a **GNU Affero General Public License v3.0** (`AGPL-3.0-only`):

- Texto oficial: [`LICENSE`](LICENSE)
- Resumo em português, sem valor legal: [`LICENSE.pt-BR`](LICENSE.pt-BR)
- Direitos autorais e licença comercial: [`docs/legal/COPYRIGHT.md`](docs/legal/COPYRIGHT.md)
- Uso do nome e do logotipo: [`docs/legal/TRADEMARKS.md`](docs/legal/TRADEMARKS.md)

Quem rodar uma versão modificada do Arah como serviço precisa oferecer o código-fonte correspondente aos usuários que interagem com ela pela rede. A licença não dá direito de usar a marca Arah.

**Transição planejada (ainda não vigente):** o projeto está preparando um modelo de código disponível (fair-code) para versões futuras, com uso comunitário gratuito e remuneração da exploração comercial da plataforma por operadores independentes. A AGPL atual e os direitos das versões anteriores permanecem inalterados. Consulte [política e minutas](docs/legal/LICENSING_TRANSITION.md), [auditoria](docs/legal/IP_AUDIT.md) e [operação comercial](docs/legal/COMMERCIAL_OPERATIONS.md).

Arah canta para avisar, proteger e comunicar. Que esta plataforma faça o mesmo.
