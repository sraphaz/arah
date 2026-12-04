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
  });

  /// Conversas diretas (DM).
  final List<DirectConversation> direct;
  final List<ChatConversationSummary> channels;
  final List<ChatConversationSummary> groups;
  final bool isLoading;
  final Object? error;
  final ChatListTab tab;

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
      direct.any((d) => d.hasUnread && !blockedUserIds.contains(d.otherUserId)) ||
      [...channels, ...groups].any((c) => c.unreadCount > 0);

  ChatListState copyWith({
    List<DirectConversation>? direct,
    List<ChatConversationSummary>? channels,
    List<ChatConversationSummary>? groups,
    bool? isLoading,
    Object? error,
    ChatListTab? tab,
  }) =>
      ChatListState(
        direct: direct ?? this.direct,
        channels: channels ?? this.channels,
        groups: groups ?? this.groups,
        isLoading: isLoading ?? false,
        error: error,
        tab: tab ?? this.tab,
      );
}

class ChatListNotifier extends StateNotifier<ChatListState> {
  ChatListNotifier(this._ref) : super(const ChatListState()) {
    refreshAll();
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
      safe(() => _repo.listDirect(territoryId)),
      safe(() => _repo.listChannels(territoryId)),
      safe(() => _repo.listGroups(territoryId)),
    ]);
    if (!mounted) return;
    final direct = results[0] as List<DirectConversation>?;
    final channels = results[1] as List<ChatConversationSummary>?;
    final groups = results[2] as List<ChatConversationSummary>?;
    final failedActive = switch (state.tab) {
      ChatListTab.direct => direct == null,
      ChatListTab.channels => channels == null,
      ChatListTab.groups => groups == null,
    };
    state = state.copyWith(
      direct: direct,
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
          final direct = await _repo.listDirect(territoryId);
          if (mounted) state = state.copyWith(direct: direct);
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

  Future<void> send(String text) async {
    if (text.trim().isEmpty) return;
    final message = await _repo.sendMessage(conversationId: conversationId, text: text.trim());
    if (mounted) state = ChatConversationState(messages: [...state.messages, message]);
    // Prévia e ordem da caixa de entrada acompanham a mensagem nova.
    if (_ref.exists(chatListProvider)) {
      await _ref.read(chatListProvider.notifier).refresh();
    }
  }
}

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
