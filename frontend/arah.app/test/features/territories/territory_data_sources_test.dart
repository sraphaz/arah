import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/territories/data/territory_data_sources_repository.dart';
import 'package:arah_app/features/territories/presentation/screens/territory_data_sources_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

Map<String, dynamic> _source(String code, String kind, {bool enabled = true, bool available = false, bool canToggle = true}) => {
      'code': code,
      'name': 'Fonte $code',
      'description': 'O que a fonte $code traz.',
      'kind': kind,
      'license': 'ODbL',
      'attribution': '© OpenStreetMap contributors',
      'url': 'https://example.org',
      'available': available,
      'enabled': enabled,
      'enabledIsDefault': true,
      'canToggle': canToggle,
      'refreshMinutes': 10080,
      'refreshIsDefault': true,
      'defaultRefreshMinutes': 10080,
      'minRefreshMinutes': 1440,
      'maxRefreshMinutes': 129600,
      'lastRunAtUtc': null,
      'nextRunAtUtc': null,
      'lastStatus': null,
      'lastError': null,
      'lastItemCount': 0,
    };

class _Client implements BffClient {
  final patches = <(String, Map<String, dynamic>?)>[];
  final sources = {
    'osm': _source('osm', 'Places', available: true),
    'inmet-avisos': _source('inmet-avisos', 'Alerts', canToggle: false),
    'gbif': _source('gbif', 'Knowledge'),
  };

  @override
  Future<BffResponse> get(String journey, String pathAndQuery,
      {String? sessionIdOverride, Map<String, dynamic>? queryParameters}) async {
    expect('$journey/$pathAndQuery', 'territories/t1/data-sources');
    return BffResponse(statusCode: 200, data: {'territoryId': 't1', 'sources': sources.values.toList()});
  }

  @override
  Future<BffResponse> patch(String journey, String pathAndQuery,
      {Map<String, dynamic>? body, String? sessionIdOverride}) async {
    patches.add((pathAndQuery, body));
    final code = pathAndQuery.split('/').last;
    final next = {...sources[code]!};
    if (body?['enabled'] case final bool on) next['enabled'] = on;
    sources[code] = next;
    return BffResponse(statusCode: 200, data: next);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(_Client client) => ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWith((ref) => 't1'),
        territoryDataSourcesRepositoryProvider.overrideWithValue(TerritoryDataSourcesRepository(client: client)),
      ],
      child: const MaterialApp(
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        locale: Locale('pt'),
        home: TerritoryDataSourcesScreen(),
      ),
    );

void main() {
  test('frequência em palavras', () async {
    final l10n = await AppLocalizations.delegate.load(const Locale('pt'));
    expect(formatRefresh(l10n, 15), '15 min');
    expect(formatRefresh(l10n, 180), '3 h');
    expect(formatRefresh(l10n, 1440), '1 dia');
    expect(formatRefresh(l10n, 10080), '7 dias');
  });

  testWidgets('fontes vêm ligadas; desligar grava só aquela fonte', (tester) async {
    final client = _Client();
    await tester.pumpWidget(_app(client));
    await tester.pumpAndSettle();

    final osm = find.byKey(const ValueKey('data-source-switch-osm'));
    expect(tester.widget<Switch>(osm).value, isTrue);
    // Grupos por tipo (o título do grupo aparece em maiúsculas).
    expect(find.text('LUGARES'), findsOneWidget);
    expect(find.text('ALERTAS'), findsOneWidget);

    await tester.tap(osm);
    await tester.pumpAndSettle();

    expect(client.patches.single.$1, 't1/data-sources/osm');
    expect(client.patches.single.$2, {'enabled': false});
    expect(tester.widget<Switch>(osm).value, isFalse);
  });

  testWidgets('alerta oficial de risco não se desliga pela curadoria', (tester) async {
    final client = _Client();
    await tester.pumpWidget(_app(client));
    await tester.pumpAndSettle();

    final inmet = tester.widget<Switch>(find.byKey(const ValueKey('data-source-switch-inmet-avisos')));
    expect(inmet.value, isTrue);
    expect(inmet.onChanged, isNull);
  });
}
