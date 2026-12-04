/**
 * Telas das jornadas para avaliação: abre cada jornada do app com o BFF
 * simulado e fotografa os passos (e a tela equivalente do handoff, quando há).
 *
 * Não é teste de regressão: só roda com JOURNEY_SCREENS=1. As imagens vão para
 * JOURNEY_SCREENS_DIR (padrão test-results/journeys) e, com
 * HANDOFF_METRICS_LOG=1, para o log em base64 (linhas UX_IMAGE <nome> <i>/<n> <dados>).
 * JOURNEYS=demandas,... escolhe as jornadas (padrão: todas).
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

test.skip(!process.env.JOURNEY_SCREENS, 'Telas das jornadas só rodam com JOURNEY_SCREENS=1.');

const OUT_DIR = process.env.JOURNEY_SCREENS_DIR || path.join(__dirname, '..', 'test-results', 'journeys');
const HANDOFF_URL =
  process.env.HANDOFF_BASE_URL || 'http://127.0.0.1:4184/design-system/ui_kits/app/index.html';
const WANTED = (process.env.JOURNEYS || '').split(',').map((s) => s.trim()).filter(Boolean);
const wants = (name) => WANTED.length === 0 || WANTED.includes(name);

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

async function settle(page) {
  let previous = await page.screenshot();
  for (let i = 0; i < 20; i += 1) {
    await page.waitForTimeout(200);
    const current = await page.screenshot();
    if (current.equals(previous)) return;
    previous = current;
  }
}

async function tapText(page, text) {
  const target = page.getByText(text, { exact: true }).last();
  await target.waitFor({ state: 'visible', timeout: 20000 });
  const box = await target.boundingBox();
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
}

async function go(page, route) {
  await page.evaluate((r) => { window.location.hash = `#/${r}`; }, route);
  await page.waitForTimeout(800);
  await settle(page);
}

function json(body, status = 200) {
  return { status, contentType: 'application/json; charset=utf-8', body: JSON.stringify(body) };
}

function isoAgo(minutes) {
  return new Date(Date.now() - minutes * 60 * 1000).toISOString();
}

// ---------------------------------------------------------------- demandas

const DEMANDS_OPEN = [
  {
    id: 'd1', territoryId: 't1', kind: 'Service', title: 'Conserto de bicicleta',
    description: 'O pneu traseiro furou e a corrente está escapando. Preciso até sábado para ir à feira.',
    category: 'Consertos', budgetCents: 5000, neededByUtc: new Date(Date.now() + 3 * 864e5).toISOString(),
    visibility: 'Public', status: 'Active', createdBy: { userId: 'u2', displayName: 'Dona Marta' },
    openOfferCount: 0, isMine: false, myOfferStatus: null, createdAtUtc: isoAgo(90),
  },
  {
    id: 'd3', territoryId: 't1', kind: 'Item', title: 'Escada de 3 metros emprestada',
    description: 'Para limpar a calha antes das chuvas.', category: null, budgetCents: null,
    visibility: 'ResidentsOnly', status: 'Active', createdBy: { userId: 'u3', displayName: 'Seu Tião' },
    openOfferCount: 1, isMine: false, myOfferStatus: 'Pending', createdAtUtc: isoAgo(60 * 26),
  },
];
const DEMAND_MINE = {
  id: 'd2', territoryId: 't1', kind: 'Service', title: 'Aulas de violão para iniciante',
  description: 'Duas vezes por semana, à tarde.', category: 'Aulas', budgetCents: 8000,
  visibility: 'Public', status: 'Active', createdBy: { userId: 'user-1', displayName: 'Você' },
  openOfferCount: 2, isMine: true, myOfferStatus: null, createdAtUtc: isoAgo(60 * 5),
};
const DEMAND_MINE_OFFERS = [
  {
    id: 'o1', demandId: 'd2', offeredBy: { userId: 'u4', displayName: 'Bruno Caiçara' },
    message: 'Dou aula na minha varanda, terças e quintas às 16h. Tenho violão para emprestar.',
    priceCents: 6000, availability: 'terças e quintas, 16h', status: 'Pending', isMine: false, createdAtUtc: isoAgo(120),
  },
  {
    id: 'o2', demandId: 'd2', offeredBy: { userId: 'u5', displayName: 'Marina Souza' },
    message: 'Posso ensinar o básico de graça em troca de ajuda na horta.',
    priceCents: null, availability: 'sábados de manhã', status: 'Pending', isMine: false, createdAtUtc: isoAgo(40),
  },
];

async function mockDemands(page) {
  // Rotas registradas depois valem antes das do mockShellFeedBff.
  await page.route('**/api/v2/journeys/membership/**', (route) => {
    const m = new URL(route.request().url()).pathname.match(/\/membership\/([^/]+)\/me$/);
    if (!m) return route.fallback();
    return route.fulfill(json({ id: 'm1', userId: 'user-1', territoryId: m[1], role: 'RESIDENT' }));
  });
  await page.route('**/api/v2/journeys/demands**', (route) => {
    const url = new URL(route.request().url());
    const p = url.pathname.replace(/.*\/journeys\/demands\/?/, '');
    if (p === '') {
      if (route.request().method() === 'POST') return route.fulfill(json({ demand: DEMAND_MINE, offers: [] }, 201));
      const mine = url.searchParams.get('scope') === 'mine';
      return route.fulfill(json({ items: mine ? [DEMAND_MINE] : DEMANDS_OPEN, hasMore: false }));
    }
    if (p === 'd2') return route.fulfill(json({ demand: DEMAND_MINE, offers: DEMAND_MINE_OFFERS }));
    if (p === 'd3') {
      return route.fulfill(json({
        demand: DEMANDS_OPEN[1],
        offers: [{
          id: 'o9', demandId: 'd3', offeredBy: { userId: 'user-1', displayName: 'Você' },
          message: 'Tenho uma escada de alumínio, posso levar amanhã cedo.', priceCents: null,
          availability: 'amanhã cedo', status: 'Pending', isMine: true, createdAtUtc: isoAgo(30),
        }],
      }));
    }
    return route.fulfill(json({ demand: DEMANDS_OPEN[0], offers: [] }));
  });
}

async function demandasJourney(page) {
  await go(page, 'home');
  try {
    await tapText(page, 'Serviços');
    await settle(page);
    await shoot(page, 'demandas_01_hub_servicos');
  } catch (error) {
    console.log(`JOURNEY_MISS hub: ${error.message.split('\n')[0]}`);
  }
  await go(page, 'demands');
  await shoot(page, 'demandas_02_abertos');
  await tapText(page, 'Meus pedidos');
  await settle(page);
  await shoot(page, 'demandas_03_meus_pedidos');
  await tapText(page, 'Pedir');
  await settle(page);
  await shoot(page, 'demandas_04_novo_pedido');
  await go(page, 'demands/d1');
  await shoot(page, 'demandas_05_detalhe_oferecer');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 700);
  await settle(page);
  await shoot(page, 'demandas_06_formulario_oferta');
  await go(page, 'demands/d3');
  await shoot(page, 'demandas_07_minha_oferta');
  await go(page, 'demands/d2');
  await shoot(page, 'demandas_08_quem_pediu_ofertas');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 700);
  await settle(page);
  await shoot(page, 'demandas_09_quem_pediu_ofertas_fim');
}

// ---------------------------------------------------------------- execução

const JOURNEYS = [
  { name: 'demandas', handoff: ['demands'], mock: mockDemands, run: demandasJourney },
];

test('jornadas: app', async ({ page, context, baseURL }) => {
  test.setTimeout(600000);
  await grantOnboardingGeolocation(context, baseURL);
  await mockTileServer(context);
  await mockShellFeedBff(page);
  for (const journey of JOURNEYS.filter((j) => wants(j.name))) {
    await journey.mock(page);
  }
  // Mesmo caminho da auditoria de UX: sessão, escolha do território no onboarding e shell.
  await seedAuthenticatedSession(page);
  await page.waitForURL(/onboarding|home/, { timeout: 60000 });
  await activateFlutterSemantics(page);
  await settle(page);
  if (page.url().includes('onboarding')) {
    await tapOnboardingContinue(page);
    await page.waitForURL('**/home', { timeout: 60000 });
  }
  await activateFlutterSemantics(page);
  await settle(page);
  for (const journey of JOURNEYS.filter((j) => wants(j.name))) {
    try {
      await journey.run(page);
    } catch (error) {
      console.log(`JOURNEY_MISS ${journey.name}: ${error.message.split('\n')[0]}`);
      await shoot(page, `${journey.name}_erro`);
    }
  }
});

test('jornadas: handoff', async ({ page }) => {
  test.setTimeout(300000);
  const overlays = JOURNEYS.filter((j) => wants(j.name)).flatMap((j) => j.handoff.map((h) => [j.name, h]));
  if (overlays.length === 0) return;
  await page.addInitScript(() => {
    localStorage.setItem('arah_app_v1', JSON.stringify({ app: { stage: 'app', territoryId: 't1', role: 'morador', likes: {}, notifReads: [] } }));
  });
  await page.goto(HANDOFF_URL, { waitUntil: 'networkidle' });
  await page.waitForFunction(() => !!window.appNav, null, { timeout: 120000 });
  const device = page.locator('#root > div');
  for (const [name, overlay] of overlays) {
    await page.evaluate((o) => { window.appNav.goTab('feed'); window.appNav.push(o); }, overlay);
    await page.waitForTimeout(600);
    await shoot(device, `${name}_00_handoff_${overlay}`);
  }
});
