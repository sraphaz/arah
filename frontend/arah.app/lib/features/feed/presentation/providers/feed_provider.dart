import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/network/bff_client.dart';
import '../../../../core/providers/app_providers.dart';
import '../../data/repositories/feed_repository.dart';
import '../../domain/feed_interaction.dart';
import '../../../media/data/repositories/media_repository.dart';

/// Estado do feed com paginação: itens carregados, página atual, se há mais.
class FeedState {
  const FeedState({
    this.items = const [],
    this.page = 1,
    this.hasMore = false,
    this.isLoading = false,
    this.error,
  });

  final List<dynamic> items;
  final int page;
  final bool hasMore;
  final bool isLoading;
  final Object? error;

  static const initial = FeedState();
}

/// Notifier do feed por território: carrega primeira página, loadMore e refresh.
class FeedNotifier extends StateNotifier<FeedState> {
  FeedNotifier(this._ref, this.territoryId) : super(FeedState.initial) {
    if (territoryId != null && territoryId!.isNotEmpty) {
      _loadPage(1, append: false);
    }
    // Ligar/desligar o filtro por interesses recarrega a primeira página
    // (não anexa resultados filtrados a uma lista sem filtro).
    _ref.listen<bool>(filterFeedByInterestsProvider, (previous, next) {
      if (previous != next) refresh();
    });
  }

  final Ref _ref;
  final String? territoryId;

  BffClient get _client => _ref.read(bffClientProvider);

  Future<void> _loadPage(int pageNumber, {required bool append}) async {
    final tid = territoryId ?? '';
    if (tid.isEmpty) return;
    final filterByInterests = _ref.read(filterFeedByInterestsProvider);
    state = FeedState(
      items: append ? state.items : [],
      page: state.page,
      hasMore: state.hasMore,
      isLoading: true,
      error: null,
    );
    try {
      var path = 'territory-feed?territoryId=$tid&pageNumber=$pageNumber&pageSize=${AppConstants.defaultPageSize}';
      if (filterByInterests) path += '&filterByInterests=true';
      final response = await _client.get('feed', path);
      final data = response.data as Map<String, dynamic>?;
      final list = data != null ? (data['items'] as List?) ?? [] : [];
      final hasMore = list.length >= AppConstants.defaultPageSize;
      state = FeedState(
        items: append ? [...state.items, ...list] : list,
        page: pageNumber,
        hasMore: hasMore,
        isLoading: false,
        error: null,
      );
    } catch (e) {
      state = FeedState(
        items: state.items,
        page: state.page,
        hasMore: state.hasMore,
        isLoading: false,
        error: e,
      );
    }
  }

  /// Puxar para atualizar: recarrega primeira página.
  Future<void> refresh() async {
    if (territoryId == null || territoryId!.isEmpty) return;
    await _loadPage(1, append: false);
  }

  /// Carregar próxima página (scroll infinito).
  Future<void> loadMore() async {
    if (state.isLoading || !state.hasMore) return;
    await _loadPage(state.page + 1, append: true);
  }

  /// Interage com um post (like, comment, share) e atualiza o item localmente.
  Future<void> interact({
    required String postId,
    required FeedInteractionAction action,
    String? commentContent,
  }) async {
    final tid = territoryId ?? '';
    if (tid.isEmpty) return;

    final repository = _ref.read(feedRepositoryProvider);
    final result = await repository.interactPost(
      postId: postId,
      territoryId: tid,
      action: action,
      commentContent: commentContent,
    );

    final updatedItems = state.items.map((rawItem) {
      final item = rawItem as Map<String, dynamic>;
      final post = item['post'] as Map<String, dynamic>?;
      if (post?['id']?.toString() != postId) return item;

      return {
        ...item,
        'counts': result['counts'] ?? item['counts'],
        'userInteractions': result['userInteractions'] ?? item['userInteractions'],
      };
    }).toList();

    state = FeedState(
      items: updatedItems,
      page: state.page,
      hasMore: state.hasMore,
      isLoading: false,
      error: null,
    );
  }

  /// Remove um post do feed localmente após DELETE bem-sucedido.
  Future<void> deletePost(String postId) async {
    final tid = territoryId ?? '';
    if (tid.isEmpty) return;

    final repository = _ref.read(feedRepositoryProvider);
    await repository.deletePost(postId: postId, territoryId: tid);

    final updatedItems = state.items.where((rawItem) {
      final item = rawItem as Map<String, dynamic>;
      final post = item['post'] as Map<String, dynamic>?;
      return post?['id']?.toString() != postId;
    }).toList();

    state = FeedState(
      items: updatedItems,
      page: state.page,
      hasMore: state.hasMore,
      isLoading: false,
      error: null,
    );
  }
}

/// Ativar para filtrar o feed pelos interesses do usuário (me/interests).
final filterFeedByInterestsProvider = StateProvider<bool>((ref) => false);

/// Filtro opcional por tipo de post (General, Alert, etc.). Null = todos.
final filterFeedTypeProvider = StateProvider<String?>((ref) => null);

final mediaRepositoryProvider = Provider<MediaRepository>((ref) {
  return MediaRepository(client: ref.watch(bffClientProvider));
});

final feedNotifierProvider =
    StateNotifierProvider.autoDispose.family<FeedNotifier, FeedState, String?>((ref, territoryId) {
  return FeedNotifier(ref, territoryId);
});

final feedRepositoryProvider = Provider<FeedRepository>((ref) {
  return FeedRepository(client: ref.watch(bffClientProvider));
});

/// Provider legado (FutureProvider) para compatibilidade; preferir feedNotifierProvider.
@Deprecated('Use feedNotifierProvider(territoryId) para paginação e refresh')
final feedProvider = FutureProvider.autoDispose.family<FeedData, String?>((ref, territoryId) async {
  final client = ref.watch(bffClientProvider);
  final tid = territoryId ?? '';
  final path = 'territory-feed?territoryId=$tid&pageNumber=1&pageSize=${AppConstants.defaultPageSize}';
  final response = await client.get('feed', path);
  final data = response.data as Map<String, dynamic>?;
  final items = data != null ? (data['items'] as List?) ?? [] : [];
  return FeedData(items: items, hasMore: false);
});

class FeedData {
  const FeedData({required this.items, required this.hasMore});
  final List<dynamic> items;
  final bool hasMore;
}
