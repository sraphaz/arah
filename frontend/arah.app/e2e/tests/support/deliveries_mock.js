// Entregas (FASE21): corridas fictícias em andamento, uma de cada lado.
const minutesAgo = (minutes) => new Date(Date.now() - minutes * 60 * 1000).toISOString();

const run = (id, fields) => ({
  id,
  territoryId: 't1',
  size: 'Small',
  feeCents: 800,
  status: 'PickedUp',
  courierVehicle: 'Bicycle',
  isRequester: false,
  isCourier: false,
  createdAtUtc: minutesAgo(50),
  acceptedAtUtc: minutesAgo(35),
  pickedUpAtUtc: minutesAgo(12),
  ...fields,
});

const RUNS = {
  // Pedi, e o entregador mostra onde está.
  e1: run('e1', {
    pickup: 'Padaria da praça',
    dropoff: 'Portão azul depois da ponte',
    description: 'Duas sacolas de pão',
    requester: { userId: 'user-1', displayName: 'Ana Ribeiro' },
    courier: { userId: 'user-caio', displayName: 'Caio Prado' },
    isRequester: true,
  }),
  // Estou levando para outra pessoa.
  e2: run('e2', {
    pickup: 'Mercearia da Dona Lúcia',
    dropoff: 'Casa amarela da capela',
    description: 'Cesta de hortaliças',
    requester: { userId: 'user-marta', displayName: 'Dona Marta' },
    courier: { userId: 'user-1', displayName: 'Ana Ribeiro' },
    isCourier: true,
  }),
};

async function mockDeliveries(page) {
  await page.route('**/api/v2/journeys/deliveries/**', (route) => {
    const [id, action] = new URL(route.request().url()).pathname.split('/deliveries/')[1].split('/');
    const body = action === 'courier-location' ? { latitude: -23.7628, longitude: -45.6369, atUtc: minutesAgo(0) } : RUNS[id];
    return route.fulfill({
      status: body ? 200 : 404,
      contentType: 'application/json; charset=utf-8',
      body: JSON.stringify(body ?? {}),
    });
  });
}

module.exports = { mockDeliveries };
