// Produtores do território (FASE17): lojas e produtos fictícios.
const product = (itemId, title, priceAmount, unit) => ({ itemId, title, priceAmount, currency: 'BRL', unit });

const PRODUCERS = [
  {
    storeId: 'store-horta',
    storeName: 'Horta da Dona Lúcia',
    description: 'Hortaliças sem veneno, colhidas na véspera.',
    ownerUserId: 'user-lucia',
    products: [product('pr1', 'Cesta da semana', 38, 'cesta'), product('pr2', 'Couve', 5, 'maço')],
  },
  {
    storeId: 'store-mel',
    storeName: 'Meliponário do Seu Tião',
    description: 'Mel de abelhas nativas da mata.',
    ownerUserId: 'user-tiao',
    products: [product('pr3', 'Mel de jataí', 45, 'vidro')],
  },
  { storeId: 'store-queijo', storeName: 'Queijaria da serra', description: null, ownerUserId: 'user-lia', products: [] },
];

async function mockProducers(page) {
  await page.route('**/api/v2/journeys/marketplace-v1/stores/producers**', (route) =>
    route.fulfill({
      status: 200,
      contentType: 'application/json; charset=utf-8',
      body: JSON.stringify({ items: PRODUCERS, pageNumber: 1, pageSize: 20, totalCount: PRODUCERS.length, hasNextPage: false }),
    }));
}

module.exports = { mockProducers };
