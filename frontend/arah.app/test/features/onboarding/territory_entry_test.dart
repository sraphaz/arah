import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/geo/geo_location_provider.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/onboarding/data/models/onboarding_models.dart';
import 'package:arah_app/features/onboarding/data/repositories/onboarding_repository.dart';
import 'package:arah_app/features/onboarding/presentation/providers/onboarding_providers.dart';
import 'package:arah_app/features/onboarding/presentation/screens/onboarding_screen.dart';
import 'package:arah_app/features/territories/data/repositories/territories_repository.dart';
import 'package:arah_app/features/territories/presentation/providers/territories_list_provider.dart';
import 'package:arah_app/features/territories/presentation/widgets/territory_selector.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:go_router/go_router.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _Geo extends GeoLocationNotifier {
  _Geo(this._position);

  final GeoPosition? _position;

  @override
  Future<GeoPosition?> fetch() async {
    if (_position != null) state = _position;
    return _position;
  }
}

class _Repo extends OnboardingRepository {
  _Repo({this.location})
      : super(client: BffClient(config: const AppConfig(bffBaseUrl: 'http://test')));

  final TerritoryLocation? location;
  final completed = <String>[];
  final provisioned = <String>[];

  @override
  Future<TerritoryLocation> locate({required double latitude, required double longitude}) async => location!;

  @override
  Future<List<TerritoryPlace>> searchPlaces(String query) async => const [
        TerritoryPlace(territoryId: 'camburi', name: 'Camburi', city: 'São Sebastião', state: 'SP', isNeighborhood: true),
        TerritoryPlace(name: 'Cambuí', city: 'Cambuí', state: 'MG', ibgeCode: 3110301),
      ];

  @override
  Future<String> territoryIdFor(TerritoryPlace place) async {
    if (place.existsOnArah) return place.territoryId!;
    provisioned.add(place.name);
    return 'novo-cambui';
  }

  @override
  Future<CompleteOnboardingResult> completeOnboarding(String selectedTerritoryId) async {
    completed.add(selectedTerritoryId);
    return CompleteOnboardingResult.fromJson({
      'territory': {'id': selectedTerritoryId, 'name': 'x'},
    });
  }
}

TerritoryLocation _location({required int people}) => TerritoryLocation(
      territoryId: 'juquehy',
      name: 'Juquehy',
      city: 'São Sebastião',
      state: 'SP',
      isNeighborhood: true,
      created: people == 0,
      peopleCount: people,
      residentCount: 0,
    );

Future<void> _pump(WidgetTester tester, {required _Repo repo, GeoPosition? position}) async {
  SharedPreferences.setMockInitialValues({});
  final router = GoRouter(routes: [
    GoRoute(path: '/', builder: (_, __) => const OnboardingScreen()),
    GoRoute(path: '/home', builder: (_, __) => const Scaffold(body: Text('FEED'))),
    GoRoute(path: '/login', builder: (_, __) => const Scaffold(body: Text('LOGIN'))),
  ]);
  await tester.pumpWidget(ProviderScope(
    overrides: [
      geoLocationStateProvider.overrideWith((ref) => _Geo(position)),
      onboardingRepositoryProvider.overrideWithValue(repo),
    ],
    child: MaterialApp.router(
      routerConfig: router,
      locale: const Locale('pt'),
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      supportedLocales: AppLocalizations.supportedLocales,
    ),
  ));
  await tester.pumpAndSettle();
}

const _here = GeoPosition(latitude: -23.78, longitude: -45.71);

void main() {
  selectorTests();

  testWidgets('com gente no bairro, entra direto no feed sem escolher nada', (tester) async {
    final repo = _Repo(location: _location(people: 3));
    await _pump(tester, repo: repo, position: _here);

    expect(repo.completed, ['juquehy']);
    expect(find.text('FEED'), findsOneWidget);
    final container = ProviderScope.containerOf(tester.element(find.text('FEED')));
    expect(container.read(selectedTerritoryIdValueProvider), 'juquehy');
  });

  testWidgets('primeira pessoa vê que é a primeira e entra com um toque', (tester) async {
    final repo = _Repo(location: _location(people: 0));
    await _pump(tester, repo: repo, position: _here);

    expect(find.text('Você é a primeira pessoa do Arah em Juquehy'), findsOneWidget);
    expect(find.textContaining('Ninguém se cadastrou como morador'), findsOneWidget);
    expect(repo.completed, isEmpty);

    await tester.tap(find.text('Entrar em Juquehy'));
    await tester.pumpAndSettle();
    expect(repo.completed, ['juquehy']);
    expect(find.text('FEED'), findsOneWidget);
  });

  testWidgets('sem localização, busca pelo nome e entra numa cidade nova', (tester) async {
    final repo = _Repo();
    await _pump(tester, repo: repo);

    expect(find.text('Onde você está?'), findsOneWidget);
    expect(find.textContaining('Não conseguimos sua localização'), findsOneWidget);
    expect(find.text('Desenhar território'), findsNothing);

    await tester.enterText(find.byKey(const ValueKey('entry-search')), 'Camb');
    await tester.pump(const Duration(milliseconds: 400));
    await tester.pumpAndSettle();

    expect(find.text('Camburi'), findsOneWidget);
    expect(find.text('Bairro de São Sebastião · SP'), findsOneWidget);
    expect(find.textContaining('Ainda não está no Arah'), findsOneWidget);

    await tester.tap(find.text('Cambuí'));
    await tester.pumpAndSettle();
    expect(repo.provisioned, ['Cambuí']);
    expect(repo.completed, ['novo-cambui']);
    expect(find.text('FEED'), findsOneWidget);
  });

  testWidgets('não é aqui: da tela de boas-vindas vai para a busca', (tester) async {
    final repo = _Repo(location: _location(people: 0));
    await _pump(tester, repo: repo, position: _here);

    await tester.tap(find.text('Não é aqui? Buscar outro lugar'));
    await tester.pumpAndSettle();
    expect(find.text('Busque seu bairro ou sua cidade pelo nome.'), findsOneWidget);
    expect(repo.completed, isEmpty);
  });
}

class _Territories extends TerritoriesRepository {
  _Territories() : super(client: BffClient(config: const AppConfig(bffBaseUrl: 'http://test')));

  final entered = <String>[];

  @override
  Future<void> enterTerritory(String territoryId) async => entered.add(territoryId);
}

void selectorTests() {
  testWidgets('troca de território: busca uma cidade nova e entra nela', (tester) async {
    SharedPreferences.setMockInitialValues({});
    final repo = _Repo();
    final territories = _Territories();
    await tester.pumpWidget(ProviderScope(
      overrides: [
        geoLocationStateProvider.overrideWith((ref) => _Geo(null)),
        onboardingRepositoryProvider.overrideWithValue(repo),
        territoriesRepositoryProvider.overrideWithValue(territories),
        territoriesListProvider.overrideWith((ref) async => const []),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(body: TerritorySelector()),
      ),
    ));
    await tester.pumpAndSettle();

    await tester.enterText(find.byType(TextField), 'Camb');
    await tester.pump(const Duration(milliseconds: 450));
    await tester.pumpAndSettle();
    expect(find.text('Camburi'), findsOneWidget);

    await tester.tap(find.text('Cambuí'));
    await tester.pumpAndSettle();
    expect(repo.provisioned, ['Cambuí']);
    expect(territories.entered, ['novo-cambui']);
    final container = ProviderScope.containerOf(tester.element(find.byType(TerritorySelector)));
    expect(container.read(selectedTerritoryIdValueProvider), 'novo-cambui');
  });
}
