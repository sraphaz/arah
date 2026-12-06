# Canvas executivo — Estado do Arah

**Versão**: 1.1  
**Atualizado**: 2026-12-05  
**Público**: diretoria, produto, ops, investidores internos  
**Fontes**: [PLATFORM_STATE](./PLATFORM_STATE.md) · [STATUS_FASES](../STATUS_FASES.md) · [FEATURE_MATRIX](../FEATURE_MATRIX_API_BFF_APP.md) · [Visão de produto](../product/01_PRODUCT_VISION.md) · [Sustentação](../backlog-api/REALINHAMENTO_SUSTENTACAO_OPERACIONAL.md)

> Documento de **síntese executiva**. Detalhe técnico vive nos links; este canvas responde: *o que é o produto, o que já existe, o que está testado, o que falta, o que são instâncias, e o que vem a seguir*.

---

## 1. Em uma página

| Dimensão | Situação hoje |
|----------|---------------|
| **Produto** | Plataforma comunitária **território-first** com app Flutter, BFF e API alinhados: conta, território (fundar, propor, residência), feed, eventos, mapa, mensagens, governança, mercado com Pix e as funções da comunidade (compra coletiva, hospedagem, demandas, trocas, entregas, carteira, bem-estar) |
| **Maturidade de código** | Fases 1–16 completas; funções da comunidade (17–22) em 1ª entrega; bem-estar (51) entregue; FASE52–53 ✅; FASE55 e FASE62 em progresso |
| **Testado** | Testes automáticos e revisão em todo PR; teste de fumaça do piloto (health, login, cadastro, foto, exclusão). **Fluxos completos ainda não testados ao vivo** |
| **Go-live produção** | **Ainda não**. Falta configuração humana (FASE54): pagamentos (Asaas), push (Firebase), armazenamento de mídia, `BaseUrl` e App Links |
| **Receita** | Open-core em código: cotação, divisão da taxa, gate comercial, estorno no provedor, repasse, gestão financeira do território. Cobrança real liga com as chaves do provedor |
| **Próximo P0** | Configurar o piloto (FASE54) → ligar pagamentos e subcontas (FASE55) → FASE62.b–c; em paralelo, próximas entregas das funções da comunidade e TI |

```mermaid
flowchart LR
  subgraph feito["Já existe"]
    MVP["App comunitário<br/>API·BFF·Flutter"]
    COM["Funções da comunidade<br/>1ª entrega + bem-estar"]
    S0a["FASE52 CI/CD"]
    S0b["FASE53 Core"]
    S0c["FASE54 piloto no ar"]
    M55["FASE55 mercado, estorno,<br/>repasse, gestão financeira"]
  end
  subgraph agora["Agora"]
    Ops["Config do deploy<br/>Asaas · Firebase · mídia · domínio"]
  end
  subgraph depois["Em seguida"]
    S1["S1: cobrança real + cockpit"]
    Next["Próximas entregas 17–22 / TI / 24.0b"]
  end
  MVP --> S0a --> S0b --> S0c --> Ops --> S1
  M55 -.-> Ops
  COM -.-> Next
  S1 --> Next
```

---

## 2. O que é o produto (estratégia)

### Norte

**Arah** é uma plataforma operacional de **organização comunitária territorial**: o território físico é a unidade central; presença e vínculo local importam mais que engajamento infinito.

| Princípio | Significa na prática |
|-----------|----------------------|
| Território-first | Entidade `Territory` é geográfica e neutra — sem lógica social embutida |
| Comunidade-first | Visitor → resident; feed + mapa + membership |
| Open-core | Morador **não paga** pelo núcleo; receita vem de comércio (planos + taxa/split) |
| Autonomia local | Implementador local + fundo do território no split; soberania de dados por instância |
| Sem vigilância | Inteligência territorial com revisão humana; sem decisão opaca de IA |

### Estratégia em três camadas

| Camada | Objetivo | Status |
|--------|----------|--------|
| **A. Produto comunitário** | Valor no território (feed, mapa, mercado, governança…) | ✅ MVP+ estável no app |
| **B. Sustentação operacional (52–61)** | Colocar no ar, cobrar, operar multi-instância | 🟡 S0 quase fechada; S1 em curso |
| **C. Diferenciação** | Inteligência territorial, saúde hídrica, economia local avançada | ⏳ Planejado / início pontual |

**Regra de prioridade atual**: sustentação S0–S1 **viabiliza** o piloto; funcionalidades comunitárias 17+ e TI **não competem** com o fechamento do go-live — rodam em paralelo só quando não roubam o P0 de ops/receita.

---

## 3. Estratégia de funcionalidades

### Como decidimos o que entra

1. **Alinhamento vertical** — o que existe na API deve existir no BFF e no app (já alcançado na matriz base).
2. **Onda S0 → S1 → S2…** — infra → receita → transparência → multi-instância → federação → capital.
3. **Trilhas transversais** — TI (World Monitor) e corpos d’água — sem substituir a numeração FASE*.
4. **Spec-before-code** — fases S0+ com `docs/specs/` e `Spec-Id` no PR.

### Mapa de frentes

| Frente | O que entrega | Quando |
|--------|---------------|--------|
| Comunidade no app | Uso diário do território | ✅ Agora |
| Design high-premium | UX/UI (gaps DSG web; app Ondas A–I ✅) | 🟡 Web residual |
| Monetização | Planos Loja/Pro, quote, split, Aratá | 🟡 v0 código; fechar com piloto |
| Cockpit implementador | Operar territórios e receita (web) | ⏳ FASE57 |
| Multi-instância / federação | Vários territórios, soberania, opt-in | ⏳ FASE58–59 |
| Inteligência Territorial | Sinais externos → inbox → publicação | ⏳ TI-0…TI-3 (MVP) |
| Saúde / corpos d’água | Rios, nascentes como ativos curáveis | 🟡 WA-N1 ponto ✅ na API (sem BFF/Flutter); curso 24.0b ⏳ |

---

## 4. O que já está desenvolvido (de fato)

### Superfície do produto (usuário final)

| Capacidade | API | BFF | App | Nota |
|------------|-----|-----|-----|------|
| Conta: e-mail e senha, Google, 2FA, nova senha, sessões, LGPD | ✅ | ✅ | ✅ | Google liga com o Firebase no deploy |
| Território: escolher, fundar, propor, residência | ✅ | ✅ | ✅ | Contorno do IBGE; curadoria provisória na fundação |
| Feed + posts + fotos e vídeos | ✅ | ✅ | ✅ | Mídia em nuvem é configuração do deploy |
| Mapa colaborativo + pins | ✅ | ✅ | ✅ | Eventos, assets, alertas, posts |
| Eventos | ✅ | ✅ | ✅ | Presença, quem vai, lembrete de 24 h |
| Mensagens diretas e chat | ✅ | ✅ | ✅ | Bloqueio respeitado; imagem e áudio por chave do território |
| Notificações e push | ✅ | ✅ | ✅ | Push liga com o Firebase |
| Governança: votações, eleição de curadoria, moderação, denúncias | ✅ | ✅ | ✅ | |
| Mercado: lojas, estoque, Pix, estorno, repasse, KYC | ✅ | ✅ | ✅ | Provedor real desligado até as chaves |
| Gestão financeira do território | ✅ | ✅ | ✅ | Nomeada pela curadoria |
| Compra coletiva, hospedagem, demandas, trocas, entregas, carteira | ✅ | ✅ | ✅ | 1ª entrega; pagamento combinado entre as partes |
| Bem-estar (espaços, profissionais, agenda) | ✅ | ✅ | ✅ | Pagamento pelo app com reserva da vaga |
| Assets / corpos d’água (ponte TerritoryAsset) | ✅ | ✅ | ✅ | WA-E* — jornada `assets` no BFF/app |
| NaturalAsset ponto (WA-N1) | ✅ | ⏳ | ⏳ | `/natural-assets` só em `Arah.Api` |

Fonte: [FEATURE_MATRIX_API_BFF_APP.md](../FEATURE_MATRIX_API_BFF_APP.md) · [STATUS_FASES.md](../STATUS_FASES.md).

### Plataforma / engenharia

| Bloco | Estado |
|-------|--------|
| Clean Architecture .NET (`Arah.*`) | ✅ |
| BFF por jornadas (Flutter-only) | ✅ |
| CI/CD, GHCR, deploy staging, gate prod | ✅ FASE52 |
| Arah Core (registro, heartbeat, releases, diretório) | ✅ FASE53 |
| Piloto gratuito no GCP (`arah-piloto`) | 🟡 FASE54 — no ar, configuração pendente |
| Quote / receipt / gate comercial / estorno no provedor / repasse / estoque | ✅ FASE55 (provedor real desligado) |
| Travas de dinheiro entre instâncias (Postgres) e sessões no banco | ✅ |
| CD do app: APK, iOS e site web com App Links | ✅ |
| Operação por agentes (Cursor + CI) | ✅ |

### Design app

Ondas **A–I** (APP-DS-01…17): shell, jornadas, checkout PIX, CRUD/foto produtos, saldo vendedor, QR PIX, stubs “Em breve” — **entregues**.

---

## 5. O que já está testado

| Camada | Prática | Estado |
|--------|---------|--------|
| Unitário / integração .NET | `dotnet test` em CI; cobertura alvo **>90%** negócio | ✅ Pipeline verde em main |
| Spec harness | Specs YAML + `spec-harness` / gates | ✅ Ativo (fases S0+) |
| Agents gates | QA / Security nos PRs | ✅ |
| Flutter / Wiki / Portal | Jobs CI dedicados | ✅ (lint wiki/portal: usar `npm test` + type-check) |
| Teste de fumaça do piloto | Health, login social protegido, cadastro, foto e exclusão de conta | ✅ `arah-piloto` |
| Jornadas do app em tela | Playwright com BFF simulado (`journey-screens.yml`) | ✅ Telas de cada entrega revisadas |
| Pagamentos reais (Asaas sandbox) | Cobrança, webhook, estorno | ⬜ Aguarda as chaves no deploy |
| E2E produção / multi-instância | FASE58 | ⏳ Não iniciado |

**Leitura executiva**: o *produto lógico* está coberto por testes automatizados e revisão. Os fluxos completos **ainda não foram testados ao vivo**: o piloto em ambiente real depende de configuração humana, não de código.

---

## 6. O que falta em geral

### Bloqueadores de go-live (P0)

| Item | Dono | Doc |
|------|------|-----|
| Pagamentos: chave e webhook do Asaas no deploy; subcontas de quem recebe | Humano ops | [PAGAMENTOS_PROVEDOR.md](./PAGAMENTOS_PROVEDOR.md) |
| Push: projeto Firebase, apps e conta de serviço | Humano ops | [PUSH_FIREBASE.md](./PUSH_FIREBASE.md) |
| Mídia em nuvem, `BaseUrl`, domínio e App Links | Humano ops | [PILOT_STAGING_CONFIG_TODO.md](./PILOT_STAGING_CONFIG_TODO.md) · [APP_LINKS.md](./APP_LINKS.md) |
| Teste ao vivo dos fluxos completos (mercado, funções da comunidade, bem-estar) | Produto | [STATUS_FASES.md](../STATUS_FASES.md) |
| Backup agendado em ambiente real | Ops | FASE54 / 58 |

### Receita / operação (S1–S2)

| Item | Fase | Lacuna |
|------|------|--------|
| Cobrança real e subcontas | FASE55 | Código pronto; liga com as chaves |
| NFS-e e guarda fiscal | FASE62.b–c | Pendente |
| Transparência pública de taxas | FASE56 | Pendente |
| Cockpit web do implementador | FASE57 | Pendente |
| Ciclo deploy/backup/rollback multi-instância | FASE58 | Pendente |
| Federação entre territórios | FASE59 | Pendente |
| App papel implementador | FASE60 | Pendente |
| Capital territorial | FASE61 | Pendente |

### Produto comunitário (próximas entregas)

Compra coletiva, hospedagem, demandas, trocas, entregas e carteira já estão no app em 1ª entrega. Próximo: pagamento pelo app nessas funções, combinação automática de trocas, rotas de entrega e compra da moeda com reais.

### Trilhas transversais

| Trilha | Feito | Falta |
|--------|-------|-------|
| Corpos d’água | WA-E1…E4; WA-N1 ponto (API-only) | BFF/Flutter para NaturalAsset; 24.0b LineString; sensibilidade AC-WA-3…5 |
| Inteligência Territorial | Specs/issues TI-0…7 abertas | Execução TI-0 → MVP TI-1…3 |
| Design web | Parte DSG | DSG-04 espaçamento, DSG-06 glass, DSG-07 syntax WCAG |
| DoD retrofit | Parcial | DOD-05…08, DOD-10 |

---

## 7. Instâncias — o que são e por que importam

### Analogia

Pense no Arah como uma **rede de “cidades digitais”**:

- Cada **instância** é o *servidor / stack* que hospeda um ou mais territórios (API, banco, mídia, workers).
- O **Arah Core** é o *cartório / torre de controle*: sabe quais instâncias existem, se estão saudáveis, qual versão rodam — **sem guardar** o feed, o chat ou os dados sociais do território.

```mermaid
flowchart TB
  Core["Arah Core<br/>control plane<br/>registro · releases · identidade · telemetria"]
  I1["Instância gerenciada<br/>Piloto / staging<br/>Postgres + API + BFF + storage"]
  I2["Instância gerenciada<br/>Território B futuro"]
  I3["Instância soberana<br/>Implementador opera a infra"]
  T1["Território Sertão…"]
  T2["Território X"]
  T3["Território Y"]
  Core -.->|"heartbeat 30s · directory"| I1
  Core -.-> I2
  Core -.->|"federação opt-in"| I3
  I1 --> T1
  I2 --> T2
  I3 --> T3
```

### Conceitos-chave

| Termo | Significado |
|-------|-------------|
| **Instância** | Deploy completo da plataforma (código + dados) capaz de servir territórios |
| **Território** | Lugar geográfico neutro *dentro* de uma instância — unidade de comunidade |
| **Core** | Control plane global: registro de instâncias, catálogo de releases, identidade federada (`globalUserId`), agregação de health/ledger |
| **Instância gerenciada** | Infra operada pela plataforma Arah (recomendado para o **piloto**) |
| **Instância soberana** | Infra operada pelo implementador local; pode federar-se depois (FASE59) |
| **Piloto** | 1ª instância gerenciada de verdade — scripts em `infrastructure/pilot/` + verify no deploy staging |

### Estado atual das instâncias

| Aspecto | Hoje |
|---------|------|
| Modelo Core + Instance no código | ✅ FASE53 |
| Compose + scripts piloto | ✅ FASE54 código |
| Registro + heartbeat no CI/staging | ✅ quando secrets/JWT ok |
| Várias instâncias em produção | ❌ Ainda não (FASE58) |
| Federação entre territórios | ❌ FASE59 |
| Piloto `arah-piloto` (1 instância) | 🟡 No ar; configuração do deploy pendente |

**Por que isso é estratégico**: sem instância piloto estável não há cobrança real, não há SLA, não há cockpit útil. Multi-instância permite *muitos territórios* e *soberania de dados* sem um monólito global de conteúdo.

Detalhe: [FASE53](../backlog-api/FASE53.md) · [FASE54](../backlog-api/FASE54.md) · [FASE58](../backlog-api/FASE58.md) · [Anexo instâncias](../handoff/arquitetura-c4/Anexo%20Handoff%20-%20Operacao%20Instancias%20e%20Federacao.dc.html).

---

## 8. Próximas funcionalidades (pipeline)

### Imediato (próximo ciclo humano)

1. **Ops**: completar [PILOT_STAGING_CONFIG_TODO](./PILOT_STAGING_CONFIG_TODO.md) (Asaas, Firebase, mídia, domínio) e fechar **FASE54**.
2. **Produto**: testar ao vivo, no piloto, os fluxos de mercado, funções da comunidade e bem-estar.
3. **Eng**: FASE62.b–c (NFS-e e guarda fiscal) e próximas entregas das funções da comunidade.

### Curto prazo (S1)

| Entrega | Fase |
|---------|------|
| Transparência de taxas | FASE56 |
| Cockpit implementador (web) | FASE57 |

### Paralelo recomendado (squad distinto)

| Entrega | ID |
|---------|-----|
| Contratos + fixtures World Monitor | TI-0 |
| MVP sinais → inbox → publicação | TI-1…TI-3 |
| Curso d’água (LineString) | FASE24.0b |
| Gaps design web | DSG-04/06/07 |

### Médio prazo (S2–S4)

Operação multi-instância → federação → app implementador → capital territorial (**FASE58–61**).

---

## 9. Canvas visual (Business Model + Delivery)

### Proposta de valor

```text
Moradores          → pertencimento, informação, cuidado coletivo no território
Comércios locais   → loja digital com taxa transparente (não paywall comunitário)
Implementadores    → operação, receita compartilhada, autonomia
Plataforma         → split + planos comerciais (open-core)
```

### Motor de receita (open-core)

| Fonte | Quem paga | Status |
|-------|-----------|--------|
| Plano Loja / Pro | Comércio | ✅ Gate v0 |
| Taxa por transação + split | Embutida no checkout | ✅ Quote/receipt/refund v0 |
| Consumo medido (IA, mídia…) | Comércio / uso avançado | ⏳ |
| Patrocínio / doação / capital | Futuro | ⏳ FASE61 |

### Riscos executivos

| Risco | Mitigação |
|-------|-----------|
| Piloto sem configuração → “código pronto, ar não” | Checklist FASE54 e manual prático com dono humano |
| Funções da comunidade sem teste ao vivo | Teste guiado no piloto antes de abrir para mais territórios |
| Core como SPOF | Instância autônoma se Core cair (desenho FASE54/58) |
| IA / sinais sem governança | TI: revisão humana obrigatória |

---

## 10. Indicadores rápidos (snapshot 2026-12-05)

| Indicador | Valor |
|-----------|-------|
| Fases 1–16 | ✅ Completas |
| Funções da comunidade (17–22) | 🔄 1ª entrega no app |
| Bem-estar (51) | ✅ Entregue |
| Fases sustentação 52–53 | ✅ Completas |
| FASE54 | 🟡 Piloto no ar · configuração do deploy pendente |
| FASE55 | 🟡 Mercado, estorno, repasses e gestão financeira prontos; provedor real desligado |
| FASE62 | 🟡 62.0 e 62.a ✅ · 62.b–c pendentes |
| Alinhamento API↔BFF↔App | ✅ |
| Go-live produção | ❌ Depende da configuração FASE54 e do teste ao vivo |

---

## 11. Onde aprofundar

| Pergunta | Documento |
|----------|-----------|
| Operabilidade por nível | [PLATFORM_STATE.md](./PLATFORM_STATE.md) |
| Status de cada fase | [STATUS_FASES.md](../STATUS_FASES.md) |
| Fila machine-readable | [PHASE_QUEUE.yaml](../_meta/PHASE_QUEUE.yaml) |
| O que o app usa | [FEATURE_MATRIX…](../FEATURE_MATRIX_API_BFF_APP.md) |
| Monetização | [FASE55](../backlog-api/FASE55.md) · [Adendo](../handoff/arquitetura-c4/Adendo%20de%20Monetizacao%20-%20Handoff%20Arah.dc.html) |
| TI / World Monitor | [REALINHAMENTO_INTELIGENCIA_TERRITORIAL.md](../backlog-api/REALINHAMENTO_INTELIGENCIA_TERRITORIAL.md) |
| DoD / qualidade | [DEFINITION_OF_DONE.md](../governance/DEFINITION_OF_DONE.md) |

---

### Changelog deste canvas

- **1.1** (2026-12-05): funções da comunidade em 1ª entrega, bem-estar, mercado com estorno e repasse seguros, gestão financeira, piloto no GCP; bloqueadores passam a ser configuração do deploy e teste ao vivo.
- **1.0** (2026-08-15): primeira versão executiva — estado do produto, testes, lacunas, instâncias, estratégia e pipeline.
