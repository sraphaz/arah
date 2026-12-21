import 'package:flutter/foundation.dart' show setEquals;
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/providers/app_providers.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../safety/presentation/providers/safety_providers.dart';
import '../../data/models/chat_models.dart';
import '../../data/repositories/chat_repository.dart';

final chatRepositoryProvider = Provider<ChatRepository>(
  (ref) => ChatRepository(client: ref.watch(bffClientProvider)),
);

enum ChatListTab { direct, channels, groups }

class ChatListState {
  const ChatListState({
    this.direct = const [],
    this.channels = const [],
    this.groups = const [],
    this.isLoading = false,
    this.error,
    this.tab = ChatListTab.direct,
    this.directPagesLoaded = 0,
    this.directHasMore = false,
    this.directUnreadLater = false,
    this.isLoadingMoreDirect = false,
  });

  /// Conversas diretas (DM).
  final List<DirectConversation> direct;
  final List<ChatConversationSummary> channels;
  final List<ChatConversationSummary> groups;
  final bool isLoading;
  final Object? error;
  final ChatListTab tab;

  /// Páginas da caixa de entrada de DMs já carregadas.
  final int directPagesLoaded;

  /// Há mais conversas diretas para carregar.
  final bool directHasMore;

  /// O servidor avisou que há DM não lida depois das páginas carregadas.
  final bool directUnreadLater;

  /// Carregando a próxima página de DMs.
  final bool isLoadingMoreDirect;

  List<ChatConversationSummary> get activeItems =>
      tab == ChatListTab.channels ? channels : groups;

  /// Há algo a mostrar na aba atual?
  bool get activeIsEmpty =>
      tab == ChatListTab.direct ? direct.isEmpty : activeItems.isEmpty;

  /// Alguma conversa com mensagem não lida (ponto na top bar).
  bool get hasUnread => hasUnreadExcluding(const {});

  /// Como [hasUnread], sem contar DMs de quem foi bloqueado (a caixa de
  /// entrada também não as mostra).
  bool hasUnreadExcluding(Set<String> blockedUserIds) =>
      directUnreadLater ||
      direct.any((d) => d.hasUnread && !blockedUserIds.contains(d.otherUserId)) ||
      [...channels, ...groups].any((c) => c.unreadCount > 0);

  ChatListState copyWith({
    List<DirectConversation>? direct,
    List<ChatConversationSummary>? channels,
    List<ChatConversationSummary>? groups,
    bool? isLoading,
    Object? error,
    ChatListTab? tab,
    int? directPagesLoaded,
    bool? directHasMore,
    bool? directUnreadLater,
    bool? isLoadingMoreDirect,
  }) =>
      ChatListState(
        direct: direct ?? this.direct,
        channels: channels ?? this.channels,
        groups: groups ?? this.groups,
        isLoading: isLoading ?? false,
        error: error,
        tab: tab ?? this.tab,
        directPagesLoaded: directPagesLoaded ?? this.directPagesLoaded,
        directHasMore: directHasMore ?? this.directHasMore,
        directUnreadLater: directUnreadLater ?? this.directUnreadLater,
        // Só quem pediu a próxima página solta a trava (trocar de aba não solta).
        isLoadingMoreDirect: isLoadingMoreDirect ?? this.isLoadingMoreDirect,
      );

  /// Troca a caixa de entrada pelas [pages] carregadas, sem repetir conversa.
  ChatListState withDirectPages(List<DirectInboxPage> pages) {
    final seen = <String>{};
    final items = [
      for (final page in pages)
        for (final item in page.items)
          if (seen.add(item.conversationId)) item,
    ];
    final last = pages.isEmpty ? const DirectInboxPage() : pages.last;
    return copyWith(
      direct: items,
      directPagesLoaded: pages.length,
      directHasMore: last.hasMore,
      // Fora das páginas carregadas: só a última resposta sabe.
      directUnreadLater: last.hasUnreadLater,
    );
  }
}

class ChatListNotifier extends StateNotifier<ChatListState> {
  ChatListNotifier(this._ref) : super(const ChatListState()) {
    refreshAll();
    // Bloquear ou desbloquear muda a caixa de entrada (o servidor tira as
    // conversas com bloqueados) e o aviso de não lida mais abaixo.
    _ref.listen<Set<String>>(blockedUserIdsProvider, (previous, next) {
      if (previous != null && !setEquals(previous, next)) _reloadDirect();
    });
  }

  final Ref _ref;

  ChatRepository get _repo => _ref.read(chatRepositoryProvider);

  void setTab(ChatListTab tab) {
    state = state.copyWith(tab: tab);
    refresh();
  }

  /// Carrega as três listas de uma vez: o ponto de não lida na top bar
  /// precisa de DMs, canais e grupos, qualquer que seja a aba aberta.
  Future<void> refreshAll() async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      state = const ChatListState();
      return;
    }
    state = state.copyWith(isLoading: true);
    Future<T?> safe<T>(Future<T> Function() load) async {
      try {
        return await load();
      } catch (_) {
        return null;
      }
    }

    final results = await Future.wait([
      safe(() => _loadDirectPages(territoryId)),
      safe(() => _repo.listChannels(territoryId)),
      safe(() => _repo.listGroups(territoryId)),
    ]);
    if (!mounted) return;
    final directLoad = results[0] as _DirectLoad?;
    // Uma recarga mais nova da caixa de entrada vale sobre esta.
    final direct = directLoad != null && _isCurrent(directLoad.generation) ? directLoad.pages : null;
    final channels = results[1] as List<ChatConversationSummary>?;
    final groups = results[2] as List<ChatConversationSummary>?;
    final failedActive = switch (state.tab) {
      ChatListTab.direct => directLoad == null,
      ChatListTab.channels => channels == null,
      ChatListTab.groups => groups == null,
    };
    final base = direct == null ? state : state.withDirectPages(direct);
    state = base.copyWith(
      channels: channels,
      groups: groups,
      error: failedActive ? StateError('load failed') : null,
    );
  }

  Future<void> refresh() async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      state = const ChatListState();
      return;
    }
    state = state.copyWith(isLoading: true);
    try {
      switch (state.tab) {
        case ChatListTab.direct:
          final load = await _loadDirectPages(territoryId);
          if (mounted && _isCurrent(load.generation)) state = state.withDirectPages(load.pages);
        case ChatListTab.channels:
          final channels = await _repo.listChannels(territoryId);
          if (mounted) state = state.copyWith(channels: channels);
        case ChatListTab.groups:
          final groups = await _repo.listGroups(territoryId);
          if (mounted) state = state.copyWith(groups: groups);
      }
    } catch (e) {
      if (mounted) state = state.copyWith(error: e);
    }
  }

  /// Geração da caixa de entrada: cada recarga começa uma nova. Resposta de
  /// geração velha (recarga ou próxima página) é descartada.
  int _directGeneration = 0;

  bool _isCurrent(int generation) => generation == _directGeneration;

  /// Recarrega as páginas de DMs já abertas (ao menos a primeira), para a
  /// lista não encolher quando a pessoa volta de uma conversa.
  Future<_DirectLoad> _loadDirectPages(String territoryId) async {
    final generation = ++_directGeneration;
    // A recarga invalida a próxima página que estiver a caminho.
    if (state.isLoadingMoreDirect) state = state.copyWith(isLoadingMoreDirect: false);
    final wanted = state.directPagesLoaded < 1 ? 1 : state.directPagesLoaded;
    final pages = <DirectInboxPage>[];
    for (var page = 1; page <= wanted; page++) {
      final result = await _repo.listDirect(territoryId, page: page);
      pages.add(result);
      if (!result.hasMore) break;
    }
    return (generation: generation, pages: pages);
  }

  /// Recarrega só a caixa de entrada de DMs, com as páginas já abertas.
  Future<void> _reloadDirect() async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) return;
    try {
      final load = await _loadDirectPages(territoryId);
      if (mounted && _isCurrent(load.generation)) state = state.withDirectPages(load.pages);
    } catch (_) {
      // Fica a caixa de entrada que já estava na tela.
    }
  }

  /// Próxima página da caixa de entrada de DMs.
  Future<void> loadMoreDirect() async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) return;
    if (!state.directHasMore || state.isLoadingMoreDirect) return;
    final loadedBefore = state.directPagesLoaded;
    final generation = _directGeneration;
    state = state.copyWith(isLoadingMoreDirect: true);
    try {
      final next = await _repo.listDirect(territoryId, page: loadedBefore + 1);
      if (!mounted) return;
      // A lista foi recarregada no meio do caminho: esta página já não se
      // encaixa (e a trava já foi solta pela recarga).
      if (!_isCurrent(generation) || state.directPagesLoaded != loadedBefore) return;
      final seen = state.direct.map((d) => d.conversationId).toSet();
      state = state.copyWith(
        direct: [...state.direct, ...next.items.where((d) => !seen.contains(d.conversationId))],
        directPagesLoaded: loadedBefore + 1,
        directHasMore: next.hasMore,
        directUnreadLater: next.hasUnreadLater,
        isLoadingMoreDirect: false,
      );
    } catch (_) {
      // Falhou a próxima página: o que já está na tela fica; dá para tentar de novo.
      if (mounted && _isCurrent(generation)) state = state.copyWith(isLoadingMoreDirect: false);
    }
  }

  /// Abre (ou reaproveita) a conversa direta com [userId]; devolve o id.
  Future<String> openDirect(String userId) async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      throw StateError('Território não selecionado');
    }
    return _repo.openDirect(territoryId: territoryId, userId: userId);
  }

  Future<ChatConversationSummary> createGroup(String name) async {
    final territoryId = _ref.read(selectedTerritoryIdValueProvider);
    if (territoryId == null || territoryId.isEmpty) {
      throw StateError('Território não selecionado');
    }
    final group = await _repo.createGroup(territoryId: territoryId, name: name);
    await refresh();
    return group;
  }
}

class ChatConversationState {
  const ChatConversationState({
    this.messages = const [],
    this.isLoading = false,
    this.error,
  });

  final List<ChatMessage> messages;
  final bool isLoading;
  final Object? error;
}

class ChatConversationNotifier extends StateNotifier<ChatConversationState> {
  ChatConversationNotifier(this._ref, this.conversationId) : super(const ChatConversationState()) {
    refresh();
  }

  final Ref _ref;
  final String conversationId;

  ChatRepository get _repo => _ref.read(chatRepositoryProvider);

  Future<void> refresh() async {
    state = ChatConversationState(messages: state.messages, isLoading: true);
    try {
      final messages = await _repo.getMessages(conversationId);
      if (!mounted) return;
      state = ChatConversationState(messages: messages.reversed.toList());
      if (messages.isNotEmpty) await _markRead(messages.first.id);
    } catch (e) {
      if (mounted) state = ChatConversationState(error: e);
    }
  }

  /// Marca até a mensagem mais nova mostrada como lida e atualiza a caixa de
  /// entrada (selo de não lida). Falhar aqui não atrapalha a conversa.
  Future<void> _markRead(String messageId) async {
    try {
      await _repo.markRead(conversationId: conversationId, messageId: messageId);
    } catch (_) {
      return;
    }
    if (_ref.exists(chatListProvider)) {
      await _ref.read(chatListProvider.notifier).refresh();
    }
  }

  /// Envia texto, foto ou os dois. A foto sobe antes e vai pelo id ([mediaId]).
  Future<void> send(String text, {String? mediaId}) async {
    if (text.trim().isEmpty && mediaId == null) return;
    final message = await _repo.sendMessage(conversationId: conversationId, text: text.trim(), mediaId: mediaId);
    if (mounted) state = ChatConversationState(messages: [...state.messages, message]);
    // Prévia e ordem da caixa de entrada acompanham a mensagem nova.
    if (_ref.exists(chatListProvider)) {
      await _ref.read(chatListProvider.notifier).refresh();
    }
  }
}

/// Páginas da caixa de entrada e a geração da recarga que as trouxe.
typedef _DirectLoad = ({int generation, List<DirectInboxPage> pages});

final chatListProvider =
    StateNotifierProvider.autoDispose<ChatListNotifier, ChatListState>((ref) {
  return ChatListNotifier(ref);
});

final chatConversationProvider = StateNotifierProvider.autoDispose
    .family<ChatConversationNotifier, ChatConversationState, String>((ref, conversationId) {
  return ChatConversationNotifier(ref, conversationId);
});

/// Ponto de não lida da top bar: ignora DMs de quem foi bloqueado e reage a
/// bloquear e desbloquear.
final chatHasUnreadProvider = Provider<bool>((ref) {
  final state = ref.watch(chatListProvider);
  final blocked = ref.watch(blockedUserIdsProvider);
  return state.hasUnreadExcluding(blocked);
});
