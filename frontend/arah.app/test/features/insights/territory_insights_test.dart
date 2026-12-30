import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/insights/data/territory_insights.dart';
import 'package:arah_app/features/insights/presentation/territory_insights_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

class _FakeInsights extends Fake implements InsightsRepository {
  _FakeInsights(this.view, {this.rulesView});

  final TerritoryInsights view;
  final InsightRules? rulesView;
  final calls = <String>[];

  @override
  Future<TerritoryInsights> get(String territoryId) async => view;

  @override
  Future<void> dismiss(String territoryId, String key) async => calls.add('dismiss:$key');

  @override
  Future<InsightRules> rules(String territoryId) async => rulesView ?? (throw UnimplementedError());

  @override
  Future<void> setRule(String territoryId, String rule, {required bool enabled}) async => calls.add('rule:$rule:$enabled');
}

void main() {
  testWidgets('AC-F67-17: mostra a mudança desde o mês passado, sem julgar', (tester) async {
    tester.view.physicalSize = const Size(1200, 4200);
    tester.view.devicePixelRatio = 1.5;
    addTearDown(tester.view.reset);
    Widget app(Map<String, dynamic> indicator) => ProviderScope(
          key: UniqueKey(),
          overrides: [
            selectedTerritoryIdValueProvider.overrideWithValue('t1'),
            insightsRepositoryProvider.overrideWithValue(_FakeInsights(TerritoryInsights.fromJson({
              'generatedAtUtc': DateTime.now().toUtc().toIso8601String(),
              'measuringSince': '2026-12-01',
              'dimensions': [
                {'key': 'community', 'indicators': [indicator]},
              ],
              'insights': const [],
            }))),
          ],
          child: const MaterialApp(
            locale: Locale('pt'),
            localizationsDelegates: AppLocalizations.localizationsDelegates,
            supportedLocales: AppLocalizations.supportedLocales,
            home: TerritoryInsightsScreen(),
          ),
        );
    await tester.pumpWidget(app({'key': 'active_projects', 'value': 5, 'previous': 3}));
    await tester.pumpAndSettle();
    expect(find.text('↑ 2 desde o mês passado'), findsOneWidget);
    expect(find.byKey(const ValueKey('insights-measuring-since')), findsNothing);

    await tester.pumpWidget(app({'key': 'active_projects', 'value': 5}));
    await tester.pumpAndSettle();
    expect(find.textContaining('Medindo desde dezembro de 2026'), findsOneWidget);
  });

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

  testWidgets('Onda 3: necessidade do projeto que combina com oferta, "Não mostrar" e regras da curadoria', (tester) async {
    tester.view.physicalSize = const Size(1200, 4200);
    tester.view.devicePixelRatio = 1.5;
    addTearDown(tester.view.reset);
    final view = TerritoryInsights.fromJson({
      'generatedAtUtc': DateTime.now().toUtc().toIso8601String(),
      'dimensions': const [],
      'insights': [
        {
          'rule': 'project-need-meets-offer',
          'dimension': 'community',
          'confidence': 'medium',
          'limitation': 'text_similarity',
          'facts': {'project': 'Horta da escola', 'need': 'Enxadas para a horta', 'offer': 'Empresto enxadas'},
          'evidence': [
            {'kind': 'Project', 'id': 'p1', 'title': 'Horta da escola'},
            {'kind': 'Demand', 'id': 'd9', 'title': 'Empresto enxadas'},
          ],
          'action': 'connect_offer',
          'actionTarget': {'kind': 'Project', 'id': 'p1', 'title': 'Horta da escola'},
          'key': 'project-need-meets-offer:abc',
        },
      ],
    });
    final repo = _FakeInsights(view, rulesView: const InsightRules(rules: {'similar-needs': true, 'project-need-meets-offer': true}, canEdit: true));
    final router = GoRouter(initialLocation: '/insights', routes: [
      GoRoute(path: '/insights', builder: (_, __) => const TerritoryInsightsScreen()),
    ]);
    await tester.pumpWidget(ProviderScope(
      overrides: [
        insightsRepositoryProvider.overrideWithValue(repo),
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

    expect(find.text('"Enxadas para a horta" pode vir de: Empresto enxadas'), findsOneWidget);
    expect(find.text('Ver o projeto'), findsOneWidget);
    expect(find.text('Regras de sugestão'), findsOneWidget);

    await tester.tap(find.text('Não mostrar'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('dismiss:project-need-meets-offer:abc'));

    await tester.tap(find.text('Pedidos parecidos'));
    await tester.pumpAndSettle();
    expect(repo.calls, contains('rule:similar-needs:false'));
  });
}
