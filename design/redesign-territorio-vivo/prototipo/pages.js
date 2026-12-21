// Páginas: fluxo demonstrativo, avaliação e diagnóstico.
window.PAGES = (() => {
  const $ = (s) => document.querySelector(s);
  const ms = (n, c = '') => `<span class="ms ${c}" aria-hidden="true">${n}</span>`;
  const cap = (n) => `<img src="captures/${n}.jpg" alt="Captura do app atual" style="width:100%;display:block">`;

  // ---------- Fluxo Rio do Peixe ----------
  const STEPS = [
    ['Abre o Ará', { s: 'feed' }, '01-feed', 'Abre no feed de Socorro.', 'O feed abre com o rio no topo.'],
    ['Descobre a publicação sobre o Rio do Peixe', { s: 'feed', scroll: 'Rio do Peixe mais turvo' }, '01-feed', 'Aparece como post Geral; nada diz que é uma observação ambiental nem onde fica.', 'O cartão diz que é uma observação, onde fica, quantos confirmaram e a que projeto se liga.'],
    ['Acessa a observação ambiental', { s: 'post', id: 'obs1' }, '17-detalhe-post', 'O detalhe tem o post e os comentários. Sem local no mapa e sem ligação com projeto.', 'O detalhe mostra a trilha: observação → projeto → mutirão → conhecimento.'],
    ['Descobre o projeto de regeneração', { s: 'projeto' }, '02-feed-rolado', '<span class="lim">Não existe Projeto.</span> A pessoa só acha o mutirão se rolar o feed até o post fixado (um Alerta).', 'Um toque leva ao projeto, com objetivo, progresso e quem participa.'],
    ['Conhece as necessidades', { s: 'projeto', scroll: 'Do que o projeto precisa' }, '09-eventos', '<span class="lim">Necessidades não existem.</span> A lista de materiais fica no texto; Eventos mostra só data e local.', 'Cada necessidade mostra quanto falta e tem “Oferecer”.'],
    ['Oferece ferramentas, mudas ou tempo', { s: 'projeto', scroll: 'Do que o projeto precisa', sheet: 'offer', sel: { tools: true, presence: true } }, '14-demandas', '<span class="lim">Sem ligação com o projeto.</span> Teria que criar uma Oferta em Demandas (só moradores) ou mandar mensagem.', 'Escolhe o que oferece e assume o compromisso; quem organiza é avisado.'],
    ['Confirma participação no mutirão', { s: 'projeto', scroll: 'Próximo encontro', commits: { tools: 'Levar 2 enxadas e 1 cavadeira', presence: 'Estar no mutirão de sábado' } }, '09-eventos', 'Existe: “Participar” no evento. É o único passo do fluxo que o app já cobre.', 'A presença entra junto com o compromisso; o evento mostra “Vou”.'],
    ['Acompanha a evolução do projeto', { s: 'projeto', scroll: 'Etapas', commits: { tools: 'Levar 2 enxadas e 1 cavadeira', presence: 'Estar no mutirão de sábado' }, C: { s: 'territorio', root: true } }, '02-feed-rolado', '<span class="lim">Não há acompanhamento</span>: sem etapas nem evidências; depende de novos posts no feed.', 'Etapas, evidências e o que mudou desde a última visita. Em C, a aba Participação reúne tudo.'],
    ['Vê os resultados no painel de insights', { s: 'insights' }, '06c-servicos-vida', '<span class="lim">Não há painel de insights.</span> Métricas mostra números gerais de 30 dias.', 'A leitura “1.150 mudas plantadas” traz fonte, método e o caminho para as evidências.'],
    ['Consulta o conhecimento produzido', { s: 'memoria' }, '06c-servicos-vida', '<span class="lim">Conhecimento não é registrado.</span> “Aprendizado” está Em breve.', 'O guia escrito pelo projeto fica na memória do território.'],
  ];
  let fi = 0;
  function flow() {
    const el = $('#flowPage');
    el.innerHTML = `<h1>Do rio ao mutirão: o mesmo caminho, hoje e depois</h1><p class="lead">Uma moradora vê o Rio do Peixe turvo, descobre o projeto de mata ciliar, oferece ferramentas, vai ao mutirão e depois vê o resultado. Território no estado maduro.</p>
      <p>Hoje o app cobre 1 dos 10 passos (confirmar presença em evento). Nas alternativas, todos os 10 acontecem sem sair do fluxo; a diferença entre A, B e C é como se chega e quanto o mapa participa.</p>
      <div class="gap24" style="height:20px"></div><div class="fsteps" id="fsteps">${STEPS.map((s, i) => `<button data-i="${i}" class="${i === fi ? 'on' : ''}"><b>${i + 1}</b><span>${s[0]}</span></button>`).join('')}</div><div class="row" style="gap:8px;margin:12px 0 20px"><button class="btn sec2" id="fprev">${ms('arrow_back')}Anterior</button><button class="btn" id="fnext">Próximo${ms('arrow_forward')}</button><span class="meta" id="fpos"></span></div><div class="fphones" id="fphones"></div>`;
    $('#fsteps').addEventListener('click', (e) => { const b = e.target.closest('[data-i]'); if (!b) return; const k = STEPS.findIndex((_, n) => String(n) === b.dataset.i); if (k >= 0) { fi = k; flowStep(); } });
    $('#fprev').onclick = () => { fi = Math.max(0, fi - 1); flowStep(); };
    $('#fnext').onclick = () => { fi = Math.min(STEPS.length - 1, fi + 1); flowStep(); };
    if (!window.__fk) { window.__fk = 1; addEventListener('keydown', (e) => { if ($('#flowPage').hidden || /INPUT|SELECT|TEXTAREA/.test(e.target.tagName)) return; if (e.key === 'ArrowRight') $('#fnext').click(); if (e.key === 'ArrowLeft') $('#fprev').click(); }); }
    flowStep();
  }
  function flowStep() {
    document.querySelectorAll('#fsteps [data-i]').forEach((b) => b.classList.toggle('on', +b.dataset.i === fi));
    const on = document.querySelector('#fsteps .on'); on && on.scrollIntoView({ block: 'nearest', inline: 'center' }); document.querySelector('#fpos').textContent = `Passo ${fi + 1} de ${STEPS.length} · use as setas do teclado`;
    const [title, cfg, before, lim, after] = STEPS[fi];
    const box = $('#fphones'); box.innerHTML = '';
    ['antes', 'A', 'B', 'C'].forEach((v) => {
      const col = document.createElement('div'); col.className = 'col';
      col.innerHTML = `<div class="colhd">${{ antes: 'Antes', A: 'A · Conservadora', B: 'B · Equilibrada', C: 'C · Transformadora' }[v]}</div>`;
      if (v === 'antes') {
        col.innerHTML += `<div class="phone"><div class="scr cap"><div class="capimgs">${cap(before)}</div></div></div><p class="fcap"><b>Passo ${fi + 1}.</b> ${lim}</p>`;
      } else {
        const ph = new APP.Phone(v); ph.sc = 2; ph.ui = 'normal';
        const c = { ...cfg, ...(cfg[v] || {}) };
        if (c.root || ['feed', 'territorio'].includes(c.s)) ph.stack = [{ s: c.s, p: {} }];
        else ph.stack = [{ s: v === 'C' ? 'explorar' : 'territorio', p: {} }, { s: c.s, p: { id: c.id } }];
        if (c.commits) { ph.st.commits = { ...c.commits }; ph.st.joined = true; }
        if (c.sheet) { ph.sheet = c.sheet; ph.st.offerSel = c.sel; }
        col.appendChild(ph.el); ph.render();
        if (c.scroll) requestAnimationFrame(() => { const view = ph.el.querySelector('.view'); const hit = [...ph.el.querySelectorAll('h2,h3')].find((h) => h.textContent.includes(c.scroll)); if (view && hit) view.scrollTop = hit.getBoundingClientRect().top - view.getBoundingClientRect().top - 60; });
        const p = document.createElement('p'); p.className = 'fcap'; p.innerHTML = `<b>Passo ${fi + 1}.</b> ${after}`; col.appendChild(p);
      }
      box.appendChild(col);
    });
  }

  // ---------- Avaliação ----------
  const CRIT = [
    ['Familiaridade para novos usuários', 3, 4, 5, 3],
    ['Facilidade de navegação', 3, 4, 4, 3],
    ['Descoberta de funcionalidades', 2, 3, 4, 4],
    ['Hierarquia visual', 2, 3, 5, 4],
    ['Carga cognitiva (5 = mais leve)', 3, 4, 4, 2],
    ['Interações para o fluxo Rio do Peixe (5 = menos)', 1, 4, 5, 4],
    ['Acessibilidade', 3, 4, 4, 3],
    ['Coerência com o propósito do Ará', 2, 3, 5, 5],
    ['Escalabilidade da arquitetura de informação', 2, 4, 5, 4],
    ['Consistência com o design system', 5, 5, 4, 3],
    ['Complexidade de implementação (5 = mais simples)', 5, 4, 3, 1],
    ['Capacidade de promover cooperação real', 1, 3, 4, 5],
  ];
  function evalPage() {
    const sum = [1, 2, 3, 4].map((k) => CRIT.reduce((a, r) => a + r[k], 0));
    const cell = (n) => `<td><span class="score s${n}">${n}</span></td>`;
    $('#evalPage').innerHTML = `<h1>Recomendação: Alternativa B, construída em ondas que começam por A</h1>
      <p class="lead">B dá ao Ará a cara de rede social que as pessoas já sabem usar e põe a cooperação no centro, sem pedir uma nova forma de navegar. C é a direção de longo prazo para o mapa, mas é cara e arriscada como primeira mudança.</p>
      <p>As notas abaixo são <b>avaliação heurística</b> (Nielsen, carga cognitiva, contagem de toques no protótipo) feita pelo time de design. <b>Não há teste com usuários</b> ainda; cada nota é uma hipótese a validar.</p>
      <h2>Notas por critério (1 a 5)</h2><div class="scroll"><table><thead><tr><th>Critério</th><th>Antes</th><th>A</th><th>B</th><th>C</th></tr></thead><tbody>${CRIT.map((r) => `<tr><td>${r[0]}</td>${cell(r[1])}${cell(r[2])}${cell(r[3])}${cell(r[4])}</tr>`).join('')}<tr><td><b>Total (60)</b></td>${sum.map((s) => `<td><b>${s}</b></td>`).join('')}</tr></tbody></table></div>
      <p class="meta" style="margin-top:8px">Fluxo Rio do Peixe, contado no protótipo: Antes não completa (1 de 10 passos); A ≈ 9 toques; B ≈ 7; C ≈ 8 (o mapa acrescenta um passo para quem não começa por ele).</p>
      <h2>As três alternativas</h2><div class="scroll"><table><thead><tr><th></th><th>A · Conservadora</th><th>B · Equilibrada</th><th>C · Transformadora</th></tr></thead><tbody>
      <tr><td>Ideia</td><td>Mesmas 5 abas e o mesmo visual. Serviços vira “Território” organizado por intenção; o feed ganha cartões contextuais.</td><td>Feed visual e editorial, criação por intenção, “Meu Território” como capa viva da comunidade, Projetos e Insights como destinos.</td><td>O território é um mapa vivo com lentes. A 4ª aba vira “Participação” (compromissos e acompanhamento).</td></tr>
      <tr><td>Benefícios</td><td>Menor risco; reaproveita quase tudo; reduz a monotonia do hub.</td><td>Familiar para quem usa Instagram; hierarquia clara; integra domínios pelo feed sem esconder o diretório.</td><td>A mais fiel ao propósito territorial; ótima para cooperação local e leitura espacial.</td></tr>
      <tr><td>Limitações</td><td>Ainda parece um catálogo; insights e projetos ficam num nível abaixo.</td><td>Exige o agregado Projeto e o serviço de Insights; editorial pede curadoria de conteúdo.</td><td>Mapa como tela principal pesa em aparelhos simples e redes lentas; menos familiar.</td></tr>
      <tr><td>Risco de adoção</td><td>Baixo.</td><td>Baixo a médio (rótulos novos: “Criar”, “Meu Território”).</td><td>Alto: muda o modelo mental e a aba Explorar.</td></tr>
      <tr><td>Complexidade</td><td>Baixa: shell, hub e cartões.</td><td>Média: + Projetos, Insights, criação unificada.</td><td>Alta: + renderização de mapa pesada, lentes, sincronização mapa↔lista, acessibilidade do mapa.</td></tr>
      </tbody></table></div>
      <h2>Estratégia preliminar de implementação incremental</h2><ol>
      <li><b>Onda 1 — fundação (A).</b> <code>FeedPostCard</code> evoluído com slot de domínio e registro de variantes por tipo de entidade; cartões de Evento, Oferta/Demanda, Compra coletiva e Votação no feed (as entidades já existem). Renomear a 4ª aba e reorganizar o hub por intenções, com o diretório pesquisável no fim.</li>
      <li><b>Onda 2 — criação unificada.</b> Folha de intenção no botão central, roteando para os formulários que já existem (post, evento, demanda/oferta, votação) antes de criar os novos.</li>
      <li><b>Onda 3 — Projetos.</b> Spec do agregado <code>Project</code> (objetivo, etapas, necessidades, participantes, orçamento, evidências) na API → BFF (<code>journeys/projects</code>) → app. Ligações com Event, Demand, Asset e Post.</li>
      <li><b>Onda 4 — Observação e Saúde (F24).</b> Tipo de post “observação” ligado a NaturalAsset, confirmação por moradores e sugestão de projeto.</li>
      <li><b>Onda 5 — Insights.</b> Leituras com fonte e método a partir de Analytics (F25) e da inteligência territorial (TI-3/TI-6), sempre com “Como sabemos”.</li>
      <li><b>Onda 6 — Memória e o mapa como lente (de C).</b> Biblioteca de conhecimento e camadas por intenção no Mapa; avaliar a aba Território-mapa com teste de usabilidade antes de trocar a navegação.</li></ol>
      <p>Cada onda é um PR de UX com <code>Spec-Id: app-ux-handoff</code> (ou spec própria para Projeto/Insights), atrás de flag por território, com as telas da jornada anexadas.</p>
      <h2>Inventário de componentes e correspondência com o design system</h2><div class="scroll"><table><thead><tr><th>Componente</th><th>Base no DS atual</th><th>Situação</th></tr></thead><tbody>
      ${[['Cartão de feed com slot de domínio (16 variantes)', 'FeedPostCard · ArahCard · ArahAvatar · ArahRoleBadge', 'Evoluir: separar cabeçalho, mídia, bloco de domínio e ações'], ['Bloco de domínio: data, enquete, números', 'ArahDateBadge · ArahPollOption · ArahStatCard', 'Existem; compor no slot'], ['Bloco de domínio: progresso, preço, troca', 'ArahCard tone · ArahMetaRow', 'Novo: barra de progresso e “oferece ↔ procura”'], ['Botão de participação com verbo próprio', 'ArahButton (primário/ghost)', 'Existe; padronizar verbos'], ['Folha de intenção (criar)', 'ArahGlassCard · ArahComposer', 'Novo'], ['Hub Território por intenção', 'ArahSectionHeader · ArahGrid · ArahServiceTile', 'Recompor; diretório reaproveita ArahServiceTile'], ['Diretório pesquisável', 'ArahServiceTile · ArahField', 'Evoluir'], ['Oportunidade (precisa de você)', 'ArahListItem · ArahIconTile', 'Evoluir'], ['Insight com “Como sabemos”', 'ArahCard · IntelligenceAlertPanel · ArahNotice', 'Novo (reaproveita o painel de fonte do TI-3)'], ['Projeto: capa, etapas, necessidades, orçamento, evidências', 'ArahCard · ArahChip · ArahListItem · ArahStatCard', 'Novo'], ['Linha do tempo (etapas, memória)', '—', 'Novo'], ['Camadas do mapa por intenção', 'ArahMapCanvas · ArahMapPinMarker · ArahMapGlass', 'Evoluir'], ['Faixa de mapa no cartão (C)', 'ArahMapCanvas · ArahMapVignette', 'Novo'], ['Saberes e contribuições no perfil', 'ArahChip · ArahListItem', 'Novo'], ['Estados: vazio, carregando, erro, sem permissão', 'ArahEmptyState · ArahErrorState · ArahListSkeleton · ArahNotice', 'Existem; aplicar nas telas novas']].map((r) => `<tr><td>${r[0]}</td><td>${r[1]}</td><td>${r[2]}</td></tr>`).join('')}</tbody></table></div>
      <p>Tokens: tudo no protótipo usa <code>--premium-*</code> de <code>design-system/colors_and_type.css</code>, Sora + Geist e Material Symbols Rounded (ADR-021). Novos tons usados: violeta (governança/conhecimento) e rosa (pedidos) — precisam entrar em <code>app.tokens.json</code> e no gerador.</p>`;
  }

  // ---------- Diagnóstico ----------
  function diag() {
    $('#diagPage').innerHTML = `<h1>O Ará já faz muito; a interface ainda mostra isso como um catálogo</h1>
      <p class="lead">A matriz API × BFF × App está alinhada: 32 jornadas no ar. O problema não é falta de função, é como as funções chegam às pessoas.</p>
      <h2>O que observamos nas capturas reais</h2><div style="display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,230px),1fr));gap:16px">${[['01-feed', 'Feed só conhece dois tipos (Geral e Alerta). Evento, oferta, compra coletiva e votação vivem fora dele.'], ['05-servicos', 'Serviços é uma grade de 24 ícones iguais, cada um com “No ar”. O selo repete o que o toque já diria.'], ['06b-servicos-fim', '“Em breve” com o código da fase (E10, F46, F26) ocupa o mesmo peso visual das funções prontas.'], ['03-explorar', 'Explorar repete atalhos que também estão em Serviços (Mapa, Eventos, Alertas, Governança, Mercado).'], ['04-publicar', 'Publicar é um formulário único; não há como dizer “quero oferecer” ou “quero organizar”.'], ['07-perfil', 'Perfil é um menu de conta; não mostra o que a pessoa sabe nem como participa.']].map(([c, t]) => `<figure style="margin:0"><div style="border-radius:18px;overflow:hidden;border:1px solid var(--line)">${cap(c)}</div><figcaption style="font-size:13px;color:var(--fg2);margin-top:8px">${t}</figcaption></figure>`).join('')}</div>
      <h2>Achados</h2><ul>
      <li><b>Redundância:</b> 6 atalhos de Explorar repetem itens de Serviços; Mensagens aparece na TopBar e no Perfil.</li>
      <li><b>Monotonia:</b> três telas seguidas (Explorar, Serviços, Perfil) usam a mesma grade 2 colunas de ícone + rótulo.</li>
      <li><b>Descoberta:</b> as jornadas econômicas (F17–F22) só são alcançáveis pelo hub; nada no feed leva a elas.</li>
      <li><b>Excesso de selos:</b> “No ar” em 18 itens e “Em breve” com fase em 6 — informação de roadmap na interface do morador.</li>
      <li><b>Sem integração entre domínios:</b> um alerta, uma demanda e um evento sobre o mesmo rio não se ligam.</li>
      <li><b>O que funciona bem e deve ficar:</b> tokens premium e tipografia (ADR-021), TopBar com território, filtros em chips, cartões de post, estados vazios bem escritos, aviso de visitante, mapa com contorno e pins por tipo.</li></ul>
      <h2>Funcionalidades: implementado, incompleto, planejado</h2><div class="scroll"><table><thead><tr><th>Situação</th><th>Itens</th></tr></thead><tbody>
      <tr><td><span class="pill live">No app</span></td><td>Auth, onboarding por bairro, feed (geral/alerta, mídia, carrossel), eventos, mapa e pins, chat, notificações, conexões, recursos do território, mercado e loja, compra coletiva, hospedagem, demandas/ofertas, trocas, entregas, carteira, bem-estar, governança/votações, moderação, assinaturas, métricas 30 dias, alertas da inteligência territorial, fundação e finanças do território.</td></tr>
      <tr><td><span class="pill part">Parcial</span></td><td>Métricas (F25: painel completo pendente), corpos d’água (24.0, ponto em revisão), compra coletiva e economia F17–F22 em 1ª entrega, monetização F55.</td></tr>
      <tr><td><span class="pill new">Planejado / não existe</span></td><td>Projetos do território, observação ambiental, Saúde do território (F24), memória (TI-6), participação comunitária na inteligência (TI-4), sementes (F48), aprendizado (F45), babás, aluguéis, hub digital, IA (F23/F27).</td></tr></tbody></table></div>
      <h2>Arquitetura de informação proposta (B)</h2><div class="scroll"><table><thead><tr><th>Aba</th><th>Pergunta</th><th>Contém</th><th>Vem de</th></tr></thead><tbody>
      <tr><td>Feed</td><td>O que está acontecendo?</td><td>Publicações + cartões contextuais das 16 variantes</td><td>Feed atual</td></tr>
      <tr><td>Explorar</td><td>O que existe ao meu redor?</td><td>Busca, mapa, perto de você, pessoas que sabem fazer, troca de território</td><td>Explorar + Mapa</td></tr>
      <tr><td>Criar</td><td>O que quero compartilhar ou realizar?</td><td>Folha de intenção → formulário curto</td><td>Publicar + criar evento/demanda/votação</td></tr>
      <tr><td>Meu Território</td><td>Como está nossa comunidade e como contribuir?</td><td>Pulso, oportunidades, intenções, projetos, insights, economia, memória, diretório</td><td>Serviços</td></tr>
      <tr><td>Perfil</td><td>Quem sou e como participo?</td><td>Identidade, saberes, contribuições, publicações, conta</td><td>Perfil</td></tr></tbody></table></div>
      <p>TopBar mantida (território + Mensagens + Notificações). A mudança na bottom-nav (Publicar → Criar, Serviços → Meu Território) altera a decisão 4 do ADR-021 e pede um ADR novo se aprovada.</p>
      <h2>Método e limites</h2><p>Capturas: build web da release <code>main-36b5e9d</code>, executada localmente com o BFF simulado pelos helpers do e2e do repositório (<code>frontend/arah.app/e2e/tests/support/onboarding_helpers.js</code>) e conteúdo de Socorro trocado por dados fictícios. A tela de Métricas e o detalhe de alerta da inteligência não foram capturados. O app foi visto no tema escuro (padrão do shell).</p>`;
  }
  function show(v) { if (v === 'flow') flow(); if (v === 'eval') evalPage(); if (v === 'diag') diag(); }
  return { show };
})();
