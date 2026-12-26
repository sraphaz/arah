import 'package:arah_app/core/design_system.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/territories/data/repositories/territories_repository.dart';
import 'package:arah_app/features/territories/presentation/providers/territories_list_provider.dart';
import 'package:arah_app/features/territories/presentation/screens/join_territory_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _FakeTerritories implements TerritoriesRepository {
  final entered = <String>[];

  @override
  Future<void> enterTerritory(String territoryId) async => entered.add(territoryId);

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(_FakeTerritories repo, {String? selected, TerritoryDetail? detail}) {
  final router = GoRouter(
    initialLocation: '/join',
    routes: [
      GoRoute(path: '/join', builder: (_, __) => const JoinTerritoryScreen(territoryId: 't1', to: '/projects/p1')),
      GoRoute(path: '/home', builder: (_, __) => const Text('rota:home')),
      GoRoute(path: '/projects/:id', builder: (_, state) => Text('rota:projeto ${state.pathParameters['id']}')),
    ],
  );
  return ProviderScope(
    overrides: [
      territoriesRepositoryProvider.overrideWithValue(repo),
      selectedTerritoryIdValueProvider.overrideWithValue(selected),
      territoryDetailProvider('t1').overrideWith((ref) async => detail),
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

const _cunha = TerritoryDetail(id: 't1', name: 'Cunha', latitude: -23, longitude: -44.9);

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();
  setUp(() => SharedPreferences.setMockInitialValues({}));

  testWidgets('AC-F67-8: entra no território e segue para o que mandaram', (tester) async {
    final repo = _FakeTerritories();
    await tester.pumpWidget(_app(repo, detail: _cunha));
    await tester.pumpAndSettle();
    expect(find.text('Você recebeu um convite'), findsOneWidget);

    await tester.tap(find.text('Entrar em Cunha'));
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();
    expect(repo.entered, ['t1']);
    expect(find.text('rota:projeto p1'), findsOneWidget);
  });

  testWidgets('quem já está no território passa direto', (tester) async {
    final repo = _FakeTerritories();
    await tester.pumpWidget(_app(repo, selected: 't1', detail: _cunha));
    await tester.pumpAndSettle();
    expect(repo.entered, isEmpty);
    expect(find.text('rota:projeto p1'), findsOneWidget);
  });

  testWidgets('território que não existe não deixa entrar', (tester) async {
    await tester.pumpWidget(_app(_FakeTerritories()));
    await tester.pumpAndSettle();
    expect(find.byKey(const Key('join-invalid')), findsOneWidget);
    expect(find.byKey(const Key('join-enter')), findsNothing);
  });
}
