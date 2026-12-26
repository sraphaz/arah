import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/home/presentation/widgets/create_intent_sheet.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

Widget _app({required VoidCallback onShare}) {
  Widget dest(GoRouterState state) => Scaffold(body: Text('rota:${state.uri}'));
  final router = GoRouter(routes: [
    GoRoute(
      path: '/',
      builder: (context, _) => Scaffold(
        body: Builder(
          builder: (context) => TextButton(
            onPressed: () => showCreateIntentSheet(context, onShare: onShare, territoryId: 't1'),
            child: const Text('abrir'),
          ),
        ),
      ),
    ),
    for (final path in ['/demands', '/events', '/events/new', '/projects', '/governance/new', '/trades', '/add-product-journey', '/alerts', '/group-buys'])
      GoRoute(path: path, builder: (_, state) => dest(state)),
  ]);
  return ProviderScope(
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
  // Cada intenção abre o formulário dela: rota de formulário ou a folha de
  // pedido/oferta/troca já no modo certo (sem passar pela lista).
  const cases = <(CreateIntent, String)>[
    (CreateIntent.offer, 'Nova oferta'),
    (CreateIntent.ask, 'Novo pedido'),
    (CreateIntent.event, 'rota:/events/new?territoryId=t1'),
    (CreateIntent.project, 'rota:/projects?create=1'),
    (CreateIntent.proposal, 'rota:/governance/new'),
    (CreateIntent.trade, 'Nova troca'),
    (CreateIntent.sell, 'rota:/add-product-journey'),
    (CreateIntent.groupBuy, 'rota:/group-buys?create=1'),
    (CreateIntent.warn, 'rota:/alerts?create=1'),
  ];

  for (final (intent, expected) in cases) {
    testWidgets('Criar → ${intent.name} abre $expected', (tester) async {
      tester.view.physicalSize = const Size(780, 1688);
      tester.view.devicePixelRatio = 2;
      addTearDown(tester.view.reset);

      await tester.pumpWidget(_app(onShare: () {}));
      await tester.tap(find.text('abrir'));
      await tester.pumpAndSettle();
      await tester.tap(find.byKey(ValueKey('create-intent-${intent.name}')));
      await tester.pumpAndSettle();

      expect(find.text(expected), findsOneWidget);
      expect(find.text('O que você quer fazer?'), findsNothing);
    });
  }

  testWidgets('Criar → Compartilhar chama o compositor e fecha a folha', (tester) async {
    tester.view.physicalSize = const Size(780, 1688);
    tester.view.devicePixelRatio = 2;
    addTearDown(tester.view.reset);
    var shared = 0;
    await tester.pumpWidget(_app(onShare: () => shared++));
    await tester.tap(find.text('abrir'));
    await tester.pumpAndSettle();
    await tester.tap(find.byKey(const ValueKey('create-intent-share')));
    await tester.pumpAndSettle();

    expect(shared, 1);
    expect(find.text('O que você quer fazer?'), findsNothing);
  });
}
