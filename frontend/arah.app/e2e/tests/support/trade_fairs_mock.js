// Feira de trocas (FASE20): dados fictícios, registrados antes de entrar no território e só nos prints que os usam.
const at = (days, hours = 0) => new Date(Date.now() + (days * 24 + hours) * 60 * 60 * 1000).toISOString();

const FAIR = {
  id: 'f1',
  territoryId: 't1',
  title: 'Feira de trocas da praça',
  description: 'Traga o que está parado em casa e leve o que faz falta. Sem dinheiro.',
  startsAtUtc: at(4),
  endsAtUtc: at(4, 3),
  locationLabel: 'Praça da capela',
  status: 'SCHEDULED',
  kind: 'TRADEFAIR',
  createdByDisplayName: 'Dona Marta',
};

const PARTICIPANTS = [
  ['user-ana', 'Ana Ribeiro', 'CONFIRMED', 'Livros infantis'],
  ['user-tiao', 'Seu Tião', 'CONFIRMED', 'Mel de jataí e mudas de pitanga'],
  ['user-lia', 'Lia Moura', 'INTERESTED', null],
].map(([userId, displayName, status, bringing]) => ({ userId, displayName, status, bringing }));

async function mockTradeFairs(page) {
  const json = (body) => (route) =>
    route.fulfill({ status: 200, contentType: 'application/json; charset=utf-8', body: JSON.stringify(body) });
  const counts = { interestedCount: 1, confirmedCount: 2 };
  await page.route('**/api/v2/journeys/events-v1/trade-fairs**', json([{ ...FAIR, ...counts, eventId: FAIR.id }]));
  await page.route('**/api/v2/journeys/events-v1/f1/participants**', json(PARTICIPANTS));
  await page.route('**/api/v2/journeys/events/territory-events**', json({
    items: [{ event: FAIR, participants: counts, userParticipation: { status: 'CONFIRMED', bringing: 'Livros infantis' } }],
    pagination: { totalPages: 1 },
  }));
}

module.exports = { mockTradeFairs };
