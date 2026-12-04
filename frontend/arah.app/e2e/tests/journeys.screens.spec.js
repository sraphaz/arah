/**
 * Telas das jornadas para avaliação: abre cada jornada do app com o BFF
 * simulado e fotografa os passos (e a tela equivalente do handoff, quando há).
 *
 * Não é teste de regressão: só roda com JOURNEY_SCREENS=1. As imagens vão para
 * JOURNEY_SCREENS_DIR (padrão test-results/journeys) e, com
 * HANDOFF_METRICS_LOG=1, para o log em base64 (linhas UX_IMAGE <nome> <i>/<n> <dados>).
 * JOURNEYS=demandas,... escolhe as jornadas (padrão: todas).
 */
const fs = require('fs');
const path = require('path');
const { test } = require('@playwright/test');
const {
  activateFlutterSemantics,
  grantOnboardingGeolocation,
  mockShellFeedBff,
  mockTileServer,
  seedAuthenticatedSession,
  tapOnboardingContinue,
} = require('./support/onboarding_helpers');

test.skip(!process.env.JOURNEY_SCREENS, 'Telas das jornadas só rodam com JOURNEY_SCREENS=1.');

const OUT_DIR = process.env.JOURNEY_SCREENS_DIR || path.join(__dirname, '..', 'test-results', 'journeys');
const HANDOFF_URL =
  process.env.HANDOFF_BASE_URL || 'http://127.0.0.1:4184/design-system/ui_kits/app/index.html';
const WANTED = (process.env.JOURNEYS || '').split(',').map((s) => s.trim()).filter(Boolean);
const wants = (name) => WANTED.length === 0 || WANTED.includes(name);

function logImage(name, buffer) {
  if (!process.env.HANDOFF_METRICS_LOG) return;
  const b64 = buffer.toString('base64');
  const size = 4000;
  const total = Math.ceil(b64.length / size);
  for (let i = 0; i < total; i += 1) {
    console.log(`UX_IMAGE ${name} ${i + 1}/${total} ${b64.slice(i * size, (i + 1) * size)}`);
  }
}

async function shoot(target, name) {
  fs.mkdirSync(OUT_DIR, { recursive: true });
  const buffer = await target.screenshot({ type: 'jpeg', quality: 72 });
  fs.writeFileSync(path.join(OUT_DIR, `${name}.jpg`), buffer);
  logImage(name, buffer);
}

async function settle(page) {
  let previous = await page.screenshot();
  for (let i = 0; i < 20; i += 1) {
    await page.waitForTimeout(200);
    const current = await page.screenshot();
    if (current.equals(previous)) return;
    previous = current;
  }
}

async function tapText(page, text) {
  const target = page.getByText(text, { exact: true }).last();
  await target.waitFor({ state: 'visible', timeout: 20000 });
  const box = await target.boundingBox();
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
}

async function go(page, route) {
  await page.evaluate((r) => { window.location.hash = `#/${r}`; }, route);
  await page.waitForTimeout(800);
  await settle(page);
}

function json(body, status = 200) {
  return { status, contentType: 'application/json; charset=utf-8', body: JSON.stringify(body) };
}

function isoAgo(minutes) {
  return new Date(Date.now() - minutes * 60 * 1000).toISOString();
}

// ---------------------------------------------------------------- demandas

const DEMANDS_OPEN = [
  {
    id: 'd1', territoryId: 't1', kind: 'Service', title: 'Conserto de bicicleta',
    description: 'O pneu traseiro furou e a corrente está escapando. Preciso até sábado para ir à feira.',
    category: 'Consertos', budgetCents: 5000, neededByUtc: new Date(Date.now() + 3 * 864e5).toISOString(),
    visibility: 'Public', status: 'Active', createdBy: { userId: 'u2', displayName: 'Dona Marta' },
    openOfferCount: 0, isMine: false, myOfferStatus: null, createdAtUtc: isoAgo(90),
  },
  {
    id: 'd3', territoryId: 't1', kind: 'Item', title: 'Escada de 3 metros emprestada',
    description: 'Para limpar a calha antes das chuvas.', category: null, budgetCents: null,
    visibility: 'ResidentsOnly', status: 'Active', createdBy: { userId: 'u3', displayName: 'Seu Tião' },
    openOfferCount: 1, isMine: false, myOfferStatus: 'Pending', createdAtUtc: isoAgo(60 * 26),
  },
  {
    id: 'd4', territoryId: 't1', kind: 'Service', direction: 'Offer', title: 'Ofereço aulas de violão',
    description: 'Sábados de manhã, na praça da capela. Tenho dois violões para emprestar.', category: 'Educação',
    budgetCents: null, visibility: 'Public', status: 'Active', createdBy: { userId: 'u4', displayName: 'Bruno Caiçara' },
    openOfferCount: 3, isMine: false, myOfferStatus: null, createdAtUtc: isoAgo(60 * 4),
  },
  {
    id: 'd5', territoryId: 't1', kind: 'Service', direction: 'Offer', title: 'Conserto de redes de pesca',
    description: 'Remendo e entralho. Entrego em dois dias.', category: 'Serviço', budgetCents: 3000,
    visibility: 'Public', status: 'Active', createdBy: { userId: 'u2', displayName: 'Dona Marta' },
    openOfferCount: 0, isMine: false, myOfferStatus: null, createdAtUtc: isoAgo(60 * 30),
  },
];
const DEMAND_MINE = {
  id: 'd2', territoryId: 't1', kind: 'Service', title: 'Aulas de violão para iniciante',
  description: 'Duas vezes por semana, à tarde.', category: 'Aulas', budgetCents: 8000,
  visibility: 'Public', status: 'Active', createdBy: { userId: 'user-1', displayName: 'Você' },
  openOfferCount: 2, isMine: true, myOfferStatus: null, createdAtUtc: isoAgo(60 * 5),
};
const DEMAND_MINE_OFFERS = [
  {
    id: 'o1', demandId: 'd2', offeredBy: { userId: 'u4', displayName: 'Bruno Caiçara' },
    message: 'Dou aula na minha varanda, terças e quintas às 16h. Tenho violão para emprestar.',
    priceCents: 6000, availability: 'terças e quintas, 16h', status: 'Pending', isMine: false, createdAtUtc: isoAgo(120),
  },
  {
    id: 'o2', demandId: 'd2', offeredBy: { userId: 'u5', displayName: 'Marina Souza' },
    message: 'Posso ensinar o básico de graça em troca de ajuda na horta.',
    priceCents: null, availability: 'sábados de manhã', status: 'Pending', isMine: false, createdAtUtc: isoAgo(40),
  },
];

async function mockDemands(page) {
  // Rotas registradas depois valem antes das do mockShellFeedBff.
  await page.route('**/api/v2/journeys/membership/**', (route) => {
    const m = new URL(route.request().url()).pathname.match(/\/membership\/([^/]+)\/me$/);
    if (!m) return route.fallback();
    return route.fulfill(json({ id: 'm1', userId: 'user-1', territoryId: m[1], role: 'RESIDENT' }));
  });
  await page.route('**/api/v2/journeys/demands**', (route) => {
    const url = new URL(route.request().url());
    const p = url.pathname.replace(/.*\/journeys\/demands\/?/, '');
    if (p === '') {
      if (route.request().method() === 'POST') return route.fulfill(json({ demand: DEMAND_MINE, offers: [] }, 201));
      const mine = url.searchParams.get('scope') === 'mine';
      const direction = url.searchParams.get('direction');
      const open = DEMANDS_OPEN.filter((d) => !direction || (d.direction || 'Need') === direction);
      return route.fulfill(json({ items: mine ? [DEMAND_MINE] : open, hasMore: false }));
    }
    if (p === 'd4') return route.fulfill(json({ demand: DEMANDS_OPEN[2], offers: [] }));
    if (p === 'd2') return route.fulfill(json({ demand: DEMAND_MINE, offers: DEMAND_MINE_OFFERS }));
    if (p === 'd3') {
      return route.fulfill(json({
        demand: DEMANDS_OPEN[1],
        offers: [{
          id: 'o9', demandId: 'd3', offeredBy: { userId: 'user-1', displayName: 'Você' },
          message: 'Tenho uma escada de alumínio, posso levar amanhã cedo.', priceCents: null,
          availability: 'amanhã cedo', status: 'Pending', isMine: true, createdAtUtc: isoAgo(30),
        }],
      }));
    }
    return route.fulfill(json({ demand: DEMANDS_OPEN[0], offers: [] }));
  });
}

async function demandasJourney(page) {
  await go(page, 'home');
  try {
    await tapText(page, 'Serviços');
    await settle(page);
    await shoot(page, 'demandas_01_hub_servicos');
  } catch (error) {
    console.log(`JOURNEY_MISS hub: ${error.message.split('\n')[0]}`);
  }
  await go(page, 'demands');
  await shoot(page, 'demandas_02_abertos');
  try {
    await tapText(page, 'Ofertas');
    await settle(page);
    await shoot(page, 'demandas_02b_so_ofertas');
    await tapText(page, 'Tudo');
    await settle(page);
  } catch (error) {
    console.log(`JOURNEY_MISS ofertas: ${error.message.split('\n')[0]}`);
  }
  await tapText(page, 'Meus pedidos');
  await settle(page);
  await shoot(page, 'demandas_03_meus_pedidos');
  await tapText(page, 'Pedir ou oferecer');
  await settle(page);
  await shoot(page, 'demandas_04_novo_pedido');
  try {
    await tapText(page, 'Ofereço');
    await settle(page);
    await shoot(page, 'demandas_04b_nova_oferta');
  } catch (error) {
    console.log(`JOURNEY_MISS nova oferta: ${error.message.split('\n')[0]}`);
  }
  await go(page, 'demands/d4');
  await shoot(page, 'demandas_04c_oferta_interesse');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 700);
  await settle(page);
  await shoot(page, 'demandas_04d_oferta_formulario');
  await go(page, 'demands/d1');
  await shoot(page, 'demandas_05_detalhe_oferecer');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 700);
  await settle(page);
  await shoot(page, 'demandas_06_formulario_oferta');
  await go(page, 'demands/d3');
  await shoot(page, 'demandas_07_minha_oferta');
  await go(page, 'demands/d2');
  await shoot(page, 'demandas_08_quem_pediu_ofertas');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 700);
  await settle(page);
  await shoot(page, 'demandas_09_quem_pediu_ofertas_fim');
}


// ---------------------------------------------------------------- compra coletiva

const GB_TIERS = [
  { minQuantity: 10, priceCents: 350000 },
  { minQuantity: 20, priceCents: 240000 },
  { minQuantity: 30, priceCents: 190000 },
];
const GB_OPEN = {
  id: 'g1', territoryId: 't1', title: 'Compra coletiva de placas solares',
  description: 'Quanto mais famílias entram, menor o preço por placa. Negociação coletiva direto com o fornecedor regional.',
  unit: 'famílias', goalQuantity: 30, tiers: GB_TIERS, deadlineUtc: new Date(Date.now() + 12 * 864e5).toISOString(),
  status: 'Open', organizer: { userId: 'u2', displayName: 'Conselho de Moradores' }, totalQuantity: 22, participantCount: 22,
  reachedTier: GB_TIERS[1], nextTier: GB_TIERS[2], isOrganizer: false, myQuantity: null, isJoinable: true,
  participantNames: ['Dona Marta', 'Seu Tião', 'Bruno Caiçara', 'Marina Souza', 'Ana Ribeiro'], createdAtUtc: isoAgo(60 * 48),
};
const GB_SECOND = {
  ...GB_OPEN, id: 'g2', title: 'Cestas de orgânicos do sítio Boa Vista', unit: 'cestas', goalQuantity: 40,
  description: 'Entrega toda sexta na praça da capela.', tiers: [{ minQuantity: 15, priceCents: 9000 }, { minQuantity: 30, priceCents: 7500 }],
  totalQuantity: 9, participantCount: 6, reachedTier: null, nextTier: { minQuantity: 15, priceCents: 9000 },
  organizer: { userId: 'u4', displayName: 'Bruno Caiçara' }, participantNames: ['Ana Ribeiro', 'Seu Tião'],
  deadlineUtc: new Date(Date.now() + 4 * 864e5).toISOString(),
};
const GB_MINE = {
  ...GB_OPEN, id: 'g3', title: 'Filtros de água para a vila', unit: 'filtros', goalQuantity: 20,
  description: 'Filtros de barro com vela de carvão ativado.', tiers: [{ minQuantity: 10, priceCents: 18000 }, { minQuantity: 20, priceCents: 14500 }],
  totalQuantity: 13, participantCount: 7, reachedTier: { minQuantity: 10, priceCents: 18000 }, nextTier: { minQuantity: 20, priceCents: 14500 },
  organizer: { userId: 'user-1', displayName: 'Você' }, isOrganizer: true, participantNames: ['Dona Marta', 'Marina Souza', 'Seu Tião'],
};
const GB_MINE_PARTICIPANTS = [
  { userId: 'u2', displayName: 'Dona Marta', quantity: 3, joinedAtUtc: isoAgo(300) },
  { userId: 'u5', displayName: 'Marina Souza', quantity: 2, joinedAtUtc: isoAgo(200) },
  { userId: 'u3', displayName: 'Seu Tião', quantity: 1, joinedAtUtc: isoAgo(100) },
];

async function mockGroupBuys(page) {
  await page.route('**/api/v2/journeys/membership/**', (route) => {
    const m = new URL(route.request().url()).pathname.match(/\/membership\/([^/]+)\/me$/);
    if (!m) return route.fallback();
    return route.fulfill(json({ id: 'm1', userId: 'user-1', territoryId: m[1], role: 'RESIDENT' }));
  });
  await page.route('**/api/v2/journeys/group-buys**', (route) => {
    const url = new URL(route.request().url());
    const p = url.pathname.replace(/.*\/journeys\/group-buys\/?/, '');
    const method = route.request().method();
    if (p === '') {
      if (method === 'POST') return route.fulfill(json({ groupBuy: GB_MINE, participants: [] }, 201));
      const mine = url.searchParams.get('scope') === 'mine';
      return route.fulfill(json({ items: mine ? [GB_MINE, { ...GB_OPEN, myQuantity: 2 }] : [GB_OPEN, GB_SECOND], hasMore: false }));
    }
    if (p === 'g3') return route.fulfill(json({ groupBuy: GB_MINE, participants: GB_MINE_PARTICIPANTS }));
    if (p === 'g1/participation') {
      return route.fulfill(json({ groupBuy: { ...GB_OPEN, myQuantity: 2, totalQuantity: 24, participantCount: 23 }, participants: [] }));
    }
    return route.fulfill(json({ groupBuy: GB_OPEN, participants: [] }));
  });
}

async function compraColetivaJourney(page) {
  await go(page, 'home');
  try {
    await tapText(page, 'Serviços');
    await settle(page);
    await shoot(page, 'compra_01_hub_servicos');
  } catch (error) {
    console.log(`JOURNEY_MISS hub: ${error.message.split('\n')[0]}`);
  }
  await go(page, 'group-buys');
  await shoot(page, 'compra_02_abertas');
  await tapText(page, 'Minhas');
  await settle(page);
  await shoot(page, 'compra_03_minhas');
  await tapText(page, 'Organizar compra coletiva');
  await settle(page);
  await shoot(page, 'compra_04_nova_compra');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 700);
  await settle(page);
  await shoot(page, 'compra_05_nova_compra_faixas');
  await go(page, 'group-buys/g1');
  await shoot(page, 'compra_06_detalhe');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 700);
  await settle(page);
  await shoot(page, 'compra_07_detalhe_entrar');
  try {
    await tapText(page, 'Entrar na compra coletiva');
    await settle(page);
    await shoot(page, 'compra_08_depois_de_entrar');
  } catch (error) {
    console.log(`JOURNEY_MISS entrar: ${error.message.split('\n')[0]}`);
  }
  await go(page, 'group-buys/g3');
  await shoot(page, 'compra_09_quem_organizou');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 900);
  await settle(page);
  await shoot(page, 'compra_10_quem_entrou');
}


// ---------------------------------------------------------------- hospedagem

function dayIso(days) {
  const d = new Date(Date.now() + days * 864e5);
  return d.toISOString().slice(0, 10);
}
const ST_HOUSE = {
  id: 's1', territoryId: 't1', title: 'Casa caiçara à beira-mar',
  description: 'Varanda de frente para o mar, rede e cozinha completa. A dois minutos da praia.',
  kind: 'WholeHome', maxGuests: 4, nightlyPriceCents: 18000, minNights: 2, cleaningFeeCents: 6000, instantBook: true,
  houseRules: 'Sem festas. Silêncio depois das 22h. Animais bem-vindos.',
  status: 'Active', host: { userId: 'u2', displayName: 'Dona Marta' }, isHost: false,
  booked: [{ checkIn: dayIso(3), checkOut: dayIso(6) }, { checkIn: dayIso(12), checkOut: dayIso(14) }], createdAtUtc: isoAgo(600),
};
const ST_ROOM = {
  ...ST_HOUSE, cleaningFeeCents: 0, instantBook: false, id: 's2', title: 'Quarto na vila, perto da trilha', kind: 'PrivateRoom', maxGuests: 2, nightlyPriceCents: 9000,
  minNights: 1, host: { userId: 'u4', displayName: 'Bruno Caiçara' }, booked: [],
};
const ST_CAMP = {
  ...ST_HOUSE, id: 's3', title: 'Camping ecológico do rio', kind: 'Camping', maxGuests: 6, nightlyPriceCents: 4500,
  minNights: 1, host: { userId: 'u6', displayName: 'Coletivo Maré' }, booked: [],
};
const ST_MINE = {
  ...ST_ROOM, id: 's4', title: 'Quarto dos fundos com quintal', host: { userId: 'user-1', displayName: 'Você' }, isHost: true,
  booked: [{ checkIn: dayIso(8), checkOut: dayIso(10) }],
};
function stayRequest(over) {
  return {
    id: 'r1', listingId: 's1', territoryId: 't1', listingTitle: 'Casa caiçara à beira-mar', listingKind: 'WholeHome',
    host: { userId: 'u2', displayName: 'Dona Marta' }, guest: { userId: 'user-1', displayName: 'Você' }, isHost: false,
    checkIn: dayIso(20), checkOut: dayIso(23), nights: 3, guests: 2, message: 'Chegamos no fim da tarde.',
    nightlyPriceCents: 18000, totalCents: 54000, status: 'Pending', createdAtUtc: isoAgo(30), ...over,
  };
}
const ST_TRIPS = [
  stayRequest({}),
  stayRequest({ id: 'r5', checkIn: dayIso(0), checkOut: dayIso(3), nights: 3, status: 'Accepted', cleaningFeeCents: 6000,
    totalCents: 60000, canCheckIn: true, message: '',
    checkInInstructions: 'A chave fica no vaso azul ao lado do portão. Wi-Fi: maresia2026. Qualquer coisa, me chame no app.' }),
  stayRequest({ id: 'r2', listingId: 's3', listingTitle: 'Camping ecológico do rio', listingKind: 'Camping',
    host: { userId: 'u6', displayName: 'Coletivo Maré' }, checkIn: dayIso(-20), checkOut: dayIso(-18), nights: 2,
    nightlyPriceCents: 4500, totalCents: 9000, status: 'Accepted', message: '' }),
];
const ST_RECEIVED = [
  stayRequest({ id: 'r3', listingId: 's4', listingTitle: 'Quarto dos fundos com quintal', listingKind: 'PrivateRoom',
    host: { userId: 'user-1', displayName: 'Você' }, guest: { userId: 'u7', displayName: 'Ana Ribeiro' }, isHost: true,
    checkIn: dayIso(15), checkOut: dayIso(17), nights: 2, guests: 1, nightlyPriceCents: 9000, totalCents: 18000,
    message: 'Vou fazer a trilha da cachoeira, chego de manhã.' }),
  stayRequest({ id: 'r6', listingId: 's4', listingTitle: 'Quarto dos fundos com quintal', listingKind: 'PrivateRoom',
    host: { userId: 'user-1', displayName: 'Você' }, guest: { userId: 'u8', displayName: 'Marina Souza' }, isHost: true,
    checkIn: dayIso(-1), checkOut: dayIso(1), nights: 2, guests: 1, nightlyPriceCents: 9000, totalCents: 18000,
    status: 'Accepted', checkedInAtUtc: isoAgo(600), canCheckOut: true, message: '' }),
  stayRequest({ id: 'r4', listingId: 's4', listingTitle: 'Quarto dos fundos com quintal', listingKind: 'PrivateRoom',
    host: { userId: 'user-1', displayName: 'Você' }, guest: { userId: 'u3', displayName: 'Seu Tião' }, isHost: true,
    checkIn: dayIso(8), checkOut: dayIso(10), nights: 2, guests: 2, nightlyPriceCents: 9000, totalCents: 18000,
    status: 'Accepted', message: '' }),
];

async function mockStays(page) {
  await page.route('**/api/v2/journeys/membership/**', (route) => {
    const m = new URL(route.request().url()).pathname.match(/\/membership\/([^/]+)\/me$/);
    if (!m) return route.fallback();
    return route.fulfill(json({ id: 'm1', userId: 'user-1', territoryId: m[1], role: 'RESIDENT' }));
  });
  await page.route('**/api/v2/journeys/stays**', (route) => {
    const url = new URL(route.request().url());
    const p = url.pathname.replace(/.*\/journeys\/stays\/?/, '');
    const method = route.request().method();
    if (p === '') {
      if (method === 'POST') return route.fulfill(json(ST_MINE, 201));
      const mine = url.searchParams.get('scope') === 'mine';
      return route.fulfill(json({ items: mine ? [ST_MINE] : [ST_HOUSE, ST_ROOM, ST_CAMP], hasMore: false }));
    }
    if (p === 'requests') {
      const host = url.searchParams.get('role') === 'host';
      return route.fulfill(json({ items: host ? ST_RECEIVED : ST_TRIPS, hasMore: false }));
    }
    if (p === 's1/requests') return route.fulfill(json(stayRequest({}), 201));
    if (p.startsWith('requests/')) return route.fulfill(json(stayRequest({ status: 'Accepted' })));
    const byId = { s1: ST_HOUSE, s2: ST_ROOM, s3: ST_CAMP, s4: ST_MINE };
    return route.fulfill(json(byId[p] || ST_HOUSE));
  });
}

async function hospedagemJourney(page) {
  await go(page, 'home');
  try {
    await tapText(page, 'Serviços');
    await settle(page);
    await shoot(page, 'hosp_01_hub_servicos');
  } catch (error) {
    console.log(`JOURNEY_MISS hub: ${error.message.split('\n')[0]}`);
  }
  await go(page, 'stays');
  await shoot(page, 'hosp_02_explorar');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 700);
  await settle(page);
  await shoot(page, 'hosp_03_explorar_mais');
  await go(page, 'stays/s1');
  await shoot(page, 'hosp_04_detalhe');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 900);
  await settle(page);
  await shoot(page, 'hosp_05_detalhe_datas');
  try {
    await tapText(page, 'Reservar');
    await settle(page);
    await shoot(page, 'hosp_06_reserva_quando');
    await tapText(page, 'Continuar');
    await settle(page);
    await shoot(page, 'hosp_07_reserva_quem');
    await tapText(page, 'Continuar');
    await settle(page);
    await shoot(page, 'hosp_08_reserva_revisar');
    await tapText(page, 'Reservar');
    await settle(page);
    await shoot(page, 'hosp_09_pedido_enviado');
  } catch (error) {
    console.log(`JOURNEY_MISS reserva: ${error.message.split('\n')[0]}`);
  }
  await go(page, 'stays?tab=trips');
  await shoot(page, 'hosp_10_minhas_reservas');
  await go(page, 'stays?tab=hosting');
  await shoot(page, 'hosp_11_hospedar');
  await page.mouse.move(195, 600);
  await page.mouse.wheel(0, 900);
  await settle(page);
  await shoot(page, 'hosp_12_hospedar_mais');
  try {
    await page.mouse.wheel(0, -3000);
    await settle(page);
    await tapText(page, 'Anunciar hospedagem');
    await settle(page);
    await shoot(page, 'hosp_13_anunciar');
  } catch (error) {
    console.log(`JOURNEY_MISS anunciar: ${error.message.split('\n')[0]}`);
  }
}

// ---------------------------------------------------------------- execução

const JOURNEYS = [
  { name: 'demandas', handoff: ['demands'], mock: mockDemands, run: demandasJourney },
  { name: 'compra', handoff: ['groupbuy'], mock: mockGroupBuys, run: compraColetivaJourney },
  { name: 'hospedagem', handoff: ['hosting'], mock: mockStays, run: hospedagemJourney },
];

test('jornadas: app', async ({ page, context, baseURL }) => {
  test.setTimeout(600000);
  await grantOnboardingGeolocation(context, baseURL);
  await mockTileServer(context);
  await mockShellFeedBff(page);
  for (const journey of JOURNEYS.filter((j) => wants(j.name))) {
    await journey.mock(page);
  }
  // Mesmo caminho da auditoria de UX: sessão, escolha do território no onboarding e shell.
  await seedAuthenticatedSession(page);
  await page.waitForURL(/onboarding|home/, { timeout: 60000 });
  await activateFlutterSemantics(page);
  await settle(page);
  if (page.url().includes('onboarding')) {
    await tapOnboardingContinue(page);
    await page.waitForURL('**/home', { timeout: 60000 });
  }
  await activateFlutterSemantics(page);
  await settle(page);
  for (const journey of JOURNEYS.filter((j) => wants(j.name))) {
    try {
      await journey.run(page);
    } catch (error) {
      console.log(`JOURNEY_MISS ${journey.name}: ${error.message.split('\n')[0]}`);
      await shoot(page, `${journey.name}_erro`);
    }
  }
});

test('jornadas: handoff', async ({ page }) => {
  test.setTimeout(300000);
  const overlays = JOURNEYS.filter((j) => wants(j.name)).flatMap((j) => j.handoff.map((h) => [j.name, h]));
  if (overlays.length === 0) return;
  await page.addInitScript(() => {
    localStorage.setItem('arah_app_v1', JSON.stringify({ app: { stage: 'app', territoryId: 't1', role: 'morador', likes: {}, notifReads: [] } }));
  });
  await page.goto(HANDOFF_URL, { waitUntil: 'networkidle' });
  await page.waitForFunction(() => !!window.appNav, null, { timeout: 120000 });
  const device = page.locator('#root > div');
  for (const [name, overlay] of overlays) {
    await page.evaluate((o) => { window.appNav.goTab('feed'); window.appNav.push(o); }, overlay);
    await page.waitForTimeout(600);
    await shoot(device, `${name}_00_handoff_${overlay}`);
  }
});
