// Pedidos do território (FASE19): dados fictícios registrados depois do mock do
// shell, só nos testes que os usam (o feed dos outros testes não muda).
const isoIn = (days) => new Date(Date.now() + days * 24 * 60 * 60 * 1000).toISOString();

const demand = (id, displayName, fields) => ({
  id,
  territoryId: 't1',
  direction: 'Need',
  visibility: 'Public',
  status: 'Active',
  createdBy: { userId: `user-${id}`, displayName },
  openOfferCount: 0,
  isMine: false,
  createdAtUtc: isoIn(-1),
  media: [],
  ...fields,
});

const DEMANDS = [
  demand('d1', 'Joana Prado', { kind: 'Service', title: 'Conserto de bicicleta', description: 'Pneu furado.', category: 'Consertos', budgetCents: 5000 }),
  demand('d2', 'Seu Tião', { kind: 'Item', title: 'Mudas nativas para a margem', description: 'Dez mudas já ajudam.', category: 'Horta', budgetCents: 3000 }),
];

const offer = (id, displayName, fields) => ({
  id,
  demandId: 'd3',
  offeredBy: { userId: `user-${id}`, displayName },
  status: 'Pending',
  isMine: false,
  createdAtUtc: isoIn(-1),
  ...fields,
});

// Meu pedido com duas ofertas: numa a contraproposta espera resposta, na outra dá para contrapropor.
const MY_DEMAND = {
  demand: demand('d3', 'Ana Ribeiro', {
    kind: 'Service', title: 'Poda da mangueira do quintal', description: 'Galhos encostando no telhado.', category: 'Jardim', budgetCents: 12000, isMine: true, openOfferCount: 2,
  }),
  offers: [
    offer('o1', 'Seu Tião', { message: 'Faço com escada e serrote, levo os galhos.', priceCents: 15000, availability: 'domingo', counter: { id: 'c1', priceCents: 12000, availability: 'sábado de manhã' } }),
    offer('o2', 'Joana Prado', { message: 'Posso podar na semana que vem.', priceCents: 13000, availability: 'terça à tarde' }),
  ],
};

const DETAILS = { d1: { demand: DEMANDS[0], offers: [] }, d3: MY_DEMAND };

async function mockDemands(page) {
  await page.route('**/api/v2/journeys/demands**', (route) => {
    const [, id] = /\/demands\/(\w+)$/.exec(new URL(route.request().url()).pathname) ?? [];
    return route.fulfill({
      status: 200,
      contentType: 'application/json; charset=utf-8',
      body: JSON.stringify(DETAILS[id] ?? { items: DEMANDS, hasMore: false }),
    });
  });
}

module.exports = { mockDemands };
