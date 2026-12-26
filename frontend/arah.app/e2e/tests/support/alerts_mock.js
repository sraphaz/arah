// Alertas oficiais (FASE67): textos fictícios no formato do INMET, só nos testes que os usam.
const hoursFromNow = (hours) => new Date(Date.now() + hours * 60 * 60 * 1000).toISOString();

const HEAT = {
  postId: 'alert-heat',
  title: 'Aviso de onda de calor — grande perigo',
  description:
    'INMET publica aviso iniciando em: 23/12/2026 12:25. Risco à saúde. Temperatura 5ºC acima da média por período maior do que 5 dias.\n\nContate a Defesa Civil (telefone: 199).\n\nFonte: INMET',
  severity: 'emergency',
  sourceCode: 'inmet-avisos',
  attribution: 'Fonte: INMET',
};
const STORM = {
  postId: 'alert-storm',
  title: 'Aviso de tempestade — perigo potencial',
  description:
    'INMET publica aviso iniciando em: 25/12/2026 00:00. Chuva entre 20 e 30 mm/h ou até 50 mm/dia, ventos intensos (40-60 km/h), e queda de granizo. Baixo risco de corte de energia elétrica, estragos em plantações, queda de galhos de árvores e de alagamentos.\n\nEm caso de rajadas de vento: não se abrigue debaixo de árvores.\n\nFonte: INMET',
  severity: 'watch',
  sourceCode: 'inmet-avisos',
  attribution: 'Fonte: INMET',
};

const reply = (route, body) =>
  route.fulfill({ status: 200, contentType: 'application/json; charset=utf-8', body: JSON.stringify(body) });

const feedItem = (alert) => ({
  post: { id: alert.postId, title: alert.title, content: alert.description, type: 'ALERT', tags: ['alerta', alert.sourceCode], createdAtUtc: hoursFromNow(-2) },
  author: { displayName: 'Arah · dados abertos' },
  counts: { likes: 0, comments: 0, shares: 0 },
});

async function mockOfficialAlerts(page) {
  await page.route('**/api/v2/journeys/territories/*/official-alerts**', (route) =>
    reply(route, {
      alerts: [
        { ...HEAT, expiresAtUtc: hoursFromNow(50) },
        { ...STORM, expiresAtUtc: hoursFromNow(20) },
      ],
      uncheckedSources: [],
    }),
  );
  await page.route('**/api/v2/journeys/alerts**', (route) => reply(route, []));
  await page.route('**/api/v2/journeys/feed/territory-feed**', (route) =>
    reply(route, { items: [feedItem(HEAT), feedItem(STORM)], pageNumber: 1, pageSize: 20, totalCount: 2 }),
  );
}

module.exports = { mockOfficialAlerts };
