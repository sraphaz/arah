import 'package:arah_app/core/providers/main_shell_tab_provider.dart';
import 'package:arah_app/core/theme/app_theme.dart';
import 'package:arah_app/features/feed/presentation/providers/composer_suggestion_provider.dart';
import 'package:arah_app/features/profile/data/models/me_profile.dart';
import 'package:arah_app/features/profile/presentation/widgets/welcome_steps.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';

MeProfile _profile(DateTime created, {int posts = 0}) =>
    MeProfile(id: 'u1', displayName: 'Téo', createdAtUtc: created, postsCount: posts, connectionsCount: 0);

void main() {
  test('AC-F67-15: só na primeira semana e enquanto os números são zero', () {
    final now = DateTime.utc(2026, 12, 26);
    expect(isNewcomer(_profile(now.subtract(const Duration(days: 2))), now), isTrue);
    expect(isNewcomer(_profile(now.subtract(const Duration(days: 8))), now), isFalse);
    expect(isNewcomer(_profile(now.subtract(const Duration(days: 2)), posts: 1), now), isFalse);
  });

  testWidgets('AC-F67-15: "Dizer oi" leva à publicação com uma sugestão, sem publicar', (tester) async {
    await tester.pumpWidget(ProviderScope(
      child: MaterialApp(
        theme: AppTheme.dark,
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: Scaffold(body: WelcomeSteps(hasInterests: true, onInterests: () {})),
      ),
    ));
    await tester.pumpAndSettle();
    expect(find.text('Escolher interesses'), findsNothing);

    await tester.tap(find.text('Dizer oi'));
    final container = ProviderScope.containerOf(tester.element(find.byType(WelcomeSteps)));
    expect(container.read(mainShellTabProvider), 2);
    expect(container.read(composerSuggestionProvider), startsWith('Oi, vizinhança!'));
  });
}
