import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/insights/data/territory_insights.dart';
import 'package:arah_app/features/insights/presentation/territory_insights_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

class _FakeInsights extends Fake implements InsightsRepository {
  _FakeInsights(this.view);

  final TerritoryInsights view;

  @override
  Future<TerritoryInsights> get(String territoryId) async => view;
}

void main() {
  testWidgets('Visão do território: sugestão com evidência e ação; fonte indisponível aparece como —', (tester) async {
    tester.view.physicalSize = const Size(1200, 4200);
    tester.view.devicePixelRatio = 1.5;
    addTearDown(tester.view.reset);
    final view = TerritoryInsights.fromJson({
      'generatedAtUtc': DateTime.now().toUtc().toIso8601String(),
      'dimensions': [
        {
          'key': 'economy',
          'indicators': [
            {'key': 'open_needs', 'value': 6, 'capped': false},
          ],
        },
        {
          'key': 'nature',
          'indicators': [
            {'key': 'natural_assets', 'value': null, 'capped': false},
            {'key': 'active_alerts', 'value': 200, 'capped': true},
          ],
        },
      ],
      'insights': [
        {
          'rule': 'similar-needs',
          'dimension': 'economy',
          'confidence': 'medium',
          'limitation': 'text_similarity',
          'facts': {'keyword': 'muda', 'count': '3'},
          'evidence': [
            {'kind': 'Demand', 'id': 'd1', 'title': 'Preciso de mudas nativas'},
          ],
          'action': 'create_group_buy',
          'actionTarget': null,
        },
      ],
    });
    final router = GoRouter(initialLocation: '/insights', routes: [
      GoRoute(path: '/insights', builder: (_, __) => const TerritoryInsightsScreen()),
      GoRoute(path: '/group-buys', builder: (_, __) => const Scaffold(body: Text('compras coletivas'))),
      GoRoute(path: '/demands/:id', builder: (_, s) => Scaffold(body: Text('pedido ${s.pathParameters['id']}'))),
    ]);
    await tester.pumpWidget(ProviderScope(
      overrides: [
        insightsRepositoryProvider.overrideWithValue(_FakeInsights(view)),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
      ],
      child: MaterialApp.router(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        routerConfig: router,
      ),
    ));
    await tester.pumpAndSettle();

    expect(find.text('3 pedidos parecidos: "muda"'), findsOneWidget);
    expect(find.text('Preciso de mudas nativas'), findsOneWidget);
    expect(find.textContaining('Limitação: compara palavras'), findsOneWidget);
    expect(find.text('6'), findsOneWidget);
    expect(find.text('—'), findsOneWidget);
    expect(find.text('200+'), findsOneWidget);

    await tester.tap(find.text('Preciso de mudas nativas'));
    await tester.pumpAndSettle();
    expect(find.text('pedido d1'), findsOneWidget);
    router.pop();
    await tester.pumpAndSettle();

    await tester.tap(find.text('Organizar uma compra coletiva'));
    await tester.pumpAndSettle();
    expect(find.text('compras coletivas'), findsOneWidget);
  });
}
