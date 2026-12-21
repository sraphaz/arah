const { test, expect } = require('@playwright/test');
const {
  activateFlutterSemantics,
  grantOnboardingGeolocation,
  mockShellFeedBff,
  mockTileServer,
  seedAuthenticatedSession,
  tapOnboardingContinue,
  waitForFeed,
} = require('./support/onboarding_helpers');

// Projetos do território (FASE63): dados fictícios só deste teste, registrados
// depois do mock do shell para valer só aqui (o feed dos outros testes não muda).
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

async function tapCenter(page, locator) {
  const box = await locator.boundingBox();
  if (!box) throw new Error('Unable to resolve a tappable bounding box.');
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
}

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

test('Território leva ao projeto e o visitante oferece ajuda a uma necessidade', async ({
  context,
  page,
  baseURL,
}) => {
  await grantOnboardingGeolocation(context, baseURL);
  await mockTileServer(context);
  await mockShellFeedBff(page);
  const offers = await mockProjects(page);
  await seedAuthenticatedSession(page);
  await activateFlutterSemantics(page);
  await tapOnboardingContinue(page);
  await waitForFeed(page);

  await tapCenter(page, page.getByText('Território', { exact: true }).last());
  // O projeto em destaque é um cartão tocável: o nome dele está no rótulo do botão.
  await tapCenter(
    page,
    page.getByRole('button', { name: /Mata ciliar do rio/ }).or(page.getByRole('button', { name: /Ver o que falta/ })).first(),
  );

  const body = page.locator('body');
  await expect(body).toContainText('O que falta');
  await expect(body).toContainText('136 de 200 mudas');

  await tapCenter(page, page.getByText(/Oferecer ajuda/).first());
  await expect(body).toContainText('Só você e a organização veem o que você ofereceu.');
  // Espera a folha terminar de subir: um toque durante a animação cai fora do botão.
  await page.waitForTimeout(1000);
  await tapCenter(page, page.getByRole('button', { name: /Oferecer ajuda/ }).last());

  await expect.poll(() => offers.length).toBe(1);
  expect(offers[0]).toMatchObject({ quantity: 1 });
});
