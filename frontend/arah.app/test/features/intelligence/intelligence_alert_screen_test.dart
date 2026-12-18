import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/intelligence/data/intelligence_repository.dart';
import 'package:arah_app/features/intelligence/presentation/intelligence_alert_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  testWidgets('alerta mostra o bloco de fonte e a linha do tempo', (tester) async {
    final alert = TerritorialAlert.fromJson({
      'id': 'a1',
      'postId': 'p1',
      'title': 'Rio do Peixe pode transbordar',
      'summary': 'Nível subindo',
      'severity': 'emergency',
      'status': 'active',
      'sourceBlock': 'Fonte: dados via World Monitor · fonte: GDACS — https://gdacs.example/x',
      'validUntilUtc': '2026-12-19T10:00:00Z',
      'timeline': [
        {'kind': 'Published', 'text': 'Publicado pela curadoria.', 'createdAtUtc': '2026-12-18T10:00:00Z'},
        {'kind': 'Update', 'text': 'Ponte interditada.', 'createdAtUtc': '2026-12-18T11:00:00Z'},
      ],
    });
    await tester.pumpWidget(ProviderScope(
      overrides: [
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
        intelligenceAlertProvider((territoryId: 'tA', alertId: null, postId: 'p1')).overrideWith((ref) async => alert),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: IntelligenceAlertScreen(postId: 'p1', territoryId: 'tA'),
      ),
    ));
    await tester.pumpAndSettle();

    expect(find.text('Rio do Peixe pode transbordar'), findsOneWidget);
    expect(find.byKey(const Key('alert-source-block')), findsOneWidget);
    expect(find.textContaining('fonte: GDACS — https://gdacs.example/x'), findsOneWidget);
    expect(find.text('Emergência'), findsOneWidget);
    expect(find.text('Ponte interditada.'), findsOneWidget);
    // A API disse que quem vê não é da curadoria (viewerCanUpdate ausente): sem botão de atualizar.
    expect(find.byKey(const Key('alert-add-update')), findsNothing);
  });
}
