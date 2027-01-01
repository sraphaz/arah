import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../../../core/providers/paged_list.dart';
import '../data/stay.dart';
import '../data/stays_repository.dart';
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_providers.dart';
import '../../numbers/presentation/owner_numbers_section.dart';

final staysRepositoryProvider = Provider<StaysRepository>(
  (ref) => StaysRepository(client: ref.watch(bffClientProvider)),
);

/// Lista em páginas (hospedagens ou pedidos).
typedef StayListState<T> = PagedListState<T>;
typedef StayListNotifier<T> = PagedListNotifier<T>;

/// Adapta a página de hospedagem ao formato da lista paginada.
Future<PagedResult<T>> _paged<T>(Future<StayPage<T>> page) async {
  final p = await page;
  return (items: p.items, hasMore: p.hasMore);
}

/// O que a pessoa procura em Explorar. Vale para a lista, o mapa e a reserva, enquanto Hospedagem está aberta.
final staySearchProvider = StateProvider.autoDispose<StaySearch>((ref) => noStaySearch);

typedef StayListKey = ({String territoryId, bool mine});

/// Hospedagens ativas do território (`mine: false`) ou as que eu hospedo (`mine: true`).
final stayListingsProvider = StateNotifierProvider.autoDispose
    .family<StayListNotifier<StayListing>, StayListState<StayListing>, StayListKey>((ref, key) {
  final repo = ref.watch(staysRepositoryProvider);
  // As minhas aparecem sempre, livres ou não.
  final search = key.mine ? noStaySearch : ref.watch(staySearchProvider);
  return StayListNotifier<StayListing>(
    (page) => _paged(repo.list(key.territoryId, mine: key.mine, page: page, search: search)),
    (l) => l.id,
  );
});

/// As que salvei no território, a última primeiro.
final stayFavoritesProvider = StateNotifierProvider.autoDispose
    .family<StayListNotifier<StayListing>, StayListState<StayListing>, String>((ref, territoryId) {
  final repo = ref.watch(staysRepositoryProvider);
  return StayListNotifier<StayListing>((page) => _paged(repo.favorites(territoryId, page: page)), (l) => l.id);
});

/// Pedidos que fiz (`mine: false`) ou que recebi como quem hospeda (`mine: true`).
final stayRequestsProvider = StateNotifierProvider.autoDispose
    .family<StayListNotifier<StayRequest>, StayListState<StayRequest>, StayListKey>((ref, key) {
  final repo = ref.watch(staysRepositoryProvider);
  return StayListNotifier<StayRequest>((page) => _paged(repo.requests(key.territoryId, asHost: key.mine, page: page)), (r) => r.id);
});

final stayDetailProvider = FutureProvider.autoDispose.family<StayListing, String>(
  (ref, id) => ref.watch(staysRepositoryProvider).get(id),
);

/// O que disse quem se hospedou, as avaliações mais novas primeiro.
final stayReviewsProvider = StateNotifierProvider.autoDispose
    .family<StayListNotifier<StayReview>, StayListState<StayReview>, String>((ref, listingId) {
  final repo = ref.watch(staysRepositoryProvider);
  return StayListNotifier<StayReview>((page) => _paged(repo.reviews(listingId, page: page)), (r) => r.id);
});

typedef StayMapKey = ({String territoryId, StayArea area});

/// Hospedagens do território marcadas no pedaço do mapa que a pessoa está olhando.
final stayMapProvider = FutureProvider.autoDispose.family<StayPage<StayListing>, StayMapKey>(
  (ref, key) => ref.watch(staysRepositoryProvider).list(key.territoryId, area: key.area, search: ref.watch(staySearchProvider)),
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
    Set<StayAmenity>? amenities,
    int? weekPriceCents,
    int? monthPriceCents,
    int? instantMaxNights,
    int? instantMinNoticeDays,
    bool? instantVerifiedOnly,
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
      amenities: amenities,
      weekPriceCents: weekPriceCents,
      monthPriceCents: monthPriceCents,
      instantMaxNights: instantMaxNights,
      instantMinNoticeDays: instantMinNoticeDays,
      instantVerifiedOnly: instantVerifiedOnly,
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

  /// Marca o lugar no mapa ou, com [point] nulo, tira a hospedagem de lá.
  Future<StayListing> saveLocation(String id, StayLocation? point) async {
    final listing = point == null ? await _repo.removeLocation(id) : await _repo.setLocation(id, point);
    _ref.invalidate(stayDetailProvider(listing.id));
    _invalidateListings(listing.territoryId);
    return listing;
  }

  /// Salva ou tira das salvas e só termina com o detalhe relido: antes disso o marcador ainda diria o contrário. Relê
  /// também quando dá erro, porque a API pode ter gravado e só a resposta se perdido.
  Future<void> setFavorite(StayListing listing, {required bool favorite}) async {
    try {
      await _repo.setFavorite(listing.id, favorite: favorite);
    } finally {
      _ref.invalidate(stayDetailProvider(listing.id));
      _ref.invalidate(stayFavoritesProvider(listing.territoryId));
      try {
        await _ref.read(stayDetailProvider(listing.id).future);
      } catch (_) {
        // A própria tela mostra que o detalhe não carregou.
      }
    }
  }

  /// Avalia a estadia. Relê também quando dá erro: a API pode ter gravado e só a resposta se perdido, e então não dá
  /// mais para avaliar.
  Future<void> review(StayRequest request, {required int rating, String? comment}) async {
    try {
      await _repo.review(request.id, rating: rating, comment: comment);
    } finally {
      _ref.invalidate(stayRequestsProvider((territoryId: request.territoryId, mine: false)));
      _ref.invalidate(stayReviewsProvider(request.listingId));
      _ref.invalidate(stayDetailProvider(request.listingId));
      _ref.invalidate(stayFavoritesProvider(request.territoryId));
      _invalidateListings(request.territoryId);
    }
  }

  Future<StayListing> setStatus(String id, {required bool active}) async {
    final listing = await _repo.setStatus(id, active: active);
    _ref.invalidate(stayDetailProvider(listing.id));
    _invalidateListings(listing.territoryId);
    return listing;
  }

  Future<StayListing> block(String id, {required DateTime from, required DateTime to}) =>
      _afterCalendar(id, _repo.block(id, from: from, to: to));

  Future<StayListing> unblock(String id, String blockId) => _afterCalendar(id, _repo.unblock(id, blockId));

  /// Relê a agenda também quando dá erro: a API pode ter gravado e só a resposta se perdido, ou o período
  /// mudou noutro aparelho. As buscas por data dependem da agenda e também são relidas.
  Future<StayListing> _afterCalendar(String id, Future<StayListing> action) async {
    try {
      return await action;
    } finally {
      _ref.invalidate(stayDetailProvider(id));
      _ref.invalidate(stayListingsProvider);
      _ref.invalidate(stayMapProvider);
    }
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
    // Aceitar, reservar ou cancelar muda o que está livre na busca por data.
    _ref.invalidate(stayListingsProvider((territoryId: request.territoryId, mine: false)));
    _ref.invalidate(stayMapProvider);
    // A família inteira, e não a deste território: assim só relê o quadro que estiver aberto.
    _ref.invalidate(ownerNumbersProvider);
    return request;
  }

  void _invalidateListings(String territoryId) {
    _ref.invalidate(stayListingsProvider((territoryId: territoryId, mine: true)));
    _ref.invalidate(stayListingsProvider((territoryId: territoryId, mine: false)));
    _ref.invalidate(stayMapProvider);
  }
}

final staysActionsProvider = Provider<StaysActions>((ref) => StaysActions(ref));
