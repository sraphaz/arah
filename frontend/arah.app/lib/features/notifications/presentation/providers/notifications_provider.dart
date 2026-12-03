import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/providers/app_providers.dart';
import '../../data/models/notification_item.dart';
import '../../data/repositories/notifications_repository.dart';

final notificationsRepositoryProvider = Provider<NotificationsRepository>((ref) {
  return NotificationsRepository(client: ref.watch(bffClientProvider));
});

/// Estado da lista de notificações: itens, página, hasMore, loading, error.
class NotificationsState {
  const NotificationsState({
    this.items = const [],
    this.page = 1,
    this.hasMore = false,
    this.isLoading = false,
    this.error,
  });

  final List<NotificationItem> items;
  final int page;
  final bool hasMore;
  final bool isLoading;
  final Object? error;

  static const initial = NotificationsState();
}

class NotificationsNotifier extends StateNotifier<NotificationsState> {
  NotificationsNotifier(this._ref) : super(NotificationsState.initial) {
    loadPage(1, append: false);
  }

  final Ref _ref;

  NotificationsRepository get _repo => _ref.read(notificationsRepositoryProvider);

  Future<void> loadPage(int pageNumber, {required bool append}) async {
    state = NotificationsState(
      items: append ? state.items : [],
      page: state.page,
      hasMore: state.hasMore,
      isLoading: true,
      error: null,
    );
    try {
      final page = await _repo.getPaged(
        pageNumber: pageNumber,
        pageSize: AppConstants.defaultPageSize,
      );
      state = NotificationsState(
        items: append ? [...state.items, ...page.items] : page.items,
        page: pageNumber,
        hasMore: page.hasMore,
        isLoading: false,
        error: null,
      );
    } catch (e) {
      state = NotificationsState(
        items: state.items,
        page: state.page,
        hasMore: state.hasMore,
        isLoading: false,
        error: e,
      );
    }
  }

  Future<void> refresh() async {
    await loadPage(1, append: false);
  }

  Future<void> loadMore() async {
    if (state.isLoading || !state.hasMore) return;
    await loadPage(state.page + 1, append: true);
  }

  int get unreadCount => state.items.where((n) => !n.isRead).length;

  void _setItems(List<NotificationItem> items) {
    state = NotificationsState(
      items: items,
      page: state.page,
      hasMore: state.hasMore,
      isLoading: state.isLoading,
      error: state.error,
    );
  }

  /// Volta para não lidas só as notificações que [stamp] marcou, no estado
  /// atual: o que outras operações mudaram (marcar todas, carregar mais) fica.
  void _undoRead(DateTime stamp, {String? onlyId}) {
    _setItems([
      for (final n in state.items)
        (n.readAtUtc == stamp && (onlyId == null || n.id == onlyId))
            ? n.asUnread()
            : n,
    ]);
  }

  /// Lidas na tela que a API ainda não confirmou.
  final _pendingReads = <String>{};

  /// Marca como lida na hora e confirma na API; se a API falhar, desfaz só ela.
  Future<void> markAsRead(NotificationItem item) async {
    if (item.isRead) return;
    final stamp = DateTime.now();
    _pendingReads.add(item.id);
    _setItems([
      for (final n in state.items) n.id == item.id ? n.copyWith(readAtUtc: stamp) : n,
    ]);
    try {
      await _repo.markAsRead(item.id);
    } catch (_) {
      // Se um "marcar todas" confirmou no meio-tempo, ele trocou a marca e a
      // notificação continua lida.
      if (mounted) _undoRead(stamp, onlyId: item.id);
    } finally {
      _pendingReads.remove(item.id);
    }
  }

  /// Marca todas como lidas (na API, inclusive as das próximas páginas).
  /// Lança se a API recusar, depois de desfazer só o que esta operação marcou.
  Future<void> markAllAsRead() async {
    if (unreadCount == 0) return;
    final stamp = DateTime.now();
    _setItems([
      for (final n in state.items)
        !n.isRead || _pendingReads.contains(n.id) ? n.copyWith(readAtUtc: stamp) : n,
    ]);
    try {
      await _repo.markAllAsRead();
    } catch (_) {
      if (mounted) _undoRead(stamp);
      rethrow;
    }
  }
}

final notificationsProvider =
    StateNotifierProvider.autoDispose<NotificationsNotifier, NotificationsState>((ref) {
  return NotificationsNotifier(ref);
});
