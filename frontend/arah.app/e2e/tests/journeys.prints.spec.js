const { test, expect } = require('@playwright/test');
const {
  activateFlutterSemantics,
  grantOnboardingGeolocation,
  mockShellFeedBff,
  mockTileServer,
  seedAuthenticatedSession,
  waitForFeed,
} = require('./support/onboarding_helpers');
const { ERROR_TEXT, printJourney } = require('./support/journey_prints');
const { mockOfficialAlerts } = require('./support/alerts_mock');
const { mockDemands } = require('./support/demands_mock');
const { mockProjects } = require('./support/projects_mock');
const { mockStays } = require('./support/stays_mock');

// Prints das jornadas principais: a evidência de UI de cada entrega. O CI publica a pasta
// `prints-jornadas/` como artefato. BFF simulada e pessoas, lojas e lugares fictícios.

const openRoute = (route) => (page) =>
  page.evaluate((hash) => { window.location.hash = hash; }, `#${route}`);

const tapLabel = (label) => async (page) => {
  const target = page.getByText(label, { exact: true }).last();
  // Quando os dados chegam, o Flutter troca o elemento do mesmo texto: espera um que tenha lugar na tela.
  let box = null;
  await expect.poll(async () => (box = await target.boundingBox()), { timeout: 15000, message: `Texto sem área de toque: ${label}` }).not.toBeNull();
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
};

// Botões do fim da página: rola até eles estarem na tela. Longe dela, o Flutter nem os põe na página.
const tapAtTheEnd = (label) => async (page) => {
  await page.mouse.move(195, 500);
  await expect(async () => {
    await page.mouse.wheel(0, 4000);
    const box = await page.getByText(label, { exact: true }).last().boundingBox({ timeout: 1000 });
    expect(box.y + box.height).toBeLessThan(page.viewportSize().height);
  }).toPass({ timeout: 15000 });
  await tapLabel(label)(page);
};

const openDemandFilter = async (page) => {
  await openRoute('/demands')(page);
  await tapLabel('Filtrar')(page);
};

// Pelo mapa: toca no preço e arrasta um pouco, para aparecer "Buscar nesta área".
const openStaysMap = async (page) => {
  await openRoute('/stays')(page);
  await tapLabel('Mapa')(page);
  const price = page.getByRole('button', { name: /^Casa caiçara à beira-mar, R/ });
  await price.waitFor({ state: 'attached', timeout: 15000 });
  const box = await price.boundingBox();
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
  await page.getByText('Reservar', { exact: true }).last().waitFor({ state: 'attached', timeout: 15000 });
  await page.mouse.move(120, 420);
  await page.mouse.down();
  await page.mouse.move(150, 400, { steps: 6 });
  await page.mouse.up();
};

// As datas mudam todo dia: o print fica só com as pessoas.
const openStaySearch = async (page) => {
  await openRoute('/stays')(page);
  await page.getByText('Reservar', { exact: true }).last().waitFor({ state: 'attached', timeout: 15000 });
  await tapLabel('Quando e quantas pessoas?')(page);
  const more = page.getByRole('button', { name: 'Mais pessoas' });
  await more.waitFor({ state: 'attached', timeout: 15000 });
  const box = await more.boundingBox();
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
};

const openStayPlace = async (page) => {
  await openRoute('/stays/h3')(page);
  await tapAtTheEnd('Editar hospedagem')(page);
  await tapAtTheEnd('Mudar o lugar')(page);
};

const SIGNED_IN_JOURNEYS = [
  { name: '02-feed', open: () => {}, expected: ['Você é visitante de Camburi', 'Mutirão de limpeza no costão'] },
  { name: '03-publicacao', open: openRoute('/post?territoryId=t1&postId=p1'), expected: ['12 COMENTÁRIOS', 'Vou levar mudas de pitanga'] },
  { name: '04-criar', open: tapLabel('Criar'), expected: ['Compartilhar um momento'] },
  { name: '05-explorar', open: tapLabel('Explorar'), expected: ['Trocar de território'] },
  { name: '06-meu-territorio', open: tapLabel('Território'), expected: ['Mata ciliar do rio'] },
  { name: '07-perfil', open: tapLabel('Perfil'), expected: ['Ana Ribeiro'] },
  { name: '08-mapa', open: openRoute('/map'), expected: ['6 pontos'] },
  { name: '09-eventos', open: openRoute('/events'), expected: ['Roda de conversa sobre água', 'Presença confirmada'] },
  { name: '10-mercado', open: openRoute('/marketplace'), expected: ['Robalo fresco da manhã', 'R$ 45,00'] },
  { name: '11-votacoes', open: openRoute('/governance?territoryId=t1'), expected: ['Horário da feira de sábado', 'Representante de águas'] },
  { name: '12-projetos', open: openRoute('/projects'), expected: ['Mata ciliar do rio'] },
  { name: '13-projeto', open: openRoute('/projects/p1'), expected: ['O que falta', '136 de 200 mudas'] },
  { name: '14-notificacoes', open: openRoute('/notifications'), expected: ['Novo alerta no seu território', 'Lembrete de evento'] },
  { name: '15-chat', open: openRoute('/chat/ch1'), expected: ['Confirmado o mutirão de sábado?'] },
  { name: '16-demandas', open: openRoute('/demands'), expected: ['Mudas nativas para a margem', 'Filtrar'] },
  { name: '17-demandas-filtro', open: openDemandFilter, expected: ['Filtrar demandas', 'Ver resultados'] },
  { name: '18-demanda-contraproposta', open: openRoute('/demands/d3'), expected: ['Poda da mangueira do quintal', 'Sua contraproposta'] },
  { name: '19-demanda-oferecer', open: openRoute('/demands/d1'), expected: ['Conserto de bicicleta', 'Só quem pediu vê a sua oferta.', 'Fotos'] },
  { name: '20-hospedagem', open: openRoute('/stays'), expected: ['Casa caiçara à beira-mar', 'Reservar'] },
  { name: '21-hospedagem-agenda', open: openRoute('/stays/h3'), expected: ['Quarto com janela para a mata', 'Bloqueado por você · 7 noites', 'Bloquear datas'] },
  { name: '22-troca-que-combina', open: openRoute('/demands/d4'), expected: ['Hortaliças da horta', 'Combinam com a sua troca'.toUpperCase(), 'Mel de jataí'] },
  { name: '23-hospedagem-mapa', open: openStaysMap, expected: ['Buscar nesta área', 'Casa caiçara à beira-mar', 'Reservar'] },
  { name: '24-hospedagem-regiao', open: openRoute('/stays/h1'), expected: ['O que o lugar tem'.toUpperCase(), 'Entrada sem degraus', 'Região aproximada, num raio de 500 m'] },
  { name: '25-hospedagem-marcar-lugar', open: openStayPlace, expected: ['Região mostrada: raio de 500 m', 'Usar este lugar'] },
  { name: '26-hospedagem-busca', open: openStaySearch, expected: ['Quando você vem?', 'Qualquer data', 'O lugar precisa ter', 'Aceita animais', 'Ver hospedagens'] },
  { name: '30-convite', open: openRoute('/join?territoryId=t2'), expected: ['Você recebeu um convite', 'Entrar em Boiçucanga', 'Agora não'] },
  { name: '31-busca-lugar', open: openRoute('/search?q=mirante'), expected: ['Mirante da Prainha', 'Lugar'] },
];

async function enterTerritory({ context, page, baseURL }) {
  await grantOnboardingGeolocation(context, baseURL);
  await mockTileServer(context);
  await mockShellFeedBff(page);
  await mockProjects(page);
  await mockDemands(page);
  await mockStays(page);
  await seedAuthenticatedSession(page);
  await waitForFeed(page);
}

test('o reconhecimento de erro pega os estados de erro do app e não os textos comuns', () => {
  for (const text of ['Não foi possível carregar conexões.', 'Erro ao carregar.', 'Tentar de novo', 'Sessão expirada. Faça login novamente.']) {
    expect(text).toMatch(ERROR_TEXT);
  }
  for (const text of ['Nenhuma conversa ainda.', 'Terreno na beira do rio', 'Confirme residência para votar e ver tudo.']) {
    expect(text).not.toMatch(ERROR_TEXT);
  }
});

test('tela com estado de erro não vira print', async ({ context, page, baseURL }) => {
  test.setTimeout(60000);
  await enterTerritory({ context, page, baseURL });
  await page.route('**/events/territory-events**', (route) => route.fulfill({ status: 500, body: '{}' }));

  await openRoute('/events')(page);
  await expect(page.locator('body')).toContainText('Tentar de novo', { timeout: 15000 });
  await expect(printJourney(page, { name: 'tela-com-erro', expected: ['Eventos'] })).rejects.toThrow(/Tentar de novo/);
});

// Com aviso oficial em vigor: as três telas dizem o mesmo.
for (const { name, open, expected } of [
  { name: '27-feed-aviso-oficial', open: () => {}, expected: ['Aviso de onda de calor', 'Grande perigo', 'Ver completo'] },
  { name: '28-alertas', open: openRoute('/alerts'), expected: ['Oficiais', 'Aviso de onda de calor', 'Defesa Civil 199'] },
  { name: '29-territorio-com-alerta', open: tapLabel('Território'), expected: ['Aviso de onda de calor', 'Mata ciliar do rio'] },
]) {
  test(`print ${name}`, async ({ context, page, baseURL }) => {
    test.setTimeout(60000);
    await enterTerritory({ context, page, baseURL });
    await mockOfficialAlerts(page);
    await page.reload({ waitUntil: 'networkidle' });
    await activateFlutterSemantics(page);
    await open(page);
    await printJourney(page, { name, expected });
  });
}

// Primeira semana: convites no lugar dos três zeros.
test('print 32-perfil-chegada', async ({ context, page, baseURL }) => {
  test.setTimeout(60000);
  await enterTerritory({ context, page, baseURL });
  const json = (body) => ({ status: 200, contentType: 'application/json; charset=utf-8', body: JSON.stringify(body) });
  await page.route('**/me/profile', (route) =>
    route.request().method() === 'GET'
      ? route.fulfill(json({ id: 'user-1', displayName: 'Téo Lima', interests: [], createdAtUtc: new Date().toISOString() }))
      : route.fallback());
  await page.route('**/me/profile/stats', (route) => route.fulfill(json({ postsCount: 0, connectionsCount: 0, interestsCount: 0 })));
  await page.route('**/me/interests', (route) => (route.request().method() === 'GET' ? route.fulfill(json([])) : route.fallback()));
  await page.reload({ waitUntil: 'networkidle' });
  await activateFlutterSemantics(page);
  await tapLabel('Perfil')(page);
  await printJourney(page, { name: '32-perfil-chegada', expected: ['Dizer oi', 'Escolher interesses', 'Contar de um lugar querido'] });
});

test('print 01-login', async ({ page }) => {
  await page.goto('/', { waitUntil: 'networkidle' });
  await activateFlutterSemantics(page);
  await printJourney(page, { name: '01-login', expected: ['Entrar com Google', 'Entrar com e-mail'] });
});

for (const { name, open, expected } of SIGNED_IN_JOURNEYS) {
  test(`print ${name}`, async ({ context, page, baseURL }) => {
    test.setTimeout(60000);
    await enterTerritory({ context, page, baseURL });
    await open(page);
    await printJourney(page, { name, expected });
  });
}
