/**
 * Auditoria de UX/UI: captura as telas do handoff (design-system/ui_kits/app)
 * e as do app Flutter no mesmo perfil mobile, para comparação lado a lado.
 *
 * Não é um teste de regressão: só roda com UX_AUDIT=1. As imagens vão para
 * UX_AUDIT_DIR (padrão test-results/ux-audit) e, com HANDOFF_METRICS_LOG=1,
 * também para o log em base64 (linhas UX_IMAGE <nome> <i>/<n> <dados>).
 */
const fs = require('fs');
const path = require('path');
const { test } = require('@playwright/test');
const {
  activateFlutterSemantics,
  grantOnboardingGeolocation,
  mockShellFeedBff,
  mockTileServer,
  seedAuthenticatedSession,
  tapOnboardingContinue,
} = require('./support/onboarding_helpers');

const HANDOFF_URL =
  process.env.HANDOFF_BASE_URL ||
  'http://127.0.0.1:4184/design-system/ui_kits/app/index.html';
const OUT_DIR =
  process.env.UX_AUDIT_DIR || path.join(__dirname, '..', 'test-results', 'ux-audit');

test.skip(!process.env.UX_AUDIT, 'Auditoria de UX só roda com UX_AUDIT=1.');

function logImage(name, buffer) {
  if (!process.env.HANDOFF_METRICS_LOG) return;
  const b64 = buffer.toString('base64');
  const size = 4000;
  const total = Math.ceil(b64.length / size);
  for (let i = 0; i < total; i += 1) {
    console.log(`UX_IMAGE ${name} ${i + 1}/${total} ${b64.slice(i * size, (i + 1) * size)}`);
  }
}

async function shoot(target, name) {
  fs.mkdirSync(OUT_DIR, { recursive: true });
  const buffer = await target.screenshot({ type: 'jpeg', quality: 72 });
  fs.writeFileSync(path.join(OUT_DIR, `${name}.jpg`), buffer);
  logImage(name, buffer);
}

async function quiet(page) {
  await page.addStyleTag({
    content: `*, *::before, *::after { animation: none !important; transition: none !important; caret-color: transparent !important; }`,
  });
  await page.evaluate(() => document.fonts?.ready ?? Promise.resolve());
}

// ---------------------------------------------------------------- handoff

const HANDOFF_TABS = ['feed', 'explore', 'post', 'services', 'profile'];
const HANDOFF_OVERLAYS = [
  'notifications', 'chats', 'map', 'events', 'market', 'store', 'wallet',
  'saved', 'settings', 'elections', 'manage', 'health', 'groupbuy', 'hosting',
  'demands', 'trades', 'delivery', 'sitters', 'wellness', 'rental', 'digital',
  'metrics', 'seeds', 'learning', 'ai', 'achievements', 'subscriptions',
];
const HANDOFF_JOURNEYS = ['residencia', 'checkout', 'vote', 'create', 'subscribe', 'reserva'];

async function openHandoff(page, stage) {
  await page.addInitScript((s) => {
    localStorage.setItem(
      'arah_app_v1',
      JSON.stringify({ app: { stage: s, territoryId: 't1', role: 'visitante', likes: {}, notifReads: [] } }),
    );
  }, stage);
  await page.goto(HANDOFF_URL, { waitUntil: 'networkidle' });
  await quiet(page);
  await page.waitForTimeout(600);
}

test('handoff: todas as telas', async ({ context }) => {
  test.setTimeout(600000);
  for (const stage of ['login', 'onboarding']) {
    const page = await context.newPage();
    await openHandoff(page, stage);
    await shoot(page.locator('#root > div'), `handoff_${stage}`);
    await page.close();
  }

  const page = await context.newPage();
  await openHandoff(page, 'app');
  await page.waitForFunction(() => !!window.appNav);
  const device = page.locator('#root > div');

  for (const tab of HANDOFF_TABS) {
    await page.evaluate((t) => window.appNav.goTab(t), tab);
    await page.waitForTimeout(400);
    await shoot(device, `handoff_tab_${tab}`);
  }
  for (const overlay of HANDOFF_OVERLAYS) {
    await page.evaluate((o) => { window.appNav.goTab('feed'); window.appNav.push(o); }, overlay);
    await page.waitForTimeout(400);
    await shoot(device, `handoff_screen_${overlay}`);
  }
  // Detalhe de post e conversa.
  await page.evaluate(() => { window.appNav.goTab('feed'); window.appNav.push('post', 'p1'); });
  await page.waitForTimeout(400);
  await shoot(device, 'handoff_screen_post_detail');
  await page.evaluate(() => { window.appNav.goTab('feed'); window.appNav.push('chat', window.ARAH.chats[0].id); });
  await page.waitForTimeout(400);
  await shoot(device, 'handoff_screen_chat_thread');

  for (const journey of HANDOFF_JOURNEYS) {
    await page.evaluate((j) => { window.appNav.goTab('feed'); window.openJourney(j, {}); }, journey);
    await page.waitForTimeout(500);
    await shoot(device, `handoff_journey_${journey}`);
    await page.evaluate(() => window.openJourney && window.appNav.goTab('feed'));
    await page.reload({ waitUntil: 'networkidle' });
    await quiet(page);
    await page.waitForFunction(() => !!window.appNav);
  }
});

// ---------------------------------------------------------------- app

const APP_TABS = [['Feed', 'feed']];
const APP_ROUTES = [
  'settings', 'settings/blocked', 'legal/terms', 'legal/privacy',
  'post?territoryId=t1&postId=p1',
];

async function tapText(page, text) {
  const target = page.getByText(text, { exact: true }).last();
  await target.waitFor({ state: 'visible', timeout: 20000 });
  const box = await target.boundingBox();
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
}

async function settle(page) {
  // Espera a tela parar de mudar (no máximo ~4s).
  let previous = await page.screenshot();
  for (let i = 0; i < 20; i += 1) {
    await page.waitForTimeout(200);
    const current = await page.screenshot();
    if (current.equals(previous)) return;
    previous = current;
  }
}

test('app: todas as telas', async ({ page, context, baseURL }) => {
  test.setTimeout(600000);
  await grantOnboardingGeolocation(context, baseURL);
  await mockTileServer(context);
  await mockShellFeedBff(page);

  // Login (sem sessão).
  await page.goto('/', { waitUntil: 'networkidle' });
  await page.waitForTimeout(2500);
  await shoot(page, 'app_login');

  // Onboarding e shell.
  await seedAuthenticatedSession(page);
  await page.waitForURL(/onboarding|home/, { timeout: 60000 });
  await activateFlutterSemantics(page);
  await settle(page);
  if (page.url().includes('onboarding')) {
    await shoot(page, 'app_onboarding');
    await tapOnboardingContinue(page);
    await page.waitForURL('**/home', { timeout: 60000 });
  }
  await activateFlutterSemantics(page);
  await settle(page);

  for (const [label, name] of APP_TABS) {
    try {
      await tapText(page, label);
      await settle(page);
      await shoot(page, `app_tab_${name}`);
    } catch (error) {
      console.log(`UX_AUDIT_MISS tab ${name}: ${error.message.split('\n')[0]}`);
    }
  }

  for (const route of APP_ROUTES) {
    try {
      await page.evaluate((r) => { window.location.hash = `#/${r}`; }, route);
      await page.waitForTimeout(800);
      await settle(page);
      await shoot(page, `app_route_${route.split('?')[0].replace(/[-/]/g, '_')}`);
    } catch (error) {
      console.log(`UX_AUDIT_MISS route ${route}: ${error.message.split('\n')[0]}`);
    }
  }

  // Configurações rolada (privacidade, LGPD, termos) e o fluxo de denúncia.
  async function step(name, fn) {
    try { await fn(); } catch (error) {
      console.log(`UX_AUDIT_MISS ${name}: ${error.message.split('\n')[0]}`);
    }
  }
  await step('settings scrolled', async () => {
    await page.evaluate(() => { window.location.hash = '#/settings'; });
    await page.waitForTimeout(800);
    await settle(page);
    await page.mouse.move(195, 500);
    await page.mouse.wheel(0, 900);
    await page.waitForTimeout(600);
    await shoot(page, 'app_settings_2');
  });
  await step('export', async () => {
    await tapText(page, 'Exportar meus dados');
    await settle(page);
    await shoot(page, 'app_export_sheet');
    await page.keyboard.press('Escape');
    await settle(page);
  });
  await step('delete account', async () => {
    await page.evaluate(() => { window.location.hash = '#/settings'; });
    await page.waitForTimeout(800);
    await settle(page);
    await page.mouse.move(195, 500);
    await page.mouse.wheel(0, 900);
    await page.waitForTimeout(600);
    await tapText(page, 'Excluir conta');
    await settle(page);
    await shoot(page, 'app_delete_dialog');
    await tapText(page, 'Cancelar');
    await settle(page);
  });
  await step('comment actions', async () => {
    await page.evaluate(() => { window.location.hash = '#/post?territoryId=t1&postId=p1'; });
    await page.waitForTimeout(800);
    await settle(page);
    const more = page.getByRole('button', { name: 'Mais ações' }).first();
    await more.waitFor({ state: 'visible', timeout: 20000 });
    const box = await more.boundingBox();
    await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
    await settle(page);
    await shoot(page, 'app_content_actions');
    await tapText(page, 'Denunciar Dona Lúcia');
    await settle(page);
    await shoot(page, 'app_report_sheet');
    await tapText(page, 'Spam ou golpe');
    await settle(page);
    await shoot(page, 'app_report_sheet_selected');
  });

  // Minha loja (segunda aba do Mercado).
  try {
    await page.evaluate(() => { window.location.hash = '#/marketplace'; });
    await page.waitForTimeout(800);
    await settle(page);
    await tapText(page, 'Minha loja');
    await settle(page);
    await shoot(page, 'app_store');
    await page.mouse.move(195, 500);
    await page.mouse.wheel(0, 640);
    await page.waitForTimeout(500);
    await shoot(page, 'app_store_2');
  } catch (error) {
    console.log(`UX_AUDIT_MISS store: ${error.message.split('\n')[0]}`);
  }

  // Galeria do design system (build com DS_GALLERY=true), rolando a página.
  try {
    await page.evaluate(() => { window.location.hash = '#/design-system'; });
    await page.waitForTimeout(800);
    await settle(page);
    for (let i = 1; i <= 8; i += 1) {
      await shoot(page, `app_gallery_${i}`);
      await page.mouse.move(195, 500);
      await page.mouse.wheel(0, 640);
      await page.waitForTimeout(500);
    }
  } catch (error) {
    console.log(`UX_AUDIT_MISS gallery: ${error.message.split('\n')[0]}`);
  }

  // Seletor de território e detalhe de post a partir do feed.
  try {
    await page.evaluate(() => { window.location.hash = '#/home'; });
    await settle(page);
    await tapText(page, 'Feed');
    await settle(page);
    await tapText(page, 'Camburi');
    await settle(page);
    await shoot(page, 'app_sheet_territory');
  } catch (error) {
    console.log(`UX_AUDIT_MISS territory sheet: ${error.message.split('\n')[0]}`);
  }
});
