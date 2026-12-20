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

async function tapTextCenter(page, locator) {
  const box = await locator.boundingBox();
  if (!box) throw new Error('Unable to resolve a tappable bounding box.');
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
}

/** Fotos de verdade geradas no próprio navegador (JPEG e PNG, tamanhos diferentes). */
async function makePhotos(page) {
  const encoded = await page.evaluate(async () => {
    const make = async (w, h, color, type) => {
      const canvas = document.createElement('canvas');
      canvas.width = w;
      canvas.height = h;
      const ctx = canvas.getContext('2d');
      ctx.fillStyle = color;
      ctx.fillRect(0, 0, w, h);
      ctx.fillStyle = '#ffffff';
      ctx.fillRect(w / 4, h / 4, w / 2, h / 2);
      const blob = await new Promise((resolve) => canvas.toBlob(resolve, type, 0.9));
      const bytes = new Uint8Array(await blob.arrayBuffer());
      let binary = '';
      for (const b of bytes) binary += String.fromCharCode(b);
      return btoa(binary);
    };
    return [
      await make(3000, 2000, '#2b6246', 'image/jpeg'),
      await make(1080, 1350, '#e8a06a', 'image/png'),
      await make(1200, 1200, '#86aeea', 'image/jpeg'),
    ];
  });
  return [
    { name: 'fundacao-1.jpg', mimeType: 'image/jpeg', buffer: Buffer.from(encoded[0], 'base64') },
    { name: 'fundacao-2.png', mimeType: 'image/png', buffer: Buffer.from(encoded[1], 'base64') },
    { name: 'fundacao-3.jpg', mimeType: 'image/jpeg', buffer: Buffer.from(encoded[2], 'base64') },
  ];
}

test('publicar: escolher várias fotos da galeria no navegador monta o carrossel', async ({
  context,
  page,
  baseURL,
}) => {
  const errors = [];
  page.on('console', (msg) => {
    if (/Seletor de fotos falhou|Foto não lida/.test(msg.text())) errors.push(msg.text());
  });

  await grantOnboardingGeolocation(context, baseURL);
  await mockTileServer(context);
  await mockShellFeedBff(page);
  await seedAuthenticatedSession(page);
  await activateFlutterSemantics(page);
  await tapOnboardingContinue(page);
  await waitForFeed(page);

  // ADR-026: o botão central abre a folha de intenção; "Compartilhar um momento" abre o compositor.
  await tapTextCenter(page, page.getByText('Criar', { exact: true }).last());
  // O item da folha junta título e dica num rótulo só de acessibilidade.
  const share = page.getByText(/Compartilhar um momento/).first();
  await expect(share).toBeVisible({ timeout: 20000 });
  await tapTextCenter(page, share);
  const choose = page.getByText('Escolher fotos', { exact: true }).first();
  await expect(choose).toBeVisible({ timeout: 20000 });

  const photos = await makePhotos(page);
  const [chooser] = await Promise.all([
    page.waitForEvent('filechooser', { timeout: 20000 }),
    tapTextCenter(page, choose),
  ]);
  expect(chooser.isMultiple()).toBe(true);
  await chooser.setFiles(photos);

  await expect(page.locator('body')).toContainText('1/3', { timeout: 30000 });
  await expect(page.locator('body')).toContainText('Mídia · 3/10');
  await expect(page.locator('body')).not.toContainText('Confira as permissões');
  expect(errors).toEqual([]);
});
