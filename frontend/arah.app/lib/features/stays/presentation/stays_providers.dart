import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../data/stay.dart';
import '../data/stays_repository.dart';
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_providers.dart';

final staysRepositoryProvider = Provider<StaysRepository>(
  (ref) => StaysRepository(client: ref.watch(bffClientProvider)),
);

/// Lista em páginas (hospedagens ou pedidos).
class StayListState<T> {
  const StayListState({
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

  StayListState<T> copyWith({
    List<T>? items,
    bool? hasMore,
    int? pagesLoaded,
    bool? isLoading,
    bool? isLoadingMore,
    bool? loadMoreFailed,
    Object? error,
  }) =>
      StayListState<T>(
        items: items ?? this.items,
        hasMore: hasMore ?? this.hasMore,
        pagesLoaded: pagesLoaded ?? this.pagesLoaded,
        isLoading: isLoading ?? this.isLoading,
        isLoadingMore: isLoadingMore ?? this.isLoadingMore,
        loadMoreFailed: loadMoreFailed ?? this.loadMoreFailed,
        error: error,
      );
}

class StayListNotifier<T> extends StateNotifier<StayListState<T>> {
  StayListNotifier(this._load, this._id) : super(StayListState<T>(isLoading: true)) {
    refresh();
  }

  final Future<StayPage<T>> Function(int page) _load;
  final String Function(T) _id;

  /// Cada recarga começa uma geração nova; resposta de geração velha é descartada.
  int _generation = 0;

  Future<void> refresh() async {
    final generation = ++_generation;
    state = state.copyWith(isLoading: true, isLoadingMore: false, loadMoreFailed: false, error: null);
    try {
      final page = await _load(1);
      if (!mounted || generation != _generation) return;
      state = StayListState<T>(items: page.items, hasMore: page.hasMore, pagesLoaded: 1);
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

typedef StayListKey = ({String territoryId, bool mine});

/// Hospedagens ativas do território (`mine: false`) ou as que eu hospedo (`mine: true`).
final stayListingsProvider = StateNotifierProvider.autoDispose
    .family<StayListNotifier<StayListing>, StayListState<StayListing>, StayListKey>((ref, key) {
  final repo = ref.watch(staysRepositoryProvider);
  return StayListNotifier<StayListing>((page) => repo.list(key.territoryId, mine: key.mine, page: page), (l) => l.id);
});

/// Pedidos que fiz (`mine: false`) ou que recebi como quem hospeda (`mine: true`).
final stayRequestsProvider = StateNotifierProvider.autoDispose
    .family<StayListNotifier<StayRequest>, StayListState<StayRequest>, StayListKey>((ref, key) {
  final repo = ref.watch(staysRepositoryProvider);
  return StayListNotifier<StayRequest>((page) => repo.requests(key.territoryId, asHost: key.mine, page: page), (r) => r.id);
});

final stayDetailProvider = FutureProvider.autoDispose.family<StayListing, String>(
  (ref, id) => ref.watch(staysRepositoryProvider).get(id),
);

/// Ações que sobrevivem à tela: listas e detalhe se atualizam mesmo que a pessoa já tenha saído.
class StaysActions {
  StaysActions(this._ref);

  final Ref _ref;

  StaysRepository get _repo => _ref.read(staysRepositoryProvider);

  Future<StayListing> save({
    String? id,
    required String territoryId,
    required String title,
    String? description,
    required StayKind kind,
    required int maxGuests,
    required int nightlyPriceCents,
    required int minNights,
    String? houseRules,
    bool active = true,
    int cleaningFeeCents = 0,
    bool instantBook = false,
    String? checkInInstructions,
  }) async {
    final listing = await _repo.save(
      id: id,
      territoryId: territoryId,
      title: title,
      description: description,
      kind: kind,
      maxGuests: maxGuests,
      nightlyPriceCents: nightlyPriceCents,
      minNights: minNights,
      houseRules: houseRules,
      active: active,
      cleaningFeeCents: cleaningFeeCents,
      instantBook: instantBook,
      checkInInstructions: checkInInstructions,
    );
    _ref.invalidate(stayDetailProvider(listing.id));
    _invalidateListings(listing.territoryId);
    return listing;
  }

  /// Envia as fotos e vídeos novos do anúncio e atualiza detalhe, listas e viagens (capa).
  Future<void> saveMedia(StayListing listing, MediaDraft draft) async {
    if (!draft.changed) return;
    final saved = await draft.save(_ref.read(mediaRepositoryProvider), 'stay-listing', listing.id);
    if (saved == null) return;
    _ref.invalidate(stayDetailProvider(listing.id));
    _invalidateListings(listing.territoryId);
    _ref.invalidate(stayRequestsProvider);
  }

  Future<StayListing> setStatus(String id, {required bool active}) async {
    final listing = await _repo.setStatus(id, active: active);
    _ref.invalidate(stayDetailProvider(listing.id));
    _invalidateListings(listing.territoryId);
    return listing;
  }

  Future<StayRequest> request(String listingId,
          {required DateTime checkIn, required DateTime checkOut, required int guests, String? message}) =>
      _after(_repo.request(listingId, checkIn: checkIn, checkOut: checkOut, guests: guests, message: message));

  Future<StayRequest> accept(String requestId) => _after(_repo.accept(requestId));

  Future<StayRequest> decline(String requestId) => _after(_repo.decline(requestId));

  Future<StayRequest> cancel(String requestId) => _after(_repo.cancel(requestId));

  Future<StayRequest> checkIn(String requestId) => _after(_repo.checkIn(requestId));

  Future<StayRequest> checkOut(String requestId) => _after(_repo.checkOut(requestId));

  Future<StayRequest> _after(Future<StayRequest> action) async {
    final request = await action;
    _ref.invalidate(stayDetailProvider(request.listingId));
    _ref.invalidate(stayRequestsProvider((territoryId: request.territoryId, mine: true)));
    _ref.invalidate(stayRequestsProvider((territoryId: request.territoryId, mine: false)));
    return request;
  }

  void _invalidateListings(String territoryId) {
    _ref.invalidate(stayListingsProvider((territoryId: territoryId, mine: true)));
    _ref.invalidate(stayListingsProvider((territoryId: territoryId, mine: false)));
  }
}

final staysActionsProvider = Provider<StaysActions>((ref) => StaysActions(ref));
