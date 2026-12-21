// Apresentação: escolha de tela, versão, comparação lado a lado e cenário.
(() => {
  const $ = (s, r = document) => r.querySelector(s);
  const esc = (t) => String(t).replace(/[&<>"']/g, (c) => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
  // Texto vindo do DOM é reconstruído caractere a caractere a partir de tabelas fixas:
  // o que sai daqui nunca carrega HTML, venha o que vier da página.
  const charTable = (chars) => Object.fromEntries(Array.from(chars).map((c) => [c, c]));
  const ID_CHARS = charTable('abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789_-');
  const TEXT_CHARS = charTable('abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 -áàâãéêíóôõúüçÁÀÂÃÉÊÍÓÔÕÚÜÇ');
  const rebuild = (v, table) => Array.from(String(v ?? '')).slice(0, 40).map((c) => (Object.prototype.hasOwnProperty.call(table, c) ? table[c] : '')).join('');
  const SCREENS = [['feed', '1. Feed territorial'], ['post', '2. Detalhe de publicação'], ['explorar', '3. Explorar'], ['mapa', '4. Mapa e descoberta'], ['criar', '5. Criação unificada'], ['territorio', '6. Meu Território'], ['insights', '7. Insights do território'], ['projetos', '8. Projetos do território'], ['projeto', '9. Detalhe de projeto'], ['cooperacao', '10. Oportunidades de cooperação'], ['economia', '11. Economia local'], ['saude', '12. Saúde e regeneração'], ['governanca', '13. Governança comunitária'], ['memoria', '14. Memória territorial'], ['perfil', '15. Perfil comunitário']];
  const VERS = [['antes', 'Antes'], ['A', 'A · Conservadora'], ['B', 'B · Equilibrada'], ['C', 'C · Transformadora']];
  const UISTATES = [['normal', 'Normal'], ['loading', 'Carregando'], ['error', 'Erro'], ['visitante', 'Visitante']];
  const ROOTS = { A: ['feed', 'explorar', 'territorio', 'perfil'], B: ['feed', 'explorar', 'territorio', 'perfil'], C: ['feed', 'explorar', 'territorio', 'perfil'] };

  // Capturas reais (build web da release main-36b5e9d, BFF simulado) — o que existe hoje.
  const BEFORE = {
    feed: [['01-feed', '02-feed-rolado'], 'Feed real: publicações só de dois tipos (Geral e Alerta). Evento, oferta, projeto e votação não aparecem como cartões próprios.'],
    post: [['17-detalhe-post'], 'Detalhe real: o post e os comentários. Não há ligação com observação, projeto ou evento.'],
    explorar: [['03-explorar', '03b-explorar-rolado'], 'Explorar real: miniatura do mapa, seis atalhos de ferramentas e a troca de território.'],
    mapa: [['13-mapa'], 'Mapa real: contorno do território, pins por tipo e filtros Todos/Natureza/Comer.'],
    criar: [['04-publicar'], 'Publicar real: fotos, legenda, título, tipo (Geral/Alerta) e visibilidade. Um formulário para tudo.'],
    territorio: [['05-servicos', '06-servicos-rolado', '06b-servicos-fim', '06c-servicos-vida'], 'Serviços real: diretório em grade, 24 itens em 5 categorias, cada um com “No ar” ou “Em breve” e a fase.'],
    insights: [['06c-servicos-vida'], 'Não há painel de insights. Existe “Métricas” (30 dias, F25 parcial — tela não capturada) e alertas da inteligência territorial no feed.'],
    projetos: [['02-feed-rolado'], 'Não existe entidade Projeto. Iniciativas aparecem como posts fixados ou alertas.'],
    projeto: [['09-eventos'], 'Não existe detalhe de projeto. O mais próximo é um evento isolado, sem necessidades, etapas ou orçamento.'],
    cooperacao: [['14-demandas'], 'Demandas e ofertas existem (F19), em tela própria, sem ligação com projetos. Visitante não pode pedir.'],
    economia: [['10-mercado', '15-compra-coletiva'], 'Mercado e Compra coletiva existem em telas separadas (e trocas, entregas, hospedagem e carteira em outras).'],
    saude: [['12-recursos', '18-alertas'], 'Recursos do território e Alertas existem. “Saúde do território” (F24) está Em breve.'],
    governanca: [['08-governanca'], 'Governança real: votações com filtro, voto inline e resultados.'],
    memoria: [['06c-servicos-vida'], 'Não existe memória territorial. “Aprendizado” (F45) está Em breve; TI-6 (memória) pendente.'],
    perfil: [['07-perfil'], 'Perfil real: identidade, residência, números e um menu de conta. Não mostra saberes nem participação.'],
  };

  const NOTES = {
    feed: { st: 'part', dom: 'Post · Event · NaturalAsset · Demand · GroupBuy · Voting · StoreItem · Alert', A: 'Mesmo cartão de hoje com uma faixa de contexto e um bloco de domínio. Filtros por intenção.', B: 'Imagem maior, ordem editorial, “Hoje em Socorro” no topo. Menos bordas, mais respiro.', C: 'Pulso do território em mapa no topo; cartões com localização ganham uma faixa de mapa.', add: 'Os 16 tipos de cartão compartilham autor, ações sociais (curtir, comentar, compartilhar, salvar) e um bloco de domínio com a ação de participar, sempre com verbo próprio.' },
    post: { st: 'part', dom: 'Post + entidade de origem', A: 'Detalhe igual ao de hoje + bloco de domínio.', B: 'Acrescenta a trilha “Como isso se conecta”: observação → projeto → mutirão → conhecimento.', C: 'Igual ao B, com o contexto no mapa.' },
    explorar: { st: 'part', dom: 'Map pins · Territories · People · Places', A: 'Busca, mapa e seis portas de descoberta (pessoas, lugares, natureza, serviços, comércio, oportunidades).', B: 'Mapa grande, “Perto de você agora” e “Quem sabe fazer”.', C: 'Explorar vira a aba Território: o mapa é a tela, com lentes e um painel deslizante.' },
    mapa: { st: 'live', dom: 'Map pins', A: 'Camadas por intenção (natureza, projetos, economia, agenda, necessidades) e cartão do pin com ação.', B: 'Igual ao A.', C: 'O mapa é a casa do território; o painel inferior leva a insights, projetos e cooperação.' },
    criar: { st: 'part', dom: 'Post · Event · Project · Demand · Offer · Voting · Observation · Knowledge', A: 'Lista agrupada: compartilhar, oferecer, pedir; depois Organizar e Registrar.', B: 'Três intenções grandes + grupos menores (revelação progressiva).', C: 'Igual ao B, mais “começar pelo lugar” (toque no mapa).', add: 'A intenção vem antes do formulário. Cada formulário é curto e publica no feed com o cartão certo.' },
    territorio: { st: 'new', dom: 'Todas as jornadas do hub de Serviços', A: 'Serviços vira “Território”: oportunidades para agir no topo, intenções em seguida, diretório completo no fim.', B: '“Meu Território” editorial: capa com o pulso, intenções, o que precisa de você, projeto em destaque, insights, economia, memória e o diretório.', C: 'A aba Território é o mapa vivo (veja Explorar). A 4ª aba vira “Participação”: compromissos, projetos acompanhados e oportunidades.', add: 'O diretório pesquisável continua, mas fechado e no fim. Itens “Em breve” não ocupam o topo.' },
    insights: { st: 'new', dom: 'Analytics (F25) · Intelligence (TI) · Projects', A: 'Lista de leituras com fonte e ação.', B: 'Primeira leitura em destaque; textos curtos.', C: 'Leitura também no mapa (onde há mais observações).', add: 'Toda leitura tem “Como sabemos” (fonte e atualização) e uma ação. Com pouco dado, o painel diz isso em vez de inventar números.' },
    projetos: { st: 'new', dom: 'Project (novo agregado)', A: 'Lista compacta com progresso.', B: 'Cartões editoriais com imagem.', C: 'Mapa dos projetos no topo.' },
    projeto: { st: 'new', dom: 'Project · Need · Step · Event · Budget · Evidence', A: 'Mesma estrutura, menos imagem.', B: 'Capa maior.', C: 'Igual ao B.', add: 'Necessidades com “Oferecer”, etapas, próximo encontro, orçamento aberto, evidências, impacto com método e aprendizados. No território recém-fundado vira “projeto em formação”.' },
    cooperacao: { st: 'part', dom: 'Demand · Offer · Trade · Project need · Asset loan', A: 'Uma lista com filtros.', B: 'Igual, com “combina com você”.', C: 'Igual ao B.' },
    economia: { st: 'part', dom: 'Marketplace · GroupBuy · Trades · Stays · Deliveries', A: 'Um lugar para produtos, serviços, trocas e compras coletivas.', B: 'Leitura da economia no topo.', C: 'Igual ao B.' },
    saude: { st: 'new', dom: 'NaturalAsset · Alert · Observation · Project', A: 'Rio, recursos, alertas e ações.', B: 'Igual.', C: 'Igual, com o mapa de calor.' },
    governanca: { st: 'live', dom: 'Voting · Council', A: 'Votações existentes + leitura de participação.', B: 'Igual.', C: 'Igual.' },
    memoria: { st: 'new', dom: 'Knowledge · Memory (TI-6)', A: 'Linha do tempo e guias.', B: 'Igual.', C: 'Igual.' },
    perfil: { st: 'part', dom: 'Me · Membership · Contributions', A: 'Perfil de hoje + saberes e participação.', B: 'Igual, com grade de publicações.', C: 'Igual.', add: 'Contribuições são registros, não pontos: sem ranking, sem selos, visíveis só para moradores.' },
  };

  const G = { screen: 'feed', ver: 'B', mode: 'one', cmp: 'antes', sc: 1, mark: true, ui: 'normal' };
  try {
    const saved = JSON.parse(localStorage.getItem('ara-proto') || '{}');
    // Só valores conhecidos voltam do armazenamento local.
    if (SCREENS.some(([id]) => id === saved.screen)) G.screen = saved.screen;
    if (VERS.some(([id]) => id === saved.ver)) G.ver = saved.ver;
    if (VERS.some(([id]) => id === saved.cmp)) G.cmp = saved.cmp;
    if (saved.mode === 'one' || saved.mode === 'two') G.mode = saved.mode;
    if ([0, 1, 2].includes(saved.sc)) G.sc = saved.sc;
    if (UISTATES.some(([id]) => id === saved.ui)) G.ui = saved.ui;
    if (typeof saved.mark === 'boolean') G.mark = saved.mark;
  } catch (e) {}
  const save = () => { try { localStorage.setItem('ara-proto', JSON.stringify(G)); } catch (e) {} };

  class Phone {
    constructor(v) {
      this.v = v; this.el = document.createElement('div'); this.el.className = 'phone';
      this.st = { likes: {}, saves: {}, commits: {}, filter: 'all' };
      this.stack = []; this.sheet = null; this.toast = null;
      this.el.addEventListener('click', (e) => this.click(e));
      this.el.addEventListener('input', (e) => { if (e.target.dataset.act !== 'dirsearch') return; this.st.dir = true; this.st.dirq = rebuild(e.target.value, TEXT_CHARS); this.keep(); this.render(); const i = this.el.querySelector('[data-act=dirsearch]'); if (i) { i.focus(); i.setSelectionRange(i.value.length, i.value.length); } });
    }
    open(screen) {
      this.sheet = null; this.st.intent = null;
      if (screen === 'criar') { this.stack = [{ s: 'feed', p: {} }]; this.sheet = 'criar'; }
      else if (screen === 'territorio' && this.v === 'C') this.stack = [{ s: 'explorar', p: {} }];
      else if (['feed', 'explorar', 'territorio', 'perfil'].includes(screen) || (screen === 'mapa' && this.v === 'C')) this.stack = [{ s: screen === 'mapa' ? 'explorar' : screen, p: {} }];
      else this.stack = [{ s: this.parentOf(screen), p: {} }, { s: screen, p: { id: screen === 'post' ? 'obs1' : undefined } }];
      this.render();
    }
    parentOf(s) { return { post: 'feed', mapa: 'explorar' }[s] || (this.v === 'C' ? 'explorar' : 'territorio'); }
    get cur() { return this.stack[this.stack.length - 1]; }
    tabOf(s) { if (['feed', 'post'].includes(s)) return 'feed'; if (['explorar', 'mapa'].includes(s)) return 'explorar'; if (s === 'perfil') return 'perfil'; return this.v === 'C' ? (s === 'territorio' ? 'territorio' : 'explorar') : 'territorio'; }
    get U() { return this.ui || G.ui; }
    ctx() { return { v: this.v, sc: D.SC[this.sc ?? G.sc], p: this.cur.p, st: { ...this.st, state: this.U } }; }
    render() {
      if (this.v === 'antes') return this.renderBefore();
      const { s } = this.cur; const ctx = this.ctx();
      const isRoot = this.stack.length === 1;
      let html;
      if (this.U === 'loading') html = S.loading();
      else if (this.U === 'error') html = S.error();
      else html = s === 'explorar' && this.v === 'C' ? S.mapa(ctx, true) : S[s](ctx);
      const fullMap = (s === 'mapa') || (s === 'explorar' && this.v === 'C');
      const nav = isRoot || this.v === 'C' && s === 'explorar' ? UI.nav({ v: this.v, tab: this.tabOf(s) }) : '';
      const sheet = this.sheet ? `<div class="scrim" data-close></div><div class="sheet ph" role="dialog" aria-label="Painel">${this.sheet === 'criar' ? S.criarSheet(ctx) : this.sheet === 'offer' ? S.offerSheet(ctx) : S.terrSheet(ctx)}</div>` : '';
      this.el.innerHTML = `<div class="scr ph v${this.v} ${G.mark ? 'marknew' : ''}"><div class="sbar"><span>9:41</span><i>●●● ▲ ▮</i></div>${fullMap && !['loading','error'].includes(this.U) ? `<div class="view" style="padding:0;overflow:hidden">${html}</div>` : `<div class="view">${html}</div>`}${nav}${sheet}${this.toast ? `<div class="toast" role="status">${UI.ms('check_circle', 'f c-canopy')}<span class="sp"></span></div>` : ''}</div>`;
      // O texto do aviso entra como texto, nunca como HTML.
      if (this.toast) this.el.querySelector('.toast .sp').textContent = this.toast;
      // A busca digitada volta como valor e texto, nunca como HTML.
      const q = this.st.dirq || ''; const inp = this.el.querySelector('[data-act=dirsearch]'); if (inp) inp.value = q;
      const none = this.el.querySelector('[data-dirnone]'); if (none) none.textContent = `Nada com “${q.trim()}”.`;
      const view = this.el.querySelector('.view'); if (view && this.keepScroll) { view.scrollTop = this.keepScroll; this.keepScroll = 0; view.style.animation = 'none'; }
    }
    renderBefore() {
      const [imgs, note] = BEFORE[G.screen] || [['01-feed'], ''];
      this.el.innerHTML = `<div class="scr cap"><div class="capimgs" tabindex="0" aria-label="Capturas do app atual">${imgs.map((i) => `<img src="captures/${esc(i)}.jpg" alt="Captura do app atual" loading="lazy">`).join('')}<div class="cnote">${esc(note)}</div></div></div>`;
    }
    say(t) { this.toast = t; this.render(); clearTimeout(this.tt); this.tt = setTimeout(() => { this.toast = null; this.keep(); this.render(); }, 2200); }
    keep() { const v = this.el.querySelector('.view'); this.keepScroll = v ? v.scrollTop : 0; }
    click(e) {
      if (this.v === 'antes') return;
      const t = e.target.closest('[data-go],[data-tab],[data-back],[data-sheet],[data-close],[data-intent],[data-act],[data-filter],[data-layer],[data-pin],[data-ptab],[data-cf],[data-offer],[data-toast]');
      if (!t || !this.el.contains(t)) return;
      // Identificadores reconstruídos pela tabela fixa; o aviso vai à parte, como texto.
      const d = {};
      for (const [k, v] of Object.entries(t.dataset)) { if (k !== 'toast') d[rebuild(k, ID_CHARS)] = rebuild(v, ID_CHARS); }
      if (d.act === 'dirsearch') return;
      e.stopPropagation();
      if ('toast' in t.dataset) return this.say(t.dataset.toast);
      if ('close' in d) { this.sheet = null; this.st.intent = null; this.keep(); return this.render(); }
      if ('intent' in d) { this.st.intent = d.intent || null; return this.render(); }
      if ('offer' in d) { this.st.offerSel = { ...(this.st.offerSel || {}), [d.offer]: !(this.st.offerSel || {})[d.offer] }; return this.render(); }
      if ('sheet' in d) { this.keep(); if (d.go) this.push(d.go, d.id); this.sheet = d.sheet; this.st.intent = d.p || null; return this.render(); }
      if ('tab' in d) { this.stack = [{ s: d.tab, p: {} }]; this.sheet = null; syncSel(this, d.tab === 'territorio' && this.v === 'C' ? null : d.tab); return this.render(); }
      if ('back' in d) { if (this.stack.length > 1) this.stack.pop(); syncSel(this, this.cur.s); return this.render(); }
      if ('filter' in d) { this.st.filter = d.filter; return this.render(); }
      if ('layer' in d) { this.st.layer = d.layer; this.st.pin = null; return this.render(); }
      if ('pin' in d) { this.st.pin = this.st.pin === d.pin ? null : d.pin; return this.render(); }
      if ('ptab' in d) { this.st.ptab = d.ptab; return this.render(); }
      if ('cf' in d) { this.st.cf = d.cf; return this.render(); }
      if (d.act) return this.act(d, t);
      if (d.go) { this.push(d.go, d.id); }
    }
    push(s, id) {
      if (s === 'perfil' || s === 'feed') { this.stack = [{ s, p: {} }]; }
      else if (s === 'criar') { this.sheet = 'criar'; }
      else this.stack.push({ s, p: { id } });
      this.sheet = s === 'criar' ? 'criar' : null;
      syncSel(this, s); this.render();
    }
    act(d, t) {
      const st = this.st; this.keep();
      switch (d.act) {
        case 'like': st.likes[d.id] = !st.likes[d.id]; break;
        case 'save': st.saves[d.id] = !st.saves[d.id]; return this.say(st.saves[d.id] ? 'Salvo para depois' : 'Removido dos salvos');
        case 'share': return this.say('Link copiado para compartilhar');
        case 'vote': if (this.U === 'visitante') return this.say('Só moradores votam. Confirme sua residência.'); st.voted = 'vt1'; return this.say('Voto registrado. Resultado parcial visível.');
        case 'join': if (this.U === 'visitante' && D.SC[this.sc ?? G.sc].lvl > 0) return this.say('Confirme residência para participar.'); st.joined = !st.joined; return this.say(st.joined ? 'Você agora participa do projeto' : 'Você saiu do projeto');
        case 'commit': { const map = { tools: 'Levar 2 enxadas e 1 cavadeira', mudas: 'Levar mudas', presence: 'Estar no mutirão de sábado', transport: 'Transportar mudas' }; Object.entries(st.offerSel || {}).forEach(([k, v]) => { if (v) st.commits[k] = map[k]; }); st.offerSel = {}; this.sheet = null; st.joined = true; return this.say('Compromisso registrado. Quem organiza foi avisado.'); }
        case 'publish': this.sheet = null; st.intent = null; return this.say('Publicado no feed de Socorro');
        case 'method': st.method = st.method === d.id ? null : d.id; break;
        case 'dir': st.dir = !st.dir; break;
        case 'chip': t.parentElement.querySelectorAll('.chip').forEach((c) => c.classList.toggle('on', c === t)); return;
        case 'retry': this.ui = null; G.ui = 'normal'; save(); renderControls(); phones.forEach((p) => p.render()); return;
        case 'confirm': return this.say('Obrigado. Sua confirmação reforça a observação.');
        case 'observacao': this.push('mapa'); this.st.pin = 'obs1'; return this.render();
        case 'evento': this.sheet = 'offer'; st.offerSel = { presence: true }; break;
        case 'demanda': case 'compra': case 'troca': case 'oferta': case 'recurso': case 'cooperacao': return this.say({ demanda: 'Contribuição combinada com a escola', compra: 'Você entrou na compra coletiva', troca: 'Proposta de troca enviada', oferta: 'Interesse enviado ao Sítio Boa Vista', recurso: 'Pedido de empréstimo enviado', cooperacao: 'Compromisso registrado' }[d.act]);
        case 'produto': return this.say('Item adicionado ao carrinho do Mercado');
        case 'conhecimento': this.push('memoria'); return;
        case 'alerta': return this.say('Abriria o alerta com fonte e linha do tempo (TI-3)');
      }
      this.render();
    }
  }

  let phones = [];
  function syncSel(ph, s) { if (ph !== phones[0] || !s) return; if (SCREENS.some(([id]) => id === s)) { G.screen = s; $('#screenSel').value = s; renderNotes(); save(); } }

  function renderControls() {
    $('#screenSel').innerHTML = SCREENS.map(([id, lb]) => `<option value="${id}" ${G.screen === id ? 'selected' : ''}>${lb}</option>`).join('');
    $('#verSeg').innerHTML = VERS.map(([id, lb]) => `<button data-v="${id}" class="${G.ver === id ? 'on' : ''}">${lb}</button>`).join('');
    $('#cmpSeg').innerHTML = VERS.filter(([id]) => id !== G.ver).map(([id, lb]) => `<button data-v="${id}" class="${G.cmp === id ? 'on' : ''}">${lb.split(' · ')[0]}</button>`).join('');
    $('#scSeg').innerHTML = D.SC.map((s, i) => `<button data-i="${i}" class="${G.sc === i ? 'on' : ''}">${s.label}</button>`).join('');
    if (!$('#uiSeg')) { const w = document.createElement('div'); w.className = 'ctl'; w.innerHTML = '<span>Estado</span><div class="seg" id="uiSeg"></div>'; $('#controls').insertBefore(w, $('.ctl.chk')); }
    $('#uiSeg').innerHTML = UISTATES.map(([id, lb]) => `<button data-u="${id}" class="${G.ui === id ? 'on' : ''}">${lb}</button>`).join('');
    document.querySelectorAll('#modeSeg button').forEach((b) => b.classList.toggle('on', b.dataset.mode === G.mode));
    $('#cmpWrap').hidden = G.mode !== 'two';
    $('#markNew').checked = G.mark;
  }
  function renderStage() {
    const vs = G.mode === 'two' ? [G.cmp, G.ver].sort((a, b) => VERS.findIndex((x) => x[0] === a) - VERS.findIndex((x) => x[0] === b)) : [G.ver];
    $('#stage').innerHTML = ''; phones = [];
    vs.forEach((v) => {
      const col = document.createElement('div'); col.className = 'col';
      const lb = VERS.find((x) => x[0] === v)[1];
      col.innerHTML = `<div class="colhd">${lb}<small>${v === 'antes' ? 'capturas reais' : 'protótipo interativo'}</small></div>`;
      const ph = new Phone(v); phones.push(ph); col.appendChild(ph.el); $('#stage').appendChild(col); ph.open(G.screen);
    });
    renderNotes();
  }
  function renderNotes() {
    const n = NOTES[G.screen]; const sc = D.SC[G.sc];
    const stl = { live: ['live', 'Existe hoje'], part: ['part', 'Existe em parte'], new: ['new', 'Não existe hoje'] }[n.st];
    const lb = SCREENS.find((s) => s[0] === G.screen)[1];
    $('#notes').innerHTML = `<h2>${lb.replace(/^\d+\. /, '')}</h2><p><span class="pill ${stl[0]}">${stl[1]}</span> <span class="pill">${sc.label}</span></p>
      <h3>Hoje no app</h3><p>${BEFORE[G.screen][1]}</p>
      <h3>Entidades de domínio</h3><p>${n.dom}</p>
      ${n.add ? `<h3>Princípio</h3><p>${n.add}</p>` : ''}
      <h3>Nas alternativas</h3><ul><li><b>A</b> — ${n.A}</li><li><b>B</b> — ${n.B}</li><li><b>C</b> — ${n.C}</li></ul>
      <h3>Cenário: ${sc.label}</h3><p>${sc.desc}</p>
      <h3>Como usar</h3><p>Toque nos cartões, botões e abas dentro do celular. O contorno tracejado laranja marca o que ainda não existe no app (desligue em “Marcar o que ainda não existe”).</p>`;
  }

  // Controles
  $('#screenSel').addEventListener('change', (e) => { const v = e.target.value; if (!SCREENS.some(([id]) => id === v)) return; G.screen = v; save(); renderStage(); });
  $('#verSeg').addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return; const v = VERS.find(([id]) => id === b.dataset.v); if (!v) return; G.ver = v[0]; if (G.cmp === G.ver) G.cmp = G.ver === 'antes' ? 'B' : 'antes'; save(); renderControls(); renderStage(); });
  $('#cmpSeg').addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return; const v = VERS.find(([id]) => id === b.dataset.v); if (!v) return; G.cmp = v[0]; save(); renderControls(); renderStage(); });
  $('#modeSeg').addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return; const m = ['one', 'two'].find((x) => x === b.dataset.mode); if (!m) return; G.mode = m; save(); renderControls(); renderStage(); });
  $('#scSeg').addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return; const i = Number.parseInt(b.dataset.i, 10); if (!(i >= 0 && i < D.SC.length)) return; G.sc = i; save(); renderControls(); phones.forEach((p) => p.render()); renderNotes(); });
  $('#controls').addEventListener('click', (e) => { const b = e.target.closest('#uiSeg button'); if (!b) return; const u = UISTATES.find(([id]) => id === b.dataset.u); if (!u) return; G.ui = u[0]; save(); renderControls(); phones.forEach((p) => p.render()); });
  $('#markNew').addEventListener('change', (e) => { G.mark = e.target.checked; save(); phones.forEach((p) => p.render()); });
  $('#views').addEventListener('click', (e) => { const b = e.target.closest('button'); if (!b) return; showView(['proto', 'flow', 'eval', 'diag'].find((x) => x === b.dataset.view) || 'proto'); });
  function showView(v) {
    document.querySelectorAll('#views button').forEach((x) => x.classList.toggle('on', x.dataset.view === v));
    $('#controls').hidden = v !== 'proto'; $('#main').hidden = v !== 'proto';
    $('#flowPage').hidden = v !== 'flow'; $('#evalPage').hidden = v !== 'eval'; $('#diagPage').hidden = v !== 'diag';
    if (v !== 'proto') PAGES.show(v);
    if (location.hash.slice(1) !== v) history.replaceState(null, '', v === 'proto' ? location.pathname : '#' + v);
  }
  window.APP = { Phone, G, BEFORE };
  try { window.claude?.hot?.snapshot?.(() => G); } catch (e) {}
  renderControls(); renderStage();
  const h = location.hash.slice(1); if (['flow', 'eval', 'diag'].includes(h)) showView(h);
  addEventListener('hashchange', () => { const x = location.hash.slice(1); showView(['flow', 'eval', 'diag'].includes(x) ? x : 'proto'); });
})();
