import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/features/services/presentation/screens/services_hub_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  testWidgets('ServicesHubScreen mostra categorias live e Em breve',
      (WidgetTester tester) async {
    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          currentTerritoryNameProvider.overrideWithValue('Camburi'),
        ],
        child: MaterialApp(
          locale: const Locale('pt'),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          home: const Scaffold(body: ServicesHubScreen()),
        ),
      ),
    );
    await tester.pumpAndSettle();

    // Ciclo territorial no topo: Visão do território (FASE64) e Projetos (FASE63).
    expect(find.text('Seu território'), findsOneWidget);
    expect(find.text('Visão do território'), findsOneWidget);
    expect(find.text('Projetos'), findsOneWidget);
    expect(find.text('Ferramentas do território'), findsOneWidget);
    await tester.scrollUntilVisible(find.text('Mercado'), 200, scrollable: find.byType(Scrollable).first);
    expect(find.text('Mercado'), findsOneWidget);

    // Itens "Em breve" ficam abaixo do fold no ListView lazy — rola até achar.
    // A Carteira (F22) saiu do "Em breve"; Saúde do território (F24) ainda não.
    await tester.scrollUntilVisible(
      find.text('F24'),
      200,
      scrollable: find.byType(Scrollable).first,
    );
    expect(find.text('Em breve'), findsWidgets);
    expect(find.text('F24'), findsOneWidget);
  });
}
