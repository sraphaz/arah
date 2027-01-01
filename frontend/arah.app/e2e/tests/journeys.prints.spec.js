const { test, expect } = require('@playwright/test');
const {
  activateFlutterSemantics,
  grantOnboardingGeolocation,
  mockShellFeedBff,
  mockTileServer,
  seedAuthenticatedSession,
  waitForFeed,
} = require('./support/onboarding_helpers');
const { ERROR_TEXT, printJourney } = require('./support/journey_prints');
const { mockOfficialAlerts } = require('./support/alerts_mock');
const { PRIVATE_PHOTO_PATH, mockChatWithPrivatePhoto } = require('./support/chat_photo_mock');
const { mockDeliveries } = require('./support/deliveries_mock');
const { mockDemands } = require('./support/demands_mock');
const { mockGroupBuys } = require('./support/group_buys_mock');
const { mockProducers } = require('./support/producers_mock');
const { mockProjects } = require('./support/projects_mock');
const { mockStays } = require('./support/stays_mock');
const { mockTradeFairs } = require('./support/trade_fairs_mock');
const { mockWallet } = require('./support/wallet_mock');

// Prints das jornadas principais: a evidência de UI de cada entrega. O CI publica a pasta
// `prints-jornadas/` como artefato. BFF simulada e pessoas, lojas e lugares fictícios.

const openRoute = (route) => (page) =>
  page.evaluate((hash) => { window.location.hash = hash; }, `#${route}`);

const tapLabel = (label) => async (page) => {
  const target = page.getByText(label, { exact: true }).last();
  // Quando os dados chegam, o Flutter troca o elemento do mesmo texto: espera um que tenha lugar na tela.
  let box = null;
  await expect.poll(async () => (box = await target.boundingBox()), { timeout: 15000, message: `Texto sem área de toque: ${label}` }).not.toBeNull();
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
};

// Botões do fim da página: rola até eles estarem na tela. Longe dela, o Flutter nem os põe na página.
const tapAtTheEnd = (label) => async (page) => {
  await page.mouse.move(195, 500);
  await expect(async () => {
    await page.mouse.wheel(0, 4000);
    const box = await page.getByText(label, { exact: true }).last().boundingBox({ timeout: 1000 });
    expect(box.y + box.height).toBeLessThan(page.viewportSize().height);
  }).toPass({ timeout: 15000 });
  await tapLabel(label)(page);
};

// O que fica no meio da página: rola até o texto estar inteiro na tela.
const openAndReveal = (route, text) => async (page) => {
  await openRoute(route)(page);
  await reveal(text)(page);
};

const reveal = (text) => async (page) => {
  const target = page.getByText(text).or(page.getByLabel(text)).last();
  await page.mouse.move(195, 500);
  await expect(async () => {
    const box = await target.boundingBox({ timeout: 1000 }).catch(() => null);
    const visible = box !== null && box.y + box.height < page.viewportSize().height - 40;
    // Cada volta pode esperar 1 s pelo texto: passos curtos não chegam ao fim de uma página longa em 15 s.
    if (!visible) await page.mouse.wheel(0, 300);
    expect(visible).toBe(true);
  }).toPass({ timeout: 15000 });
};

const openMyStoreMark = async (page) => {
  await openRoute('/marketplace')(page);
  await tapLabel('Minha loja')(page);
  await reveal('Produzo aqui')(page);
};

const openStoreNumbers = async (page) => {
  await openRoute('/marketplace')(page);
  await tapLabel('Minha loja')(page);
  await reveal('Soma dos produtos')(page);
};

const openNextItemsForm = async (page) => {
  await openRoute('/group-buys/g1')(page);
  await tapAtTheEnd('Mudar os itens da votação')(page);
};

const openGroupBuyDelivery = async (page) => {
  await openAndReveal('/group-buys/g3', 'Pedir para um vizinho trazer')(page);
  await tapLabel('Pedir para um vizinho trazer')(page);
};

const openFundContribution = async (page) => {
  await openRoute('/wallet/fund')(page);
  await tapLabel('Pôr na caixa')(page);
};

const openScheduleEditor = async (page) => {
  await openRoute('/demands/d8')(page);
  await tapLabel('Dias e horários')(page);
};

const openDemandFilter = async (page) => {
  await openRoute('/demands')(page);
  await tapLabel('Filtrar')(page);
};

// Pelo mapa: toca no preço e arrasta um pouco, para aparecer "Buscar nesta área".
const openStaysMap = async (page) => {
  await openRoute('/stays')(page);
  await tapLabel('Mapa')(page);
  const price = page.getByRole('button', { name: /^Casa caiçara à beira-mar, R/ });
  await price.waitFor({ state: 'attached', timeout: 15000 });
  const box = await price.boundingBox();
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
  await page.getByText('Reservar', { exact: true }).last().waitFor({ state: 'attached', timeout: 15000 });
  await page.mouse.move(120, 420);
  await page.mouse.down();
  await page.mouse.move(150, 400, { steps: 6 });
  await page.mouse.up();
};

// As datas mudam todo dia: o print fica só com as pessoas.
const openStaySearch = async (page) => {
  await openRoute('/stays')(page);
  await page.getByText('Reservar', { exact: true }).last().waitFor({ state: 'attached', timeout: 15000 });
  await tapLabel('Quando e quantas pessoas?')(page);
  const more = page.getByRole('button', { name: 'Mais pessoas' });
  await more.waitFor({ state: 'attached', timeout: 15000 });
  const box = await more.boundingBox();
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
};

const openSavedStays = async (page) => {
  await openRoute('/stays')(page);
  await tapLabel('Salvas')(page);
  await expect(page.getByText('Casa caiçara à beira-mar', { exact: true })).toHaveCount(0, { timeout: 15000 });
};

// Com a nota já escolhida, para o print mostrar as estrelas e o botão de enviar ligado.
const openStayReview = async (page) => {
  await openRoute('/stays?tab=trips')(page);
  await tapLabel('Avaliar')(page);
  const stars = page.getByRole('button', { name: '4 estrelas' });
  await stars.waitFor({ state: 'attached', timeout: 15000 });
  const box = await stars.boundingBox();
  await page.touchscreen.tap(box.x + box.width / 2, box.y + box.height / 2);
};

const openStayForm = async (page) => {
  await openRoute('/stays/h3')(page);
  await tapAtTheEnd('Editar hospedagem')(page);
};

// As regras ficam no meio do formulário: rola até elas subirem para a tela.
const openStayRules = async (page) => {
  await openStayForm(page);
  await page.mouse.move(195, 500);
  await expect(async () => {
    await page.mouse.wheel(0, 300);
    const box = await page.getByLabel('Dias de antecedência (opcional)').boundingBox({ timeout: 1000 });
    expect(box.y + box.height).toBeLessThan(600);
  }).toPass({ timeout: 15000 });
};

const openStayPlace = async (page) => {
  await openStayForm(page);
  await tapAtTheEnd('Mudar o lugar')(page);
};

const SIGNED_IN_JOURNEYS = [
  { name: '02-feed', open: () => {}, expected: ['Você é visitante de Camburi', 'Mutirão de limpeza no costão'] },
  { name: '03-publicacao', open: openRoute('/post?territoryId=t1&postId=p1'), expected: ['12 COMENTÁRIOS', 'Vou levar mudas de pitanga'] },
  { name: '04-criar', open: tapLabel('Criar'), expected: ['Compartilhar um momento'] },
  { name: '05-explorar', open: tapLabel('Explorar'), expected: ['Trocar de território'] },
  { name: '06-meu-territorio', open: tapLabel('Território'), expected: ['Mata ciliar do rio'] },
  { name: '07-perfil', open: tapLabel('Perfil'), expected: ['Ana Ribeiro'] },
  { name: '08-mapa', open: openRoute('/map'), expected: ['6 pontos'] },
  { name: '09-eventos', open: openRoute('/events'), expected: ['Roda de conversa sobre água', 'Presença confirmada'] },
  { name: '10-mercado', open: openRoute('/marketplace'), expected: ['Robalo fresco da manhã', 'R$ 45,00'] },
  { name: '11-votacoes', open: openRoute('/governance?territoryId=t1'), expected: ['Horário da feira de sábado', 'Representante de águas'] },
  { name: '12-projetos', open: openRoute('/projects'), expected: ['Mata ciliar do rio'] },
  { name: '13-projeto', open: openRoute('/projects/p1'), expected: ['O que falta', '136 de 200 mudas'] },
  { name: '14-notificacoes', open: openRoute('/notifications'), expected: ['Novo alerta no seu território', 'Lembrete de evento'] },
  { name: '15-chat', open: openRoute('/chat/ch1'), expected: ['Confirmado o mutirão de sábado?'] },
  { name: '16-demandas', open: openRoute('/demands'), expected: ['Mudas nativas para a margem', 'Filtrar'] },
  { name: '17-demandas-filtro', open: openDemandFilter, expected: ['Filtrar demandas', 'Ver resultados'] },
  { name: '18-demanda-contraproposta', open: openRoute('/demands/d3'), expected: ['Poda da mangueira do quintal', 'Sua contraproposta'] },
  { name: '19-demanda-oferecer', open: openRoute('/demands/d1'), expected: ['Conserto de bicicleta', 'Só quem pediu vê a sua oferta.', 'Fotos'] },
  { name: '20-hospedagem', open: openRoute('/stays'), expected: ['Casa caiçara à beira-mar', 'Reservar'] },
  { name: '21-hospedagem-agenda', open: openRoute('/stays/h3'), expected: ['Quarto com janela para a mata', 'Bloqueado por você · 7 noites', 'Bloquear datas'] },
  { name: '22-troca-que-combina', open: openRoute('/demands/d4'), expected: ['Hortaliças da horta', 'Combinam com a sua troca'.toUpperCase(), 'Mel de jataí'] },
  { name: '23-hospedagem-mapa', open: openStaysMap, expected: ['Buscar nesta área', 'Casa caiçara à beira-mar', 'Reservar'] },
  { name: '24-hospedagem-regiao', open: openRoute('/stays/h1'), expected: ['O que o lugar tem'.toUpperCase(), 'Entrada sem degraus', 'Região aproximada, num raio de 500 m'] },
  { name: '25-hospedagem-marcar-lugar', open: openStayPlace, expected: ['Região mostrada: raio de 500 m', 'Usar este lugar'] },
  { name: '26-hospedagem-busca', open: openStaySearch, expected: ['Quando você vem?', 'Qualquer data', 'O lugar precisa ter', 'Aceita animais', 'Ver hospedagens'] },
  { name: '27-hospedagem-salvas', open: openSavedStays, expected: ['Camping na mata', 'Salvas'] },
  { name: '28-hospedagem-avaliar', open: openStayReview, expected: ['Como foi?', 'Enviar avaliação'] },
  { name: '29-hospedagem-avaliacoes', open: openRoute('/stays/h2'), expected: ['Camping na mata', 'R$ 35 / noite a partir de 7 noites', 'Reserva automática só para: estadias de até 10 noites · pedidos com pelo menos 2 dias de antecedência. Os outros pedidos esperam a resposta de Seu Tião.', '4,7 · 3 avaliações', 'Dormi ouvindo o rio. Banheiro limpo e sombra o dia todo.'] },
  { name: '30-hospedagem-precos', open: openStayForm, expected: ['Preço por noite, 7 noites ou mais (opcional)', 'Preço por noite, 28 noites ou mais (opcional)'] },
  { name: '31-hospedagem-regras', open: openStayRules, expected: ['Até quantas noites (opcional)', 'Dias de antecedência (opcional)', 'Só para quem tem a identidade verificada'] },
  { name: '32-compra-coletiva', open: openRoute('/group-buys'), expected: ['Cesta de hortaliças da semana', 'Toda semana', 'A cada 4 semanas'] },
  { name: '33-compra-coletiva-repete', open: openAndReveal('/group-buys/g1', /Quando esta rodada fechar/), expected: ['A compra se repete?', 'Tomate · 3', 'Quando esta rodada fechar, a próxima abre com as mesmas condições. Quem entrou decide de novo se participa.'] },
  { name: '34-trocas-feiras', setup: mockTradeFairs, open: openRoute('/trades'), expected: ['Próximas feiras de trocas'.toUpperCase(), 'Feira de trocas da praça', 'Marcar uma feira de trocas', 'Mel de jataí'] },
  { name: '35-feira-de-trocas', setup: mockTradeFairs, open: openRoute('/events/f1?territoryId=t1'), expected: ['Feira de trocas da praça', 'O que você vai levar', 'leva: Mel de jataí e mudas de pitanga'] },
  { name: '36-compra-coletiva-votar', open: openAndReveal('/group-buys/g2', /2 pessoas votaram/), expected: ['O que vem na próxima rodada?', 'Mel de jataí · 2', '2 pessoas votaram.'] },
  { name: '37-compra-coletiva-perguntar', open: openNextItemsForm, expected: ['Um item por linha (de 2 a 10)', 'Tirar a votação'] },
  { name: '38-compra-coletiva-retirada', open: openAndReveal('/group-buys/g3', 'Pedir para um vizinho trazer'), expected: ['Fechada', 'Retirada: Barracão da associação, sábado das 9h às 12h', 'Pedir para um vizinho trazer'] },
  { name: '39-compra-coletiva-entrega', open: openGroupBuyDelivery, expected: ['Nova entrega', 'Passe o local da retirada só a quem aceitar levar.'] },
  { name: '40-caixa-comum', setup: mockWallet, open: openRoute('/wallet/fund'), expected: ['Na caixa agora', 'Apoio para Seu Tião', 'Sua contribuição', 'Apoiar alguém'] },
  { name: '41-caixa-comum-por', setup: mockWallet, open: openFundContribution, expected: ['Quanto você quer pôr na caixa?', 'Na lista aparece só o valor, sem o seu nome.'] },
  { name: '42-caixa-comum-apoiar', setup: mockWallet, open: openRoute('/wallet/fund/allocate'), expected: ['Quem vai receber o apoio?', 'Dona Marta'] },
  { name: '43-regras-da-moeda', setup: mockWallet, open: openRoute('/wallet/rules'), expected: ['Teto de créditos por mês', 'Ana Ribeiro', 'Atalhos do Enviar: de 20, 50 para 20, 50, 80, 120'] },
  { name: '47-convite', open: openRoute('/join?territoryId=t2'), expected: ['Você recebeu um convite', 'Entrar em Boiçucanga', 'Agora não'] },
  { name: '48-busca-lugar', open: openRoute('/search?q=mirante'), expected: ['Mirante da Prainha', 'Lugar'] },
  { name: '50-produtores', setup: mockProducers, open: openRoute('/producers'), expected: ['Horta da Dona Lúcia', 'R$ 38,00 / cesta', 'Mel de jataí', 'Nada à venda agora'] },
  { name: '51-loja-produzo-aqui', open: openMyStoreMark, expected: ['Produzo aqui', 'A loja aparece em Produtores do território'] },
  { name: '52-compra-coletiva-produto', open: openRoute('/group-buys/g2'), expected: ['Mel de jataí direto do meliponário', 'De Meliponário do Seu Tião'] },
  { name: '53-entrega-onde-esta', setup: mockDeliveries, open: openRoute('/deliveries/e1'), expected: ['Onde está Caio Prado'.toUpperCase(), 'Última posição: agora'] },
  { name: '54-entrega-mostrar-onde-estou', setup: mockDeliveries, open: openRoute('/deliveries/e2'), expected: ['Mostrar onde estou', 'Só Dona Marta vê, com esta tela aberta. Desligar apaga.'] },
  { name: '56-loja-numeros', open: openStoreNumbers, expected: ['Este mês'.toUpperCase(), 'Vendas pagas', 'Mês passado: 12'] },
  { name: '57-hospedagem-numeros', open: openRoute('/stays?tab=hosting'), expected: ['Este mês'.toUpperCase(), 'Noites ocupadas', 'Pedidos esperando sua resposta'] },
  { name: '58-oferta-com-horarios', open: openRoute('/demands/d7'), expected: ['Aula de violão para iniciantes', 'segunda-feira, das 09:00 às 12:00', 'quinta-feira, das 14:00 às 18:00'] },
  { name: '59-oferta-mudar-horarios', open: openScheduleEditor, expected: ['Quando você atende? (opcional)', 'Adicionar horário', 'Salvar horários'] },
];

async function enterTerritory({ context, page, baseURL, setup }) {
  await grantOnboardingGeolocation(context, baseURL);
  await mockTileServer(context);
  await mockShellFeedBff(page);
  await mockProjects(page);
  await mockDemands(page);
  await mockStays(page);
  await mockGroupBuys(page);
  await setup?.(page);
  await seedAuthenticatedSession(page);
  await waitForFeed(page);
}

test('o reconhecimento de erro pega os estados de erro do app e não os textos comuns', () => {
  for (const text of ['Não foi possível carregar conexões.', 'Erro ao carregar.', 'Tentar de novo', 'Sessão expirada. Faça login novamente.']) {
    expect(text).toMatch(ERROR_TEXT);
  }
  for (const text of ['Nenhuma conversa ainda.', 'Terreno na beira do rio', 'Confirme residência para votar e ver tudo.']) {
    expect(text).not.toMatch(ERROR_TEXT);
  }
});

test('tela com estado de erro não vira print', async ({ context, page, baseURL }) => {
  test.setTimeout(60000);
  await enterTerritory({ context, page, baseURL });
  await page.route('**/events/territory-events**', (route) => route.fulfill({ status: 500, body: '{}' }));

  await openRoute('/events')(page);
  await expect(page.locator('body')).toContainText('Tentar de novo', { timeout: 15000 });
  await expect(printJourney(page, { name: 'tela-com-erro', expected: ['Eventos'] })).rejects.toThrow(/Tentar de novo/);
});

// Com aviso oficial em vigor: as três telas dizem o mesmo.
for (const { name, open, expected } of [
  { name: '44-feed-aviso-oficial', open: () => {}, expected: ['Aviso de onda de calor', 'Grande perigo', 'Ver completo'] },
  { name: '45-alertas', open: openRoute('/alerts'), expected: ['Oficiais', 'Aviso de onda de calor', 'Defesa Civil 199'] },
  { name: '46-territorio-com-alerta', open: tapLabel('Território'), expected: ['Aviso de onda de calor', 'Mata ciliar do rio'] },
]) {
  test(`print ${name}`, async ({ context, page, baseURL }) => {
    test.setTimeout(60000);
    await enterTerritory({ context, page, baseURL });
    await mockOfficialAlerts(page);
    await page.reload({ waitUntil: 'networkidle' });
    await activateFlutterSemantics(page);
    await open(page);
    await printJourney(page, { name, expected });
  });
}

// Primeira semana: convites no lugar dos três zeros.
test('print 49-perfil-chegada', async ({ context, page, baseURL }) => {
  test.setTimeout(60000);
  await enterTerritory({ context, page, baseURL });
  const json = (body) => ({ status: 200, contentType: 'application/json; charset=utf-8', body: JSON.stringify(body) });
  await page.route('**/me/profile', (route) =>
    route.request().method() === 'GET'
      ? route.fulfill(json({ id: 'user-1', displayName: 'Téo Lima', interests: [], createdAtUtc: new Date().toISOString() }))
      : route.fallback());
  await page.route('**/me/profile/stats', (route) => route.fulfill(json({ postsCount: 0, connectionsCount: 0, interestsCount: 0 })));
  await page.route('**/me/interests', (route) => (route.request().method() === 'GET' ? route.fulfill(json([])) : route.fallback()));
  await page.reload({ waitUntil: 'networkidle' });
  await activateFlutterSemantics(page);
  await tapLabel('Perfil')(page);
  await printJourney(page, { name: '49-perfil-chegada', expected: ['Dizer oi', 'Escolher interesses', 'Contar de um lugar querido'] });
});

// A foto da conversa só abre com o login: a BFF simulada recusa quem não o manda.
test('print 55-chat-com-foto', async ({ context, page, baseURL }) => {
  test.setTimeout(60000);
  await enterTerritory({ context, page, baseURL, setup: mockChatWithPrivatePhoto });
  const photo = page.waitForResponse((response) => response.url().endsWith(PRIVATE_PHOTO_PATH));
  await openRoute('/chat/ch1')(page);
  expect((await photo).status()).toBe(200);
  await printJourney(page, { name: '55-chat-com-foto', expected: ['Olha como ficou o costão'] });
});

test('print 01-login', async ({ page }) => {
  await page.goto('/', { waitUntil: 'networkidle' });
  await activateFlutterSemantics(page);
  await printJourney(page, { name: '01-login', expected: ['Entrar com Google', 'Entrar com e-mail'] });
});

for (const { name, setup, open, expected } of SIGNED_IN_JOURNEYS) {
  test(`print ${name}`, async ({ context, page, baseURL }) => {
    test.setTimeout(60000);
    await enterTerritory({ context, page, baseURL, setup });
    await open(page);
    await printJourney(page, { name, expected });
  });
}
