import 'package:arah_app/core/providers/current_territory_name_provider.dart';
import 'package:arah_app/features/profile/presentation/screens/settings_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

void main() {
  setUp(() => SharedPreferences.setMockInitialValues({}));

  testWidgets('SettingsScreen agrupa conta e preferências', (tester) async {
    await tester.pumpWidget(
      ProviderScope(
        overrides: [
          currentTerritoryNameProvider.overrideWithValue('Camburi'),
        ],
        child: const MaterialApp(
          locale: Locale('pt'),
          localizationsDelegates: AppLocalizations.localizationsDelegates,
          supportedLocales: AppLocalizations.supportedLocales,
          home: SettingsScreen(),
        ),
      ),
    );
    await tester.pumpAndSettle();

    expect(find.text('Configurações'), findsOneWidget);
    expect(find.text('CONTA'), findsOneWidget);
    expect(find.text('PREFERÊNCIAS'), findsOneWidget);
    expect(find.text('Meu território'), findsOneWidget);
    expect(find.text('Camburi'), findsOneWidget);
    expect(find.text('Salvos'), findsOneWidget);
    expect(find.text('Escuro'), findsOneWidget);

    // LGPD, segurança e documentos ficam mais abaixo.
    await tester.scrollUntilVisible(find.text('Política de privacidade'), 200,
        scrollable: find.byType(Scrollable).first);
    expect(find.text('PRIVACIDADE E SEGURANÇA'), findsOneWidget);
    expect(find.text('Contas bloqueadas'), findsOneWidget);
    expect(find.text('Exportar meus dados'), findsOneWidget);
    expect(find.text('Excluir conta'), findsOneWidget);
    expect(find.text('SOBRE E TERMOS'), findsOneWidget);
    expect(find.text('Termos de uso'), findsOneWidget);
  });
}
