import 'package:arah_app/core/network/bff_client.dart';
import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/curation/data/curation_repository.dart';
import 'package:arah_app/features/curation/presentation/curation_validations_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

class _Client implements BffClient {
  final patches = <String, Map<String, dynamic>?>{};
  var places = <Map<String, dynamic>>[
    {'id': 'p1', 'name': 'Padaria da esquina', 'category': 'estabelecimento', 'status': 'SUGGESTED', 'confirmationCount': 2, 'createdAtUtc': '2026-12-01T10:00:00Z'},
    {'id': 'p2', 'name': 'Praça', 'category': 'espaço público', 'status': 'VALIDATED', 'confirmationCount': 5, 'createdAtUtc': '2026-11-01T10:00:00Z'},
  ];
  var alerts = <Map<String, dynamic>>[
    {'id': 'a1', 'title': 'Poste apagado', 'description': 'Rua das Flores, 120', 'status': 'PENDING', 'createdAtUtc': '2026-12-02T10:00:00Z'},
    {'id': 'a2', 'title': 'Antigo', 'description': '', 'status': 'VALIDATED', 'createdAtUtc': '2026-11-02T10:00:00Z'},
  ];

  @override
  Future<BffResponse> get(String journey, String pathAndQuery,
      {String? sessionIdOverride, Map<String, dynamic>? queryParameters}) async {
    expect(queryParameters, {'territoryId': 't1'});
    return BffResponse(statusCode: 200, data: journey == 'map' ? places : alerts);
  }

  @override
  Future<BffResponse> patch(String journey, String pathAndQuery,
      {Map<String, dynamic>? body, String? sessionIdOverride}) async {
    patches['$journey/$pathAndQuery'] = body;
    if (journey == 'map') places = places.where((p) => !pathAndQuery.contains(p['id'] as String)).toList();
    if (journey == 'alerts') alerts = alerts.where((a) => !pathAndQuery.contains(a['id'] as String)).toList();
    return BffResponse(statusCode: 204);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

void main() {
  test('fila traz só lugares sugeridos e alertas pendentes', () async {
    final repo = CurationRepository(client: _Client());
    expect((await repo.pendingPlaces('t1')).map((e) => e.id), ['p1']);
    expect((await repo.pendingAlerts('t1')).map((e) => e.id), ['a1']);
  });

  testWidgets('aprovar lugar e recusar alerta mandam a decisão certa e tiram da fila', (tester) async {
    final client = _Client();
    await tester.pumpWidget(ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWith((ref) => 't1'),
        curationRepositoryProvider.overrideWithValue(CurationRepository(client: client)),
      ],
      child: const MaterialApp(
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        locale: Locale('pt'),
        home: CurationValidationsScreen(),
      ),
    ));
    await tester.pumpAndSettle();

    expect(find.text('Padaria da esquina'), findsOneWidget);
    expect(find.text('Poste apagado'), findsOneWidget);
    expect(find.text('Praça'), findsNothing);

    await tester.tap(find.descendant(of: find.byKey(const ValueKey('validation-p1')), matching: find.text('Aprovar')));
    await tester.pumpAndSettle();
    expect(client.patches['map/entities/p1/validation?territoryId=t1'], {'status': 'Validated'});
    expect(find.text('Padaria da esquina'), findsNothing);

    await tester.tap(find.descendant(of: find.byKey(const ValueKey('validation-a1')), matching: find.text('Recusar')));
    await tester.pumpAndSettle();
    expect(client.patches['alerts/a1/validation?territoryId=t1'], {'status': 'Rejected'});
    expect(find.text('Nada esperando validação.'), findsOneWidget);
  });
}
