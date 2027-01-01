// Compra coletiva (FASE17): dados fictícios registrados depois do mock do shell, só nos testes que os usam.
const dayIn = (days) => new Date(Date.now() + days * 24 * 60 * 60 * 1000).toISOString();

const tier = (minQuantity, priceCents) => ({ minQuantity, priceCents });

const vote = (options, voterCount, mine = []) => ({
  options: options.map(([name, votes]) => ({ name, votes, mine: mine.includes(name) })),
  voterCount,
});

const groupBuy = (id, displayName, fields) => ({
  id,
  territoryId: 't1',
  description: '',
  deadlineUtc: dayIn(5),
  status: 'Open',
  organizer: { userId: `user-${id}`, displayName },
  isOrganizer: false,
  isJoinable: true,
  recurrence: 'None',
  participantNames: [],
  createdAtUtc: dayIn(-2),
  media: [],
  ...fields,
});

// A minha compra semanal, com a segunda faixa já alcançada.
const MINE = groupBuy('g1', 'Ana Ribeiro', {
  title: 'Cesta de hortaliças da semana',
  description: 'Colhida na véspera. Retirada na praça, sábado de manhã.',
  unit: 'cestas',
  goalQuantity: 30,
  tiers: [tier(10, 4500), tier(20, 3800), tier(30, 3200)],
  isOrganizer: true,
  recurrence: 'Weekly',
  totalQuantity: 22,
  participantCount: 3,
  reachedTier: tier(20, 3800),
  nextTier: tier(30, 3200),
  participantNames: ['Lia Moura', 'Caio Prado', 'Joana Reis'],
  items: ['Couve', 'Cenoura', 'Beterraba'],
  nextItems: vote([['Tomate', 3], ['Couve', 2], ['Abobrinha', 1], ['Rúcula', 0]], 3),
});

const OPEN = [
  MINE,
  groupBuy('g2', 'Seu Tião', {
    title: 'Mel de jataí direto do meliponário',
    product: { itemId: 'pr3', title: 'Mel de jataí', storeId: 'store-mel', storeName: 'Meliponário do Seu Tião' },
    unit: 'potes',
    goalQuantity: 40,
    tiers: [tier(10, 3500), tier(40, 2800)],
    recurrence: 'EveryFourWeeks',
    totalQuantity: 12,
    participantCount: 2,
    reachedTier: tier(10, 3500),
    nextTier: tier(40, 2800),
    myQuantity: 2,
    participantNames: ['Ana Ribeiro', 'Dona Marta'],
    nextItems: vote([['Mel de jataí', 2], ['Própolis', 1], ['Favo de mel', 0]], 2, ['Mel de jataí', 'Própolis']),
  }),
];

// Fechada, com a minha parte para retirar.
const CLOSED = groupBuy('g3', 'Dona Marta', {
  title: 'Café da serra torrado na semana',
  unit: 'pacotes',
  goalQuantity: 20,
  tiers: [tier(10, 3200), tier(20, 2700)],
  status: 'Confirmed',
  isJoinable: false,
  totalQuantity: 24,
  participantCount: 3,
  reachedTier: tier(20, 2700),
  myQuantity: 3,
  participantNames: ['Ana Ribeiro', 'Seu Tião', 'Lia Moura'],
  pickup: 'Barracão da associação, sábado das 9h às 12h',
});

const PARTICIPANTS = [
  ['user-lia', 'Lia Moura', 10],
  ['user-caio', 'Caio Prado', 8],
  ['user-joana', 'Joana Reis', 4],
].map(([userId, displayName, quantity]) => ({ userId, displayName, quantity, joinedAtUtc: dayIn(-1) }));

const DETAILS = { g1: { groupBuy: MINE, participants: PARTICIPANTS }, g2: { groupBuy: OPEN[1], participants: [] }, g3: { groupBuy: CLOSED, participants: [] } };

async function mockGroupBuys(page) {
  await page.route('**/api/v2/journeys/group-buys**', (route) => {
    const { pathname } = new URL(route.request().url());
    return route.fulfill({
      status: 200,
      contentType: 'application/json; charset=utf-8',
      body: JSON.stringify(DETAILS[pathname.split('/').pop()] ?? { items: OPEN, hasMore: false }),
    });
  });
}

module.exports = { mockGroupBuys };
