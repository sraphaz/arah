// Componentes compartilhados entre as alternativas A, B e C.
window.UI = (() => {
  const { P } = D;
  const esc = (t) => String(t ?? '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;').replace(/'/g, '&#39;');
  const ms = (name, cls = '') => `<span class="ms ${cls}" aria-hidden="true">${name}</span>`;
  const av = (k, cls = '') => { const p = P[k] || P.ana; return `<span class="av ${cls}" style="background:${p.c}">${p.i}</span>`; };
  const tag = (txt, tone = '', ic = '') => `<span class="tag ${tone ? 't-' + tone : ''}">${ic ? ms(ic) : ''}${txt}</span>`;
  const NEW = (label = 'Novo') => ` data-new="${label}"`;
  const lv = (ctx) => ctx.sc.lvl;
  const vis = (arr, ctx) => arr.filter((x) => x.l <= lv(ctx));

  const KIND = { // rótulo, ícone, tom, verbo de participação, existe hoje no feed?
    publicacao: ['Publicação', 'chat_bubble', '', null, true],
    foto: ['Foto', 'photo_camera', '', null, true],
    produto: ['Produto local', 'storefront', 'gold', ['Comprar', 'shopping_bag'], false],
    oferta: ['Oferta', 'redeem', 'canopy', ['Tenho interesse', 'front_hand'], false],
    demanda: ['Pedido', 'volunteer_activism', 'rose', ['Contribuir', 'volunteer_activism'], false],
    troca: ['Troca', 'handshake', 'gold', ['Propor troca', 'swap_horiz'], false],
    compra: ['Compra coletiva', 'groups', 'gold', ['Entrar na compra', 'group_add'], false],
    evento: ['Evento', 'event', 'event', ['Participar', 'event_available'], false],
    projeto: ['Projeto', 'park', 'canopy', ['Conhecer projeto', 'arrow_forward'], false],
    observacao: ['Observação ambiental', 'visibility', 'water', ['Ver no mapa', 'map'], false],
    alerta: ['Alerta', 'warning', 'alert', ['Ver detalhes', 'info'], true],
    votacao: ['Votação', 'how_to_vote', 'violet', ['Votar', 'how_to_vote'], false],
    cooperacao: ['Cooperação', 'diversity_3', 'canopy', ['Assumir compromisso', 'handshake'], false],
    recurso: ['Recurso disponível', 'inventory_2', 'alert', ['Pedir emprestado', 'back_hand'], false],
    conhecimento: ['Conhecimento', 'menu_book', 'violet', ['Ler guia', 'auto_stories'], false],
    resultado: ['Resultado', 'emoji_events', 'canopy', ['Ver evidências', 'fact_check'], false],
  };

  function author(p, ctx, extra = '') {
    const a = P[p.who];
    return `<div class="ph-h">${av(p.who)}<div class="who sp"><b>${a.n}</b><span class="meta">${a.role} · ${p.t}${extra}</span></div><button class="ibtn" style="border:0;background:none" aria-label="Mais opções">${ms('more_horiz')}</button></div>`;
  }

  function domainBlock(p, ctx) {
    const k = KIND[p.kind]; const v = ctx.v;
    const cta = k[3] ? `<button class="btn sm ${p.kind === 'observacao' ? 'ghost' : ''}" data-act="${p.kind}" data-id="${p.id}">${ms(k[3][1])}${k[3][0]}</button>` : '';
    let inner = '';
    switch (p.kind) {
      case 'produto': inner = `<div class="row"><div class="sp"><b style="font:600 18px var(--sora)">${p.price}</b> <span class="meta">${p.unit} · ${p.stock} disponíveis</span></div>${cta}</div>`; break;
      case 'oferta': inner = `<div class="row"><span class="itile">${ms('redeem')}</span><div class="sp"><b>${p.off}</b><div class="meta">Retirada no sítio · até domingo</div></div></div><div class="row">${cta}<button class="btn sm sec2" data-go="cooperacao">Ver outras ofertas</button></div>`; break;
      case 'demanda': { const pc = Math.round(p.need.have / p.need.goal * 100); inner = `<div class="row"><b class="sp">${p.need.have} de ${p.need.goal} ${p.need.unit}</b><span class="meta">${pc}%</span></div><div class="bar"><i style="width:${pc}%;background:var(--rose)"></i></div><div class="row">${cta}<span class="meta">12 vizinhos já ajudaram</span></div>`; break; }
      case 'troca': inner = `<div class="row" style="align-items:stretch"><div class="sp"><div class="meta">Oferece</div><b>${p.give}</b></div>${ms('sync_alt', 'c-gold')}<div class="sp" style="text-align:right"><div class="meta">Procura</div><b>${p.want}</b></div></div><div class="row">${cta}</div>`; break;
      case 'compra': { const pc = Math.round(p.gb.have / p.gb.goal * 100); inner = `<div class="row"><b class="sp">${p.gb.have} de ${p.gb.goal} sacos</b><span class="meta">${p.gb.price} · fecha em ${p.gb.ends}</span></div><div class="bar"><i style="width:${pc}%;background:var(--gold)"></i></div><div class="row">${cta}</div>`; break; }
      case 'evento': inner = `<div class="row"><div style="text-align:center;min-width:44px"><b style="font:600 22px/1 var(--sora)">${p.ev.d}</b><div class="meta">${p.ev.m}</div></div><div class="sp"><b>${p.ev.h}</b><div class="meta">${ms('place')} ${p.ev.loc} · ${p.ev.going} confirmados</div></div></div><div class="row">${cta}<button class="btn sm sec2" data-go="projeto">Do projeto</button></div>`; break;
      case 'projeto': { const pr = D.projects[0]; const pc = pr.pct[lv(ctx)]; inner = `<div class="row"><div class="sp"><b>${pc}% concluído</b><div class="meta">${pr.people[lv(ctx)]} participantes · 4 necessidades abertas</div></div></div><div class="bar"><i style="width:${pc}%"></i></div><div class="row"><button class="btn sm" data-go="projeto">${ms('arrow_forward')}Conhecer projeto</button><button class="btn sm sec2" data-go="projeto" data-sheet="offer">${ms('volunteer_activism')}Contribuir</button></div>`; break; }
      case 'observacao': inner = `<div class="row"><span class="itile water">${ms('visibility')}</span><div class="sp"><b>${p.obs.tipo}</b><div class="meta">${ms('place')} ${p.where} · confirmada por ${p.obs.conf} moradores</div></div></div>${lv(ctx) >= 1 ? `<div class="row" style="padding:9px 10px;border-radius:12px;background:var(--canopyDim)"><span class="ms c-canopy">park</span><div class="sp" style="font-size:13px">Ligada ao projeto <b>Mata ciliar do Rio do Peixe</b></div><button class="link" data-go="projeto">Ver</button></div>` : `<div class="row" style="font-size:13px;color:var(--fg2)">${ms('lightbulb', 'c-gold')} Ainda não há projeto para este trecho.</div><button class="btn sm ghost" data-go="criar" data-p="projeto">${ms('add')}Propor um projeto</button>`}<div class="row"><button class="btn sm sec2" data-act="confirm">${ms('done')}Também vi</button><button class="btn sm sec2" data-go="mapa">${ms('map')}No mapa</button></div>`; break;
      case 'alerta': inner = `<div class="row"><span class="tag t-alert">${p.al.sev}</span><span class="meta">${p.al.until}</span></div><div class="meta">${ms('verified')} ${p.al.src}</div>`; break;
      case 'votacao': inner = p.vt.opts.map(([o, pc], i) => `<button class="li" style="padding:9px 10px;border:1px solid var(--line);border-radius:12px;margin-bottom:6px;position:relative;overflow:hidden" data-act="vote" data-i="${i}"><span style="position:absolute;inset:0;width:${ctx.voted === p.id ? pc : 0}%;background:rgba(183,166,232,.14);transition:width .4s var(--ease)"></span><span class="sp" style="position:relative">${o}</span><span class="meta" style="position:relative">${ctx.voted === p.id ? pc + '%' : ''}</span></button>`).join('') + `<div class="meta">${p.vt.votes} votos · encerra em ${p.vt.ends} · só moradores</div>`; break;
      case 'cooperacao': inner = `<div class="row"><span class="itile">${ms('diversity_3')}</span><div class="sp"><b>Oferece: ferramentas e manhãs de sábado</b><div class="meta">Para ${p.coop}</div></div></div><div class="row">${cta}</div>`; break;
      case 'recurso': inner = `<div class="row" style="flex-wrap:wrap;gap:6px">${p.items.map((i) => `<span class="chip">${i}</span>`).join('')}</div><div class="row">${cta}<span class="meta">Devolução combinada</span></div>`; break;
      case 'conhecimento': inner = `<div class="row"><span class="itile violet">${ms('menu_book')}</span><div class="sp"><b>Guia · ${p.kn.read} de leitura</b><div class="meta">Produzido pelo projeto Mata ciliar · ${p.kn.saves} salvaram</div></div></div><div class="row">${cta}</div>`; break;
      case 'resultado': inner = `<div class="row" style="justify-content:space-between">${p.res.map(([a, b]) => `<div class="kpi"><b>${b}</b><span>${a}</span></div>`).join('')}</div><div class="row"><button class="btn sm sec2" data-go="projeto">${ms('fact_check')}Ver evidências</button><button class="btn sm sec2" data-go="insights">${ms('insights')}No painel</button></div>`; break;
      default: return '';
    }
    const isNew = !k[4];
    return `<div class="dom"${isNew ? NEW('Novo: card contextual') : ''}>${inner}</div>`;
  }

  function media(p, ctx, h) {
    if (p.kind === 'resultado' && ctx.v !== 'A') return `<div class="media" style="display:grid;grid-template-columns:1fr 1fr;gap:2px">${ART.svg(p.artB, { h, label: 'Antes' })}${ART.svg(p.art, { h, label: 'Depois' })}<span class="cnt" style="left:10px;right:auto">Antes</span><span class="cnt">Depois</span></div>`;
    if (!p.art) return '';
    return `<div class="media">${ART.svg(p.art, { h, label: p.title || 'Foto' })}${p.n ? `<span class="cnt">1/${p.n}</span>` : ''}</div>`;
  }

  function post(p, ctx) {
    const k = KIND[p.kind]; const v = ctx.v; const liked = ctx.likes && ctx.likes[p.id];
    const saved = ctx.saves && ctx.saves[p.id];
    const head = author(p, ctx, p.where && v === 'C' ? '' : '');
    const ctxRow = p.kind === 'publicacao' || p.kind === 'foto' ? '' : `<div class="ctx">${tag(k[0], k[2], k[1])}${p.where ? `<span class="meta">${ms('place')} ${p.where}</span>` : ''}</div>`;
    const mh = v === 'B' ? (p.kind === 'foto' ? 340 : 250) : 220;
    const body = `<div class="body">${p.title ? `<h3 style="${v === 'B' ? 'font-size:19px' : ''}">${p.title}</h3>` : ''}<p>${p.text}</p></div>`;
    const geo = v === 'C' && ['observacao', 'evento', 'recurso', 'projeto', 'oferta'].includes(p.kind) ? `<div class="mapstrip map" data-go="mapa"${NEW('Novo: contexto no mapa')}>${ART.map({ h: 74, label: false, boundary: false, heat: p.kind === 'observacao' })}<span style="position:absolute;left:12px;bottom:8px" class="tag t-water">${ms('near_me')}1,2 km de você</span></div>` : '';
    const acts = `<div class="acts">
      <button class="${liked ? 'on' : ''}" data-act="like" data-id="${p.id}" aria-label="Curtir">${ms('favorite')}${p.likes + (liked ? 1 : 0)}</button>
      <button data-go="post" data-id="${p.id}" aria-label="Comentar">${ms('mode_comment')}${p.com}</button>
      <button data-act="share" aria-label="Compartilhar">${ms('ios_share')}</button>
      <button class="cta" data-act="save" data-id="${p.id}" aria-label="Salvar">${ms(saved ? 'bookmark' : 'bookmark_border', saved ? 'f' : '')}</button></div>`;
    if (v === 'B') return `<article class="post" data-go="post" data-id="${p.id}">${head}${ctxRow}${media(p, ctx, mh)}${body}${domainBlock(p, ctx)}${acts}</article>`;
    return `<article class="post" data-go="post" data-id="${p.id}">${head}${ctxRow}${body}${media(p, ctx, mh)}${geo}${domainBlock(p, ctx)}${acts}</article>`;
  }

  function nav(ctx) {
    const v = ctx.v; const cur = ctx.tab;
    const items = {
      A: [['feed', 'eco', 'Feed'], ['explorar', 'explore', 'Explorar'], ['criar', 'add', 'Criar'], ['territorio', 'nature_people', 'Território'], ['perfil', 'person', 'Perfil']],
      B: [['feed', 'eco', 'Feed'], ['explorar', 'explore', 'Explorar'], ['criar', 'add', 'Criar'], ['territorio', 'nature_people', 'Meu Território'], ['perfil', 'person', 'Perfil']],
      C: [['feed', 'eco', 'Feed'], ['explorar', 'travel_explore', 'Território'], ['criar', 'add', 'Criar'], ['territorio', 'event_upcoming', 'Participação'], ['perfil', 'person', 'Perfil']],
    }[v];
    return `<nav class="nav" aria-label="Navegação principal">${items.map(([id, ic, lb]) => id === 'criar'
      ? `<button class="ctr" data-sheet="criar"${NEW('Criação unificada')} aria-label="${lb}"><span class="plus">${ms(ic)}</span><span>${lb}</span></button>`
      : `<button class="${cur === id ? 'on' : ''}" data-tab="${id}"${id === 'territorio' ? NEW(v === 'C' ? 'Nova aba' : 'Substitui Serviços') : ''}${id === 'explorar' && v === 'C' ? NEW('Explorar + mapa') : ''}>${ms(ic)}<span>${lb}</span></button>`).join('')}</nav>`;
  }

  function topbar(ctx) {
    return `<div class="tbar"><button class="terr" data-sheet="terr">${`<svg width="32" height="32" viewBox="0 0 32 32" aria-hidden="true"><circle cx="16" cy="16" r="15" fill="#1d3a2a"/><path d="M9 21c4-1 6-5 7-11 1 6 3 10 7 11" stroke="#A6D6B9" stroke-width="2.2" fill="none" stroke-linecap="round"/></svg>`}<span><small>Território</small><b>Socorro</b> ${ms('unfold_more', 'muted')}</span></button><span class="sp"></span><button class="ibtn" aria-label="Mensagens">${ms('forum')}</button><button class="ibtn" aria-label="Notificações">${ms('notifications')}<i class="dot"></i></button></div>`;
  }
  const appbar = (title, back = true, right = '') => `<div class="apbar">${back ? `<button class="back" data-back aria-label="Voltar">${ms('arrow_back')}</button>` : '<span style="width:6px"></span>'}<h1 class="sp">${title}</h1>${right}</div>`;

  function pins(list) {
    return list.map(([x, y, ic, c, id, lb]) => `<button class="pin" style="left:${x}%;top:${y}%" data-pin="${id}" aria-label="${lb}"><i style="background:${c}">${ms(ic)}</i></button>`).join('');
  }
  const PINS = (ctx) => {
    const l = lv(ctx);
    const a = [[43, 62, 'visibility', '#6FC5D6', 'obs1', 'Observação: margem cedendo'], [70, 36, 'water_drop', '#6FC5D6', 'nasc', 'Nascente do Salto'], [30, 30, 'landscape', '#A6D6B9', 'mir', 'Mirante da Serra']];
    if (l >= 1) a.push([54, 55, 'park', '#81C784', 'proj', 'Projeto Mata ciliar'], [36, 50, 'event', '#86AEEA', 'ev1', 'Mutirão de plantio'], [62, 72, 'storefront', '#D9B45A', 'feira', 'Feira do produtor'], [24, 64, 'handyman', '#E8A06A', 'rec1', 'Roçadeira para empréstimo']);
    if (l >= 2) a.push([78, 58, 'school', '#B7A6E8', 'esc', 'Escola rural'], [50, 26, 'recycling', '#81C784', 'col', 'Coleta seletiva']);
    return a;
  };

  function empty(ic, title, text, btn = '', tone = '') {
    return `<div class="empty"><span class="itile ${tone}">${ms(ic)}</span><h3>${title}</h3><p>${text}</p>${btn}</div>`;
  }
  function spark(vals, color = 'var(--canopyS)', h = 36) {
    const max = Math.max(...vals); const w = 100 / (vals.length - 1);
    const pts = vals.map((v, i) => `${(i * w).toFixed(1)},${(h - v / max * (h - 4) - 2).toFixed(1)}`).join(' ');
    return `<svg viewBox="0 0 100 ${h}" preserveAspectRatio="none" style="width:100%;height:${h}px;display:block" aria-hidden="true"><polyline points="${pts}" fill="none" stroke="${color}" stroke-width="2" vector-effect="non-scaling-stroke"/></svg>`;
  }
  return { esc, ms, av, tag, NEW, lv, vis, KIND, post, nav, topbar, appbar, pins, PINS, empty, spark, domainBlock };
})();
