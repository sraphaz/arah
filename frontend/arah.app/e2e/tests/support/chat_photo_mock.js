const fs = require('fs');
const path = require('path');

// Conversa com uma foto privada (#720): o link é o endereço da API, que só entrega com o login.
const PHOTO_ID = '6f1c2d3e-4a5b-4c6d-8e7f-90a1b2c3d4e5';
const PRIVATE_PHOTO_PATH = `/api/v2/journeys/media/${PHOTO_ID}`;
const PHOTO = fs.readFileSync(path.resolve(__dirname, '../../../../../design-system/assets/cover-rainforest.png'));

const minutesAgo = (minutes) => new Date(Date.now() - minutes * 60 * 1000).toISOString();

async function mockChatWithPrivatePhoto(page) {
  await page.route('**/chat/conversations/*/messages**', (route) => {
    if (route.request().method() !== 'GET') return route.fallback();
    return route.fulfill({
      status: 200,
      contentType: 'application/json; charset=utf-8',
      // A API devolve da mais nova para a mais antiga (o app inverte).
      body: JSON.stringify({
        messages: [
          { id: 'f2', text: 'Que lindo! Sábado tem mais.', senderUserId: 'user-1', createdAtUtc: minutesAgo(5) },
          {
            id: 'f1',
            text: 'Olha como ficou o costão depois do mutirão.',
            senderUserId: 'u2',
            senderName: 'Dona Lúcia',
            createdAtUtc: minutesAgo(20),
            mediaUrl: `/api/v1/media/${PHOTO_ID}`,
          },
        ],
      }),
    });
  });
  await page.route(`**${PRIVATE_PHOTO_PATH}`, (route) => {
    const signedIn = (route.request().headers().authorization ?? '').startsWith('Bearer ');
    return signedIn
      ? route.fulfill({ status: 200, contentType: 'image/png', body: PHOTO })
      : route.fulfill({ status: 404, contentType: 'application/json', body: '{}' });
  });
}

module.exports = { PRIVATE_PHOTO_PATH, mockChatWithPrivatePhoto };
