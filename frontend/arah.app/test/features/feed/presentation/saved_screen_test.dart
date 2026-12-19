import 'package:arah_app/features/auth/presentation/providers/auth_state_provider.dart';
import 'package:arah_app/features/feed/data/saved_posts_repository.dart';
import 'package:arah_app/features/feed/presentation/providers/saved_posts_provider.dart';
import 'package:arah_app/features/feed/presentation/screens/saved_screen.dart';
import 'package:arah_app/features/marketplace/data/saved_items.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _FakeSavedRepo implements SavedPostsRepository {
  _FakeSavedRepo({List<SavedPost>? remote, this.fail = false, Set<String>? failIds, Set<String>? goneIds})
      : remote = [...?remote],
        failIds = {...?failIds},
        goneIds = {...?goneIds};

  final List<SavedPost> remote;
  final bool fail;
  final Set<String> failIds;
  final Set<String> goneIds;
  final saved = <String>[];
  final removed = <String>[];

  @override
  Future<List<SavedPost>> list() async => remote;

  @override
  Future<void> save(String postId) async {
    if (goneIds.contains(postId)) throw const SavedPostUnavailableException();
    if (fail || failIds.contains(postId)) throw Exception('offline');
    saved.add(postId);
  }

  @override
  Future<void> remove(String postId) async {
    if (fail) throw Exception('offline');
    removed.add(postId);
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

class _FakeSavedItems implements SavedItemsRepository {
  _FakeSavedItems(this.items);
  final List<SavedMarketItem> items;

  @override
  Future<List<SavedMarketItem>> list() async => items;

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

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

  ProviderContainer containerFor(String? userId, {SavedPostsRepository? repo, List<SavedMarketItem> items = const []}) =>
      ProviderContainer(
        overrides: [
          currentUserIdProvider.overrideWithValue(userId),
          savedPostsRepositoryProvider.overrideWithValue(repo ?? _FakeSavedRepo()),
          savedItemsRepositoryProvider.overrideWithValue(_FakeSavedItems(items)),
        ],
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

  test('salvos vêm do servidor e o que só estava no aparelho sobe uma vez', () async {
    SharedPreferences.setMockInitialValues({
      savedPostsKeyFor('u1'):
          '[{"postId":"local","territoryId":"t1","title":"Só no aparelho","savedAt":"2026-12-01T10:00:00Z"}]',
    });
    final repo = _FakeSavedRepo(remote: [
      SavedPost(postId: 'remoto', territoryId: 't1', title: 'Do servidor', savedAt: DateTime.utc(2026, 12, 3)),
    ]);
    final container = containerFor('u1', repo: repo);
    addTearDown(container.dispose);

    await container.read(savedPostsProvider.notifier).load();

    expect(repo.saved, ['local']);
    expect(container.read(savedPostsProvider).map((p) => p.postId), ['remoto', 'local']);
  });

  test('marcar vai para o servidor e volta atrás se ele recusar', () async {
    final ok = _FakeSavedRepo();
    final container = containerFor('u1', repo: ok);
    addTearDown(container.dispose);
    final post = SavedPost(postId: 'p1', territoryId: 't1', title: 'Mutirão', savedAt: DateTime.utc(2026, 12, 1));
    await container.read(savedPostsProvider.notifier).toggle(post);
    expect(ok.saved, ['p1']);
    await container.read(savedPostsProvider.notifier).toggle(post);
    expect(ok.removed, ['p1']);

    final failing = containerFor('u2', repo: _FakeSavedRepo(fail: true));
    addTearDown(failing.dispose);
    await failing.read(savedPostsProvider.notifier).toggle(post);
    expect(failing.read(savedPostsProvider), isEmpty);
  });

  test('carga e marcação ao mesmo tempo não sobem o mesmo post duas vezes', () async {
    SharedPreferences.setMockInitialValues({
      savedPostsKeyFor('u1'):
          '[{"postId":"local","territoryId":"t1","title":"Só no aparelho","savedAt":"2026-12-01T10:00:00Z"}]',
    });
    final repo = _FakeSavedRepo();
    final container = containerFor('u1', repo: repo);
    addTearDown(container.dispose);
    final notifier = container.read(savedPostsProvider.notifier);
    final post = SavedPost(postId: 'novo', territoryId: 't1', title: 'Novo', savedAt: DateTime.utc(2026, 12, 4));

    await Future.wait([notifier.load(), notifier.load(), notifier.toggle(post)]);

    expect(repo.saved..sort(), ['local', 'novo']);
    expect(container.read(savedPostsProvider).map((p) => p.postId), ['novo', 'local']);
  });

  SavedPost sp(String id, int day) =>
      SavedPost(postId: id, territoryId: 't1', title: id, savedAt: DateTime.utc(2026, 12, day));

  test('depois da migração, o que sumiu do servidor não volta', () async {
    SharedPreferences.setMockInitialValues({
      savedPostsKeyFor('u1'):
          '[{"postId":"tirado-em-outro","territoryId":"t1","title":"x","savedAt":"2026-12-01T10:00:00Z"}]',
      savedPostsMigratedKeyFor('u1'): true,
    });
    final repo = _FakeSavedRepo(remote: [sp('remoto', 3)]);
    final container = containerFor('u1', repo: repo);
    addTearDown(container.dispose);

    await container.read(savedPostsProvider.notifier).load();

    expect(repo.saved, isEmpty);
    expect(container.read(savedPostsProvider).map((p) => p.postId), ['remoto']);
  });

  test('migração que falha guarda no aparelho e tenta de novo; post fora do ar sai', () async {
    SharedPreferences.setMockInitialValues({
      savedPostsKeyFor('u1'): '[{"postId":"a","territoryId":"t1","title":"a","savedAt":"2026-12-02T10:00:00Z"},'
          '{"postId":"fora","territoryId":"t1","title":"f","savedAt":"2026-12-01T10:00:00Z"}]',
    });
    final repo = _FakeSavedRepo(failIds: {'a'}, goneIds: {'fora'});
    final container = containerFor('u1', repo: repo);
    addTearDown(container.dispose);
    final notifier = container.read(savedPostsProvider.notifier);
    await notifier.load();

    expect(container.read(savedPostsProvider).map((p) => p.postId), ['a']);
    final prefs = await SharedPreferences.getInstance();
    expect(prefs.getBool(savedPostsMigratedKeyFor('u1')), isNull);

    repo.failIds.clear();
    await notifier.load();
    expect(repo.saved, ['a']);
    expect(prefs.getBool(savedPostsMigratedKeyFor('u1')), isTrue);
  });

  test('falha ao marcar um post não desfaz outro marcado no meio do caminho', () async {
    final repo = _FakeSavedRepo(failIds: {'a'});
    final container = containerFor('u1', repo: repo);
    addTearDown(container.dispose);
    final notifier = container.read(savedPostsProvider.notifier);
    await notifier.load();

    await Future.wait([notifier.toggle(sp('a', 1)), notifier.toggle(sp('b', 2))]);

    expect(container.read(savedPostsProvider).map((p) => p.postId), ['b']);
    expect(repo.saved, ['b']);
  });

  testWidgets('aba Mercado mostra os itens salvos com loja, preço e indisponível', (tester) async {
    final container = containerFor('u1', items: [
      SavedMarketItem(
        itemId: 'i1',
        title: 'Robalo',
        storeName: 'Peixaria da Marta',
        priceAmount: 45,
        currency: 'BRL',
        available: false,
        savedAt: DateTime.utc(2026, 12, 10),
      ),
    ]);
    addTearDown(container.dispose);
    await tester.pumpWidget(_app(container));
    await tester.pumpAndSettle();

    await tester.tap(find.text('Mercado'));
    await tester.pumpAndSettle();

    expect(find.text('Robalo'), findsOneWidget);
    expect(find.textContaining('Peixaria da Marta'), findsOneWidget);
    expect(find.textContaining('Indisponível agora'), findsOneWidget);
  });
}
