import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/territory_finance/data/territory_finance.dart';
import 'package:arah_app/features/territory_finance/presentation/territory_finance_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeRepo implements TerritoryFinanceRepository {
  _FakeRepo(this._team);

  FinanceTeam? _team;
  final appointed = <String>[];

  @override
  Future<FinanceTeam?> team(String territoryId) async => _team;

  @override
  Future<FinanceOverview> overview(String territoryId, {int? days}) async => FinanceOverview.fromJson({
        'days': days ?? 30,
        'currency': 'BRL',
        'salesCount': 4,
        'grossAmount': 400,
        'feeAmount': 40,
        'lines': [
          {'recipient': 'territory_fund', 'amount': 12},
          {'recipient': 'platform', 'amount': 12},
        ],
        'balance': {'revenueCents': 4000, 'expensesCents': 0, 'netCents': 4000, 'currency': 'BRL'},
        'canManageTeam': _team?.canManageTeam ?? false,
      });

  @override
  Future<List<FinanceCandidate>> candidates(String territoryId, String query) async =>
      const [FinanceCandidate('u2', 'Bruno Lima')];

  @override
  Future<FinanceTeam> appoint(String territoryId, String userId) async {
    appointed.add(userId);
    return _team!;
  }

  @override
  Future<FinanceTeam> remove(String territoryId, String userId) async => _team!;

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(TerritoryFinanceRepository repo) => ProviderScope(
      overrides: [
        territoryFinanceRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: TerritoryFinanceScreen(),
      ),
    );

FinanceTeam _team({required bool manage, required bool view}) => FinanceTeam.fromJson({
      'managers': [
        {'userId': 'u1', 'displayName': 'Ana Souza', 'sinceUtc': '2026-11-01T12:00:00Z', 'isMe': view},
      ],
      'maxManagers': 3,
      'canManageTeam': manage,
      'canViewFinance': view,
    });

void main() {
  testWidgets('a gestão vê os números e pode sair', (tester) async {
    tester.view.physicalSize = const Size(1200, 3000);
    tester.view.devicePixelRatio = 1.5;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app(_FakeRepo(_team(manage: false, view: true))));
    await tester.pumpAndSettle();

    expect(find.text('4'), findsOneWidget);
    expect(find.text('Fundo do território'), findsOneWidget);
    expect(find.text('Ana Souza (Você)'), findsOneWidget);
    expect(find.text('Sair da gestão'), findsOneWidget);
    expect(find.text('Nomear morador'), findsNothing);
  });

  testWidgets('a curadoria nomeia sem ver os números', (tester) async {
    tester.view.physicalSize = const Size(1200, 3000);
    tester.view.devicePixelRatio = 1.5;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo(_team(manage: true, view: false));
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.text('Vendas pagas'), findsNothing);
    await tester.tap(find.text('Nomear morador'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Bruno Lima'));
    await tester.pumpAndSettle();

    expect(repo.appointed, ['u2']);
  });

  testWidgets('quem não é curadoria nem gestão vê só o aviso', (tester) async {
    await tester.pumpWidget(_app(_FakeRepo(null)));
    await tester.pumpAndSettle();

    expect(find.text('Só a curadoria vê a gestão; os números ficam com quem ela nomear.'), findsOneWidget);
  });
}
