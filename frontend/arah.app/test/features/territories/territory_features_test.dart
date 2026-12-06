import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/territories/data/territory_features_repository.dart';
import 'package:arah_app/features/territories/presentation/screens/territory_features_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _Client implements BffClient {
  final puts = <Map<String, dynamic>?>[];
  List<String> enabled = ['CHATENABLED'];

  @override
  Future<BffResponse> get(String journey, String pathAndQuery,
      {String? sessionIdOverride, Map<String, dynamic>? queryParameters}) async {
    expect('$journey/$pathAndQuery', 'territories/t1/features');
    return BffResponse(statusCode: 200, data: {'territoryId': 't1', 'enabledFlags': enabled});
  }

  @override
  Future<BffResponse> put(String journey, String pathAndQuery,
      {Map<String, dynamic>? body, String? sessionIdOverride}) async {
    puts.add(body);
    enabled = (body!['enabledFlags'] as List).map((e) => e.toString().toUpperCase()).toList();
    return BffResponse(statusCode: 200, data: {'territoryId': 't1', 'enabledFlags': enabled});
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

void main() {
  test('repositório lê e grava a lista inteira de recursos', () async {
    final client = _Client();
    final repo = TerritoryFeaturesRepository(client: client);

    expect(await repo.load('t1'), {'CHATENABLED'});
    final saved = await repo.save('t1', {'CHATENABLED', 'MARKETPLACEENABLED'});

    expect(saved, {'CHATENABLED', 'MARKETPLACEENABLED'});
    expect(client.puts.single, {'enabledFlags': ['CHATENABLED', 'MARKETPLACEENABLED']});
  });

  testWidgets('ligar o mercado grava o recurso junto com os que já estavam ligados', (tester) async {
    final client = _Client();
    await tester.pumpWidget(ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWith((ref) => 't1'),
        territoryFeaturesRepositoryProvider.overrideWithValue(TerritoryFeaturesRepository(client: client)),
      ],
      child: const MaterialApp(
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        locale: Locale('pt'),
        home: TerritoryFeaturesScreen(),
      ),
    ));
    await tester.pumpAndSettle();

    final marketplace = find.byKey(const ValueKey('feature-MARKETPLACEENABLED'));
    expect(tester.widget<Switch>(marketplace).value, isFalse);
    expect(tester.widget<Switch>(find.byKey(const ValueKey('feature-CHATENABLED'))).value, isTrue);

    await tester.tap(marketplace);
    await tester.pumpAndSettle();

    expect(client.puts.single!['enabledFlags'], ['CHATENABLED', 'MARKETPLACEENABLED']);
    expect(tester.widget<Switch>(marketplace).value, isTrue);
  });
}
