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

// Lugares fictícios em Camburi: quem procura recebe só a região.
const near = (latitude, longitude, radiusMeters, isExact = false) => ({ latitude, longitude, radiusMeters, isExact });

const LISTINGS = [
  listing('h1', 'Dona Marta', { kind: 'WholeHome', title: 'Casa caiçara à beira-mar', maxGuests: 4, nightlyPriceCents: 18000, minNights: 2, cleaningFeeCents: 6000, amenities: ['Wifi', 'Kitchen', 'PetsAllowed', 'StepFreeAccess'], location: near(-23.7655, -45.6315, 500) }),
  listing('h2', 'Seu Tião', { kind: 'Camping', title: 'Camping na mata', maxGuests: 6, nightlyPriceCents: 4000, weekNightlyPriceCents: 3500, monthNightlyPriceCents: 2800, instantBook: true, instantMaxNights: 10, instantMinNoticeDays: 2, isFavorite: true, rating: { average: 4.67, count: 3 }, amenities: ['PetsAllowed', 'Parking'], location: near(-23.7568, -45.6448, 900) }),
];

// Minha hospedagem: uma estadia aceita e um período que bloqueei.
const MY_LISTING = listing('h3', 'Ana Ribeiro', {
  kind: 'PrivateRoom',
  title: 'Quarto com janela para a mata',
  description: 'Café da manhã com frutas do quintal.',
  maxGuests: 2,
  nightlyPriceCents: 9000,
  weekNightlyPriceCents: 7500,
  instantBook: true,
  instantMaxNights: 14,
  instantMinNoticeDays: 2,
  isHost: true,
  amenities: ['Wifi', 'WashingMachine'],
  location: near(-23.7602, -45.6381, 500, true),
  booked: [
    { checkIn: dayIn(5), checkOut: dayIn(8) },
    { checkIn: dayIn(12), checkOut: dayIn(19) },
  ],
  blocks: [{ id: 'b1', from: dayIn(12), to: dayIn(19) }],
});

const DETAILS = { h1: LISTINGS[0], h2: LISTINGS[1], h3: MY_LISTING };

const REVIEWS = [
  ['v1', 'Lia Moura', 5, 'Dormi ouvindo o rio. Banheiro limpo e sombra o dia todo.', 3],
  ['v2', 'Caio Prado', 4, 'Muito boa para a família. Leve repelente.', 12],
  ['v3', 'Joana Reis', 5, null, 20],
].map(([id, displayName, rating, comment, daysAgo]) => ({
  id, author: { userId: `user-${id}`, displayName }, rating, comment, createdAtUtc: `${dayIn(-daysAgo)}T12:00:00Z`,
}));

// A viagem que terminou ontem, ainda sem avaliação.
const FINISHED_TRIP = {
  id: 'r1',
  listingId: 'h1',
  territoryId: 't1',
  listingTitle: 'Casa caiçara à beira-mar',
  listingKind: 'WholeHome',
  host: { userId: 'user-h1', displayName: 'Dona Marta' },
  guest: { userId: 'user-1', displayName: 'Ana Ribeiro' },
  isHost: false,
  checkIn: dayIn(-4),
  checkOut: dayIn(-1),
  nights: 3,
  guests: 2,
  message: '',
  nightlyPriceCents: 18000,
  totalCents: 60000,
  cleaningFeeCents: 6000,
  status: 'Accepted',
  checkedInAtUtc: `${dayIn(-4)}T15:00:00Z`,
  checkedOutAtUtc: `${dayIn(-1)}T11:00:00Z`,
  canReview: true,
};

const inScope = (params) => ({ isFavorite }) => params.get('scope') !== 'favorites' || isFavorite === true;

// Como a API: com south, west, north e east, só as marcadas naquele pedaço do mapa.
const inArea = (params) => ({ location }) =>
  !params.has('south') ||
  (location.latitude >= Number(params.get('south')) &&
    location.latitude <= Number(params.get('north')) &&
    location.longitude >= Number(params.get('west')) &&
    location.longitude <= Number(params.get('east')));

async function mockStays(page) {
  await page.route('**/api/v2/journeys/stays**', (route) => {
    const url = new URL(route.request().url());
    const [, id] = /\/stays\/(\w+)$/.exec(url.pathname) ?? [];
    const items = () => {
      if (url.pathname.endsWith('/h2/reviews')) return REVIEWS;
      if (url.searchParams.get('scope') === 'mine') return [MY_LISTING];
      if (id === 'requests' && url.searchParams.get('role') === 'guest') return [FINISHED_TRIP];
      return id || url.pathname.endsWith('/reviews') ? [] : LISTINGS.filter(inArea(url.searchParams)).filter(inScope(url.searchParams));
    };
    return route.fulfill({
      status: 200,
      contentType: 'application/json; charset=utf-8',
      body: JSON.stringify(DETAILS[id] ?? { items: items(), hasMore: false }),
    });
  });
}

module.exports = { mockStays };
