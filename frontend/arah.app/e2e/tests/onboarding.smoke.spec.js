const { test, expect } = require('@playwright/test');
const {
  grantOnboardingGeolocation,
  mockOnboardingJourney,
  seedAuthenticatedSession,
} = require('./support/onboarding_helpers');

// F14-entrada-por-bairro: sem território salvo, o app entra sozinho no bairro da localização,
// sem lista para escolher, e abre o feed como visitante.
test('onboarding enters the neighborhood from the location straight to the feed', async ({
  context,
  page,
  baseURL,
}) => {
  await grantOnboardingGeolocation(context, baseURL);
  await mockOnboardingJourney(page);
  await seedAuthenticatedSession(page);

  await page.waitForURL('**/home', { timeout: 60000 });
  const appShell = page.locator('body');
  await expect(appShell).not.toContainText('Escolha seu território');
  await expect(appShell).toContainText('Você é visitante de Camburi');
  await expect(appShell).toContainText(
    'Confirme residência para ver posts e votar.',
  );
});
