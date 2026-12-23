// Projetos do território (FASE63): dados fictícios registrados depois do
// mock do shell, só nos testes que os usam (o feed dos outros testes não muda).
const STEPS = [
  { title: 'Limpeza da margem', status: 'Done' },
  { title: 'Plantio das mudas', status: 'Now' },
  { title: 'Cuidado no primeiro ano', status: 'Planned' },
];
const PROJECT = {
  id: 'p1',
  territoryId: 'territory-camburi',
  title: 'Mata ciliar do rio',
  goal: 'Replantar a margem com mudas nativas.',
  area: 'Regeneration',
  status: 'Active',
  createdBy: { userId: 'u4', displayName: 'Joana Prado' },
  participantCount: 5,
  openNeedCount: 1,
  progressPercent: 33,
  isParticipant: false,
  isOrganizer: false,
  isFollowing: false,
  steps: STEPS,
  media: [],
};
const DETAIL = {
  project: PROJECT,
  participantsToActivate: 3,
  needs: [{ id: 'n1', title: 'Mudas nativas', kind: 'Material', requested: 200, committed: 136, unit: 'mudas' }],
  participants: [{ userId: 'u4', displayName: 'Joana Prado', role: 'Organizer' }],
  myCommitments: [],
  history: [],
};

async function mockProjects(page) {
  const offers = [];
  await page.route('**/api/v2/journeys/projects**', async (route) => {
    const request = route.request();
    const path = new URL(request.url()).pathname;
    const json = (body) =>
      route.fulfill({ status: 200, contentType: 'application/json; charset=utf-8', body: JSON.stringify(body) });

    if (/\/needs\/n1\/commitments$/.test(path) && request.method() === 'POST') {
      offers.push(request.postDataJSON());
      return json({ id: 'c1', needId: 'n1', user: { displayName: 'Pessoa Teste' }, quantity: 1, status: 'Offered', isMine: true });
    }
    if (/\/projects\/p1\/commitments$/.test(path)) return json({ items: [] });
    if (/\/projects\/p1$/.test(path)) return json(DETAIL);
    if (/\/projects\/?$/.test(path)) return json({ items: [PROJECT], hasMore: false });
    return route.fallback();
  });
  return offers;
}

module.exports = { mockProjects };
