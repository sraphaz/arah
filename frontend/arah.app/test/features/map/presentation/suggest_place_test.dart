import 'package:arah_app/features/map/data/models/map_pin.dart';
import 'package:arah_app/features/map/data/repositories/map_repository.dart';
import 'package:arah_app/features/map/presentation/providers/map_pins_provider.dart';
import 'package:arah_app/features/map/presentation/screens/map_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:latlong2/latlong.dart';

class _FakeMapRepository implements MapRepository {
  final calls = <Map<String, Object>>[];

  @override
  Future<MapPin> suggestPlace({
    required String territoryId,
    required String name,
    required String category,
    required double latitude,
    required double longitude,
  }) async {
    calls.add({
      'territoryId': territoryId,
      'name': name,
      'category': category,
      'latitude': latitude,
      'longitude': longitude,
    });
    return MapPin(
      pinType: 'entity',
      latitude: latitude,
      longitude: longitude,
      title: name,
      entityId: 'e1',
      status: 'Suggested',
    );
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

void main() {
  testWidgets('sugerir lugar envia nome, categoria e ponto tocado', (tester) async {
    final repo = _FakeMapRepository();
    MapPin? result;
    await tester.pumpWidget(
      ProviderScope(
        overrides: [mapRepositoryProvider.overrideWithValue(repo)],
        child: MaterialApp(
          locale: const Locale('pt'),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          home: Builder(
            builder: (context) => Scaffold(
              body: TextButton(
                onPressed: () async {
                  result = await showModalBottomSheet<MapPin>(
                    context: context,
                    isScrollControlled: true,
                    builder: (_) => const SuggestPlaceSheet(
                      territoryId: 't1',
                      point: LatLng(-23.5, -45.1),
                    ),
                  );
                },
                child: const Text('abrir'),
              ),
            ),
          ),
        ),
      ),
    );
    await tester.tap(find.text('abrir'));
    await tester.pumpAndSettle();

    expect(find.text('Sugerir lugar'), findsOneWidget);

    await tester.enterText(find.byType(TextField), '  Padaria da Praça ');
    await tester.tap(find.text('Espaço público'));
    await tester.pump();
    await tester.tap(find.text('Enviar sugestão'));
    await tester.pumpAndSettle();

    expect(repo.calls, hasLength(1));
    expect(repo.calls.single['territoryId'], 't1');
    expect(repo.calls.single['category'], 'espaço público');
    expect(repo.calls.single['latitude'], -23.5);
    expect(result?.entityId, 'e1');
    expect(find.text('Sugerir lugar'), findsNothing);
  });

  testWidgets('sem nome o envio fica desligado', (tester) async {
    final repo = _FakeMapRepository();
    await tester.pumpWidget(
      ProviderScope(
        overrides: [mapRepositoryProvider.overrideWithValue(repo)],
        child: const MaterialApp(
          locale: Locale('pt'),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          home: Scaffold(
            body: SuggestPlaceSheet(territoryId: 't1', point: LatLng(0, 0)),
          ),
        ),
      ),
    );
    await tester.tap(find.text('Enviar sugestão'));
    await tester.pump();
    expect(repo.calls, isEmpty);
  });

  test('todas as categorias têm rótulo', () async {
    final l10n = await AppLocalizations.delegate.load(const Locale('pt'));
    final labels = kPlaceCategories.map((c) => placeCategoryLabel(l10n, c)).toSet();
    expect(labels, hasLength(kPlaceCategories.length));
    expect(placeCategoryLabel(l10n, 'espaço natural'), 'Espaço natural');
    // Os valores são os aceitos pela API (MapEntityCategory.Allowed).
    expect(kPlaceCategories, ['estabelecimento', 'órgão do governo', 'espaço público', 'espaço natural']);
  });
}
