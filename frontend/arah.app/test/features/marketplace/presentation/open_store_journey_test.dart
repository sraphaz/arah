import 'package:arah_app/core/config/app_config.dart';
import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/map/data/models/map_pin.dart';
import 'package:arah_app/features/map/data/models/map_place_details.dart';
import 'package:arah_app/features/map/presentation/providers/map_pins_provider.dart';
import 'package:arah_app/features/marketplace/data/models/market_fees.dart';
import 'package:arah_app/features/marketplace/data/place_claims.dart';
import 'package:arah_app/features/marketplace/presentation/providers/market_fees_provider.dart';
import 'package:arah_app/features/marketplace/presentation/screens/open_store_journey_screen.dart';
import 'package:arah_app/features/marketplace/presentation/screens/place_claims_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _FakeClaims extends PlaceClaimsRepository {
  _FakeClaims() : super(client: BffClient(config: const AppConfig(bffBaseUrl: 'http://test')));

  final decisions = <(String, bool)>[];

  @override
  Future<void> decide(String territoryId, String claimId, {required bool approve}) async =>
      decisions.add((claimId, approve));
}

Widget _app(Widget home, List<Override> overrides) => ProviderScope(
      overrides: [selectedTerritoryIdValueProvider.overrideWithValue('t1'), ...overrides],
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: home,
      ),
    );

void main() {
  testWidgets('abrir loja a partir de um lugar do mapa: preenche e revisa', (tester) async {
    await tester.pumpWidget(_app(const OpenStoreJourneyScreen(), [
      mapPinsProvider.overrideWith((ref, q) async => const [
            MapPin(pinType: 'entity', latitude: 0, longitude: 0, title: 'Padaria do Largo (demo)', entityId: 'p1'),
            MapPin(pinType: 'entity', latitude: 0, longitude: 0, title: 'Mercearia Boa Vista (demo)', entityId: 'p2'),
          ]),
      mapPlaceDetailsProvider.overrideWith((ref, key) async => const MapPlaceDetails(phone: '(19) 0000-0000')),
      marketFeesProvider.overrideWith((ref, id) async =>
          const MarketFees(fees: [MarketFee(itemType: 'PRODUCT', isPercentage: true, percent: 8)])),
    ]));
    await tester.pumpAndSettle();

    expect(find.text('Por onde começar?'), findsOneWidget);
    await tester.tap(find.text('Meu comércio já está no mapa'));
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField).first, 'padaria');
    await tester.pumpAndSettle();
    expect(find.text('Mercearia Boa Vista (demo)'), findsNothing);
    await tester.tap(find.text('Padaria do Largo (demo)'));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    expect(find.text('Sua loja'), findsOneWidget);
    expect(find.text('Padaria do Largo (demo)'), findsOneWidget);
    expect(find.text('(19) 0000-0000'), findsOneWidget);

    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    expect(find.text('Como você quer receber?'), findsOneWidget);
    expect(find.text('Sem mensalidade: 8% de cada venda confirmada pelo app, descontado no repasse.'), findsOneWidget);
    await tester.tap(find.text('Receber pelo app'));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    expect(find.text('Tudo certo?'), findsOneWidget);
    expect(find.text('Lugar no mapa: Padaria do Largo (demo) (a curadoria confirma)'), findsOneWidget);
    expect(find.text('Abrir minha loja'), findsWidgets);
  });

  testWidgets('do zero: sem nome não continua', (tester) async {
    await tester.pumpWidget(_app(const OpenStoreJourneyScreen(), []));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    expect(find.text('Sua loja'), findsOneWidget);
    await tester.tap(find.text('Continuar'));
    await tester.pumpAndSettle();
    expect(find.text('Sua loja'), findsOneWidget);
  });

  testWidgets('curadoria confirma o dono do lugar', (tester) async {
    final repo = _FakeClaims();
    await tester.pumpWidget(_app(const PlaceClaimsScreen(), [
      placeClaimsRepositoryProvider.overrideWithValue(repo),
      pendingPlaceClaimsProvider.overrideWith((ref, id) async => [
            PlaceClaim(
              id: 'c1',
              mapEntityId: 'p1',
              placeName: 'Padaria do Largo (demo)',
              storeName: 'Pães da Ana (demo)',
              claimantName: 'Ana',
              status: 'PENDING',
              createdAt: DateTime.now().toUtc(),
            ),
          ]),
    ]));
    await tester.pumpAndSettle();

    expect(find.text('Pães da Ana (demo) · pedido de Ana'), findsOneWidget);
    await tester.tap(find.text('Confirmar'));
    await tester.pumpAndSettle();
    expect(repo.decisions, [('c1', true)]);
    expect(find.text('Nenhum pedido esperando.'), findsOneWidget);
  });

  test('PlaceClaim lê a resposta da API', () {
    final c = PlaceClaim.fromJson({
      'id': 'c1',
      'mapEntityId': 'p1',
      'placeName': 'Padaria',
      'storeName': 'Pães',
      'claimantName': 'Ana',
      'status': 'Approved',
      'createdAtUtc': '2026-12-19T10:00:00Z',
    })!;
    expect(c.isApproved, isTrue);
    expect(PlaceClaim.fromJson({'id': ''}), isNull);
  });
}
