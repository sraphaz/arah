import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:arah_app/features/wallet/data/wallet.dart';
import 'package:arah_app/features/wallet/presentation/wallet_credits_screen.dart';
import 'package:arah_app/features/wallet/presentation/wallet_providers.dart';
import 'package:arah_app/features/wallet/presentation/wallet_rules_screen.dart';
import 'package:arah_app/features/wallet/presentation/wallet_screen.dart';
import 'package:arah_app/features/wallet/presentation/wallet_send_journey.dart';
import 'package:arah_app/features/wallet/presentation/wallet_settings_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

class _FakeRepo implements WalletRepository {
  _FakeRepo({required this.summaryValue, this.creditList = const [], this.revisions = const []});

  WalletSummary summaryValue;
  final List<WalletCredit> creditList;
  final List<CurrencyRulesRevision> revisions;

  /// O histórico falha enquanto isto for verdadeiro.
  bool historyFails = false;
  final calls = <String>[];

  @override
  Future<WalletSummary> summary(String territoryId) async {
    calls.add('summary:$territoryId');
    return summaryValue;
  }

  @override
  Future<WalletPage<WalletEntry>> entries(String territoryId, {int page = 1}) async => const WalletPage(items: [
        WalletEntry(id: 'e1', kind: 'Credit', amount: 200, counterpartyName: 'Curadora Ana', note: 'Mutirão'),
      ]);

  @override
  Future<WalletPage<WalletCredit>> credits(String territoryId, {int page = 1}) async => WalletPage(items: creditList);

  @override
  Future<WalletPage<CurrencyRulesRevision>> rulesHistory(String territoryId, {int page = 1}) async =>
      historyFails ? throw ApiException('HTTP 503', statusCode: 503) : WalletPage(items: revisions);

  @override
  Future<List<WalletRecipient>> recipients(String territoryId, {String? query}) async =>
      const [WalletRecipient(userId: 'u2', displayName: 'Dona Marta', isResident: true)];

  @override
  Future<WalletEntry> transfer({
    required String territoryId,
    required String toUserId,
    required int amount,
    String? note,
    required String idempotencyKey,
  }) async {
    calls.add('transfer:$territoryId:$toUserId:$amount');
    return WalletEntry(id: 'x', kind: 'Transfer', amount: -amount);
  }

  @override
  Future<WalletSettings> settings(String territoryId) async => WalletSettings(
        territoryId: territoryId,
        currencyName: summaryValue.currencyName,
        currencySymbol: summaryValue.currencySymbol,
        monthlyCreditCap: summaryValue.monthlyCreditCap,
        limits: summaryValue.limits,
      );

  @override
  Future<WalletSettings> updateSettings({
    required String territoryId,
    required String currencyName,
    required String currencySymbol,
    required int monthlyCreditCap,
    required int maxTransfer,
    required int maxCredit,
    required List<int> transferPresets,
    required List<int> creditPresets,
  }) async {
    calls.add('settings:$currencyName:$currencySymbol:$monthlyCreditCap:$maxTransfer:$maxCredit:${transferPresets.join('/')}');
    return settings(territoryId);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(_FakeRepo repo, Widget home) => ProviderScope(
      overrides: [
        walletRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        currentTerritoryNameProvider.overrideWithValue('Camburi'),
      ],
      child: MaterialApp.router(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        routerConfig: GoRouter(routes: [
          GoRoute(path: '/', builder: (_, __) => home),
          GoRoute(path: '/wallet', builder: (_, __) => const Text('carteira')),
          GoRoute(path: '/wallet/rules', builder: (_, __) => const Text('regras')),
          GoRoute(path: '/wallet/settings', builder: (_, __) => const Text('ajustes')),
          GoRoute(path: '/wallet/credits/give', builder: (_, __) => const Text('dar crédito')),
        ]),
      ),
    );

void _tall(WidgetTester tester) {
  tester.view.physicalSize = const Size(1080, 2600);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
}

void main() {
  test('o resumo lê nome, símbolo, limites e atalhos do território', () {
    final summary = WalletSummary.fromJson({
      'territoryId': 't1',
      'currency': {'name': 'Concha', 'symbol': 'Ç'},
      'balance': 120,
      'monthlyCreditCap': 100,
      'creditedThisMonth': 60,
      'limits': {'maxTransfer': 40, 'maxCredit': 60, 'transferPresets': [10, 40], 'creditPresets': [60]},
    })!;
    expect(summary.currencyName, 'Concha');
    expect(summary.limits.maxTransfer, 40);
    expect(summary.limits.transferPresets, [10, 40]);
    expect(summary.creditLeftThisMonth, 40);
    expect(parseWalletPresets('50, 20;20 abc 0'), [20, 50]);
  });

  test('avisos da carteira abrem a carteira ou a lista de créditos', () {
    final at = DateTime.utc(2026, 12, 4);
    expect(NotificationItem(id: 'n', kind: 'wallet.received', title: '', createdAtUtc: at).route, '/wallet');
    expect(NotificationItem(id: 'n', kind: 'wallet.credited', title: '', createdAtUtc: at).route, '/wallet/credits');
  });

  testWidgets('a carteira mostra o saldo com o símbolo do território', (tester) async {
    _tall(tester);
    final repo = _FakeRepo(
      summaryValue: const WalletSummary(territoryId: 't1', currencyName: 'Concha', currencySymbol: 'Ç', balance: 200, canCredit: true, monthlyCreditCap: 500),
    );
    await tester.pumpWidget(_app(repo, const WalletScreen()));
    await tester.pumpAndSettle();

    expect(find.text('Ç 200'), findsWidgets);
    expect(find.text('Concha de Camburi'), findsOneWidget);
    expect(find.text('Dar créditos comunitários'), findsOneWidget);
    expect(find.text('Crédito comunitário'), findsOneWidget);
  });

  testWidgets('o envio usa os atalhos e o máximo do território', (tester) async {
    _tall(tester);
    final repo = _FakeRepo(
      summaryValue: const WalletSummary(
        territoryId: 't1',
        currencySymbol: 'Ç',
        balance: 500,
        limits: WalletLimits(maxTransfer: 40, transferPresets: [10, 40]),
      ),
    );
    await tester.pumpWidget(_app(repo, const WalletSendJourney()));
    await tester.pumpAndSettle();

    expect(find.text('Ç 10'), findsOneWidget);
    expect(find.text('Outro valor (até Ç 40)'), findsOneWidget);
    await tester.tap(find.text('Ç 10'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Dona Marta'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Confirmar envio'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('transfer:t1:u2:10'));
  });

  testWidgets('créditos: lista pública e, para a curadoria, dar crédito e ajustes', (tester) async {
    _tall(tester);
    final repo = _FakeRepo(
      summaryValue: const WalletSummary(territoryId: 't1', canCredit: true, monthlyCreditCap: 500, creditedThisMonth: 100),
      creditList: const [WalletCredit(id: 'c1', amount: 50, recipientName: 'Dona Marta', curatorName: 'Ana', reason: 'Mutirão do costão')],
    );
    await tester.pumpWidget(_app(repo, const WalletCreditsScreen()));
    await tester.pumpAndSettle();

    expect(find.text('Dona Marta'), findsOneWidget);
    expect(find.textContaining('Mutirão do costão'), findsOneWidget);
    await tester.tap(find.text('Dar crédito'));
    await tester.pumpAndSettle();
    expect(find.text('dar crédito'), findsOneWidget);
  });

  testWidgets('qualquer membro vê as regras da moeda e o que já mudou', (tester) async {
    _tall(tester);
    final revision = CurrencyRulesRevision.fromJson({
      'id': 'r1',
      'curatorName': 'Curadora Ana',
      'changedAtUtc': '2026-12-20T15:00:00Z',
      'changes': [
        {'rule': 'MonthlyCreditCap', 'from': '1000', 'to': '1500'},
        {'rule': 'CreditPresets', 'from': '10,30', 'to': ''},
        {'rule': 'CurrencyName', 'from': 'Aratá', 'to': 'Concha'},
        {'rule': 'RegraDoFuturo', 'from': '1', 'to': '2'},
      ],
    })!;
    final repo = _FakeRepo(
      summaryValue: const WalletSummary(territoryId: 't1', currencySymbol: 'Ç', monthlyCreditCap: 1500, limits: WalletLimits(maxTransfer: 40, maxCredit: 60)),
      revisions: [revision],
    );
    await tester.pumpWidget(_app(repo, const WalletRulesScreen()));
    await tester.pumpAndSettle();

    expect(find.text('Ç 1.500'), findsOneWidget);
    expect(find.text('Ç 40'), findsOneWidget);
    expect(find.text('Ç 60'), findsOneWidget);
    expect(find.text('Curadora Ana'), findsOneWidget);
    expect(find.textContaining('de dez. de 2026'), findsOneWidget);
    expect(find.text('Teto de créditos por mês: de Ç 1.000 para Ç 1.500'), findsOneWidget);
    expect(find.text('Atalhos do Dar crédito: de 10, 30 para nenhum'), findsOneWidget);
    expect(find.text('Nome: de Aratá para Concha'), findsOneWidget);
    expect(find.textContaining('de 1 para 2'), findsNothing);
  });

  testWidgets('se o histórico falha, a tela não diz que nada mudou, e dá para tentar de novo', (tester) async {
    _tall(tester);
    final repo = _FakeRepo(
      summaryValue: const WalletSummary(territoryId: 't1'),
      revisions: const [CurrencyRulesRevision(id: 'r1', curatorName: 'Curadora Ana', changes: [])],
    )..historyFails = true;
    await tester.pumpWidget(_app(repo, const WalletRulesScreen()));
    await tester.pumpAndSettle();
    expect(find.text('Nenhuma mudança registrada'), findsNothing);

    repo.historyFails = false;
    await tester.tap(find.text('Tentar de novo'));
    await tester.pumpAndSettle();
    expect(find.text('Curadora Ana'), findsOneWidget);
    expect(find.text('Tentar de novo'), findsNothing);

    // Atualizar e falhar: o que já estava na tela fica, com o aviso.
    repo.historyFails = true;
    ProviderScope.containerOf(tester.element(find.byType(WalletRulesScreen))).read(rulesHistoryProvider('t1').notifier).refresh();
    await tester.pumpAndSettle();
    expect(find.text('Curadora Ana'), findsOneWidget);
    expect(find.text('Tentar de novo'), findsOneWidget);
  });

  testWidgets('a lista de créditos leva às regras da moeda, também para quem não é da curadoria', (tester) async {
    _tall(tester);
    await tester.pumpWidget(_app(_FakeRepo(summaryValue: const WalletSummary(territoryId: 't1')), const WalletCreditsScreen()));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Ver as regras da moeda'));
    await tester.pumpAndSettle();
    expect(find.text('regras'), findsOneWidget);
  });

  testWidgets('a curadoria ajusta a moeda do território', (tester) async {
    _tall(tester);
    final repo = _FakeRepo(summaryValue: const WalletSummary(territoryId: 't1', monthlyCreditCap: 5000));
    await tester.pumpWidget(_app(repo, const WalletSettingsScreen()));
    await tester.pumpAndSettle();

    expect(find.textContaining('valores padrão'), findsOneWidget);
    await tester.enterText(find.widgetWithText(TextField, 'Nome'), 'Concha');
    await tester.enterText(find.widgetWithText(TextField, 'Símbolo'), 'Ç');
    await tester.enterText(find.widgetWithText(TextField, 'Máximo por envio'), '40');
    await tester.enterText(find.widgetWithText(TextField, 'Atalhos do Enviar'), '40, 10');
    await tester.tap(find.text('Salvar'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('settings:Concha:Ç:5000:40:500:10/40'));
  });

  testWidgets('o link de Receber envia no território do link, com a pessoa já escolhida', (tester) async {
    _tall(tester);
    final repo = _FakeRepo(summaryValue: const WalletSummary(territoryId: 't2', balance: 500));
    await tester.pumpWidget(_app(
      repo,
      const WalletSendJourney(territoryId: 't2', initialRecipient: WalletRecipient(userId: 'u9', displayName: 'Seu Tião')),
    ));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    expect(find.text('Seu Tião'), findsOneWidget);
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Confirmar envio'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('summary:t2'));
    expect(repo.calls, contains('transfer:t2:u9:50'));
  });
}
