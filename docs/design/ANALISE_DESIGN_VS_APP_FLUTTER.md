# Análise profunda: Design especificado × App Flutter implementado

**Data**: 2026-07-15  
**Autor**: Agente cloud (análise pré-alinhamento)  
**Escopo**: `design-system/` (fonte canônica de UI) × `frontend/arah.app/` (implementação)  
**Status**: 🚧 Alinhamento avançado (Onda I 2026-08-08)  
**Próximo passo**: mídia rica no feed (multi-imagem); histórico de transações do vendedor

---

## Veredito

O app Flutter está **funcionalmente avançado** (API ↔ BFF ↔ jornadas wired), mas **visual e estruturalmente distante** do design-system premium (`design-system/ui_kits/app/` + `handoff/Especificacao-Arah.html`).

| Dimensão | Design (canônico) | App Flutter | Gap |
|----------|-------------------|-------------|-----|
| Informação arquitetura (IA) | Feed · Explorar · Publicar · **Serviços** · Perfil | Feed · Explorar · Publicar · **Notificações** · Perfil | 🔴 estrutural |
| Chrome (top bar) | Território + Mensagens + Notificações | Parcial (`TerritoryIndicatorBar` no feed; sem chrome global) | 🔴 |
| Hub Serviços | Diretório por categoria + “Em breve” | ❌ inexistente | 🔴 |
| Sistema visual | Floresta premium (`#A6D6B9` / `#0B0C0A`) + Sora/Geist | Teal portal (`#4DD4A8` / `#0A0E12`) + Inter | 🔴 |
| Componentes | JourneyShell, RoleBadge, PixPay, cards hairline | Material 3 genérico na maioria das telas | 🟠 |
| Telas núcleo | 17 desenhadas em alta fidelidade | ~23 screens, ~4 com UX “desenhada” | 🟠 |
| Backlog pré-visualizado | 16 telas “Em breve” no hub | Só Assinaturas existe (fora do hub) | 🟡 esperado |
| Docs Flutter `24`–`26` | IAs e tipografia conflitantes | Código segue outra IA ainda | 🟠 fontes múltiplas |

**Conclusão:** alinhar código ao design exige **primeiro** declarar fonte canônica única (UI kit + handoff) e **depois** refatorar IA + chrome + tokens + componentes — não só “polir cards”.

---

## 1. Fontes de verdade (e conflitos)

### 1.1 Hierarquia recomendada (esta análise)

> **APP-DS-01 — Decidido / Accepted (2026-07-21):** fonte canônica formalizada em [ADR-021](../architecture/adrs/ADR-021-design-system-app-canonic.md). Bottom-nav: Feed · Explorar · Publicar · Serviços · Perfil; TopBar: território + Mensagens + Notificações. Guidelines `26` / nav em `24` / wireframe v2 = legado.

| Prioridade | Artefato | Por quê |
|------------|----------|---------|
| **P0 canônico** | `design-system/handoff/Especificacao-Arah.html` | Catálogo 33 telas, nav, jornadas, gaps, DoD frontend |
| **P0 visual** | `design-system/ui_kits/app/` + `colors_and_type.css` (`--premium-*`) | Protótipo interativo high-fidelity |
| **P1 código atual** | `frontend/arah.app/lib/core/theme/app_design_tokens.dart` | Tokens reais em produção; divergem do premium |
| **P2 histórico** | `docs/frontend/flutter/24_*.md`, `25_*.md`, `26_*.md`, `design/app_wireframe_v2.pdf` | Úteis como contexto; **não** usar como alvo sem reconciliar |

### 1.2 Conflitos documentais já existentes

| Tema | Handoff / UI kit | Guidelines `26` | App real |
|------|------------------|-----------------|----------|
| Bottom-nav 4ª aba | **Serviços** | Mapa · Eventos · Alertas | **Notificações** |
| Tipografia | Sora + Geist | Inter | Inter (Google Fonts) |
| Tema default | Dark floresta | Light-first documentado | Dark |
| Primária app | Copa `#81C784` / premium `#A6D6B9` | Verde floresta clássico | Teal `#4DD4A8` (portal) |

> A auditoria `AUDITORIA_DESIGN.md` nota o Flutter como **A-** em tokens — isso mede **disciplina de tokenização**, não fidelidade ao UI kit premium. Esta análise cobre o segundo eixo.

---

## 2. Arquitetura de navegação

### 2.1 Spec (handoff §03)

```
Stages: Login → Onboarding → MainShell
Tabs:   Feed · Explorar · Publicar↑ · Serviços · Perfil
Top:    Território ativo | Mensagens | Notificações (badge)
Stack:  overlays push/pop (mapa, post, chat, ferramentas)
Modal:  Jornadas multi-passo (progresso → revisão → sucesso)
```

Regras: trocar aba limpa overlays; trocar território → Feed; ferramentas do território em Explorar; itens da pessoa no Perfil.

### 2.2 Implementado

```
Stages: Login → Onboarding → MainShell   ✅
Tabs:   Feed · Explorar · Publicar · Notificações · Perfil   ❌ (4ª aba)
Top:    TerritoryIndicatorBar só em Feed/Explore parcial; sem Mensagens/Notif globais   ❌
Stack:  go_router push para mapa/eventos/chat/etc.   🟡 (funciona, sem chrome unificado)
Modal:  bottom sheets / forms; sem JourneyShell   ❌
```

Evidência: `frontend/arah.app/lib/features/home/presentation/screens/main_shell_screen.dart` (comentário ainda cita “Instagram” + “Notifications placeholder”).

### 2.3 Impacto

- Notificações e Mensagens competem com o hub de produto (Serviços).
- Explorar vira “barra de ícones + seletor”, não “ferramentas do território”.
- Perfil vira dump de `ListTile`s de rotas secundárias (settings sheet), em vez de grade de ferramentas + papel.

---

## 3. Design system visual

### 3.1 Paleta

| Token | Premium UI kit | Flutter `AppDesignTokens` |
|-------|----------------|---------------------------|
| Fundo | `#0B0C0A` | `#0A0E12` (azul-noite) |
| Card | `#191B17` + hairline `rgba(255,255,255,0.07)` | `#141A21` |
| Acento | `#A6D6B9` / `#81C784` (copa) | `#4DD4A8` (teal portal) |
| Alerta | `#E8A06A` | `#F5C842` (warning genérico) |
| Evento | `#86AEEA` | `#7DD3FF` (link) |
| Água / saúde | `#6FC5D6` | — |

Leitura: o app herdou a paleta do **portal web Araponga** (teal/cyan), não a **copa floresta** do UI kit. Mesmo com tokens centralizados, a identidade percebida diverge.

### 3.2 Tipografia

| Spec premium | App |
|--------------|-----|
| Sora display + Geist corpo | Inter via `google_fonts` em `app_theme.dart` |

### 3.3 Componentes

| Componente UI kit | No Flutter |
|-------------------|------------|
| `TopBar` / `BottomNav` (Publicar elevada + glow) | `NavigationBar` Material padrão |
| `Card` hairline 18–20px | `Card` Material / poucos `ArahGlassCard` |
| `RoleBadge` / Avatar com selo morador | Ausente |
| `JourneyShell` / `SuccessView` / `PixPay` | Ausente |
| `Btn` / `Chip` / `SegTab` / `PillSelect` | Mistura Material |
| Banner-convite (visitante) | Ausente no feed |

Uso real de componentes “marca”: concentrado em **Login**, **Feed card**, **Mapa (sheet)**. Demais telas = `ListTile` + `AlertDialog`.

### 3.4 Motion

Spec: 150/250ms, `cubic-bezier(0.16,1,0.3,1)`, press `scale(0.975)`, sem bounce.  
App: `arah_motion.dart` existe; adoção nas features é baixa.

---

## 4. Matriz tela a tela (núcleo — 17 telas)

Legenda de fidelidade visual/UX (não de “API existe”):

- **A** — próximo do UI kit  
- **B** — estrutura ok, visual Material genérico  
- **C** — funcional mínimo / API wrapper  
- **D** — ausente ou IA errada  

| Tela (spec) | Flutter | API/BFF | Fidelidade | Notas |
|-------------|---------|---------|------------|-------|
| Login | `login_screen.dart` | ✅ | **B+** | Melhor tela “marca” (brand + glass); sem atmosfera premium Sora/Geist |
| Onboarding | `onboarding_screen.dart` | ✅ | **B** | Fluxo rico (geo, busca, propor território); mapa **inset** em Card; fora de `ArahScaffold` |
| Feed | `feed_screen.dart` | ✅ | **B** | Cards tipados + skeleton; falta banner visitante, selo papel, fotos hero, chrome top |
| Detalhe post | `post_detail_screen.dart` | ✅ | **A−** | Card do post, conversa na tela e campo de comentar fixo (UX onda 3) |
| Publicar | `create_post_screen.dart` | ✅ | **B−** | Form; tipos só General/Alert (spec Tip/Event no card) |
| Explorar | `explore_screen.dart` | ✅ | **A−** | Mapa do território, ferramentas em grade e troca de território (UX onda 2) |
| Mapa | `map_screen.dart` | ✅ | **A−** | Mapa escuro do `MapCanvas`, pins em gota, legenda, localizar em vidro |
| Eventos | `events_screen.dart` + create | ✅ | **B−** | Lista/FAB; cards sem composição de calendário do kit |
| Mensagens | `chat_*_screen.dart` | ✅ | **B+** | Balões eu/outro e campo de escrita do kit (UX onda 3) |
| Notificações | `notifications_screen.dart` | ✅ | **B+** | Cards do kit com lido/não lido (UX onda 1) |
| Perfil | `profile_screen.dart` | ✅ | **A−** | Avatar com selo, estatísticas, Minha conta em grade, interesses (UX onda 2) |
| Configurações | `settings_screen.dart` | ✅ | **A−** | Tela dedicada em grupos (UX onda 3) |
| Mercado | `marketplace_screen.dart` | ✅ | **A−** | Grade de produtos, seletor em blocos, sacola fixa e checkout PIX; compra coletiva depende do backend (F17) |
| Minha loja | tab no marketplace | ✅ | **B+** | Convite e painel do `StoreScreen` (saldo, pagamento, produtos); vendas do mês/pedidos e formas de pagamento dependem do backend |
| Eleições & votação | `governance_screen.dart` | ✅ | **A−** | Visual do `ElectionsScreen` (opções, resultado nas opções, aviso para visitante); candidatos com avatar e proposta dependem do backend |
| Gestão / curadoria | `moderation_screen.dart` | ✅ | **B+** | Cabeçalho do curador, números, fila com aprovar/recusar e atalho de votação do `ManageScreen` |
| **Serviços (hub)** | `services_hub_screen.dart` | ✅ | **A−** | Serviços em grade com situação e fase (UX onda 2) |

### 4.1 Telas Flutter extras (fora do catálogo handoff)

Úteis, mas reforçam a IA “lista de APIs”: Membership, Connections, Assets, Alerts, Subscriptions (esta última no handoff como backlog F15, porém já wired no app).

---

## 5. Matriz backlog (16 telas “Em breve” no UI kit)

| Tela | Fase | No app | Tratamento esperado no alinhamento |
|------|------|--------|-------------------------------------|
| Compra coletiva | F17 | ❌ | Entry no hub Serviços + selo Em breve |
| Hospedagem | F18 | ❌ | idem |
| Demandas & ofertas | F19 | ❌ | idem |
| Trocas | F20 | ❌ | idem |
| Entregas | F21 | ❌ | idem |
| Carteira Aratá | F22 | ❌ | idem |
| Babás / Bem-estar | E10 | ❌ | idem |
| Aluguéis | F46 | ❌ | idem |
| Hub digital | F26 | ❌ | idem |
| Assinaturas | F15 | ✅ tela | Mover descoberta para hub; alinhar UX |
| Saúde território | F24 | ❌ | Em breve |
| Métricas | F25 | ❌ | Em breve |
| Banco sementes | F48 | ❌ | Em breve |
| Aprendizado | F45 | ❌ | Em breve |
| Assistente IA | F27 | ❌ | Em breve |
| Conquistas | F42 | ❌ | Em breve |

O UI kit já resolve descoberta de roadmap **sem implementar backend**. O app atual esconde o futuro e espalha o presente.

---

## 6. Jornadas (spec × profundidade no cliente)

| Jornada handoff | Estado no Flutter |
|-----------------|-------------------|
| Entrada & onboarding | ✅ fluxo completo (com busca sem GPS) |
| Confirmar residência (GPS + comprovante + pending) | 🟡 botões em Membership; **sem** upload/pending/journey |
| Feed / publicar / comentar | ✅ básico; gaps mídia rica / report |
| Eventos | ✅ listar/criar/participar |
| Mercado & checkout PIX | ✅ jornada PIX + QR scannable (`ArahPixPay`) |
| Minha loja / payout | 🟡 CRUD + foto + saldo read-only; saque manual / histórico fino pendente |
| Governança | ✅ |
| Curadoria | 🟡 API lista; UX rasa |
| Jornadas multi-passo (reserva, babá, carteira…) | ❌ framework inexistente |

Padrão de permissão da spec — **banner-convite** em vez de esconder — quase não aparece.

---

## 7. Gaps priorizados (IDs novos — eixo app↔design)

Complementam `DSG-*` da `AUDITORIA_DESIGN.md` (tokens/web). Estes focam **fidelidade de produto mobile**.

| ID | Gap | Severidade | Dependência |
|----|-----|------------|-------------|
| **APP-DS-01** | Declarar fonte canônica (UI kit + handoff) e marcar `26_FLUTTER_DESIGN_GUIDELINES` / wireframe v2 como legado | ✅ Accepted ([ADR-021](../architecture/adrs/ADR-021-design-system-app-canonic.md)) | — |
| **APP-DS-02** | Trocar 4ª aba Notificações → **Serviços**; Notif/Mensagens na TopBar | ✅ | APP-DS-01 |
| **APP-DS-03** | Implementar **TopBar** território-primeiro global no MainShell | ✅ | APP-DS-02 |
| **APP-DS-04** | Hub **Serviços** (categorias + live/soon) | ✅ | APP-DS-02 |
| **APP-DS-05** | Migrar tokens Flutter canônicos → paleta **premium floresta** (ou dual-theme documentado) | ✅ | APP-DS-01 |
| **APP-DS-06** | Tipografia Sora + Geist no Flutter (ou subset aprovado) | ✅ | APP-DS-05 |
| **APP-DS-07** | Biblioteca de componentes: Card hairline, RoleBadge, Btn, JourneyShell | ✅ RoleBadge + ArahButton + JourneyShell | APP-DS-05 |
| **APP-DS-08** | Redesign Explorar (ferramentas do território, não só ícones) | ✅ chips de ferramentas + seletor | APP-DS-03 |
| **APP-DS-09** | Redesign Perfil (papel, stats, grade) + banner visitante no Feed | ✅ stats row + RoleBadge + grade + banner | APP-DS-07 |
| **APP-DS-10** | Mercado / Minha loja / Chat / Moderação: sair do padrão ListTile | ✅ Mercado/Chat/Moderação em cards | APP-DS-07 |
| **APP-DS-11** | Jornada residência (comprovante + pending) alinhada ao handoff | ✅ UI + upload media; pending status fino ainda depende do BFF | backend gaps |
| **APP-DS-12** | Estados loading/empty/error + motion 150/250 em todas as telas | ✅ empty/error centrados; motion (curve/press/page fade/JourneyShell) global | APP-DS-07 |
| **APP-DS-13** | Assinar gate visual (golden/screenshot ou checklist) no CI para regressão de IA | ✅ `design-ia-gate-check.ps1` no `run-gates` | APP-DS-02 |
| **APP-DS-14** | Checkout PIX + polish Mercado/Minha loja + hub Serviços (tiles Em breve) | ✅ jornada 4 passos + payments/enable + ArahCard no hub | APP-DS-07 / backend pay |
| **APP-DS-15** | CRUD produtos na loja + QR PIX + stub JourneyShell Em breve | ✅ `/add-product-journey`, `ArahPixPay`, `/coming-soon` | APP-DS-14 / items API |
| **APP-DS-16** | Foto do produto (upload + thumbnail Minha loja + clear no PATCH) | ✅ `mediaIds` create/update; lista com thumb | APP-DS-15 / media API |
| **APP-DS-17** | Saldo vendedor na Minha loja (BFF allowlist + card pendente/pronto/pago) | ✅ `seller-balance/me`; 404 → zero | APP-DS-14 / FASE7 API |

---

## 8. Plano de alinhamento sugerido (após aprovação)

Não estimar calendário — só ordem técnica e risco.

### Onda A — Fundação (baixo risco de feature, alto impacto de marca)

1. APP-DS-01 decisão canônica + ADR curto em `docs/architecture/adrs/`  
2. APP-DS-05 tokens premium no `AppDesignTokens` (manter aliases se preciso)  
3. APP-DS-06 fontes  
4. APP-DS-07 componentes base

### Onda B — IA (quebra controlada de navegação)

1. APP-DS-02 / 03 / 04 — shell + top bar + hub Serviços  
2. Mover rotas secundárias (mapa, eventos, mercado, governança…) para Explorar/Serviços conforme spec  
3. Deep-links e l10n atualizados

### Onda C — Telas núcleo high-fidelity

Login → Onboarding → Feed → Mapa → Publicar → Perfil → Eventos → Mercado (nessa ordem de exposição)

### Onda D — Profundidade de jornadas

Residência, checkout PIX, curadoria, JourneyShell para fluxos futuros (Em breve pode ser só UI)

---

## 9. O que já é útil para testar (sem esperar o alinhamento)

Independente do gap visual, o app **já permite validar produto**:

- Auth, onboarding (geo + busca), feed, mapa, eventos, governança, membership básico, marketplace stub, chat, alertas, assinaturas, moderação API.

Use `.\scripts\run-local-stack.ps1` + `flutter run` com `BFF_BASE_URL`.  
Referência funcional: `docs/FEATURE_MATRIX_API_BFF_APP.md` e `docs/STABLE_RELEASE_APP_ONBOARDING.md`.

O desalinhamento é de **interface e IA**, não de “app vazio”.

---

## 10. Como validar o design-system localmente

```bash
# Protótipo premium (canônico visual)
open design-system/ui_kits/app/index.html

# Spec imprimível
open design-system/handoff/Especificacao-Arah.html
```

Comparar lado a lado com o Flutter: bottom-nav, top bar, feed card, hub Serviços, tipografia.

---

## 11. Referências

| Artefato | Path |
|----------|------|
| Spec handoff | `design-system/handoff/Especificacao-Arah.html` |
| UI kit | `design-system/ui_kits/app/` |
| Tokens DS | `design-system/colors_and_type.css` |
| DS README | `design-system/README.md` |
| App shell | `frontend/arah.app/lib/features/home/presentation/screens/main_shell_screen.dart` |
| Tokens app | `frontend/arah.app/lib/core/theme/app_design_tokens.dart` |
| Matriz funcional | `docs/FEATURE_MATRIX_API_BFF_APP.md` |
| Auditoria tokens/web | `docs/design/AUDITORIA_DESIGN.md` |
| Guidelines Flutter (legado a reconciliar) | `docs/frontend/flutter/26_FLUTTER_DESIGN_GUIDELINES.md` |

---

### Changelog deste documento

- **1.8** (2026-08-08): Onda I — APP-DS-17 saldo vendedor (BFF + card Minha loja).
- **1.7** (2026-08-08): Onda H — APP-DS-16 foto do produto (upload, thumb Minha loja, clear mediaIds).
- **1.6** (2026-08-05): Onda G — APP-DS-15 CRUD produtos, QR PIX, ComingSoon JourneyShell.
- **1.5** (2026-08-05): Onda F — APP-DS-14 checkout PIX journey, Minha loja payments toggle, hub Serviços ArahCard.
- **1.4** (2026-08-05): Onda E — APP-DS-12 motion global; stats BFF no perfil.
- **1.3** (2026-07-23): Onda D — Moderação cards, ProfileStats, comprovante upload, ArahErrorState, design-ia-gate-check.
- **1.2** (2026-07-21): Onda C — JourneyShell, jornada residência v0, Mercado cards, Chat bolhas, Explorar chips, shell sem Scaffold aninhado.
- **1.1** (2026-07-21): Onda A+B — ADR-021, tokens/fonts, shell Serviços+TopBar, hub, banner visitante; APP-DS-01..06 ✅.
- **1.0** (2026-07-15): primeira análise profunda design×app; IDs APP-DS-01..13; ondas A–D.
