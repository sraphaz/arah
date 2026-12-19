const fs = require('fs');
const path = require('path');
const { test, expect } = require('@playwright/test');
const {
  activateFlutterSemantics,
  grantOnboardingGeolocation,
  mockShellFeedBff,
  seedAuthenticatedSession,
  waitForFeed,
} = require('./support/onboarding_helpers');

// Teste de tela ao vivo (workflow data-sources-live): o backend consultou Socorro de verdade
// (IBGE, OpenStreetMap, INPE, INMET) e gravou os pins em ARAH_SOCORRO_FIXTURE. Aqui o app web
// abre o mapa com esses pins e os tiles reais do OpenStreetMap, e cada filtro vira um print.
const FIXTURE_PATH = process.env.ARAH_SOCORRO_FIXTURE;
const SHOTS = path.join(__dirname, '..', 'test-results', 'socorro');

const GROUPS = {
  Natureza: ['waterfall', 'beach', 'peak', 'viewpoint', 'nature', 'park'],
  Comer: ['food'],
  Hospedagem: ['lodging', 'camping'],
  Compras: ['shop'],
  Saúde: ['health'],
  Serviços: ['school', 'worship', 'government', 'bank', 'fuel', 'service'],
  Passeios: ['attraction', 'sport'],
};

function json(body) {
  return { status: 200, contentType: 'application/json; charset=utf-8', body: JSON.stringify(body) };
}

function pointsLabel(count) {
  return count === 1 ? '1 ponto' : `${count} pontos`;
}

async function tapText(page, text) {
  const target = page.getByText(text, { exact: true }).first();
  await target.waitFor({ state: 'attached', timeout: 20000 });
  // Em tela larga o app fica numa coluna centralizada (ArahWideFrame) e a fileira de filtros rola:
  // um chip fora da coluna não recebe toque por coordenada. O clique no nó de acessibilidade aciona o
  // toque do Flutter onde quer que o chip esteja na fileira.
  await target.dispatchEvent('click');
}

async function shot(page, name) {
  // Tiles reais do OpenStreetMap: dá tempo de carregar.
  await page.waitForLoadState('networkidle').catch(() => {});
  await page.waitForTimeout(2500);
  fs.mkdirSync(SHOTS, { recursive: true });
  await page.screenshot({ path: path.join(SHOTS, `${name}.png`) });
}

test.skip(!FIXTURE_PATH, 'Só no workflow data-sources-live (precisa de ARAH_SOCORRO_FIXTURE).');

// Tela larga (coluna centralizada do ArahWideFrame); os chips são acionados pelo nó de acessibilidade.
test.use({ viewport: { width: 1440, height: 900 }, deviceScaleFactor: 1, isMobile: false, hasTouch: true });

test('Socorro ao vivo: pins reais com ícone por tipo e filtros do mapa', async ({ context, page, baseURL }) => {
  test.setTimeout(180000);
  const fixture = JSON.parse(fs.readFileSync(FIXTURE_PATH, 'utf8'));
  const { territory, pins } = fixture;
  expect(pins.length).toBeGreaterThan(0);

  await grantOnboardingGeolocation(context, baseURL);
  await context.setGeolocation({ latitude: territory.latitude, longitude: territory.longitude });

  await mockShellFeedBff(page);
  // Registrado depois: tem prioridade. O que não for de Socorro segue para o mock do feed.
  await page.route('**/api/v2/journeys/**', async (route) => {
    const url = new URL(route.request().url());
    const p = url.pathname;
    if (p.endsWith('/onboarding/locate')) {
      await route.fulfill(json({
        territoryId: territory.id, name: territory.name, city: 'Socorro', state: 'SP',
        isNeighborhood: false, created: false, municipalityId: territory.id, municipalityName: 'Socorro',
        peopleCount: 12, residentCount: 3,
      }));
      return;
    }
    if (p.endsWith(`/territories/${territory.id}`)) {
      await route.fulfill(json({
        id: territory.id, name: territory.name, latitude: territory.latitude, longitude: territory.longitude,
        boundaryPolygon: territory.boundaryPolygon,
      }));
      return;
    }
    if (p.endsWith('/map/pins')) {
      await route.fulfill(json(pins));
      return;
    }
    await route.fallback();
  });

  await seedAuthenticatedSession(page);
  await activateFlutterSemantics(page);
  await waitForFeed(page);
  await expect(page.locator('body')).toContainText('Socorro');

  // Abre o mapa (estratégia de URL com #).
  await page.evaluate(() => { window.location.hash = '#/map'; });
  await activateFlutterSemantics(page);
  const body = page.locator('body');
  await expect(body).toContainText(pointsLabel(pins.length), { timeout: 30000 });
  await shot(page, '01-todos');

  const countFor = (kinds) => pins.filter((pin) => kinds.includes(pin.kind)).length;
  let order = 2;
  for (const [label, kinds] of Object.entries(GROUPS)) {
    const expected = countFor(kinds);
    if (expected === 0) continue;
    await tapText(page, label);
    await expect(body).toContainText(pointsLabel(expected), { timeout: 15000 });
    await shot(page, `${String(order++).padStart(2, '0')}-${label.toLowerCase()}`);
    await tapText(page, label); // de novo: volta para Todos
    await expect(body).toContainText(pointsLabel(pins.length), { timeout: 15000 });
  }

  const alerts = pins.filter((pin) => pin.pinType === 'alert').length;
  if (alerts > 0) {
    // O chip de Alertas fica no fim da fileira: rola até ele.
    await page.getByText('Alertas', { exact: true }).first().scrollIntoViewIfNeeded().catch(() => {});
    await tapText(page, 'Alertas');
    await expect(body).toContainText(pointsLabel(alerts), { timeout: 15000 });
    await shot(page, `${String(order++).padStart(2, '0')}-alertas`);
  }
});
