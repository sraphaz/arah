import 'dart:async';

import 'package:arah_app/core/providers/territory_provider.dart';
import 'package:arah_app/features/chat/data/models/chat_models.dart';
import 'package:arah_app/features/chat/data/repositories/chat_repository.dart';
import 'package:arah_app/features/chat/presentation/providers/chat_provider.dart';
import 'package:arah_app/features/chat/presentation/screens/chat_list_screen.dart';
import 'package:arah_app/l10n/app_localizations.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

class _FakeChatRepository implements ChatRepository {
  _FakeChatRepository(this.direct);

  final List<DirectConversation> direct;
  List<ChatConversationSummary> channels = const [];

  @override
  Future<List<ChatConversationSummary>> listChannels(String territoryId) async => channels;

  @override
  Future<List<ChatConversationSummary>> listGroups(String territoryId) async => const [];
  final opened = <String>[];
  final marked = <String>[];
  List<ChatMessage> messages = const [];

  @override
  Future<List<ChatMessage>> getMessages(String conversationId, {int limit = 50}) async => messages;

  @override
  Future<void> markRead({required String conversationId, required String messageId}) async {
    marked.add('$conversationId:$messageId');
  }

  /// Páginas extras (a 1ª é [direct]); a última página não tem `hasMore`.
  List<DirectInboxPage>? pages;
  final requestedPages = <int>[];

  /// Se definido, a página 2 espera por ele (simula rede lenta).
  Completer<void>? holdPage2;

  @override
  Future<DirectInboxPage> listDirect(String territoryId, {int page = 1}) async {
    requestedPages.add(page);
    if (page == 2 && holdPage2 != null) await holdPage2!.future;
    final all = pages;
    if (all != null) return all[page - 1];
    return DirectInboxPage(items: direct);
  }

  @override
  Future<String> openDirect({required String territoryId, required String userId}) async {
    opened.add(userId);
    return 'c-$userId';
  }

  @override
  dynamic noSuchMethod(Invocation invocation) => super.noSuchMethod(invocation);
}

Widget _app(ChatRepository repo) => ProviderScope(
      overrides: [
        chatRepositoryProvider.overrideWithValue(repo),
        selectedTerritoryIdValueProvider.overrideWithValue('t1'),
      ],
      child: const MaterialApp(
        locale: Locale('pt'),
        localizationsDelegates: AppLocalizations.localizationsDelegates,
        supportedLocales: AppLocalizations.supportedLocales,
        home: ChatListScreen(),
      ),
    );

void main() {
  setUp(() => SharedPreferences.setMockInitialValues({}));

  test('conversa direta vem da API', () {
    final dm = DirectConversation.fromJson({
      'conversationId': 'c1',
      'otherUserId': 'u2',
      'otherDisplayName': 'Dona Marta',
      'lastPreview': 'Separei o robalo',
      'lastMessageAtUtc': '2026-12-03T12:00:00Z',
      'lastMessageIsMine': false,
      'hasUnread': true,
    })!;
    expect(dm.otherDisplayName, 'Dona Marta');
    expect(dm.hasUnread, isTrue);
    expect(DirectConversation.fromJson({'otherUserId': 'x'}), isNull);
  });

  testWidgets('abre na aba Conversas com a última mensagem e não lidas', (tester) async {
    await tester.pumpWidget(_app(_FakeChatRepository([
      DirectConversation(
        conversationId: 'c1',
        otherUserId: 'u2',
        otherDisplayName: 'Dona Marta',
        lastPreview: 'Separei o robalo, viu?',
        lastMessageAt: DateTime.now().toUtc().subtract(const Duration(hours: 1)),
        hasUnread: true,
      ),
      DirectConversation(
        conversationId: 'c2',
        otherUserId: 'u3',
        otherDisplayName: 'Coletivo Maré',
        lastPreview: 'Até amanhã',
        lastMessageAt: DateTime.now().toUtc().subtract(const Duration(days: 1)),
        lastMessageIsMine: true,
      ),
    ])));
    await tester.pumpAndSettle();

    expect(find.text('Conversas'), findsOneWidget);
    expect(find.text('Dona Marta'), findsOneWidget);
    expect(find.text('Separei o robalo, viu?'), findsOneWidget);
    expect(find.text('Você: Até amanhã'), findsOneWidget);
    expect(find.text('1h'), findsOneWidget);
  });

  testWidgets('sem conversas, explica como começar uma', (tester) async {
    await tester.pumpWidget(_app(_FakeChatRepository(const [])));
    await tester.pumpAndSettle();
    expect(find.text('Nenhuma conversa ainda.'), findsOneWidget);
  });

  test('abrir a conversa marca a mensagem mais nova como lida', () async {
    final repo = _FakeChatRepository(const [])
      ..messages = [
        ChatMessage.fromJson({'id': 'm2', 'text': 'nova', 'senderUserId': 'u2', 'createdAtUtc': '2026-12-03T12:01:00Z'}),
        ChatMessage.fromJson({'id': 'm1', 'text': 'antiga', 'senderUserId': 'u2', 'createdAtUtc': '2026-12-03T12:00:00Z'}),
      ];
    final container = ProviderContainer(overrides: [
      chatRepositoryProvider.overrideWithValue(repo),
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
    ]);
    addTearDown(container.dispose);

    final sub = container.listen(chatConversationProvider('c1'), (_, __) {});
    addTearDown(sub.close);
    await pumpEventQueue();

    expect(repo.marked, ['c1:m2']);
    expect(sub.read().messages.last.id, 'm2');
  });

  test('conversa vazia não marca nada', () async {
    final repo = _FakeChatRepository(const []);
    final container = ProviderContainer(overrides: [
      chatRepositoryProvider.overrideWithValue(repo),
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
    ]);
    addTearDown(container.dispose);
    final sub = container.listen(chatConversationProvider('c1'), (_, __) {});
    addTearDown(sub.close);
    await pumpEventQueue();
    expect(repo.marked, isEmpty);
  });

  test('ponto de não lida já conta canais na primeira carga, com a aba de conversas aberta', () async {
    final repo = _FakeChatRepository(const [])
      ..channels = const [
        ChatConversationSummary(id: 'ch1', name: 'Praça', kind: 'TERRITORYPUBLIC', status: 'ACTIVE', unreadCount: 2),
      ];
    final container = ProviderContainer(overrides: [
      chatRepositoryProvider.overrideWithValue(repo),
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
    ]);
    addTearDown(container.dispose);
    final sub = container.listen(chatListProvider, (_, __) {});
    addTearDown(sub.close);
    await pumpEventQueue();

    expect(sub.read().tab, ChatListTab.direct);
    expect(sub.read().hasUnread, isTrue);
  });

  test('DM não lida de quem foi bloqueado não acende o ponto', () {
    const state = ChatListState(direct: [
      DirectConversation(conversationId: 'c1', otherUserId: 'u2', otherDisplayName: 'X', hasUnread: true),
    ]);
    expect(state.hasUnread, isTrue);
    expect(state.hasUnreadExcluding({'u2'}), isFalse);
    expect(state.hasUnreadExcluding({'u3'}), isTrue);
  });

  DirectConversation inboxItem(String id, {bool unread = false}) =>
      DirectConversation(conversationId: id, otherUserId: 'u-$id', otherDisplayName: 'Pessoa $id', hasUnread: unread);

  testWidgets('caixa de entrada carrega mais conversas em páginas', (tester) async {
    final repo = _FakeChatRepository(const [])
      ..pages = [
        DirectInboxPage(items: [inboxItem('c1'), inboxItem('c2')], hasMore: true),
        DirectInboxPage(items: [inboxItem('c3')]),
      ];
    await tester.pumpWidget(_app(repo));
    await tester.pumpAndSettle();

    expect(find.text('Pessoa c2'), findsOneWidget);
    expect(find.text('Pessoa c3'), findsNothing);

    await tester.ensureVisible(find.text('Carregar mais'));
    await tester.tap(find.text('Carregar mais'));
    await tester.pumpAndSettle();

    expect(find.text('Pessoa c3'), findsOneWidget);
    expect(find.text('Carregar mais'), findsNothing);
    expect(repo.requestedPages, [1, 2]);
  });

  test('atualizar recarrega as páginas já abertas e o ponto conta não lida fora delas', () async {
    final repo = _FakeChatRepository(const [])
      ..pages = [
        DirectInboxPage(items: [inboxItem('c1'), inboxItem('c2')], hasMore: true, hasUnreadLater: true),
        DirectInboxPage(items: [inboxItem('c3', unread: true)]),
      ];
    final container = ProviderContainer(overrides: [
      chatRepositoryProvider.overrideWithValue(repo),
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
    ]);
    addTearDown(container.dispose);
    final sub = container.listen(chatListProvider, (_, __) {});
    addTearDown(sub.close);
    await pumpEventQueue();

    // Só a 1ª página na tela, mas há não lida mais abaixo: o ponto acende.
    expect(sub.read().direct.map((d) => d.conversationId), ['c1', 'c2']);
    expect(sub.read().hasUnread, isTrue);

    await container.read(chatListProvider.notifier).loadMoreDirect();
    expect(sub.read().direct.map((d) => d.conversationId), ['c1', 'c2', 'c3']);
    expect(sub.read().directHasMore, isFalse);

    repo.requestedPages.clear();
    await container.read(chatListProvider.notifier).refresh();
    expect(repo.requestedPages, [1, 2]);
    expect(sub.read().direct.length, 3);
  });

  test('página da caixa de entrada vem da API', () {
    final page = DirectInboxPage.fromJson({
      'items': [
        {'conversationId': 'c1', 'otherUserId': 'u2', 'otherDisplayName': 'Ana'},
      ],
      'hasMore': true,
      'hasUnreadLater': true,
    });
    expect(page.items.single.otherDisplayName, 'Ana');
    expect(page.hasMore, isTrue);
    expect(page.hasUnreadLater, isTrue);
    expect(DirectInboxPage.fromJson(null).items, isEmpty);
  });

  test('recarga com a próxima página a caminho descarta a página velha sem pular nenhuma', () async {
    final repo = _FakeChatRepository(const [])
      ..pages = [
        DirectInboxPage(items: [inboxItem('c1')], hasMore: true),
        DirectInboxPage(items: [inboxItem('c2')], hasMore: true),
        DirectInboxPage(items: [inboxItem('c3')]),
      ]
      ..holdPage2 = Completer<void>();
    final container = ProviderContainer(overrides: [
      chatRepositoryProvider.overrideWithValue(repo),
      selectedTerritoryIdValueProvider.overrideWithValue('t1'),
    ]);
    addTearDown(container.dispose);
    final sub = container.listen(chatListProvider, (_, __) {});
    addTearDown(sub.close);
    await pumpEventQueue();
    final notifier = container.read(chatListProvider.notifier);

    final pending = notifier.loadMoreDirect();
    // Trocar de aba não solta a trava; voltar para Conversas recarrega.
    notifier.setTab(ChatListTab.channels);
    expect(sub.read().isLoadingMoreDirect, isTrue);
    await notifier.refresh();
    notifier.setTab(ChatListTab.direct);
    await pumpEventQueue();
    repo.holdPage2!.complete();
    await pending;

    // A página que chegou depois da recarga não entra.
    expect(sub.read().directPagesLoaded, 1);
    expect(sub.read().isLoadingMoreDirect, isFalse);

    await notifier.loadMoreDirect();
    await notifier.loadMoreDirect();
    expect(sub.read().direct.map((d) => d.conversationId), ['c1', 'c2', 'c3']);
    expect(sub.read().directHasMore, isFalse);
  });
}
