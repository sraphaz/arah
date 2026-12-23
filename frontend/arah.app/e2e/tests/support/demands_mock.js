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

async function mockDemands(page) {
  await page.route('**/api/v2/journeys/demands**', (route) =>
    route.fulfill({
      status: 200,
      contentType: 'application/json; charset=utf-8',
      body: JSON.stringify({ items: DEMANDS, hasMore: false }),
    }),
  );
}

module.exports = { mockDemands };
