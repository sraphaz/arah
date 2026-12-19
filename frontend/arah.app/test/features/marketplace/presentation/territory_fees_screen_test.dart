import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/marketplace/data/models/market_fees.dart';
import 'package:arah_app/features/marketplace/data/repositories/market_fees_repository.dart';
import 'package:arah_app/features/marketplace/presentation/providers/market_fees_provider.dart';
import 'package:arah_app/features/marketplace/presentation/screens/territory_fees_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeRepo extends MarketFeesRepository {
  _FakeRepo() : super(client: BffClient(config: const AppConfig(bffBaseUrl: 'http://test')));

  final calls = <String>[];

  @override
  Future<MarketFees> updateRates(String territoryId, {double? productPercent, double? servicePercent}) async {
    calls.add('rates $productPercent $servicePercent');
    return const MarketFees();
  }

  @override
  Future<MarketFees> updateSplit(String territoryId,
      {required double implementer, required double territoryFund, required double platform}) async {
    calls.add('split $implementer $territoryFund $platform');
    return const MarketFees();
  }
}

Widget _app(MarketFees fees, _FakeRepo repo) => ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        marketFeesProvider.overrideWith((ref, id) async => fees),
        marketFeesRepositoryProvider.overrideWithValue(repo),
      ],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: const TerritoryFeesScreen(),
      ),
    );

const _fees = MarketFees(
  fees: [MarketFee(itemType: 'PRODUCT', isPercentage: true, percent: 8)],
  implementerPercent: 40,
  territoryFundPercent: 30,
  platformPercent: 30,
  canEdit: true,
);

void main() {
  testWidgets('curadoria muda a divisão; soma diferente de 100 não salva', (tester) async {
    // Tela alta: o formulário inteiro fica construído (a lista é preguiçosa).
    tester.view.physicalSize = const Size(800, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(_fees, repo));
    await tester.pumpAndSettle();

    final fund = find.widgetWithText(TextField, '30').first;
    await tester.enterText(fund, '35');
    await tester.pumpAndSettle();
    expect(find.text('Soma: 105% (precisa dar 100%)'), findsOneWidget);
    await tester.tap(find.text('Salvar'));
    await tester.pumpAndSettle();
    expect(repo.calls, isEmpty);

    await tester.enterText(find.widgetWithText(TextField, '40'), '35');
    await tester.pumpAndSettle();
    await tester.tap(find.text('Salvar'));
    await tester.pumpAndSettle();
    expect(repo.calls, ['split 35.0 35.0 30.0', 'rates 8.0 null']);
  });

  testWidgets('mudar só a taxa não reenvia a divisão', (tester) async {
    tester.view.physicalSize = const Size(800, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(_fees, repo));
    await tester.pumpAndSettle();

    await tester.enterText(find.widgetWithText(TextField, '8'), '7');
    await tester.pumpAndSettle();
    await tester.tap(find.text('Salvar'));
    await tester.pumpAndSettle();
    expect(repo.calls, ['rates 7.0 null']);
  });

  testWidgets('quem não é da curadoria só lê', (tester) async {
    await tester.pumpWidget(_app(
      const MarketFees(
        fees: [MarketFee(itemType: 'PRODUCT', isPercentage: true, percent: 8)],
        implementerPercent: 40,
        territoryFundPercent: 30,
        platformPercent: 30,
      ),
      _FakeRepo(),
    ));
    await tester.pumpAndSettle();
    expect(find.text('Só a curadoria eleita muda a taxa e a divisão.'), findsOneWidget);
    expect(find.text('Salvar'), findsNothing);
  });
}
