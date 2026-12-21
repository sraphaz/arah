// Captura das telas reais do app (build web da release, arah-web.zip) com o BFF
// simulado pelos helpers do e2e do repositório e um cenário fictício de Socorro.
// Uso (depois de `npm ci` em frontend/arah.app/e2e):
//   CHROME=/caminho/do/chrome FIREBASE_PKG=<pasta do pacote npm firebase@11.9.1> \
//   node capturar-antes.js <dir-da-build-web> <dir-de-saida>
// Modos: ONLY='[["/demands","14-demandas"]]' captura rotas soltas; EXTRA=1 captura detalhe e “Vida no território”.
// Sem rede para gstatic/fonts, o script serve canvaskit, firebase e Roboto localmente.
const path = require('path');
const fs = require('fs');
const http = require('http');
const E2E = path.resolve(__dirname, '../../../frontend/arah.app/e2e');
const { chromium, devices } = require(path.join(E2E, 'node_modules/playwright'));
const H = require(path.join(E2E, 'tests/support/onboarding_helpers'));

const [, , webDir, outDir] = process.argv;
fs.mkdirSync(outDir, { recursive: true });

const MIME = { '.js': 'text/javascript', '.html': 'text/html', '.json': 'application/json', '.wasm': 'application/wasm', '.png': 'image/png', '.ttf': 'font/ttf', '.otf': 'font/otf', '.svg': 'image/svg+xml' };
function serve(dir, port) {
  return new Promise((res) => {
    const s = http.createServer((req, resp) => {
      let p = decodeURIComponent(new URL(req.url, 'http://x').pathname);
      let f = path.join(dir, p);
      if (!fs.existsSync(f) || fs.statSync(f).isDirectory()) f = path.join(dir, 'index.html');
      resp.writeHead(200, { 'content-type': MIME[path.extname(f)] || 'application/octet-stream' });
      fs.createReadStream(f).pipe(resp);
    });
    s.listen(port, '127.0.0.1', () => res(s));
  });
}

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));

(async () => {
  const server = await serve(webDir, 4173);
  const browser = await chromium.launch({ executablePath: process.env.CHROME || undefined, args: ['--font-render-hinting=none'] });
  const context = await browser.newContext({
    ...devices['iPhone 13'], viewport: { width: 390, height: 844 }, deviceScaleFactor: 2,
    isMobile: true, hasTouch: true, baseURL: 'http://127.0.0.1:4173', locale: 'pt-BR',
  });
  await context.route('https://www.gstatic.com/flutter-canvaskit/**', async (route) => {
    const rel = new URL(route.request().url()).pathname.split('/').slice(3).join('/');
    const f = path.join(webDir, 'canvaskit', rel);
    await route.fulfill({ status: 200, contentType: MIME[path.extname(f)] || 'application/octet-stream', headers: { 'access-control-allow-origin': '*' }, body: fs.readFileSync(f) });
  });
  const ROBOTO = fs.readFileSync(process.env.ROBOTO_TTF || '/usr/share/fonts/truetype/google-fonts/ofl/roboto/Roboto[wdth,wght].ttf');
  const EMOJI = ['/usr/share/fonts/truetype/noto/NotoColorEmoji.ttf'].find((f) => fs.existsSync(f));
  await context.route('https://fonts.gstatic.com/**', async (route) => {
    const u = route.request().url();
    if (/roboto/i.test(u)) return route.fulfill({ status: 200, contentType: 'font/ttf', headers: { 'access-control-allow-origin': '*' }, body: ROBOTO });
    if (/emoji/i.test(u) && EMOJI) return route.fulfill({ status: 200, contentType: 'font/ttf', headers: { 'access-control-allow-origin': '*' }, body: fs.readFileSync(EMOJI) });
    return route.fulfill({ status: 404, body: '' });
  });
  await context.route('https://www.gstatic.com/firebasejs/**', async (route) => {
    const name = path.basename(new URL(route.request().url()).pathname);
    const f = path.join(process.env.FIREBASE_PKG || path.join(E2E, 'node_modules/firebase'), name);
    if (!fs.existsSync(f)) return route.fulfill({ status: 404, body: '' });
    await route.fulfill({ status: 200, contentType: 'text/javascript', headers: { 'access-control-allow-origin': '*' }, body: fs.readFileSync(f) });
  });
  await context.route('https://accounts.google.com/**', (route) => route.fulfill({ status: 200, contentType: 'text/javascript', body: '' }));
  await context.route('**/__/firebase/init.json', (route) => route.fulfill({ status: 404, body: '' }));
  const page = await context.newPage();
  await H.grantOnboardingGeolocation(context, 'http://127.0.0.1:4173');
  await H.mockTileServer(context);
  await H.mockShellFeedBff(page);
  const SOC = { id: 't1', name: 'Socorro', latitude: -22.5905, longitude: -46.5289 };
  const ago = (h) => new Date(Date.now() - h * 3600e3).toISOString();
  const COVER = 'data:image/png;base64,' + fs.readFileSync(path.resolve(__dirname, '../../../design-system/assets/cover-rainforest.png')).toString('base64');
  const post = (id, title, content, type, h, author, color, handle, likes, comments, media, extra = {}) => ({
    post: { id, title, content, type, visibility: 'Public', createdAtUtc: ago(h), ...extra },
    counts: { likes, comments, shares: 0 }, userInteractions: { liked: false, shared: false },
    media: media ? [{ url: COVER }] : [], metadata: { canDelete: false, isHighlighted: !!extra.isHighlighted },
    author: { displayName: author, avatarColor: color, handle, membership: 'MORADOR' } });
  const FEED = [
    post('s1', 'Rio do Peixe mais turvo depois da chuva', 'Passei hoje cedo pela ponte do bairro das Lavras: água barrenta e margem cedendo perto do trecho sem mata ciliar. Alguém sabe se tem algum grupo cuidando disso?', 'general', 2, 'Joana Prado', '#4F956F', 'joana.lavras', 41, 9, true),
    post('s2', 'Mutirão de plantio na margem do Rio do Peixe', 'Sábado, 8h, no trecho das Lavras. Precisamos de enxadas, luvas e mudas nativas. Café comunitário ao final.', 'alert', 5, 'Associação Amigos do Rio do Peixe', '#2A6FDB', 'amigos.riodopeixe', 64, 12, false, { isHighlighted: true }),
    post('s3', 'Excedente de banana e mandioca', 'Colhemos mais do que conseguimos vender. Quem quiser, passa no sítio até domingo — troco por mudas ou ajuda na colheita.', 'general', 20, 'Sítio Boa Vista', '#C9962B', 'sitio.boavista', 27, 6, false),
  ];
  await page.route('**/api/v2/journeys/**', async (route) => {
    const p = new URL(route.request().url()).pathname;
    const j = (b) => route.fulfill({ status: 200, contentType: 'application/json; charset=utf-8', body: JSON.stringify(b) });
    if (p.endsWith('/onboarding/locate')) return j({ territoryId: 't1', name: 'Socorro', city: 'Socorro', state: 'SP', isNeighborhood: false, created: false, municipalityId: 'm1', municipalityName: 'Socorro', peopleCount: 184, residentCount: 61 });
    if (p.endsWith('/onboarding/suggested-territories')) return j({ territories: [{ id: 't1', name: 'Socorro', region: 'Socorro · SP', members: 184, description: '0.3 km de distância', distanceKm: 0.3, latitude: SOC.latitude, longitude: SOC.longitude, isPending: false }] });
    if (p.endsWith('/territories/paged')) return j({ items: [{ id: 't1', name: 'Socorro', description: '0.3 km de distância', region: 'Socorro · SP', members: 184 }], pageNumber: 1, pageSize: 50, totalCount: 1 });
    if (/\/territories\/t1$/.test(p)) return j({ ...SOC, radiusKm: 3 });
    if (p.endsWith('/feed/territory-feed')) return j({ items: FEED, pageNumber: 1, pageSize: 20, totalCount: FEED.length });
    if (p.endsWith('/map/pins')) return j([
      { pinType: 'asset', assetSubtype: 'river', latitude: -22.588, longitude: -46.522, title: 'Rio do Peixe' },
      { pinType: 'post', latitude: -22.594, longitude: -46.531, title: 'Rio do Peixe mais turvo', postId: 's1' },
      { pinType: 'event', latitude: -22.585, longitude: -46.535, title: 'Mutirão de plantio' },
      { pinType: 'entity', latitude: -22.592, longitude: -46.527, title: 'Feira do produtor' } ]);
    if (p.endsWith('/events/territory-events')) return j({ items: [{ event: { id: 'e1', territoryId: 't1', title: 'Mutirão de plantio na margem do Rio do Peixe', description: 'Traga luvas e enxada.', startsAtUtc: ago(-70), endsAtUtc: ago(-74), locationLabel: 'Ponte das Lavras', status: 'Scheduled' } }], pagination: { totalPages: 1 } });
    if (p.endsWith('/me/profile')) return j({ id: 'user-1', displayName: 'Ana Ribeiro', email: 'ana@example.com', bio: 'Moradora de Socorro, professora e voluntária.', interests: ['Meio ambiente', 'Agroecologia'], avatarUrl: null, createdAtUtc: '2026-01-02T12:00:00Z' });
    return route.fallback();
  });
  await H.seedAuthenticatedSession(page);
  await H.activateFlutterSemantics(page);
  await H.waitForFeed(page);
  await sleep(2500);

  const shot = async (name) => {
    await sleep(1800);
    await page.screenshot({ path: path.join(outDir, `${name}.png`) });
    console.log('ok', name);
  };
  const tap = async (text) => {
    const loc = page.getByText(text, { exact: true }).last();
    const box = await loc.boundingBox();
    if (!box) throw new Error('sem alvo: ' + text);
    await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
  };
  const scrollDown = async (dy) => {
    await page.mouse.move(195, 500);
    await page.mouse.wheel(0, dy);
  };

  if (process.env.EXTRA) {
    await page.touchscreen.tap(150, 277); await shot('17-detalhe-post');
    await page.goto('/home', { waitUntil: 'networkidle' }); await H.activateFlutterSemantics(page); await sleep(3500);
    await tap('Serviços'); await sleep(1500);
    for (let i = 0; i < 12; i++) {
      const b = await page.getByText(/^Métricas/).last().boundingBox().catch(() => null);
      console.log('metricas box', JSON.stringify(b));
      if (b && b.y > 100 && b.y < 600) { await page.touchscreen.tap(b.x + b.width / 2, b.y + b.height / 2); break; }
      await page.touchscreen.tap(195, 400).catch(()=>{});
      await page.evaluate(() => 0);
      await page.mouse.move(195, 500); await page.mouse.wheel(0, 300); await sleep(600);
    }
    await shot('11-metricas');
    await browser.close(); server.close(); return;
  }
  if (process.env.ONLY) { for (const [r, n] of JSON.parse(process.env.ONLY)) await (async () => { await page.goto(r, { waitUntil: 'networkidle' }); await H.activateFlutterSemantics(page); await sleep(4000); await shot(n); })(); await browser.close(); server.close(); return; }
  await shot('01-feed');
  await scrollDown(700); await shot('02-feed-rolado');
  const steps = [
    ['Explorar', '03-explorar'],
    ['Publicar', '04-publicar'],
    ['Serviços', '05-servicos'],
    ['Perfil', '07-perfil'],
  ];
  for (const [label, name] of steps) {
    try {
      await tap(label);
      await shot(name);
      if (name === '05-servicos') {
        await scrollDown(800); await shot('06-servicos-rolado');
        await scrollDown(900); await shot('06b-servicos-fim');
      }
      if (name === '03-explorar') { await scrollDown(700); await shot('03b-explorar-rolado'); }
    } catch (e) { console.log('falhou', label, e.message); }
  }
  const go = async (r, name) => {
    try {
      await page.goto(r, { waitUntil: 'networkidle' });
      await H.activateFlutterSemantics(page);
      await sleep(4000);
      await shot(name);
    } catch (e) { console.log('falhou', r, e.message); }
  };
  const viaExplore = async (label, name) => {
    try {
      await page.goto('/home', { waitUntil: 'networkidle' }); await H.activateFlutterSemantics(page); await sleep(3500);
      await tap('Explorar'); await sleep(1500); await tap(label); await shot(name);
    } catch (e) { console.log('falhou', label, e.message); }
  };
  await viaExplore('Governança', '08-governanca');
  await viaExplore('Recursos do território', '12-recursos');
  await viaExplore('Mapa', '13-mapa');
  await viaExplore('Alertas', '18-alertas');
  try {
    await page.goto('/home', { waitUntil: 'networkidle' }); await H.activateFlutterSemantics(page); await sleep(3500);
    await tap('Serviços'); await sleep(1200);
    for (let i = 0; i < 8; i++) {
      const loc = page.getByText(/^Métricas/).last();
      const b = await loc.boundingBox().catch(() => null);
      if (b && b.y > 120 && b.y < 700) { await page.touchscreen.tap(b.x + b.width / 2, b.y + b.height / 2); break; }
      await scrollDown(350); await sleep(500);
    }
    await shot('11-metricas');
    await page.goBack(); await sleep(1500);
    for (let i = 0; i < 8; i++) {
      const loc = page.getByText('Saúde do território', { exact: true }).last();
      const b = await loc.boundingBox().catch(() => null);
      if (b && b.y > 120 && b.y < 700) { await page.touchscreen.tap(b.x + b.width / 2, b.y + b.height / 2); break; }
      await scrollDown(350); await sleep(500);
    }
    await shot('16-em-breve');
  } catch (e) { console.log('falhou metricas', e.message); }
  for (const [r, n] of [ ['/events', '09-eventos'], ['/marketplace', '10-mercado'], ['/demands', '14-demandas'], ['/group-buys', '15-compra-coletiva'], ['/post?postId=s1&territoryId=t1', '17-detalhe-post']]) await go(r, n);
  await browser.close(); server.close(); return;
  // Jornadas abertas a partir de Serviços.
  const journeys = [
    ['Governança', '08-governanca'],
    ['Eventos', '09-eventos'],
    ['Mercado', '10-mercado'],
    ['Métricas', '11-metricas'],
  ];
  for (const [label, name] of journeys) {
    try {
      await tap('Serviços');
      await sleep(800);
      await page.evaluate(() => window.scrollTo(0, 0));
      await tap(label);
      await shot(name);
      await page.goBack().catch(() => {});
      await sleep(1000);
    } catch (e) { console.log('falhou', label, e.message); }
  }
  await browser.close();
  server.close();
})();
