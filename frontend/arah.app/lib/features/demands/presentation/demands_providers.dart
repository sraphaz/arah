import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../data/demand.dart';
import '../data/demands_repository.dart';
import '../data/weekly_slot.dart';
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_providers.dart';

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
    this.loadMoreFailed = false,
    this.error,
  });

  final List<Demand> items;
  final bool hasMore;
  final int pagesLoaded;
  final bool isLoading;
  final bool isLoadingMore;

  /// A última tentativa de carregar a próxima página falhou (a tela avisa e deixa tentar de novo).
  final bool loadMoreFailed;
  final Object? error;

  DemandsListState copyWith({
    List<Demand>? items,
    bool? hasMore,
    int? pagesLoaded,
    bool? isLoading,
    bool? isLoadingMore,
    bool? loadMoreFailed,
    Object? error,
  }) =>
      DemandsListState(
        items: items ?? this.items,
        hasMore: hasMore ?? this.hasMore,
        pagesLoaded: pagesLoaded ?? this.pagesLoaded,
        isLoading: isLoading ?? this.isLoading,
        isLoadingMore: isLoadingMore ?? this.isLoadingMore,
        loadMoreFailed: loadMoreFailed ?? this.loadMoreFailed,
        error: error,
      );
}

/// `direction`: null = pedidos e ofertas; `Need` = só pedidos; `Offer` = só ofertas; `Trade` = trocas (abertas ou minhas).
typedef DemandsListKey = ({String territoryId, bool mine, String? direction, DemandsFilter filter});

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
    state = state.copyWith(isLoading: true, isLoadingMore: false, loadMoreFailed: false, error: null);
    try {
      final page = await _repo.list(key.territoryId, mine: key.mine, direction: key.direction, filter: key.filter);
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
    state = state.copyWith(isLoadingMore: true, loadMoreFailed: false, error: state.error);
    try {
      final page = await _repo.list(key.territoryId, mine: key.mine, page: next, direction: key.direction, filter: key.filter);
      if (!mounted || generation != _generation) return;
      final seen = state.items.map((d) => d.id).toSet();
      state = state.copyWith(
        items: [...state.items, ...page.items.where((d) => !seen.contains(d.id))],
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

final demandsListProvider = StateNotifierProvider.autoDispose
    .family<DemandsListNotifier, DemandsListState, DemandsListKey>(
  (ref, key) => DemandsListNotifier(ref.watch(demandsRepositoryProvider), key),
);

/// Detalhe de um pedido com as ofertas que a pessoa pode ver.
final demandDetailProvider = FutureProvider.autoDispose.family<DemandDetail, String>(
  (ref, demandId) => ref.watch(demandsRepositoryProvider).get(demandId),
);

/// Trocas dos vizinhos que combinam com uma troca minha. Recarrega quando a pessoa responde a uma delas.
final tradeMatchesProvider = FutureProvider.autoDispose.family<List<TradeMatch>, String>((ref, tradeId) {
  ref.watch(demandsRevisionProvider);
  return ref.watch(demandsRepositoryProvider).matches(tradeId);
});

/// Ações sobre pedidos que sobrevivem à tela: a resposta pode chegar depois que a
/// pessoa fechou o formulário ou voltou para a lista, e as listas e o detalhe
/// ainda assim ficam atualizados.
class DemandsActions {
  DemandsActions(this._ref);

  final Ref _ref;

  DemandsRepository get _repo => _ref.read(demandsRepositoryProvider);

  Future<DemandDetail> create({
    required String territoryId,
    required String kind,
    required String title,
    String? description,
    String? category,
    int? budgetCents,
    DateTime? neededBy,
    String visibility = 'Public',
    String direction = 'Need',
    String? wants,
    String? offerMode,
    String? conditions,
    List<WeeklySlot> weeklySlots = const [],
  }) =>
      _after(_repo.create(
        territoryId: territoryId,
        kind: kind,
        title: title,
        description: description,
        category: category,
        budgetCents: budgetCents,
        neededBy: neededBy,
        visibility: visibility,
        direction: direction,
        wants: wants,
        offerMode: offerMode,
        conditions: conditions,
        weeklySlots: weeklySlots,
      ));

  Future<DemandDetail> setWeeklySlots(String demandId, List<WeeklySlot> slots) =>
      _after(_repo.setWeeklySlots(demandId, slots));

  Future<DemandDetail> offer(String demandId, {required String message, int? priceCents, String? availability}) =>
      _after(_repo.offer(demandId, message: message, priceCents: priceCents, availability: availability));

  Future<DemandDetail> accept(String demandId, String offerId) => _after(_repo.accept(demandId, offerId));

  Future<DemandDetail> decline(String demandId, String offerId) => _after(_repo.decline(demandId, offerId));

  Future<DemandDetail> withdraw(String demandId, String offerId) => _after(_repo.withdraw(demandId, offerId));

  Future<DemandDetail> proposeCounter(String demandId, String offerId, DemandCounter counter) =>
      _after(_repo.proposeCounter(demandId, offerId, counter));

  Future<DemandDetail> acceptCounter(String demandId, String offerId, String counterId) =>
      _after(_repo.acceptCounter(demandId, offerId, counterId));

  Future<DemandDetail> declineCounter(String demandId, String offerId, String counterId) =>
      _after(_repo.declineCounter(demandId, offerId, counterId));

  Future<DemandDetail> cancel(String demandId) => _after(_repo.cancel(demandId));

  Future<DemandDetail> fulfill(String demandId) => _after(_repo.fulfill(demandId));

  /// Envia as fotos e vídeos novos do pedido e atualiza detalhe e listas.
  Future<void> saveMedia(String demandId, MediaDraft draft) async {
    if (!draft.changed) return;
    final saved = await draft.save(_ref.read(mediaRepositoryProvider), 'demand', demandId);
    if (saved == null) return;
    _ref.invalidate(demandDetailProvider(demandId));
    _ref.invalidate(demandsListProvider);
  }

  /// Envia as fotos da oferta que a pessoa fez e espera o detalhe atualizado: só então dá para
  /// editar de novo, já a partir das fotos salvas.
  Future<void> saveOfferMedia(String demandId, String offerId, MediaDraft draft) async {
    if (!draft.changed) return;
    final sending = _ref.read(offerPhotosSendingProvider.notifier);
    sending.state = {...sending.state, offerId};
    try {
      await draft.save(_ref.read(mediaRepositoryProvider), 'demand-offer', offerId);
      try {
        _ref.invalidate(demandDetailProvider(demandId));
        await _ref.read(demandDetailProvider(demandId).future);
      } catch (_) {
        // As fotos já estão salvas; a tela mostra o próprio erro de carregamento, se estiver aberta.
      }
    } finally {
      sending.state = sending.state.difference({offerId});
    }
  }

  Future<DemandDetail> _after(Future<DemandDetail> action) async {
    final detail = await action;
    _ref.invalidate(demandDetailProvider(detail.demand.id));
    // Todas as listas (abertas, minhas e cada filtro) se atualizam.
    _ref.invalidate(demandsListProvider);
    // Quem mostra pedidos fora das listas (Meu Território) observa esta revisão.
    _ref.read(demandsRevisionProvider.notifier).state++;
    return detail;
  }
}

/// Ofertas com fotos subindo agora. Vale para o app todo: o envio continua se a tela fechar, e abrir a
/// oferta de novo não pode deixar uma lista de fotos passar por cima da outra.
final offerPhotosSendingProvider = StateProvider<Set<String>>((ref) => const {});

/// Muda a cada pedido criado, oferecido, aceito ou concluído: telas que guardam pedidos
/// fora de [demandsListProvider] observam isto para recarregar.
final demandsRevisionProvider = StateProvider<int>((ref) => 0);

final demandsActionsProvider = Provider<DemandsActions>((ref) => DemandsActions(ref));
