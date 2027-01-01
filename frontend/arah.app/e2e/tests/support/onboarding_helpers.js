const fs = require('fs');
const path = require('path');

const COVER_RAINFOREST_DATA_URL = `data:image/png;base64,${fs
  .readFileSync(
    path.resolve(__dirname, '../../../../../design-system/assets/cover-rainforest.png'),
  )
  .toString('base64')}`;

const GEO_POSITION = {
  latitude: -23.76281,
  longitude: -45.63691,
};

function isoAgo({ days = 0, hours = 0, minutes = 0 }) {
  return new Date(
    Date.now() - (((days * 24 + hours) * 60 + minutes) * 60 * 1000),
  ).toISOString();
}

// Cores de avatar do UI kit (data.jsx: post.avatar), num lugar só.
const AVATAR_COLORS = {
  conselho: '#4F956F',
  marta: '#C9962B',
  mare: '#2A6FDB',
  bruno: '#377B57',
};

/** Resposta de onboarding/locate: o bairro onde a pessoa está, com gente e moradores. */
const LOCATED_TERRITORY = {
  territoryId: 't1',
  name: 'Camburi',
  city: 'São Sebastião',
  state: 'SP',
  isNeighborhood: true,
  created: false,
  municipalityId: 'm1',
  municipalityName: 'São Sebastião',
  peopleCount: 1284,
  residentCount: 312,
};

const TERRITORIES = [
  {
    id: 't1',
    name: 'Camburi',
    region: 'São Sebastião · SP',
    members: 1284,
    description: '0.4 km de distância',
    distanceKm: 0.4,
    latitude: -23.76281,
    longitude: -45.63691,
    isPending: false,
  },
  {
    id: 't3',
    name: 'Maresias',
    region: 'São Sebastião · SP',
    members: 2106,
    description: '6.2 km de distância',
    distanceKm: 6.2,
    latitude: -23.7824,
    longitude: -45.5576,
    isPending: false,
  },
  {
    id: 't2',
    name: 'Boiçucanga',
    region: 'São Sebastião · SP',
    members: 1740,
    description: '9.1 km de distância',
    distanceKm: 9.1,
    latitude: -23.7772,
    longitude: -45.6438,
    isPending: false,
  },
];

const FEED_ITEMS = [
  {
    post: {
      id: 'post-1',
      title: 'Mutirao da praca',
      content: 'Sabado, 9h. Leve agua e ferramentas leves.',
      type: 'general',
      visibility: 'Public',
      createdAtUtc: '2026-11-06T23:00:00Z',
    },
    counts: {
      likes: 4,
      comments: 1,
      shares: 0,
    },
    userInteractions: {
      liked: false,
      shared: false,
    },
    media: [],
    metadata: {
      canDelete: false,
    },
    author: {
      displayName: 'Conselho de Moradores',
      avatarColor: AVATAR_COLORS.conselho,
      handle: 'conselho.camburi',
      membership: 'MORADOR',
    },
  },
];

const SHELL_FEED_ITEMS = [
  {
    post: {
      id: 'p1',
      title: 'Mutirão de limpeza no costão neste sábado',
      content:
        'Encontro às 8h na praça da capela. Traga luvas e água. Vamos cuidar do nosso território juntos — café da manhã comunitário ao final.',
      type: 'alert',
      visibility: 'Public',
      createdAtUtc: isoAgo({ hours: 2 }),
      isHighlighted: true,
    },
    counts: {
      likes: 64,
      comments: 12,
      shares: 0,
    },
    userInteractions: {
      liked: false,
      shared: false,
    },
    media: [],
    metadata: {
      canDelete: false,
      isHighlighted: true,
    },
    author: {
      displayName: 'Conselho de Moradores',
      avatarColor: AVATAR_COLORS.conselho,
      handle: 'conselho.camburi',
      membership: 'MORADOR',
    },
  },
  {
    post: {
      id: 'p2',
      title: 'Chegou robalo fresco na peixaria',
      content:
        'Pescado da manhã pelo seu Tião. Quem quiser, é só passar até as 18h. Apoiem a pesca artesanal da vila 🐟',
      type: 'general',
      visibility: 'Public',
      createdAtUtc: isoAgo({ hours: 5 }),
    },
    counts: {
      likes: 38,
      comments: 7,
      shares: 0,
    },
    userInteractions: {
      liked: false,
      shared: false,
    },
    media: [
      {
        url: COVER_RAINFOREST_DATA_URL,
      },
    ],
    metadata: {
      canDelete: false,
    },
    author: {
      displayName: 'Dona Marta',
      avatarColor: AVATAR_COLORS.marta,
      handle: 'marta.peixaria',
      membership: 'MORADOR',
    },
  },
  {
    post: {
      id: 'p3',
      title: 'Roda de conversa: água e saneamento',
      content:
        'Próxima terça, 19h, no centro comunitário. Vamos discutir a captação da nascente e os próximos passos com a associação.',
      type: 'general',
      visibility: 'ResidentsOnly',
      createdAtUtc: isoAgo({ days: 1 }),
    },
    counts: {
      likes: 91,
      comments: 28,
      shares: 0,
    },
    userInteractions: {
      liked: false,
      shared: false,
    },
    media: [],
    metadata: {
      canDelete: false,
    },
    author: {
      displayName: 'Coletivo Maré',
      avatarColor: AVATAR_COLORS.mare,
      handle: 'coletivo.mare',
      membership: 'MORADOR',
    },
  },
];

const SHELL_NOTIFICATIONS = [
  {
    id: 'n1',
    title: 'Novo alerta no seu território',
    body: 'Conselho de Moradores publicou um aviso sobre o mutirão de sábado.',
    kind: 'alert',
    createdAtUtc: '2026-11-07T00:15:00Z',
    readAtUtc: null,
  },
  {
    id: 'n2',
    title: 'Lembrete de evento',
    body: 'Roda de conversa sobre água começa em 1 dia.',
    kind: 'event',
    createdAtUtc: '2026-11-06T22:00:00Z',
    readAtUtc: null,
  },
];

const SHELL_CHAT_CHANNELS = [
  {
    id: 'ch1',
    name: 'Conselho de Moradores',
    kind: 'CHANNEL',
    status: 'ACTIVE',
    unreadCount: 2,
  },
];

const SHELL_POST_COMMENTS = [
  {
    id: 'c1',
    content: 'Vou levar mudas de pitanga e luvas extras para quem precisar.',
    createdAtUtc: isoAgo({ hours: 1 }),
    author: { id: 'u2', displayName: 'Dona Lúcia' },
  },
  {
    id: 'c2',
    content: 'Conta comigo! Levo café e pão para o final.',
    createdAtUtc: isoAgo({ minutes: 40 }),
    author: { id: 'u3', displayName: 'Bruno Caiçara' },
  },
  {
    id: 'c3',
    content: 'Alguém de carro passa pela Barra do Una? Posso ajudar a levar os sacos.',
    createdAtUtc: isoAgo({ minutes: 12 }),
    author: { id: 'u4', displayName: 'Marina Souza' },
  },
];

// A API devolve da mais nova para a mais antiga (o app inverte).
const SHELL_CHAT_MESSAGES = [
  {
    id: 'm3',
    text: 'Ótimo, levo luvas para todo mundo.',
    senderUserId: 'u2',
    createdAtUtc: isoAgo({ minutes: 30 }),
  },
  {
    id: 'm2',
    text: 'Sim, às 8h na praça da capela.',
    senderUserId: 'user-1',
    createdAtUtc: isoAgo({ hours: 2 }),
  },
  {
    id: 'm1',
    text: 'Bom dia! Confirmado o mutirão de sábado?',
    senderUserId: 'u2',
    createdAtUtc: isoAgo({ hours: 3 }),
  },
];

// JWT sem assinatura válida, só para o app saber quem é o usuário (sub).
const TEST_ACCESS_TOKEN =
  'eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiJ1c2VyLTEifQ.test-signature';

// Pins do mapa em volta de Camburi (tipos do BFF: entity, event, alert, post, asset).
const SHELL_MAP_PINS = [
  { pinType: 'entity', latitude: -23.7598, longitude: -45.6402, title: 'Mercearia da Dona Lúcia' },
  { pinType: 'event', latitude: -23.7655, longitude: -45.6311, title: 'Roda de conversa sobre água' },
  { pinType: 'alert', latitude: -23.7689, longitude: -45.6420, title: 'Trilha do costão interditada' },
  { pinType: 'post', latitude: -23.7610, longitude: -45.6290, title: 'Mutirão de limpeza', postId: 'p1' },
  { pinType: 'asset', assetSubtype: 'spring', latitude: -23.7566, longitude: -45.6350, title: 'Nascente do Camburi' },
  { pinType: 'entity', latitude: -23.7642, longitude: -45.6455, title: 'Mirante da Prainha' },
];

// Votações do território (BFF governance/{territoryId}/votings).
const SHELL_VOTINGS = [
  {
    id: 'v1',
    territoryId: 't1',
    createdByUserId: 'u2',
    type: 'CommunityPolicy',
    title: 'Horário da feira de sábado',
    description: 'Escolha o horário da feira na praça da capela.',
    options: ['7h às 12h', '8h às 13h', '15h às 20h'],
    visibility: 'AllMembers',
    status: 'Open',
    endsAtUtc: isoAgo({ days: -3 }),
    createdAtUtc: isoAgo({ days: 2 }),
    updatedAtUtc: isoAgo({ days: 2 }),
  },
  {
    id: 'v2',
    territoryId: 't1',
    createdByUserId: 'u3',
    type: 'ThemePrioritization',
    title: 'Representante de águas',
    description: 'Resultado final da votação.',
    options: ['Coletivo Maré', 'Assoc. de Pescadores'],
    visibility: 'ResidentsOnly',
    status: 'Closed',
    createdAtUtc: isoAgo({ days: 20 }),
    updatedAtUtc: isoAgo({ days: 5 }),
  },
];

const SHELL_VOTING_RESULTS = {
  v1: { '7h às 12h': 21, '8h às 13h': 34, '15h às 20h': 9 },
  v2: { 'Coletivo Maré': 237, 'Assoc. de Pescadores': 151 },
};

// Loja da pessoa logada (Minha loja), produtos e saldo.
const SHELL_MY_STORE = {
  id: 'store-1',
  territoryId: 't1',
  displayName: 'Doces da Ana',
  description: 'Doces caseiros de banana e cocada.',
  status: 'ACTIVE',
  paymentsEnabled: true,
};

const SHELL_STORE_ITEMS = [
  { id: 'i1', territoryId: 't1', storeId: 'store-1', type: 'Product', title: 'Doce de banana caseiro', pricingType: 'Fixed', priceAmount: 18, currency: 'BRL', status: 'Active' },
  { id: 'i2', territoryId: 't1', storeId: 'store-1', type: 'Product', title: 'Cocada de forno', pricingType: 'Fixed', priceAmount: 12, currency: 'BRL', status: 'Active' },
];

const SHELL_MY_NUMBERS = {
  month: '2027-01-01',
  store: {
    current: { sales: 7, soldAmount: 284.5, currency: 'BRL' },
    previous: { sales: 12, soldAmount: 530, currency: 'BRL' },
  },
  stays: {
    current: { stays: 2, nights: 9, agreedCents: 81000 },
    previous: { stays: 3, nights: 11, agreedCents: 99000 },
    waitingReply: 1,
  },
};

const SHELL_SELLER_BALANCE = {
  pendingAmountInCents: 4200,
  readyForPayoutAmountInCents: 15600,
  paidAmountInCents: 38000,
  currency: 'BRL',
};

// Fila de curadoria (BFF moderation/{territoryId}/work-items).
const SHELL_WORK_ITEMS = [
  { id: 'w1', type: 'MODERATIONCASE', status: 'PENDING', subjectType: 'Post sinalizado', createdAtUtc: isoAgo({ hours: 3 }) },
  { id: 'w2', type: 'RESIDENCYVERIFICATION', status: 'PENDING', subjectType: 'Confirmar residência', createdAtUtc: isoAgo({ hours: 6 }), payloadJson: '{"evidenceId":"ev1"}' },
  { id: 'w3', type: 'MODERATIONCASE', status: 'APPROVED', subjectType: 'Comentário ofensivo', createdAtUtc: isoAgo({ days: 2 }) },
];

// Busca do mercado, eventos e assinaturas.
const SHELL_MARKET_ITEMS = [
  { item: { id: 'm1', title: 'Robalo fresco da manhã', priceAmount: 45, currency: 'BRL' }, store: { name: 'Peixaria da Marta' } },
  { item: { id: 'm2', title: 'Doce de banana caseiro', priceAmount: 18, currency: 'BRL' }, store: { name: 'Doces da Ana' } },
  { item: { id: 'm3', title: 'Passeio de canoa caiçara', priceAmount: 80, currency: 'BRL' }, store: { name: 'Seu Tião' } },
  { item: { id: 'm4', title: 'Cesto de palha trançado', priceAmount: 60, currency: 'BRL' }, store: { name: 'Ateliê da Vila' } },
];

const SHELL_EVENTS = [
  {
    event: { id: 'e1', territoryId: 't1', title: 'Roda de conversa sobre água', description: 'Nascentes, poços e o futuro do abastecimento na vila.', startsAtUtc: isoAgo({ days: -1, hours: -2 }), endsAtUtc: isoAgo({ days: -1 }), locationLabel: 'Capela', status: 'Scheduled' },
    participants: { interestedCount: 12, confirmedCount: 34 },
    userParticipation: null,
  },
  {
    event: { id: 'e2', territoryId: 't1', title: 'Mutirão de limpeza no costão', description: 'Traga luvas e água. Café comunitário ao final.', startsAtUtc: isoAgo({ days: -3 }), endsAtUtc: isoAgo({ days: -3, hours: 3 }), locationLabel: 'Praça da capela', status: 'Scheduled' },
    participants: { interestedCount: 20, confirmedCount: 58 },
    userParticipation: { status: 'CONFIRMED' },
  },
];

const SHELL_SUBSCRIPTION_PLANS = [
  { id: 'plan-1', name: 'Apoiador', description: 'Mantém o mapa e o feed do território no ar.', pricePerCycle: 9.9 },
  { id: 'plan-2', name: 'Guardião', description: 'Ajuda a curadoria e as rodas de conversa.', pricePerCycle: 19.9 },
  { id: 'plan-3', name: 'Raiz', description: 'Sustenta a infraestrutura comunitária do território.', pricePerCycle: 39.9 },
];

// Tile OSM fixo (PNG rasterizado de um desenho neutro de ruas). Precisa ser
// raster: o Flutter não decodifica SVG em Image.network. O handoff e o app
// recebem o mesmo arquivo, então o mapa é comparável pixel a pixel.
const TILE_PNG = fs.readFileSync(
  path.join(__dirname, '..', '..', 'fixtures', 'osm-tile.png'),
);

function territoryDetailFor(territoryId) {
  const territory = TERRITORIES.find((entry) => entry.id === territoryId);
  if (!territory) {
    return null;
  }

  return {
    id: territory.id,
    name: territory.name,
    latitude: territory.latitude,
    longitude: territory.longitude,
    radiusKm: territory.id === 't1' ? 1.2 : 1.1,
  };
}

function jsonResponse(body) {
  return {
    status: 200,
    contentType: 'application/json; charset=utf-8',
    body: JSON.stringify(body),
  };
}

async function grantOnboardingGeolocation(context, baseURL) {
  await context.setGeolocation(GEO_POSITION);
  await context.grantPermissions(['geolocation'], { origin: baseURL });
  await context.grantPermissions(['geolocation'], {
    origin: 'http://127.0.0.1:4184',
  });
}

async function mockTileServer(target) {
  await target.route('https://tile.openstreetmap.org/**', async (route) => {
    await route.fulfill({
      status: 200,
      contentType: 'image/png',
      headers: { 'access-control-allow-origin': '*' },
      body: TILE_PNG,
    });
  });
}

async function mockOnboardingBff(page) {
  await page.route('**/api/v2/journeys/**', async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;

    if (path.endsWith('/auth/check-email')) {
      await route.fulfill(jsonResponse({ exists: false }));
      return;
    }

    if (path.endsWith('/auth/signup')) {
      await route.fulfill(
        jsonResponse({
          userId: 'user-1',
          displayName: 'Pessoa Teste',
          email: 'pessoa@example.com',
          token: 'access-token-test',
          refreshToken: 'refresh-token-test',
          expiresInSeconds: 3600,
        }),
      );
      return;
    }

    if (path.endsWith('/onboarding/suggested-territories')) {
      await route.fulfill(jsonResponse({ territories: TERRITORIES }));
      return;
    }

    // Entrada direta pelo bairro da localização (F14-entrada-por-bairro): já há gente em Camburi.
    if (path.endsWith('/onboarding/locate')) {
      await route.fulfill(jsonResponse(LOCATED_TERRITORY));
      return;
    }

    if (path.endsWith('/onboarding/complete')) {
      const body = request.postDataJSON();
      const selected =
        TERRITORIES.find((entry) => entry.id === body.selectedTerritoryId) ||
        TERRITORIES[0];
      await route.fulfill(
        jsonResponse({
          territory: {
            id: selected.id,
            name: selected.name,
          },
        }),
      );
      return;
    }

    if (path.endsWith('/territories/paged')) {
      await route.fulfill(
        jsonResponse({
          items: TERRITORIES.map(({ id, name, description, region, members }) => ({
            id,
            name,
            region,
            members,
            description,
          })),
          pageNumber: 1,
          pageSize: 50,
          totalCount: TERRITORIES.length,
        }),
      );
      return;
    }

    const territoryDetailMatch = path.match(/\/territories\/([^/]+)$/);
    if (territoryDetailMatch) {
      const detail = territoryDetailFor(territoryDetailMatch[1]);
      await route.fulfill(jsonResponse(detail ?? {}));
      return;
    }

    const membershipMatch = path.match(/\/membership\/([^/]+)\/me$/);
    if (membershipMatch) {
      await route.fulfill(
        jsonResponse({
          id: `membership-${membershipMatch[1]}`,
          userId: 'user-1',
          territoryId: membershipMatch[1],
          role: 'VISITOR',
        }),
      );
      return;
    }

    if (path.endsWith('/feed/territory-feed')) {
      await route.fulfill(
        jsonResponse({
          items: FEED_ITEMS,
          pageNumber: 1,
          pageSize: 20,
          totalCount: FEED_ITEMS.length,
        }),
      );
      return;
    }

    await route.fulfill(jsonResponse({}));
  });
}

async function mockOnboardingJourney(page) {
  await mockTileServer(page);
  await mockOnboardingBff(page);
}

async function mockShellFeedBff(page) {
  await page.route('**/api/v2/journeys/**', async (route) => {
    const request = route.request();
    const url = new URL(request.url());
    const path = url.pathname;

    if (path.endsWith('/onboarding/suggested-territories')) {
      await route.fulfill(jsonResponse({ territories: TERRITORIES }));
      return;
    }

    // Entrada direta pelo bairro da localização (F14-entrada-por-bairro): já há gente em Camburi.
    if (path.endsWith('/onboarding/locate')) {
      await route.fulfill(jsonResponse(LOCATED_TERRITORY));
      return;
    }

    if (path.endsWith('/onboarding/complete')) {
      const body = request.postDataJSON();
      const selected =
        TERRITORIES.find((entry) => entry.id === body.selectedTerritoryId) ||
        TERRITORIES[0];
      await route.fulfill(
        jsonResponse({
          territory: {
            id: selected.id,
            name: selected.name,
          },
        }),
      );
      return;
    }

    if (path.endsWith('/territories/paged')) {
      await route.fulfill(
        jsonResponse({
          items: TERRITORIES.map(({ id, name, description, region, members }) => ({
            id,
            name,
            description,
            region,
            members,
          })),
          pageNumber: 1,
          pageSize: 50,
          totalCount: TERRITORIES.length,
        }),
      );
      return;
    }

    const membershipMatch = path.match(/\/membership\/([^/]+)\/me$/);
    if (membershipMatch) {
      await route.fulfill(
        jsonResponse({
          id: `membership-${membershipMatch[1]}`,
          userId: 'user-1',
          territoryId: membershipMatch[1],
          role: 'VISITOR',
        }),
      );
      return;
    }

    if (path.endsWith('/feed/territory-feed')) {
      await route.fulfill(
        jsonResponse({
          items: SHELL_FEED_ITEMS,
          pageNumber: 1,
          pageSize: 20,
          totalCount: SHELL_FEED_ITEMS.length,
        }),
      );
      return;
    }

    if (path.endsWith('/notifications/paged')) {
      await route.fulfill(
        jsonResponse({
          items: SHELL_NOTIFICATIONS,
          pageNumber: 1,
          pageSize: 20,
          totalCount: SHELL_NOTIFICATIONS.length,
          totalPages: 1,
        }),
      );
      return;
    }

    if (/\/notifications\/[^/]+\/read$/.test(path)) {
      await route.fulfill({ status: 204, body: '' });
      return;
    }

    if (/\/territories\/[^/]+\/chat\/channels$/.test(path)) {
      await route.fulfill(jsonResponse({ channels: SHELL_CHAT_CHANNELS }));
      return;
    }

    if (/\/territories\/[^/]+\/chat\/groups$/.test(path)) {
      await route.fulfill(jsonResponse({ groups: [] }));
      return;
    }

    if (path.endsWith('/marketplace/search')) {
      await route.fulfill(jsonResponse({ items: SHELL_MARKET_ITEMS }));
      return;
    }

    if (path.endsWith('/events/territory-events')) {
      await route.fulfill(jsonResponse({ items: SHELL_EVENTS, pagination: { totalPages: 1 } }));
      return;
    }

    if (/\/subscription-plans\/?$/.test(path)) {
      await route.fulfill(jsonResponse(SHELL_SUBSCRIPTION_PLANS));
      return;
    }

    if (path.endsWith('/subscriptions/me')) {
      await route.fulfill(jsonResponse({ id: 'sub-1', planId: 'plan-1', status: 'ACTIVE' }));
      return;
    }

    if (/\/moderation\/[^/]+\/work-items$/.test(path)) {
      await route.fulfill(jsonResponse(SHELL_WORK_ITEMS));
      return;
    }

    if (path.endsWith('/marketplace-v1/stores/me')) {
      await route.fulfill(jsonResponse(SHELL_MY_STORE));
      return;
    }

    if (path.endsWith('/marketplace-v1/items')) {
      await route.fulfill(jsonResponse(SHELL_STORE_ITEMS));
      return;
    }

    if (/\/territories\/[^/]+\/my-numbers$/.test(path)) {
      await route.fulfill(jsonResponse(SHELL_MY_NUMBERS));
      return;
    }

    if (/\/territories\/[^/]+\/seller-balance\/me$/.test(path)) {
      await route.fulfill(jsonResponse(SHELL_SELLER_BALANCE));
      return;
    }

    const votingResultsMatch = path.match(/\/governance\/[^/]+\/votings\/([^/]+)\/results$/);
    if (votingResultsMatch) {
      const id = votingResultsMatch[1];
      await route.fulfill(jsonResponse({ votingId: id, results: SHELL_VOTING_RESULTS[id] ?? {} }));
      return;
    }

    if (/\/governance\/[^/]+\/votings$/.test(path)) {
      await route.fulfill(jsonResponse(SHELL_VOTINGS));
      return;
    }

    if (path.endsWith('/map/pins')) {
      await route.fulfill(jsonResponse(SHELL_MAP_PINS));
      return;
    }

    const shellTerritoryMatch = path.match(/\/territories\/([^/]+)$/);
    if (shellTerritoryMatch && shellTerritoryMatch[1] !== 'paged') {
      await route.fulfill(jsonResponse(territoryDetailFor(shellTerritoryMatch[1]) ?? {}));
      return;
    }

    if (path.endsWith('/feed/post-comments')) {
      await route.fulfill(
        jsonResponse({
          items: SHELL_POST_COMMENTS,
          pagination: { hasNextPage: false },
        }),
      );
      return;
    }

    if (/\/chat\/conversations\/[^/]+\/messages$/.test(path)) {
      await route.fulfill(jsonResponse({ messages: SHELL_CHAT_MESSAGES }));
      return;
    }

    if (path.endsWith('/me/profile')) {
      await route.fulfill(
        jsonResponse({
          id: 'user-1',
          displayName: 'Ana Ribeiro',
          email: 'ana@example.com',
          bio: 'Caiçara, professora e voluntária.',
          interests: ['Meio ambiente', 'Cultura caiçara'],
          avatarUrl: null,
          createdAtUtc: '2026-01-02T12:00:00Z',
        }),
      );
      return;
    }

    if (path.endsWith('/me/profile/stats')) {
      await route.fulfill(
        jsonResponse({
          postsCount: 23,
          connectionsCount: 12,
          interestsCount: 2,
        }),
      );
      return;
    }

    if (path.endsWith('/connections')) {
      await route.fulfill(jsonResponse([]));
      return;
    }

    // Termos e privacidade: nada pendente (não bloqueia o app) e um documento
    // vigente para a leitura em Configurações.
    if (path.endsWith('/terms/pending') || path.endsWith('/privacy/pending')) {
      await route.fulfill(jsonResponse([]));
      return;
    }

    if (path.endsWith('/terms/active') || path.endsWith('/privacy/active')) {
      const terms = path.endsWith('/terms/active');
      await route.fulfill(
        jsonResponse([
          {
            id: terms ? 'terms-1' : 'privacy-1',
            version: '1.0',
            title: terms ? 'Termos de uso do Arah' : 'Política de privacidade do Arah',
            content: terms
              ? 'O Arah é uma rede do território. Ao usar, você concorda em tratar a vizinhança com respeito e em publicar só o que pode ser visto por ela.'
              : 'Guardamos só o necessário para o Arah funcionar. Você pode exportar seus dados ou excluir sua conta em Configurações.',
            effectiveDate: '2026-11-01T00:00:00Z',
            isActive: true,
          },
        ]),
      );
      return;
    }

    if (path.endsWith('/me/export')) {
      await route.fulfill(
        jsonResponse({
          user: { id: 'user-1', displayName: 'Pessoa Teste' },
          memberships: [{ territoryId: 'territory-camburi' }],
          posts: [],
          exportedAtUtc: '2026-12-03T12:00:00Z',
        }),
      );
      return;
    }

    if (/\/reports\/(posts|users)\/[^/]+$/.test(path)) {
      await route.fulfill(jsonResponse({ id: 'report-1', isDuplicate: false }));
      return;
    }

    await route.fulfill(jsonResponse({}));
  });
}

/**
 * A entrada no território é automática (localização → bairro → feed): espera chegar ao feed.
 * Mantém o nome antigo para os testes que passavam pela escolha de território.
 */
async function tapOnboardingContinue(page) {
  await waitForFeed(page);
}

/**
 * Espera o feed do território. Depois da entrada o app pode ficar em "/" (o roteador é refeito
 * quando o território muda) ou em "/home": vale o conteúdo do feed, não a URL.
 */
async function waitForFeed(page) {
  await page.waitForFunction(
    () =>
      window.location.pathname.endsWith('/home') ||
      document.body.innerText.includes('Você é visitante de'),
    null,
    { timeout: 60000 },
  );
}

/**
 * Espera a tela parar de mudar: tira capturas a cada 200ms até duas seguidas
 * serem idênticas (animações do Flutter, como a entrada dos cards do feed,
 * não são afetadas pelo `animations: 'disabled'` do Playwright).
 */
async function waitForStableFrame(page, { interval = 200, attempts = 50 } = {}) {
  let previous = await page.screenshot();
  for (let i = 0; i < attempts; i += 1) {
    await page.waitForTimeout(interval);
    const current = await page.screenshot();
    if (current.equals(previous)) return;
    previous = current;
  }
  throw new Error('A tela não estabilizou: ainda há animação rodando.');
}

async function activateFlutterSemantics(page) {
  const placeholder = page.locator('flt-semantics-placeholder');
  await placeholder
    .first()
    .waitFor({ state: 'attached', timeout: 5000 })
    .catch(() => {});
  if ((await placeholder.count()) > 0) {
    await placeholder.first().evaluate((node) => node.click());
  }
}

async function seedAuthenticatedSession(page, options = {}) {
  const territoryId = options.selectedTerritoryId;
  await page.addInitScript(({ selectedTerritoryId }) => {
    localStorage.setItem('flutter.arah_theme_mode', 'dark');
    if (selectedTerritoryId) {
      localStorage.setItem('flutter.arah_selected_territory_id', selectedTerritoryId);
    }
  }, { selectedTerritoryId: territoryId });
  await page.goto('/', { waitUntil: 'networkidle' });
  await page.evaluate(async ({ selectedTerritoryId, accessToken }) => {
    const publicKeyKey = 'FlutterSecureStorage';
    const encoder = new TextEncoder();

    const base64Encode = (bytes) => {
      let binary = '';
      bytes.forEach((byte) => {
        binary += String.fromCharCode(byte);
      });
      return btoa(binary);
    };

    const ensureKey = async () => {
      const algorithm = { name: 'AES-GCM', length: 256 };
      if (localStorage.getItem(publicKeyKey)) {
        const raw = Uint8Array.from(atob(localStorage.getItem(publicKeyKey)), (char) =>
          char.charCodeAt(0),
        );
        return crypto.subtle.importKey('raw', raw, algorithm, false, [
          'encrypt',
          'decrypt',
        ]);
      }

      const key = await crypto.subtle.generateKey(algorithm, true, [
        'encrypt',
        'decrypt',
      ]);
      const rawKey = new Uint8Array(await crypto.subtle.exportKey('raw', key));
      localStorage.setItem(publicKeyKey, base64Encode(rawKey));
      return key;
    };

    const writeSecureValue = async (key, value) => {
      const iv = crypto.getRandomValues(new Uint8Array(12));
      const cryptoKey = await ensureKey();
      const encrypted = new Uint8Array(
        await crypto.subtle.encrypt(
          { name: 'AES-GCM', iv },
          cryptoKey,
          encoder.encode(value),
        ),
      );
      localStorage.setItem(
        `${publicKeyKey}.${key}`,
        `${base64Encode(iv)}.${base64Encode(encrypted)}`,
      );
    };

    const expiry = new Date(Date.now() + 60 * 60 * 1000).toISOString();
    await writeSecureValue('arah_access_token', accessToken);
    await writeSecureValue('arah_refresh_token', 'refresh-token-test');
    await writeSecureValue('arah_token_expiry', expiry);
    if (selectedTerritoryId) {
      localStorage.setItem(
        'flutter.arah_selected_territory_id',
        selectedTerritoryId,
      );
    }
  }, { selectedTerritoryId: territoryId, accessToken: TEST_ACCESS_TOKEN });

  page.on('console', (msg) => {
    if (msg.type() === 'error' || msg.type() === 'warning') {
      console.log(`[browser ${msg.type()}] ${msg.text()}`);
    }
  });
  page.on('pageerror', (err) => console.log(`[pageerror] ${err.message}`));
  page.on('requestfailed', (req) => console.log(`[requestfailed] ${req.url()}`));
  await page.goto('/', { waitUntil: 'networkidle' });
  await activateFlutterSemantics(page);

  await page.waitForFunction(
    (selectedTerritoryId) =>
      selectedTerritoryId
        ? window.location.pathname.endsWith('/home')
        : window.location.pathname.endsWith('/home') ||
          document.body.innerText.includes('Você é visitante de') ||
          document.body.innerText.includes('Onde você está?') ||
          document.body.innerText.includes('primeira pessoa'),
    territoryId,
    { timeout: 15000 },
  ).catch(async (error) => {
    // Diagnóstico no log do CI: onde a tela parou.
    const where = await page.evaluate(() => ({
      path: window.location.pathname,
      text: document.body.innerText.slice(0, 600),
    }));
    console.log(`[seed timeout] ${JSON.stringify(where)}`);
    throw error;
  });
  await page.evaluate(
    () =>
      new Promise((resolve) =>
        requestAnimationFrame(() => requestAnimationFrame(resolve)),
      ),
  );
}

module.exports = {
  waitForFeed,
  waitForStableFrame,
  tapOnboardingContinue,
  FEED_ITEMS,
  GEO_POSITION,
  SHELL_CHAT_CHANNELS,
  SHELL_EVENTS,
  SHELL_FEED_ITEMS,
  SHELL_NOTIFICATIONS,
  TERRITORIES,
  TILE_PNG,
  activateFlutterSemantics,
  grantOnboardingGeolocation,
  mockOnboardingBff,
  mockOnboardingJourney,
  mockShellFeedBff,
  mockTileServer,
  seedAuthenticatedSession,
};
