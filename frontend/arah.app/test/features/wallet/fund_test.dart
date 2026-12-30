import 'package:arah_app/core/design_system.dart';
import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/core/widgets/arah_journey_shell.dart';
import 'package:arah_app/features/notifications/data/models/notification_item.dart';
import 'package:arah_app/features/wallet/data/community_fund.dart';
import 'package:arah_app/features/wallet/data/wallet.dart';
import 'package:arah_app/features/wallet/presentation/fund_allocate_journey.dart';
import 'package:arah_app/features/wallet/presentation/fund_screen.dart';
import 'package:arah_app/features/wallet/presentation/wallet_providers.dart';
import 'package:arah_app/features/wallet/presentation/wallet_widgets.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

class _FakeWallet implements WalletRepository {
  _FakeWallet(this.balance);

  final int balance;

  @override
  Future<WalletSummary> summary(String territoryId) async => WalletSummary(
        territoryId: territoryId,
        currencySymbol: 'Ç',
        balance: balance,
        limits: const WalletLimits(transferPresets: [20, 50, 80], creditPresets: [10, 100]),
      );

  @override
  Future<List<WalletRecipient>> recipients(String territoryId, {String? query}) async =>
      const [WalletRecipient(userId: 'u2', displayName: 'Dona Marta', isResident: true)];

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _FakeFund implements CommunityFundRepository {
  _FakeFund({this.fund = const CommunityFund(), this.items = const [], this.failure});

  final CommunityFund fund;
  final List<FundEntry> items;
  final ApiException? failure;
  final calls = <String>[];
  final keys = <String>[];

  @override
  Future<CommunityFund> get(String territoryId) async => fund;

  @override
  Future<WalletPage<FundEntry>> entries(String territoryId, {int page = 1}) async => WalletPage(items: items);

  @override
  Future<void> contribute({required String territoryId, required int amount, required String idempotencyKey}) async {
    calls.add('contribute:$territoryId:$amount');
    keys.add(idempotencyKey);
    if (failure != null) throw failure!;
  }

  @override
  Future<void> allocate({
    required String territoryId,
    required String toUserId,
    required int amount,
    required String purpose,
    required String idempotencyKey,
  }) async {
    calls.add('allocate:$toUserId:$amount:$purpose');
    if (failure != null) throw failure!;
  }
}

Future<void> _open(WidgetTester tester, _FakeFund fund, Widget home, {int balance = 60}) async {
  tester.view.physicalSize = const Size(1080, 2600);
  tester.view.devicePixelRatio = 1;
  addTearDown(tester.view.reset);
  await tester.pumpWidget(ProviderScope(
    overrides: [
      walletRepositoryProvider.overrideWithValue(_FakeWallet(balance)),
      communityFundRepositoryProvider.overrideWithValue(fund),
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
    ],
    child: MaterialApp.router(
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      routerConfig: GoRouter(routes: [
        GoRoute(path: '/', builder: (_, __) => home),
        GoRoute(path: '/wallet/fund', builder: (_, __) => const Text('caixa')),
        GoRoute(path: '/wallet/fund/allocate', builder: (_, __) => const Text('apoiar')),
      ]),
    ),
  ));
  await tester.pumpAndSettle();
}

ArahButton _button(WidgetTester tester, String label) => tester.widget<ArahButton>(find.widgetWithText(ArahButton, label));

void main() {
  test('a caixa e os movimentos vêm da API', () {
    final fund = CommunityFund.fromJson({
      'currency': {'name': 'Concha', 'symbol': 'Ç'},
      'balance': 40,
      'canAllocate': true,
      'maxContribution': 90,
    })!;
    expect((fund.currencySymbol, fund.balance, fund.canAllocate, fund.maxContribution), ('Ç', 40, true, 90));
    expect(FundEntry.fromJson({'id': 'a', 'amount': 60, 'mine': true})!.isContribution, isTrue);
    expect(FundEntry.fromJson({'id': 'b', 'amount': -20, 'recipientName': 'Bruno'})!.isContribution, isFalse);
    expect(FundEntry.fromJson({'amount': 1}), isNull);
  });

  test('o aviso de apoio abre a caixa comum', () {
    final notice = NotificationItem(id: 'n', kind: 'wallet.fund', title: '', createdAtUtc: DateTime.utc(2026, 12, 30));
    expect(notice.route, '/wallet/fund');
  });

  testWidgets('todos veem quanto há e os movimentos; a contribuição não diz de quem é', (tester) async {
    await _open(
      tester,
      _FakeFund(
        fund: const CommunityFund(currencySymbol: 'Ç', balance: 40, maxContribution: 90),
        items: const [
          FundEntry(id: 'c', amount: -20, recipientName: 'Bruno', curatorName: 'Curadora Ana', purpose: 'Conserto do telhado'),
          FundEntry(id: 'b', amount: 10),
          FundEntry(id: 'a', amount: 50, mine: true),
        ],
      ),
      const FundScreen(),
    );

    expect(find.text('Ç 40'), findsOneWidget);
    expect(find.text('Seu saldo: Ç 60'), findsOneWidget);
    expect(find.text('Apoio para Bruno'), findsOneWidget);
    expect(find.text('Conserto do telhado · liberado por Curadora Ana'), findsOneWidget);
    expect(find.text('Contribuição'), findsOneWidget);
    expect(find.text('Sua contribuição'), findsOneWidget);
    expect(find.text('Apoiar alguém'), findsNothing);
  });

  testWidgets('ponho na caixa até o que tenho', (tester) async {
    final fund = _FakeFund(fund: const CommunityFund(currencySymbol: 'Ç', maxContribution: 90));
    await _open(tester, fund, const FundScreen());
    expect(find.text('Nada na caixa ainda'), findsOneWidget);

    await tester.tap(find.text('Pôr na caixa'));
    await tester.pumpAndSettle();
    expect(find.text('Na lista aparece só o valor, sem o seu nome.'), findsOneWidget);
    expect(find.text('Outro valor (até Ç 60)'), findsOneWidget);
    expect(find.text('Ç 80'), findsNothing);
    await tester.tap(find.text('Ç 50'));
    await tester.pumpAndSettle();
    await tester.tap(find.widgetWithText(ArahButton, 'Pôr na caixa').last);
    await tester.pumpAndSettle();

    expect(fund.calls, ['contribute:t1:50']);
    expect(find.byType(FundContributeSheet), findsNothing);
    expect(find.text('Você pôs Ç 50 na caixa comum'), findsOneWidget);
  });

  testWidgets('sem resposta, só dá para repetir o mesmo valor, com a mesma chave', (tester) async {
    final fund = _FakeFund(fund: const CommunityFund(currencySymbol: 'Ç', maxContribution: 90), failure: ApiException('tempo esgotado'));
    await _open(tester, fund, const FundScreen());
    await tester.tap(find.text('Pôr na caixa'));
    await tester.pumpAndSettle();
    final confirm = find.widgetWithText(ArahButton, 'Pôr na caixa').last;
    await tester.tap(confirm);
    await tester.pumpAndSettle();
    expect(find.textContaining('nada é lançado duas vezes'), findsWidgets);

    await tester.tap(find.text('Ç 50'));
    await tester.pumpAndSettle();
    await tester.tap(confirm);
    await tester.pumpAndSettle();

    expect(fund.calls, ['contribute:t1:20', 'contribute:t1:20']);
    expect(fund.keys.toSet(), hasLength(1));
    expect(find.byType(FundContributeSheet), findsOneWidget);
  });

  testWidgets('se a API recusou, dá para mudar o valor', (tester) async {
    final fund = _FakeFund(fund: const CommunityFund(currencySymbol: 'Ç', maxContribution: 90), failure: ApiException('HTTP 409', statusCode: 409));
    await _open(tester, fund, const FundScreen());
    await tester.tap(find.text('Pôr na caixa'));
    await tester.pumpAndSettle();
    final confirm = find.widgetWithText(ArahButton, 'Pôr na caixa').last;
    await tester.tap(confirm);
    await tester.pumpAndSettle();
    expect(find.text('Saldo insuficiente.'), findsWidgets);

    await tester.tap(find.text('Ç 50'));
    await tester.pumpAndSettle();
    await tester.tap(confirm);
    await tester.pumpAndSettle();
    expect(fund.calls, ['contribute:t1:20', 'contribute:t1:50']);
  });

  testWidgets('sem saldo não dá para pôr; com a caixa vazia a curadoria não apoia', (tester) async {
    await _open(tester, _FakeFund(fund: const CommunityFund(canAllocate: true)), const FundScreen(), balance: 0);
    expect(_button(tester, 'Pôr na caixa').onPressed, isNull);
    expect(_button(tester, 'Apoiar alguém').onPressed, isNull);
  });

  testWidgets('a curadoria apoia alguém até o que há na caixa, dizendo para quê', (tester) async {
    final fund = _FakeFund(fund: const CommunityFund(currencySymbol: 'Ç', balance: 40, canAllocate: true));
    await _open(tester, fund, const FundAllocateJourney());

    await tester.tap(find.text('Dona Marta'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    expect(find.text('Na caixa: Ç 40'), findsOneWidget);
    expect(find.text('Ç 100'), findsNothing);
    await tester.enterText(find.widgetWithText(TextField, 'Para quê'), 'Conserto do telhado');
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    expect(find.textContaining('Todos os membros veem este apoio'), findsOneWidget);
    await tester.tap(find.text('Confirmar apoio'));
    await tester.pumpAndSettle();

    expect(fund.calls, ['allocate:u2:10:Conserto do telhado']);
  });

  test('só a recusa da API garante que nada foi lançado', () {
    expect(isWalletWriteUnconfirmed(ApiException('sem rede')), isTrue);
    expect(isWalletWriteUnconfirmed(ApiException('HTTP 503', statusCode: 503)), isTrue);
    expect(isWalletWriteUnconfirmed(StateError('resposta inesperada')), isTrue);
    expect(isWalletWriteUnconfirmed(ApiException('HTTP 409', statusCode: 409)), isFalse);
  });

  testWidgets('sem resposta, a curadoria não volta para mudar o apoio', (tester) async {
    final fund = _FakeFund(fund: const CommunityFund(currencySymbol: 'Ç', balance: 40, canAllocate: true), failure: ApiException('tempo esgotado'));
    await _open(tester, fund, const FundAllocateJourney());
    await tester.tap(find.text('Dona Marta'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    await tester.enterText(find.widgetWithText(TextField, 'Para quê'), 'Conserto do telhado');
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    expect(tester.widget<ArahJourneyShell>(find.byType(ArahJourneyShell)).onBack, isNotNull);
    await tester.tap(find.text('Confirmar apoio'));
    await tester.pumpAndSettle();
    expect(tester.widget<ArahJourneyShell>(find.byType(ArahJourneyShell)).onBack, isNull);
  });

  testWidgets('na carteira, a caixa comum não aparece como envio a alguém', (tester) async {
    await _open(
      tester,
      _FakeFund(),
      const Scaffold(body: Column(children: [
        WalletEntryTile(entry: WalletEntry(id: 'a', kind: 'FundContribution', amount: -20), symbol: 'Ç'),
        WalletEntryTile(entry: WalletEntry(id: 'b', kind: 'FundAllocation', amount: 30, counterpartyName: 'Ana', note: 'Telhado'), symbol: 'Ç'),
      ])),
    );
    expect(find.text('Posto na caixa comum'), findsOneWidget);
    expect(find.text('Apoio da caixa comum'), findsOneWidget);
    expect(find.text('liberado por Ana · Telhado'), findsOneWidget);
  });
}
