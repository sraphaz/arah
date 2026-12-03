import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/explore/presentation/screens/explore_screen.dart';
import 'package:arah_app/features/territories/presentation/providers/territories_list_provider.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

void main() {
  Widget app({String? territoryId}) => ProviderScope(
        overrides: [
          territoriesListProvider.overrideWith((ref) async => const [
                TerritoryItem(id: 't1', name: 'Camburi', region: 'São Sebastião · SP'),
              ]),
          selectedTerritoryIdValueProvider.overrideWith((ref) => territoryId),
          territoryDetailProvider.overrideWith((ref, id) async => null),
        ],
        child: MaterialApp(
          theme: AppTheme.dark,
          locale: const Locale('pt'),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          // Shell já fornece o cabeçalho; Explorar é conteúdo embutido.
          home: const Scaffold(body: ExploreScreen()),
        ),
      );

  testWidgets('Explorar sem território mostra só a troca de território',
      (WidgetTester tester) async {
    await tester.pumpWidget(app());
    await tester.pumpAndSettle();

    expect(find.text('Trocar de território'), findsOneWidget);
    expect(find.text('Camburi'), findsOneWidget);
    expect(find.text('Mapa do território'), findsNothing);
  });

  testWidgets('Explorar com território mostra mapa e ferramentas',
      (WidgetTester tester) async {
    await tester.pumpWidget(app(territoryId: 't1'));
    await tester.pump(const Duration(milliseconds: 100));

    expect(find.text('Mapa do território'), findsOneWidget);
    expect(find.text('Ferramentas de Camburi'), findsOneWidget);
    expect(find.text('Eventos'), findsOneWidget);
    expect(find.text('Governança'), findsOneWidget);
  });
}
