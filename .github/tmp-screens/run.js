const { chromium } = require(process.env.PW || '@playwright/test');
const H = require(process.env.HELPERS);
const fs = require('fs');

const BASE = 'http://127.0.0.1:4173';
const OUT = process.env.OUT || '/tmp/shots/out';
const ARTS = process.env.ARTS || '/tmp/shots/arts';
fs.mkdirSync(OUT, { recursive: true });
const STEP = process.argv[2] || 'all';

const uploads = [];
let published = null;

function partsOf(buf, contentType) {
  const boundary = '--' + /boundary=(.+)$/.exec(contentType)[1];
  const out = [];
  let start = buf.indexOf(boundary);
  while (start >= 0) {
    const next = buf.indexOf(boundary, start + boundary.length);
    if (next < 0) break;
    const part = buf.slice(start + boundary.length, next);
    const sep = part.indexOf('\r\n\r\n');
    if (sep >= 0) out.push({ head: part.slice(0, sep).toString(), body: part.slice(sep + 4, part.length - 2) });
    start = next;
  }
  return out;
}

(async () => {
  const browser = await chromium.launch({
    ...(process.env.LOCAL ? { executablePath: '/usr/bin/google-chrome' } : {}),
    args: ['--font-render-hinting=none', '--no-sandbox'],
  });
  const context = await browser.newContext({
    viewport: { width: 390, height: 844 },
    deviceScaleFactor: 2,
    isMobile: true,
    hasTouch: true,
    baseURL: BASE,
    userAgent:
      'Mozilla/5.0 (iPhone; CPU iPhone OS 17_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.0 Mobile/15E148 Safari/604.1',
  });
  if (process.env.LOCAL) await context.route('https://www.gstatic.com/flutter-canvaskit/**', async (route) => {
    const rest = new URL(route.request().url()).pathname.split('/').slice(3).join('/');
    const file = `/tmp/shots/web/canvaskit/${rest}`;
    if (!fs.existsSync(file)) return route.fulfill({ status: 404, body: '' });
    const type = file.endsWith('.wasm') ? 'application/wasm' : 'text/javascript';
    await route.fulfill({ status: 200, contentType: type, headers: { 'access-control-allow-origin': '*' }, body: fs.readFileSync(file) });
  });
  if (process.env.LOCAL) await context.route(/fonts\.gstatic\.com|accounts\.google\.com|fonts\.googleapis\.com/, (route) => route.fulfill({ status: 404, body: '' }));
  const page = await context.newPage();
  page.on('console', (m) => { const t = m.text(); if (/Foto|foto|Codec|codec|decode|Error|rror/.test(t)) console.log('[console]', t.slice(0, 400)); });
  page.on('pageerror', (e) => console.log('[pageerror]', String(e).slice(0, 400)));
  await H.grantOnboardingGeolocation(context, BASE);
  await H.mockTileServer(context);
  await H.mockShellFeedBff(page);
  // Rotas registradas depois têm prioridade.
  await page.route('**/api/v2/journeys/**', async (route) => {
    const req = route.request();
    const path = new URL(req.url()).pathname;
    if (path.endsWith('/media/upload')) {
      const parts = partsOf(req.postDataBuffer(), req.headers()['content-type']);
      const file = parts.find((p) => /filename=/.test(p.head));
      const id = `m${uploads.length + 1}`;
      uploads.push({ id, png: file ? file.body : null });
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ id }) });
      return;
    }
    if (path.endsWith('/feed/create-post')) {
      const body = req.postDataJSON();
      published = body;
      await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ post: { id: 'p-new' } }) });
      return;
    }
    if (path.endsWith('/feed/territory-feed') && published) {
      const media = published.mediaIds.map((id) => {
        const u = uploads.find((x) => x.id === id);
        return { url: `data:image/png;base64,${u.png.toString('base64')}` };
      });
      const item = {
        post: {
          id: 'p-new',
          title: published.title,
          content: published.content,
          type: 'general',
          visibility: 'Public',
          createdAtUtc: new Date().toISOString(),
        },
        counts: { likes: 0, comments: 0, shares: 0 },
        userInteractions: { liked: false, shared: false },
        media,
        metadata: { canDelete: true },
        author: { displayName: 'Raphael', avatarColor: '#7BC79A', handle: 'raphael', membership: 'MORADOR' },
      };
      const items = [item, ...H.SHELL_FEED_ITEMS];
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({ items, pageNumber: 1, pageSize: 20, totalCount: items.length }),
      });
      return;
    }
    await route.fallback();
  });

  await H.seedAuthenticatedSession(page);
  await H.activateFlutterSemantics(page);
  await H.waitForFeed(page);
  await page.waitForTimeout(1500);
  const shot = async (name) => {
    await page.waitForTimeout(700);
    await page.screenshot({ path: `${OUT}/${name}.png` });
    console.log('shot', name);
  };
  const tapText = async (text, opts = {}) => {
    const loc = page.getByText(text, { exact: opts.exact ?? false }).first();
    await loc.click({ timeout: 10000, force: true });
  };
  const dump = async () =>
    console.log((await page.evaluate(() => document.body.innerText)).slice(0, 800));

  try {
    await shot('00-feed');
    await tapText('Publicar', { exact: true });
    await page.waitForTimeout(1500);
    await shot('01-publicar-vazio');
    await dump();

    const chooser = page.waitForEvent('filechooser', { timeout: 10000 });
    await page.getByText(/Escolher fotos/).first().click({ force: true });
    const fc = await chooser;
    await fc.setFiles([1, 2, 3, 4, 5].map((i) => `${ARTS}/arte-${i}.png`));
    await page.waitForTimeout(3000);
    await shot('02-prevalia-4x5');
    await dump();
    if (STEP === 'stop2') return;
    console.log('texto após escolher:', (await page.evaluate(() => document.body.innerText)).slice(0, 300));

    // Desliza a prévia para a segunda foto.
    await page.mouse.move(330, 300);
    await page.mouse.down();
    await page.mouse.move(60, 300, { steps: 12 });
    await page.mouse.up();
    await page.waitForTimeout(900);
    await shot('03-previa-foto-2');

    await tapText('1:1', { exact: true });
    await page.waitForTimeout(1200);
    await shot('04-formato-1x1');
    await tapText('4:5', { exact: true });
    await page.waitForTimeout(800);

    const caption = page.getByRole('textbox').first();
    await caption.click({ force: true });
    await page.keyboard.type(
      'Hoje fundamos o Território de Socorro no Arah! Assembleia sábado, 20/12, às 10h, na Praça da Matriz. Traga a vizinhança. #territoriodesocorro',
      { delay: 5 },
    );
    await page.keyboard.press('Escape').catch(() => {});
    await page.mouse.wheel(0, 600);
    await page.waitForTimeout(800);
    await shot('05-legenda');
    await dump();

    await page.getByText('Publicar no território').first().click({ force: true });
    await page.waitForTimeout(5000);
    await shot('06-depois-de-publicar');
    await dump();
    // Pode voltar à aba Feed, se ficou na tela de publicar.
    if (!(await page.evaluate(() => document.body.innerText.includes('Hoje fundamos')))) {
      await page.getByText('Feed', { exact: true }).last().click({ force: true });
      await page.waitForTimeout(2500);
    }
    await shot('07-feed-carrossel');
    await page.mouse.move(330, 420);
    await page.mouse.down();
    await page.mouse.move(40, 420, { steps: 12 });
    await page.mouse.up();
    await page.waitForTimeout(900);
    await shot('08-feed-foto-2');
    await page.mouse.dblclick(195, 420);
    await page.waitForTimeout(400);
    await shot('09-dois-toques-curtir');
    await page.waitForTimeout(1500);
    await shot('10-curtido');
    console.log('publicado', JSON.stringify({ ...published, mediaIds: published && published.mediaIds }));
  } catch (e) {
    console.log('ERRO', e.message);
    await shot('zz-erro');
    await dump();
  }
  await browser.close();
})();
