import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../data/group_buy.dart';
import '../data/group_buys_repository.dart';
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_providers.dart';

final groupBuysRepositoryProvider = Provider<GroupBuysRepository>(
  (ref) => GroupBuysRepository(client: ref.watch(bffClientProvider)),
);

/// Lista de compras coletivas (abertas do território ou as minhas) em páginas.
class GroupBuysListState {
  const GroupBuysListState({
    this.items = const [],
    this.hasMore = false,
    this.pagesLoaded = 0,
    this.isLoading = false,
    this.isLoadingMore = false,
    this.loadMoreFailed = false,
    this.error,
  });

  final List<GroupBuy> items;
  final bool hasMore;
  final int pagesLoaded;
  final bool isLoading;
  final bool isLoadingMore;
  final bool loadMoreFailed;
  final Object? error;

  GroupBuysListState copyWith({
    List<GroupBuy>? items,
    bool? hasMore,
    int? pagesLoaded,
    bool? isLoading,
    bool? isLoadingMore,
    bool? loadMoreFailed,
    Object? error,
  }) =>
      GroupBuysListState(
        items: items ?? this.items,
        hasMore: hasMore ?? this.hasMore,
        pagesLoaded: pagesLoaded ?? this.pagesLoaded,
        isLoading: isLoading ?? this.isLoading,
        isLoadingMore: isLoadingMore ?? this.isLoadingMore,
        loadMoreFailed: loadMoreFailed ?? this.loadMoreFailed,
        error: error,
      );
}

typedef GroupBuysListKey = ({String territoryId, bool mine});

class GroupBuysListNotifier extends StateNotifier<GroupBuysListState> {
  GroupBuysListNotifier(this._repo, this.key) : super(const GroupBuysListState(isLoading: true)) {
    refresh();
  }

  final GroupBuysRepository _repo;
  final GroupBuysListKey key;

  /// Cada recarga começa uma geração nova; resposta de geração velha é descartada.
  int _generation = 0;

  Future<void> refresh() async {
    final generation = ++_generation;
    state = state.copyWith(isLoading: true, isLoadingMore: false, loadMoreFailed: false, error: null);
    try {
      final page = await _repo.list(key.territoryId, mine: key.mine);
      if (!mounted || generation != _generation) return;
      state = GroupBuysListState(items: page.items, hasMore: page.hasMore, pagesLoaded: 1);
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
      final page = await _repo.list(key.territoryId, mine: key.mine, page: next);
      if (!mounted || generation != _generation) return;
      final seen = state.items.map((g) => g.id).toSet();
      state = state.copyWith(
        items: [...state.items, ...page.items.where((g) => !seen.contains(g.id))],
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

final groupBuysListProvider = StateNotifierProvider.autoDispose
    .family<GroupBuysListNotifier, GroupBuysListState, GroupBuysListKey>(
  (ref, key) => GroupBuysListNotifier(ref.watch(groupBuysRepositoryProvider), key),
);

final groupBuyDetailProvider = FutureProvider.autoDispose.family<GroupBuyDetail, String>(
  (ref, id) => ref.watch(groupBuysRepositoryProvider).get(id),
);

/// Ações que sobrevivem à tela: detalhe e listas se atualizam mesmo que a pessoa
/// já tenha saído quando a resposta chega.
class GroupBuysActions {
  GroupBuysActions(this._ref);

  final Ref _ref;

  GroupBuysRepository get _repo => _ref.read(groupBuysRepositoryProvider);

  Future<GroupBuyDetail> create({
    required String territoryId,
    required String title,
    String? description,
    required String unit,
    required int goalQuantity,
    required List<GroupBuyTier> tiers,
    required DateTime deadline,
    GroupBuyRecurrence recurrence = GroupBuyRecurrence.none,
    String? pickup,
    String? storeItemId,
  }) =>
      _after(_repo.create(
        territoryId: territoryId,
        title: title,
        description: description,
        unit: unit,
        goalQuantity: goalQuantity,
        tiers: tiers,
        deadline: deadline,
        recurrence: recurrence,
        pickup: pickup,
        storeItemId: storeItemId,
      ));

  Future<GroupBuyDetail> join(String id, int quantity) => _after(_repo.join(id, quantity));

  Future<GroupBuyDetail> leave(String id) => _after(_repo.leave(id));

  Future<GroupBuyDetail> setRecurrence(String id, GroupBuyRecurrence recurrence) => _after(_repo.setRecurrence(id, recurrence));

  Future<GroupBuyDetail> setPickup(String id, String pickup) => _after(_repo.setPickup(id, pickup));

  Future<GroupBuyDetail> setNextItems(String id, List<String> items) => _after(_repo.setNextItems(id, items));

  Future<GroupBuyDetail> voteNextItems(String id, List<String> items) => _after(_repo.voteNextItems(id, items));

  Future<GroupBuyDetail> confirm(String id) => _after(_repo.confirm(id));

  Future<GroupBuyDetail> cancel(String id) => _after(_repo.cancel(id));

  /// Envia as fotos e vídeos novos da compra e atualiza detalhe e listas.
  Future<void> saveMedia(String groupBuyId, MediaDraft draft) async {
    if (!draft.changed) return;
    final saved = await draft.save(_ref.read(mediaRepositoryProvider), 'group-buy', groupBuyId);
    if (saved == null) return;
    _ref.invalidate(groupBuyDetailProvider(groupBuyId));
    _ref.invalidate(groupBuysListProvider);
  }

  Future<GroupBuyDetail> _after(Future<GroupBuyDetail> action) async {
    final detail = await action;
    final territoryId = detail.groupBuy.territoryId;
    _ref.invalidate(groupBuyDetailProvider(detail.groupBuy.id));
    _ref.invalidate(groupBuysListProvider((territoryId: territoryId, mine: true)));
    _ref.invalidate(groupBuysListProvider((territoryId: territoryId, mine: false)));
    return detail;
  }
}

final groupBuysActionsProvider = Provider<GroupBuysActions>((ref) => GroupBuysActions(ref));
