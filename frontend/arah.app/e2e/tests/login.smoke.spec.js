const { test, expect } = require('@playwright/test');

test('login screen shows key copy in mobile mode', async ({ page }) => {
  await page.goto('/');

  await page.waitForFunction(
    () => document.querySelector('flt-semantics-placeholder'),
    undefined,
    { timeout: 15000 },
  );
  await page.locator('flt-semantics-placeholder').evaluate((el) => el.click());
  await page.waitForFunction(
    () => document.body.innerText.includes('Arah'),
    undefined,
    { timeout: 15000 },
  );

  const appShell = page.locator('body');

  await expect(appShell).toContainText('Arah', { timeout: 15000 });
  await expect(appShell).toContainText('Entrar com Google');
  await expect(appShell).toContainText('Entrar com e-mail');
});

// Bloqueador de conteúdo ou rede restrita: os scripts do Firebase não chegam, e o app abre mesmo assim.
test('app opens when the Firebase scripts are blocked', async ({ page }) => {
  await page.route('**/__/firebase/init.json', (route) =>
    route.fulfill({
      json: { apiKey: 'chave-ficticia', appId: '1:1:web:1', projectId: 'arah-teste', messagingSenderId: '1' },
    }),
  );
  await page.route('**/firebasejs/**', (route) => route.abort());
  await page.goto('/');

  await page.locator('flt-semantics-placeholder').waitFor({ state: 'attached', timeout: 15000 });
  await page.locator('flt-semantics-placeholder').evaluate((el) => el.click());
  await expect(page.locator('body')).toContainText('Entrar com e-mail', { timeout: 15000 });
});
