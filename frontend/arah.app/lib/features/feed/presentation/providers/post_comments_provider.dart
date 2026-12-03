import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/network/api_exception.dart';
import '../../domain/feed_comment.dart';
import '../../domain/feed_interaction.dart';
import 'feed_provider.dart';

typedef PostCommentsKey = ({String territoryId, String postId});

/// Estado da conversa de um post: comentários carregados, paginação e envio.
class PostCommentsState {
  const PostCommentsState({
    this.items = const [],
    this.isLoading = false,
    this.isSubmitting = false,
    this.hasMore = false,
    this.page = 0,
    this.error,
  });

  final List<FeedComment> items;
  final bool isLoading;
  final bool isSubmitting;
  final bool hasMore;
  final int page;

  /// Mensagem pronta para a tela (ou null: usar o texto padrão de erro).
  final Object? error;

  PostCommentsState copyWith({
    List<FeedComment>? items,
    bool? isLoading,
    bool? isSubmitting,
    bool? hasMore,
    int? page,
    Object? error,
    bool clearError = false,
  }) =>
      PostCommentsState(
        items: items ?? this.items,
        isLoading: isLoading ?? this.isLoading,
        isSubmitting: isSubmitting ?? this.isSubmitting,
        hasMore: hasMore ?? this.hasMore,
        page: page ?? this.page,
        error: clearError ? null : (error ?? this.error),
      );
}

final postCommentsProvider = StateNotifierProvider.autoDispose
    .family<PostCommentsNotifier, PostCommentsState, PostCommentsKey>(
  (ref, key) => PostCommentsNotifier(ref, key)..load(),
);

class PostCommentsNotifier extends StateNotifier<PostCommentsState> {
  PostCommentsNotifier(this._ref, this._key) : super(const PostCommentsState());

  final Ref _ref;
  final PostCommentsKey _key;

  Future<void> load() => _fetch(reset: true);

  Future<void> loadMore() async {
    if (state.isLoading || !state.hasMore) return;
    await _fetch(reset: false);
  }

  Future<void> _fetch({required bool reset}) async {
    final nextPage = reset ? 1 : state.page + 1;
    state = state.copyWith(isLoading: true, clearError: true);
    try {
      final page = await _ref.read(feedRepositoryProvider).getPostComments(
            postId: _key.postId,
            territoryId: _key.territoryId,
            pageNumber: nextPage,
          );
      if (!mounted) return;
      state = state.copyWith(
        items: reset ? page.items : [...state.items, ...page.items],
        hasMore: page.hasMore,
        page: nextPage,
        isLoading: false,
      );
    } catch (e) {
      if (!mounted) return;
      state = state.copyWith(isLoading: false, error: e);
    }
  }

  /// Envia o comentário pelo feed (que atualiza a contagem) e recarrega a
  /// lista. Lança o erro para a tela mostrar o aviso.
  Future<void> submit(String content) async {
    final text = content.trim();
    if (text.isEmpty || state.isSubmitting) return;
    state = state.copyWith(isSubmitting: true);
    try {
      await _ref.read(feedNotifierProvider(_key.territoryId).notifier).interact(
            postId: _key.postId,
            action: FeedInteractionAction.comment,
            commentContent: text,
          );
      await _fetch(reset: true);
    } finally {
      if (mounted) state = state.copyWith(isSubmitting: false);
    }
  }
}

/// Mensagem de erro do servidor, se houver.
String? apiMessageOf(Object? error) =>
    error is ApiException ? error.userMessage : null;
