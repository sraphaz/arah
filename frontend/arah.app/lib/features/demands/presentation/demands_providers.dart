import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../data/demand.dart';
import '../data/demands_repository.dart';

final demandsRepositoryProvider = Provider<DemandsRepository>(
  (ref) => DemandsRepository(client: ref.watch(bffClientProvider)),
);

/// Lista de pedidos (abertos do território ou os meus) em páginas.
class DemandsListState {
  const DemandsListState({
    this.items = const [],
    this.hasMore = false,
    this.pagesLoaded = 0,
    this.isLoading = false,
    this.isLoadingMore = false,
    this.error,
  });

  final List<Demand> items;
  final bool hasMore;
  final int pagesLoaded;
  final bool isLoading;
  final bool isLoadingMore;
  final Object? error;

  DemandsListState copyWith({
    List<Demand>? items,
    bool? hasMore,
    int? pagesLoaded,
    bool? isLoading,
    bool? isLoadingMore,
    Object? error,
  }) =>
      DemandsListState(
        items: items ?? this.items,
        hasMore: hasMore ?? this.hasMore,
        pagesLoaded: pagesLoaded ?? this.pagesLoaded,
        isLoading: isLoading ?? this.isLoading,
        isLoadingMore: isLoadingMore ?? this.isLoadingMore,
        error: error,
      );
}

typedef DemandsListKey = ({String territoryId, bool mine});

class DemandsListNotifier extends StateNotifier<DemandsListState> {
  DemandsListNotifier(this._repo, this.key) : super(const DemandsListState(isLoading: true)) {
    refresh();
  }

  final DemandsRepository _repo;
  final DemandsListKey key;

  /// Cada recarga começa uma geração nova; resposta de geração velha é descartada.
  int _generation = 0;

  Future<void> refresh() async {
    final generation = ++_generation;
    state = state.copyWith(isLoading: true, isLoadingMore: false, error: null);
    try {
      final page = await _repo.list(key.territoryId, mine: key.mine);
      if (!mounted || generation != _generation) return;
      state = DemandsListState(items: page.items, hasMore: page.hasMore, pagesLoaded: 1);
    } catch (e) {
      if (!mounted || generation != _generation) return;
      state = state.copyWith(isLoading: false, error: e);
    }
  }

  Future<void> loadMore() async {
    if (!state.hasMore || state.isLoadingMore || state.isLoading) return;
    final generation = _generation;
    final next = state.pagesLoaded + 1;
    state = state.copyWith(isLoadingMore: true, error: state.error);
    try {
      final page = await _repo.list(key.territoryId, mine: key.mine, page: next);
      if (!mounted || generation != _generation) return;
      final seen = state.items.map((d) => d.id).toSet();
      state = state.copyWith(
        items: [...state.items, ...page.items.where((d) => !seen.contains(d.id))],
        hasMore: page.hasMore,
        pagesLoaded: next,
        isLoadingMore: false,
      );
    } catch (_) {
      if (mounted && generation == _generation) state = state.copyWith(isLoadingMore: false);
    }
  }
}

final demandsListProvider = StateNotifierProvider.autoDispose
    .family<DemandsListNotifier, DemandsListState, DemandsListKey>(
  (ref, key) => DemandsListNotifier(ref.watch(demandsRepositoryProvider), key),
);

/// Detalhe de um pedido com as ofertas que a pessoa pode ver.
final demandDetailProvider = FutureProvider.autoDispose.family<DemandDetail, String>(
  (ref, demandId) => ref.watch(demandsRepositoryProvider).get(demandId),
);
