import 'package:arah_app/core/geo/geo_location_provider.dart';
import 'package:arah_app/core/network/api_exception.dart';
import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/founding/data/territory_founding.dart';
import 'package:arah_app/features/founding/presentation/founding_banner.dart';
import 'package:arah_app/features/founding/presentation/founding_journey_screen.dart';
import 'package:arah_app/features/founding/presentation/founding_providers.dart';
import 'package:arah_app/features/membership/data/models/membership_info.dart';
import 'package:arah_app/features/membership/presentation/providers/membership_provider.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';

class _FakeMembershipNotifier extends MembershipNotifier {
  _FakeMembershipNotifier(super.ref) {
    state = MembershipState(membership: MembershipInfo(id: 'm1', userId: 'me', territoryId: 't1', role: 'VISITOR'));
  }

  @override
  Future<void> refresh() async {}
}

class _FakeGeo extends GeoLocationNotifier {
  _FakeGeo(this.position);

  final GeoPosition? position;

  @override
  Future<GeoPosition?> fetch() async => position;
}

class _FakeRepo implements TerritoryFoundingRepository {
  _FakeRepo(this.current, {this.failWith});

  TerritoryFounding current;
  final int? failWith;
  final calls = <String>[];

  @override
  Future<TerritoryFounding> status(String territoryId) async => current;

  @override
  Future<TerritoryFounding> found(String territoryId, {required double latitude, required double longitude}) async {
    calls.add('found:$territoryId:$latitude:$longitude');
    if (failWith != null) throw ApiException('HTTP $failWith', statusCode: failWith);
    return current = const TerritoryFounding(
      territoryId: 't1', phase: 'Founding', residentCount: 1, residentGoal: 10, isFounder: true, foundingDays: 90);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

const _open = TerritoryFounding(territoryId: 't1', phase: 'Open', canFound: true, residentGoal: 10, foundingDays: 90);

Widget _app(_FakeRepo repo, Widget home, {GeoPosition? position = const GeoPosition(latitude: -23.0, longitude: -44.9)}) =>
    ProviderScope(
      overrides: [
        territoryFoundingRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        currentTerritoryNameProvider.overrideWithValue('Cunha'),
        membershipProvider.overrideWith((ref) => _FakeMembershipNotifier(ref)),
        geoLocationStateProvider.overrideWith((ref) => _FakeGeo(position)),
      ],
      child: MaterialApp.router(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        routerConfig: GoRouter(routes: [
          GoRoute(path: '/', builder: (_, __) => home),
          GoRoute(path: '/founding', builder: (_, __) => const FoundingJourneyScreen()),
          GoRoute(path: '/home', builder: (_, __) => const Text('início')),
          GoRoute(path: '/moderation', builder: (_, __) => const Text('gestão')),
        ]),
      ),
    );

void main() {
  testWidgets('território sem fundadora convida a fundar e abre a jornada', (tester) async {
    final repo = _FakeRepo(_open);
    await tester.pumpWidget(_app(repo, const Scaffold(body: FoundingBanner(founding: _open))));
    await tester.pumpAndSettle();

    expect(find.text('Ninguém fundou Cunha ainda'), findsOneWidget);
    expect(find.text('Mora aqui? Seja a primeira pessoa.'), findsOneWidget);
    await tester.tap(find.text('Ninguém fundou Cunha ainda'));
    await tester.pumpAndSettle();
    expect(find.text('Seja a primeira pessoa de Cunha'), findsOneWidget);
    expect(find.textContaining('10 moradores ou por 90 dias'), findsOneWidget);
  });

  testWidgets('fundar com a localização dá as boas-vindas', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo(_open);
    await tester.pumpWidget(_app(repo, const FoundingJourneyScreen()));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    expect(find.text('Confirme que você está aqui'), findsOneWidget);
    await tester.tap(find.text('Usar minha localização'));
    await tester.pumpAndSettle();

    expect(repo.calls, ['found:t1:-23.0:-44.9']);
    expect(find.text('Você fundou Cunha!'), findsOneWidget);
    expect(find.text('Copiar convite para vizinhos'), findsOneWidget);
  });

  Future<void> tryToFound(WidgetTester tester) async {
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Usar minha localização'));
    await tester.pumpAndSettle();
  }

  testWidgets('fora do território, explica o motivo', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(_app(_FakeRepo(_open, failWith: 400), const FoundingJourneyScreen()));
    await tryToFound(tester);
    expect(find.textContaining('Sua localização está fora de Cunha'), findsOneWidget);
  });

  testWidgets('sem localização, pede para ativar', (tester) async {
    tester.view.physicalSize = const Size(1080, 2400);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    final repo = _FakeRepo(_open);
    await tester.pumpWidget(_app(repo, const FoundingJourneyScreen(), position: null));
    await tryToFound(tester);
    expect(find.textContaining('Não conseguimos sua localização'), findsOneWidget);
    expect(repo.calls, isEmpty);
  });

  testWidgets('quem fundou vê o progresso e o prazo; os outros, "em formação"', (tester) async {
    final founder = TerritoryFounding(
      territoryId: 't1', phase: 'Founding', residentCount: 3, residentGoal: 10, isFounder: true,
      endsAt: DateTime.utc(2027, 3, 4), founderName: 'Ana');
    await tester.pumpWidget(_app(_FakeRepo(founder), Scaffold(body: FoundingBanner(founding: founder))));
    await tester.pumpAndSettle();
    expect(find.text('Você fundou Cunha'), findsOneWidget);
    expect(find.textContaining('3 de 10 moradores'), findsOneWidget);

    const member = TerritoryFounding(territoryId: 't1', phase: 'Founding', residentCount: 3, residentGoal: 10, founderName: 'Ana');
    await tester.pumpWidget(_app(_FakeRepo(member), const Scaffold(body: FoundingBanner(founding: member))));
    await tester.pumpAndSettle();
    expect(find.text('Cunha em formação'), findsOneWidget);
    expect(find.textContaining('fundado por Ana'), findsOneWidget);
    expect(FoundingBanner.shows(const TerritoryFounding(territoryId: 't1')), isFalse);
  });
}
