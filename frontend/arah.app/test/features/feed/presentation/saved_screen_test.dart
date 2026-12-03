import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/feed/presentation/providers/saved_posts_provider.dart';
import 'package:arah_app/features/feed/presentation/screens/saved_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

Widget _app(ProviderContainer container) => UncontrolledProviderScope(
      container: container,
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: SavedScreen(),
      ),
    );

void main() {
  setUp(() => SharedPreferences.setMockInitialValues({}));

  ProviderContainer containerFor(String? userId) => ProviderContainer(
        overrides: [currentUserIdProvider.overrideWithValue(userId)],
      );

  test('SavedPostsNotifier guarda, persiste e remove', () async {
    final container = containerFor('u1');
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
    expect(prefs.getString(savedPostsKeyFor('u1')), contains('Mutirão'));

    await notifier.toggle(post);
    expect(container.read(savedPostsProvider), isEmpty);
  });

  test('cada conta vê só os próprios salvos', () async {
    final first = containerFor('u1');
    addTearDown(first.dispose);
    await first.read(savedPostsProvider.notifier).toggle(SavedPost(
          postId: 'p1',
          territoryId: 't1',
          title: 'Só da u1',
          savedAt: DateTime.utc(2026, 12, 1),
        ));

    final second = containerFor('u2');
    addTearDown(second.dispose);
    await second.read(savedPostsProvider.notifier).load();
    expect(second.read(savedPostsProvider), isEmpty);

    final anonymous = containerFor(null);
    addTearDown(anonymous.dispose);
    await anonymous.read(savedPostsProvider.notifier).toggle(SavedPost(
          postId: 'p2',
          territoryId: 't1',
          title: 'Sem dono',
          savedAt: DateTime.utc(2026, 12, 1),
        ));
    final prefs = await SharedPreferences.getInstance();
    expect(prefs.getKeys().where((k) => k.contains('Sem dono')), isEmpty);
    expect(prefs.getString(savedPostsKeyFor('u1')), isNot(contains('Sem dono')));
  });

  test('jwtSubject lê o sub do token', () {
    // {"sub":"abc-123"}
    const token = 'eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiJhYmMtMTIzIn0.sig';
    expect(jwtSubject(token), 'abc-123');
    expect(jwtSubject('access-token-test'), isNull);
    expect(jwtSubject(null), isNull);
  });

  testWidgets('SavedScreen mostra vazio e depois o post salvo',
      (tester) async {
    final container = containerFor('u1');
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
