// Hospedagem (FASE18): dados fictícios registrados depois do mock do shell, só nos testes que os usam.
const dayIn = (days) => new Date(Date.now() + days * 24 * 60 * 60 * 1000).toISOString().slice(0, 10);

const listing = (id, displayName, fields) => ({
  id,
  territoryId: 't1',
  description: '',
  houseRules: '',
  minNights: 1,
  cleaningFeeCents: 0,
  instantBook: false,
  status: 'Active',
  host: { userId: `user-${id}`, displayName },
  isHost: false,
  booked: [],
  media: [],
  ...fields,
});

const LISTINGS = [
  listing('h1', 'Dona Marta', { kind: 'WholeHome', title: 'Casa caiçara à beira-mar', maxGuests: 4, nightlyPriceCents: 18000, minNights: 2, cleaningFeeCents: 6000 }),
  listing('h2', 'Seu Tião', { kind: 'Camping', title: 'Camping na mata', maxGuests: 6, nightlyPriceCents: 4000, instantBook: true }),
];

// Minha hospedagem: uma estadia aceita e um período que bloqueei.
const MY_LISTING = listing('h3', 'Ana Ribeiro', {
  kind: 'PrivateRoom',
  title: 'Quarto com janela para a mata',
  description: 'Café da manhã com frutas do quintal.',
  maxGuests: 2,
  nightlyPriceCents: 9000,
  isHost: true,
  booked: [
    { checkIn: dayIn(5), checkOut: dayIn(8) },
    { checkIn: dayIn(12), checkOut: dayIn(19) },
  ],
  blocks: [{ id: 'b1', from: dayIn(12), to: dayIn(19) }],
});

const DETAILS = { h1: LISTINGS[0], h2: LISTINGS[1], h3: MY_LISTING };

async function mockStays(page) {
  await page.route('**/api/v2/journeys/stays**', (route) => {
    const [, id] = /\/stays\/(\w+)$/.exec(new URL(route.request().url()).pathname) ?? [];
    return route.fulfill({
      status: 200,
      contentType: 'application/json; charset=utf-8',
      body: JSON.stringify(DETAILS[id] ?? { items: id ? [] : LISTINGS, hasMore: false }),
    });
  });
}

module.exports = { mockStays };
