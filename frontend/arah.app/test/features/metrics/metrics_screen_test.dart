import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/metrics/data/territory_metrics.dart';
import 'package:arah_app/features/metrics/presentation/metrics_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeRepo implements TerritoryMetricsRepository {
  _FakeRepo({this.error});

  final Object? error;
  DateTime? since;

  @override
  Future<TerritoryMetrics> load(String territoryId, {required DateTime since, DateTime? until}) async {
    this.since = since;
    if (error != null) throw error!;
    return TerritoryMetrics.fromJson({
      'totalMembers': 128,
      'newMembersLast30Days': 9,
      'totalPosts': 42,
      'totalEvents': 5,
      'totalSalesCount': 17,
      'totalSalesAmount': 845.5,
    });
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(TerritoryMetricsRepository repo, {String? territoryId = 't1'}) => ProviderScope(
      overrides: [
        territoryMetricsRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue(territoryId),
        currentTerritoryNameProvider.overrideWithValue('Camburi'),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: MetricsScreen(),
      ),
    );

void main() {
  testWidgets('mostra os números dos últimos 30 dias', (tester) async {
    final repo = _FakeRepo();
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.text('Últimos 30 dias em Camburi. Membros é o total de moradores; novos são quem entrou no período.'), findsOneWidget);
    expect(find.text('128'), findsOneWidget);
    expect(find.text('+9'), findsOneWidget);
    expect(find.text('42'), findsOneWidget);
    expect(find.text('5'), findsOneWidget);
    expect(find.textContaining(RegExp(r'^17 vendas · R\$\s845,50$')), findsOneWidget);
    final days = DateTime.now().toUtc().difference(repo.since!).inDays;
    expect(days, 30);
  });

  testWidgets('erro oferece tentar de novo', (tester) async {
    await tester.pumpWidget(_app(_FakeRepo(error: ApiException('x', statusCode: 500))));
    await tester.pumpAndSettle();
    expect(find.text('Tentar de novo'), findsOneWidget);
  });

  testWidgets('sem território pede para escolher', (tester) async {
    await tester.pumpWidget(_app(_FakeRepo(), territoryId: null));
    await tester.pumpAndSettle();
    expect(find.text('Escolha um território para ver o feed da região'), findsOneWidget);
  });
}
