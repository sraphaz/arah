// Carteira territorial e caixa comum (FASE22): dados fictícios, vistos por quem é da curadoria.
const daysAgo = (days) => new Date(Date.now() - days * 24 * 60 * 60 * 1000).toISOString();

const currency = { name: 'Aratá', symbol: 'A̧' };

const WALLET = {
  territoryId: 't1',
  currency,
  balance: 180,
  inCirculation: 2400,
  creditedThisMonth: 350,
  monthlyCreditCap: 5000,
  canCredit: true,
  topUpAvailable: false,
  limits: { maxTransfer: 10000, maxCredit: 500, transferPresets: [20, 50, 80, 120], creditPresets: [10, 30, 50, 100] },
};

const FUND = { territoryId: 't1', currency, balance: 310, canAllocate: true, maxContribution: 10000 };

const FUND_ENTRIES = [
  { id: 'f4', amount: -120, mine: false, recipientName: 'Seu Tião', curatorName: 'Ana Ribeiro', purpose: 'Conserto do telhado depois da chuva', createdAtUtc: daysAgo(1) },
  { id: 'f3', amount: 50, mine: true, createdAtUtc: daysAgo(3) },
  { id: 'f2', amount: 80, mine: false, createdAtUtc: daysAgo(6) },
  { id: 'f1', amount: 300, mine: false, createdAtUtc: daysAgo(9) },
];

const RECIPIENTS = [
  { userId: 'user-marta', displayName: 'Dona Marta', isResident: true },
  { userId: 'user-tiao', displayName: 'Seu Tião', isResident: true },
  { userId: 'user-lia', displayName: 'Lia Moura', isResident: false },
];

const RULES_HISTORY = [
  { id: 'r2', curatorName: 'Ana Ribeiro', changedAtUtc: '2026-12-12T15:00:00Z', changes: [{ rule: 'MonthlyCreditCap', from: '3000', to: '5000' }] },
  { id: 'r1', curatorName: 'Dona Marta', changedAtUtc: '2026-11-20T15:00:00Z', changes: [
    { rule: 'MaxCredit', from: '300', to: '500' },
    { rule: 'TransferPresets', from: '20,50', to: '20,50,80,120' },
  ] },
];

const RESPONSES = {
  '': WALLET,
  entries: { items: [], hasMore: false },
  recipients: RECIPIENTS,
  'settings/history': { items: RULES_HISTORY, hasMore: false },
  fund: FUND,
  'fund/entries': { items: FUND_ENTRIES, hasMore: false },
};

async function mockWallet(page) {
  await page.route('**/api/v2/journeys/community-wallet**', (route) => {
    const path = new URL(route.request().url()).pathname.split('/community-wallet')[1].replace(/^\/|\/$/g, '');
    const body = RESPONSES[path];
    return route.fulfill({
      status: body ? 200 : 404,
      contentType: 'application/json; charset=utf-8',
      body: JSON.stringify(body ?? {}),
    });
  });
}

module.exports = { mockWallet };
