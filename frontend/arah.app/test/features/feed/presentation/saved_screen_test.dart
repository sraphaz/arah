import 'package:arah_app/features/feed/presentation/providers/saved_posts_provider.dart';
import 'package:arah_app/features/feed/presentation/screens/saved_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

Widget _app(ProviderContainer container) => UncontrolledProviderScope(
      container: container,
      child: MaterialApp(
        locale: const Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: const SavedScreen(),
      ),
    );

void main() {
  setUp(() => SharedPreferences.setMockInitialValues({}));

  test('SavedPostsNotifier guarda, persiste e remove', () async {
    final container = ProviderContainer();
    addTearDown(container.dispose);
    final notifier = container.read(savedPostsProvider.notifier);
    final post = SavedPost(
      postId: 'p1',
      territoryId: 't1',
      title: 'Mutirão',
      authorName: 'Maria',
      savedAt: DateTime.utc(2026, 12, 1),
    );

    await notifier.toggle(post);
    expect(container.read(savedPostsProvider).single.postId, 'p1');
    final prefs = await SharedPreferences.getInstance();
    expect(prefs.getString(savedPostsPrefsKey), contains('Mutirão'));

    await notifier.toggle(post);
    expect(container.read(savedPostsProvider), isEmpty);
  });

  testWidgets('SavedScreen mostra vazio e depois o post salvo',
      (tester) async {
    final container = ProviderContainer();
    addTearDown(container.dispose);

    await tester.pumpWidget(_app(container));
    await tester.pumpAndSettle();
    expect(find.text('Nada salvo ainda'), findsOneWidget);

    await container.read(savedPostsProvider.notifier).toggle(SavedPost(
          postId: 'p1',
          territoryId: 't1',
          title: 'Mutirão de limpeza',
          authorName: 'Maria',
          savedAt: DateTime.now().toUtc(),
        ));
    await tester.pumpAndSettle();
    expect(find.text('Mutirão de limpeza'), findsOneWidget);
    expect(find.textContaining('Maria'), findsWidgets);
  });
}
