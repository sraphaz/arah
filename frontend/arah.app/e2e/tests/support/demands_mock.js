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

// Minha troca, com as dos vizinhos que combinam com ela.
const MY_TRADE = demand('d4', 'Ana Ribeiro', {
  direction: 'Trade', kind: 'Item', title: 'Hortaliças da horta', description: 'Alface, couve e rúcula toda semana.', wants: 'mel ou ovos', isMine: true,
});
const MATCHES = [
  { fit: 'Both', trade: demand('d5', 'Seu Tião', { direction: 'Trade', kind: 'Item', title: 'Mel de jataí', wants: 'hortaliças' }) },
  { fit: 'GivesWhatIWant', trade: demand('d6', 'Joana Prado', { direction: 'Trade', kind: 'Item', title: 'Ovos caipiras', wants: 'ferramentas de jardim' }) },
];

// Serviços com dias e horários: o de uma vizinha e o meu.
const WEEKLY_SLOTS = [
  { day: 'Monday', from: '09:00', to: '12:00' },
  { day: 'Thursday', from: '14:00', to: '18:00' },
];
const serviceOffer = (id, displayName, fields) =>
  ({ demand: demand(id, displayName, { direction: 'Offer', kind: 'Service', weeklySlots: WEEKLY_SLOTS, ...fields }), offers: [] });
const GUITAR_LESSONS = serviceOffer('d7', 'Joana Prado', {
  title: 'Aula de violão para iniciantes', description: 'Uma hora, na varanda de casa.', budgetCents: 4000, offerMode: 'Sell',
});
const MY_TUTORING = serviceOffer('d8', 'Ana Ribeiro', {
  title: 'Reforço de leitura', description: 'Para crianças da vizinhança.', offerMode: 'Donate', isMine: true,
});

const DETAILS = { d7: GUITAR_LESSONS, d8: MY_TUTORING, d1: { demand: DEMANDS[0], offers: [] }, d3: MY_DEMAND, d4: { demand: MY_TRADE, offers: [] } };

async function mockDemands(page) {
  await page.route('**/api/v2/journeys/demands**', (route) => {
    const { pathname, searchParams } = new URL(route.request().url());
    const [, id] = /\/demands\/(\w+)$/.exec(pathname) ?? [];
    const open = searchParams.get('direction') === 'Trade' ? MATCHES.map(({ trade }) => trade) : DEMANDS;
    const list = { items: /\/matches$/.test(pathname) ? MATCHES : open, hasMore: false };
    return route.fulfill({
      status: 200,
      contentType: 'application/json; charset=utf-8',
      body: JSON.stringify(DETAILS[id] ?? list),
    });
  });
}

module.exports = { mockDemands };
