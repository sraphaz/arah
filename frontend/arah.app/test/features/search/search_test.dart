import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/search/search_providers.dart';
import 'package:arah_app/features/search/search_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

Widget _app({List<SearchHit> hits = const [], List<String>? queries}) {
  final router = GoRouter(routes: [
    GoRoute(path: '/', builder: (_, __) => const SearchScreen()),
    GoRoute(path: '/:a', builder: (_, s) => Scaffold(body: Text('rota:${s.uri}'))),
    GoRoute(path: '/:a/:b', builder: (_, s) => Scaffold(body: Text('rota:${s.uri}'))),
  ]);
  return ProviderScope(
    overrides: [
      selectedTerritoryIdValueProvider.overrideWith((ref) => 't1'),
      territorySearchProvider.overrideWith((ref, key) async {
        queries?.add(key.query);
        return hits;
      }),
    ],
    child: MaterialApp.router(
      theme: AppTheme.dark,
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
      routerConfig: router,
    ),
  );
}

void main() {
  test('busca ignora acento e caixa e exige todas as palavras', () {
    expect(normalizeSearch('Mutirão AÇÃO'), 'mutirao acao');
    expect(matchesSearch('mutirao rio', ['Mutirão de plantio', 'Rio do Peixe']), isTrue);
    expect(matchesSearch('mutirao praia', ['Mutirão de plantio', 'Rio do Peixe']), isFalse);
  });

  testWidgets('sem texto, mostra o diretório de funções', (tester) async {
    tester.view.physicalSize = const Size(780, 3000);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app());
    await tester.pumpAndSettle();

    expect(find.text('Todas as funções'), findsOneWidget);
    expect(find.text('Projetos'), findsOneWidget);
    expect(find.text('Mercado'), findsOneWidget);
    expect(find.text('No território'), findsNothing);
  });

  testWidgets('“carona” acha a função de entregas e o pedido do território', (tester) async {
    tester.view.physicalSize = const Size(780, 3000);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    final queries = <String>[];
    await tester.pumpWidget(_app(
      queries: queries,
      hits: const [
        SearchHit(
          kind: SearchHitKind.need,
          id: 'd1',
          title: 'Carona para levar as mudas',
          author: 'Joana Prado',
          route: '/demands/d1',
        ),
      ],
    ));
    await tester.pumpAndSettle();

    await tester.enterText(find.byKey(const ValueKey('search-field')), 'carona');
    await tester.pump(const Duration(milliseconds: 350));
    await tester.pumpAndSettle();

    expect(queries.last, 'carona');
    expect(find.text('No território'), findsOneWidget);
    expect(find.text('Carona para levar as mudas'), findsOneWidget);
    expect(find.text('Pedido · Joana Prado'), findsOneWidget);
    expect(find.text('Entregas'), findsOneWidget);
    expect(find.text('Mercado'), findsNothing);

    await tester.tap(find.text('Carona para levar as mudas'));
    await tester.pumpAndSettle();
    expect(find.text('rota:/demands/d1'), findsOneWidget);
  });

  testWidgets('nada encontrado diz o que foi buscado', (tester) async {
    tester.view.physicalSize = const Size(780, 3000);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app());
    await tester.pumpAndSettle();

    await tester.enterText(find.byKey(const ValueKey('search-field')), 'xyzw');
    await tester.pump(const Duration(milliseconds: 350));
    await tester.pumpAndSettle();

    expect(find.byKey(const ValueKey('search-empty')), findsOneWidget);
    expect(find.text('Nada no território com “xyzw”.'), findsOneWidget);
    expect(find.text('Nenhuma função com esse nome.'), findsOneWidget);
  });
}
