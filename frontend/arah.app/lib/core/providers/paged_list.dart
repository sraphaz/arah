import 'package:flutter_riverpod/flutter_riverpod.dart';

/// Uma página: itens e se há mais.
typedef PagedResult<T> = ({List<T> items, bool hasMore});

/// Lista em páginas carregada aos poucos ("Carregar mais"), usada por hospedagens e entregas.
class PagedListState<T> {
  const PagedListState({
    this.items = const [],
    this.hasMore = false,
    this.pagesLoaded = 0,
    this.isLoading = false,
    this.isLoadingMore = false,
    this.loadMoreFailed = false,
    this.error,
  });

  final List<T> items;
  final bool hasMore;
  final int pagesLoaded;
  final bool isLoading;
  final bool isLoadingMore;
  final bool loadMoreFailed;
  final Object? error;

  PagedListState<T> copyWith({
    List<T>? items,
    bool? hasMore,
    int? pagesLoaded,
    bool? isLoading,
    bool? isLoadingMore,
    bool? loadMoreFailed,
    Object? error,
  }) =>
      PagedListState<T>(
        items: items ?? this.items,
        hasMore: hasMore ?? this.hasMore,
        pagesLoaded: pagesLoaded ?? this.pagesLoaded,
        isLoading: isLoading ?? this.isLoading,
        isLoadingMore: isLoadingMore ?? this.isLoadingMore,
        loadMoreFailed: loadMoreFailed ?? this.loadMoreFailed,
        error: error,
      );
}

class PagedListNotifier<T> extends StateNotifier<PagedListState<T>> {
  PagedListNotifier(this._load, this._id) : super(PagedListState<T>(isLoading: true)) {
    refresh();
  }

  final Future<PagedResult<T>> Function(int page) _load;
  final String Function(T) _id;

  /// Cada recarga começa uma geração nova; resposta de geração velha é descartada.
  int _generation = 0;

  Future<void> refresh() async {
    final generation = ++_generation;
    state = state.copyWith(isLoading: true, isLoadingMore: false, loadMoreFailed: false, error: null);
    try {
      final page = await _load(1);
      if (!mounted || generation != _generation) return;
      state = PagedListState<T>(items: page.items, hasMore: page.hasMore, pagesLoaded: 1);
    } catch (e) {
      if (!mounted || generation != _generation) return;
      state = state.copyWith(isLoading: false, error: e);
    }
  }

  Future<void> loadMore() async {
    if (!state.hasMore || state.isLoadingMore || state.isLoading) return;
    final generation = _generation;
    final next = state.pagesLoaded + 1;
    state = state.copyWith(isLoadingMore: true, loadMoreFailed: false, error: state.error);
    try {
      final page = await _load(next);
      if (!mounted || generation != _generation) return;
      final seen = state.items.map(_id).toSet();
      state = state.copyWith(
        items: [...state.items, ...page.items.where((i) => !seen.contains(_id(i)))],
        hasMore: page.hasMore,
        pagesLoaded: next,
        isLoadingMore: false,
        error: state.error,
      );
    } catch (_) {
      if (mounted && generation == _generation) {
        state = state.copyWith(isLoadingMore: false, loadMoreFailed: true, error: state.error);
      }
    }
  }
}

