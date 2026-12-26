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
const { mockProjects } = require('./support/projects_mock');

async function tapCenter(page, locator) {
  const box = await locator.boundingBox();
  if (!box) throw new Error('Unable to resolve a tappable bounding box.');
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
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
  // A faixa "Hoje" do feed também traz o projeto: espera a aba trocar para não tocar nela.
  await expect(page.getByRole('button', { name: /Mata ciliar do rio, Precisa de ajuda/ })).toHaveCount(0);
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
