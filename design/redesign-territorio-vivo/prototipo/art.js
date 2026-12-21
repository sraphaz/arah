// Ilustrações em SVG (não são fotografias): cenas no espírito da aquarela da marca.
window.ART = (() => {
  let n = 0;
  const pal = {
    dawn: ['#F3D9B8', '#E9C9A6', '#B9C9A3'], day: ['#CFE3D8', '#E7EFE2', '#A9C79A'], dusk: ['#E8B59A', '#F0D2B4', '#9DB487'],
    soft: ['#E7E1CF', '#F2ECDC', '#BFCBA8'], warm: ['#F1D6A8', '#F6E6C6', '#C9B27A'], cool: ['#BFD7DE', '#DDE9E8', '#93B6A6'],
  };
  const hills = (c1, c2, c3) => `
    <path d="M0 170 Q60 120 130 150 T260 130 T400 150 V300 H0Z" fill="${c1}" opacity=".55"/>
    <path d="M0 200 Q80 160 170 190 T330 175 T400 185 V300 H0Z" fill="${c2}" opacity=".75"/>
    <path d="M0 235 Q100 205 210 228 T400 220 V300 H0Z" fill="${c3}"/>`;
  const tree = (x, y, s, c) => `<g transform="translate(${x} ${y}) scale(${s})"><rect x="-2" y="0" width="4" height="22" fill="#5b4a33"/><circle cx="0" cy="-6" r="16" fill="${c}"/><circle cx="-10" cy="2" r="11" fill="${c}" opacity=".9"/><circle cx="11" cy="1" r="12" fill="${c}" opacity=".85"/></g>`;
  const trees = (y, cs, k = 9) => Array.from({ length: k }, (_, i) => tree(15 + i * (400 / k) + (i % 2) * 9, y + (i % 3) * 6, .7 + (i % 3) * .18, cs[i % cs.length])).join('');
  const river = (col, w = 1) => `<path d="M-10 300 C 90 250 120 230 190 240 S 320 260 410 215" stroke="${col}" stroke-width="${34 * w}" fill="none" stroke-linecap="round" opacity=".95"/><path d="M-10 300 C 90 250 120 230 190 240 S 320 260 410 215" stroke="rgba(255,255,255,.35)" stroke-width="2" fill="none" stroke-dasharray="14 18"/>`;
  const seedling = (x, y, s = 1) => `<g transform="translate(${x} ${y}) scale(${s})"><path d="M0 0 V-26" stroke="#4E7A3C" stroke-width="3"/><path d="M0 -14 C -14 -20 -18 -32 -6 -34 C 0 -26 0 -20 0 -14Z" fill="#7FB069"/><path d="M0 -20 C 14 -26 20 -38 8 -40 C 2 -32 0 -26 0 -20Z" fill="#94C27B"/><ellipse cx="0" cy="2" rx="12" ry="4" fill="#6b5236"/></g>`;
  const person = (x, y, c, s = 1) => `<g transform="translate(${x} ${y}) scale(${s})"><circle cx="0" cy="-46" r="7" fill="#8a5a3c"/><path d="M-9 -38 Q0 -42 9 -38 L11 -12 H-11Z" fill="${c}"/><rect x="-8" y="-12" width="6" height="22" fill="#3d4a3a"/><rect x="2" y="-12" width="6" height="22" fill="#3d4a3a"/></g>`;
  const scenes = {
    'rio-turvo': () => [pal.soft, hills('#A9B99A', '#8FA47F', '#7C8D63') + trees(150, ['#7A9B65', '#5F8452'], 6) + river('#B79A6E', 1.1) + `<path d="M210 232 l18 22 l-30 4z" fill="#8a6a46"/><path d="M260 240 q20 10 40 2" stroke="#6b5236" stroke-width="5" fill="none"/>`],
    mudas: () => [pal.day, hills('#B7CFA5', '#9CBC88', '#7D5E3F') + [40, 95, 150, 205, 260, 315, 365].map((x, i) => seedling(x, 262 - (i % 2) * 8, 1 + (i % 3) * .15)).join('')],
    mudas2: () => [pal.warm, `<rect y="210" width="400" height="90" fill="#8B6A48"/>` + [70, 150, 230, 310].map((x) => `<rect x="${x - 26}" y="218" width="52" height="40" rx="6" fill="#3E5B3A"/>` + seedling(x, 222, 1.3)).join('')],
    mutirao: () => [pal.dawn, hills('#C5CFA2', '#A7BA87', '#8EA46F') + river('#7FB3BE', .8) + person(90, 250, '#D98C5F') + person(140, 258, '#5B8FD0') + person(300, 238, '#E3C35A') + person(345, 246, '#B0577A') + seedling(115, 262) + seedling(322, 250)],
    flores: () => [pal.dawn, hills('#D9C6A0', '#BFD09A', '#8FB07A') + Array.from({ length: 26 }, (_, i) => `<circle cx="${(i * 53) % 400}" cy="${205 + (i * 37) % 80}" r="${5 + i % 4}" fill="${['#F2E7A0', '#F7F4EA', '#E9B0C4'][i % 3]}"/>`).join('') + `<g transform="translate(250 130)"><ellipse cx="0" cy="0" rx="12" ry="8" fill="#D9A441"/><path d="M-4 -6 l8 0" stroke="#3b2b16" stroke-width="3"/><ellipse cx="-6" cy="-10" rx="10" ry="6" fill="rgba(255,255,255,.7)"/><ellipse cx="8" cy="-10" rx="10" ry="6" fill="rgba(255,255,255,.6)"/></g>`],
    queijo: () => [pal.warm, `<rect y="190" width="400" height="110" fill="#A77E52"/><ellipse cx="200" cy="200" rx="120" ry="30" fill="#E9D7A8"/><path d="M80 200 v40 q120 40 240 0 v-40" fill="#E2C98E"/><ellipse cx="200" cy="200" rx="120" ry="30" fill="#F1E2B6"/><circle cx="170" cy="198" r="6" fill="#E2C98E"/><circle cx="230" cy="205" r="4" fill="#E2C98E"/>`],
    colheita: () => [pal.dawn, `<rect y="200" width="400" height="100" fill="#8D6B45"/><path d="M90 210 h220 l-25 80 h-170z" fill="#B48A57"/>` + Array.from({ length: 6 }, (_, i) => `<path d="M${120 + i * 28} 210 q10 -50 34 -54" stroke="#E7C84E" stroke-width="13" fill="none" stroke-linecap="round"/>`).join('') + `<ellipse cx="140" cy="215" rx="30" ry="12" fill="#8a5b38"/><ellipse cx="260" cy="214" rx="34" ry="12" fill="#7d5233"/>`],
    ferramentas: () => [pal.soft, `<rect y="0" width="400" height="300" fill="#C9BBA0"/><rect x="40" y="40" width="320" height="220" rx="8" fill="#8F7553"/>` + [[100, '#6b6b6b'], [170, '#7a5a3a'], [240, '#6b6b6b'], [310, '#7a5a3a']].map(([x, c], i) => `<rect x="${x - 3}" y="70" width="6" height="150" fill="#5b4329"/><path d="M${x - 18} ${i % 2 ? 210 : 60} h36 v16 h-36z" fill="${c}"/>`).join('')],
    guia: () => [pal.day, hills('#C3D6B6', '#A8C69A', '#86AA77') + `<g transform="translate(200 160) rotate(-6)"><rect x="-90" y="-70" width="180" height="130" rx="6" fill="#F7F3E8"/><path d="M-70 -40 h140 M-70 -20 h120 M-70 0 h135 M-70 20 h90" stroke="#9BB08C" stroke-width="6" stroke-linecap="round"/>${seedling(55, 45, .9)}</g>`],
    'margem-antes': () => [pal.soft, hills('#C4B795', '#B3A27C', '#97825E') + river('#B79A6E', 1.1) + `<path d="M170 236 l26 18 l-38 6z" fill="#7d6041"/>`],
    'margem-depois': () => [pal.day, hills('#B7CFA5', '#9CBC88', '#80A86E') + trees(205, ['#6E9D5A', '#86B36C', '#5F8F50'], 10) + river('#7DB6C2', 1)],
    horta: () => [pal.day, `<rect y="170" width="400" height="130" fill="#7D5E3F"/>` + [0, 1, 2, 3].map((r) => `<rect x="20" y="${180 + r * 30}" width="360" height="18" rx="9" fill="#5F4630"/>` + Array.from({ length: 9 }, (_, i) => `<circle cx="${40 + i * 40}" cy="${185 + r * 30}" r="${9 + (i + r) % 3 * 2}" fill="${['#7FB069', '#94C27B', '#A3CF7A'][(i + r) % 3]}"/>`).join('')).join('')],
    sementes: () => [pal.warm, `<rect width="400" height="300" fill="#E9DCC0"/>` + [60, 140, 220, 300].map((x, i) => `<path d="M${x - 30} 260 h60 l-6 -90 h-48z" fill="${['#C9A46A', '#B5895A', '#D8B77E', '#A87B4F'][i]}"/>` + Array.from({ length: 10 }, (_, k) => `<circle cx="${x - 20 + (k % 5) * 10}" cy="${165 - Math.floor(k / 5) * 8}" r="4" fill="${['#6b3f2a', '#e8d19a', '#3d3d2a', '#b5553a'][i]}"/>`).join('')).join('')],
    coleta: () => [pal.cool, hills('#B5C9BD', '#9FBCA9', '#86A58D') + [110, 200, 290].map((x, i) => `<rect x="${x - 30}" y="190" width="60" height="70" rx="6" fill="${['#5B8FD0', '#E3C35A', '#6FAE6A'][i]}"/><rect x="${x - 34}" y="182" width="68" height="12" rx="4" fill="#3d4a3a"/>`).join('')],
    mel: () => [pal.warm, `<rect y="200" width="400" height="100" fill="#9A7448"/><rect x="150" y="120" width="100" height="110" rx="14" fill="#E2A93B" opacity=".9"/><rect x="160" y="105" width="80" height="20" rx="5" fill="#6b4a2a"/>`],
    pao: () => [pal.warm, `<rect y="200" width="400" height="100" fill="#8D6B45"/><ellipse cx="200" cy="200" rx="110" ry="50" fill="#C98E4E"/><path d="M130 190 q30 -20 60 0 M190 180 q30 -20 60 0" stroke="#F2D3A0" stroke-width="6" fill="none"/>`],
  };
  function svg(kind, opts = {}) {
    const f = scenes[kind] || scenes.mudas;
    const [p, body] = f();
    const id = 'a' + (++n);
    return `<svg viewBox="0 0 400 300" preserveAspectRatio="xMidYMid slice" role="img" aria-label="${opts.label || 'Ilustração'}" style="display:block;width:100%;height:${opts.h || 220}px">
      <defs><linearGradient id="${id}g" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="${p[0]}"/><stop offset="1" stop-color="${p[1]}"/></linearGradient>
      <filter id="${id}f"><feTurbulence type="fractalNoise" baseFrequency=".035" numOctaves="2" seed="${n}"/><feDisplacementMap in="SourceGraphic" scale="6"/></filter></defs>
      <rect width="400" height="300" fill="url(#${id}g)"/><g filter="url(#${id}f)">${body}</g>
      <rect width="400" height="300" fill="${p[2]}" opacity=".08"/></svg>`;
  }
  // Mapa estilizado de um trecho de Socorro (não é cartografia).
  function map(opts = {}) {
    const id = 'm' + (++n);
    const roads = ['M0 120 C 80 110 150 140 230 120 S 360 90 420 110', 'M140 0 C 150 80 130 160 170 230 S 210 320 200 420', 'M260 0 C 250 70 300 120 290 200', 'M0 260 C 90 250 160 290 260 270 S 380 300 420 290'];
    return `<svg viewBox="0 0 400 ${opts.h || 400}" preserveAspectRatio="xMidYMid slice" aria-hidden="true">
      <rect width="400" height="${opts.h || 400}" fill="#142219"/>
      ${Array.from({ length: 14 }, (_, i) => `<path d="M${(i * 71) % 400} ${(i * 113) % 380} q30 -12 60 4 q16 30 -8 52 q-38 10 -52 -16z" fill="#1A2C20" opacity=".9"/>`).join('')}
      ${roads.map((d) => `<path d="${d}" stroke="#2A3A2E" stroke-width="7" fill="none"/>`).join('')}
      <path d="M-10 330 C 70 300 110 250 170 240 S 260 200 300 170 S 380 120 420 90" stroke="#2F6F7E" stroke-width="12" fill="none" stroke-linecap="round"/>
      <path d="M-10 330 C 70 300 110 250 170 240 S 260 200 300 170 S 380 120 420 90" stroke="#58A7B6" stroke-width="3" fill="none" opacity=".8"/>
      ${opts.boundary !== false ? `<path d="M40 60 L330 40 L370 230 L250 360 L60 330 Z" fill="rgba(129,199,132,.06)" stroke="#81C784" stroke-width="1.5" stroke-dasharray="6 6"/>` : ''}
      ${opts.heat ? `<circle cx="175" cy="238" r="46" fill="rgba(232,160,106,.22)"/><circle cx="175" cy="238" r="22" fill="rgba(232,160,106,.3)"/>` : ''}
      ${opts.label !== false ? `<text x="300" y="158" fill="#7FC2CF" font-size="11" font-family="Geist" transform="rotate(-28 300 158)">Rio do Peixe</text>` : ''}
    </svg>`;
  }
  return { svg, map };
})();
