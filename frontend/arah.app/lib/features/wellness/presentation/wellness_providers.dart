import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../../../core/providers/paged_list.dart';
import '../../media/presentation/media_draft.dart';
import '../../media/presentation/media_providers.dart';
import '../data/wellness.dart';
import '../data/wellness_repository.dart';

final wellnessRepositoryProvider = Provider<WellnessRepository>(
  (ref) => WellnessRepository(client: ref.watch(bffClientProvider)),
);

/// Regras em vigor (taxa, prazos, tetos, categorias), vindas da configuração do deploy.
final wellnessSettingsProvider = FutureProvider.autoDispose<WellnessSettings>(
  (ref) => ref.watch(wellnessRepositoryProvider).settings(),
);

Future<PagedResult<T>> _paged<T>(Future<WellnessPage<T>> page) async {
  final p = await page;
  return (items: p.items, hasMore: p.hasMore);
}

typedef WellnessListKey = ({String territoryId, bool mine});
typedef WellnessOfferingsKey = ({String territoryId, bool mine, String? category});

/// Espaços ativos (`mine: false`) ou os meus.
final wellnessSpacesProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<WellnessSpace>, PagedListState<WellnessSpace>, WellnessListKey>((ref, key) {
  final repo = ref.watch(wellnessRepositoryProvider);
  return PagedListNotifier<WellnessSpace>((page) => _paged(repo.spaces(key.territoryId, mine: key.mine, page: page)), (s) => s.id);
});

/// Serviços ativos (com filtro de categoria) ou os meus.
final wellnessOfferingsProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<WellnessOffering>, PagedListState<WellnessOffering>, WellnessOfferingsKey>((ref, key) {
  final repo = ref.watch(wellnessRepositoryProvider);
  return PagedListNotifier<WellnessOffering>(
    (page) => _paged(repo.offerings(key.territoryId, mine: key.mine, category: key.category, page: page)),
    (o) => o.id,
  );
});

/// Meus agendamentos: próximos (`mine: false`) ou passados (`mine: true`).
final wellnessBookingsProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<WellnessBooking>, PagedListState<WellnessBooking>, WellnessListKey>((ref, key) {
  final repo = ref.watch(wellnessRepositoryProvider);
  return PagedListNotifier<WellnessBooking>((page) => _paged(repo.bookings(key.territoryId, past: key.mine, page: page)), (b) => b.id);
});

final wellnessSpaceProvider = FutureProvider.autoDispose.family<WellnessSpace, String>(
  (ref, id) => ref.watch(wellnessRepositoryProvider).space(id),
);

final wellnessOfferingProvider = FutureProvider.autoDispose.family<WellnessOffering, String>(
  (ref, id) => ref.watch(wellnessRepositoryProvider).offering(id),
);

final wellnessMySessionsProvider = FutureProvider.autoDispose.family<List<WellnessSession>, String>(
  (ref, territoryId) => ref.watch(wellnessRepositoryProvider).mySessions(territoryId),
);

final wellnessReceivablesProvider = FutureProvider.autoDispose.family<WellnessReceivables, String>(
  (ref, territoryId) => ref.watch(wellnessRepositoryProvider).receivables(territoryId),
);

final wellnessSessionBookingsProvider = FutureProvider.autoDispose.family<List<WellnessBooking>, String>(
  (ref, sessionId) => ref.watch(wellnessRepositoryProvider).sessionBookings(sessionId),
);

/// Pedidos de outros profissionais para atender no espaço, em páginas.
final wellnessSpaceRequestsProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<WellnessOffering>, PagedListState<WellnessOffering>, String>((ref, spaceId) {
  final repo = ref.watch(wellnessRepositoryProvider);
  return PagedListNotifier<WellnessOffering>((page) => _paged(repo.spaceRequests(spaceId, page: page)), (o) => o.id);
});

/// Avaliações do serviço, mais recentes primeiro, em páginas.
final wellnessReviewsProvider = StateNotifierProvider.autoDispose
    .family<PagedListNotifier<WellnessReview>, PagedListState<WellnessReview>, String>((ref, offeringId) {
  final repo = ref.watch(wellnessRepositoryProvider);
  return PagedListNotifier<WellnessReview>((page) => _paged(repo.reviews(offeringId, page: page)), (r) => r.id);
});

/// Ações que sobrevivem à tela: listas e detalhes se atualizam mesmo se a pessoa já saiu.
class WellnessActions {
  WellnessActions(this._ref);

  final Ref _ref;

  WellnessRepository get _repo => _ref.read(wellnessRepositoryProvider);

  Future<WellnessSpace> saveSpace({
    String? id,
    required String territoryId,
    required String name,
    String? description,
    String? address,
    List<String> categories = const [],
    bool openToProviders = false,
    bool active = true,
  }) async {
    final space = await _repo.saveSpace(
      id: id,
      territoryId: territoryId,
      name: name,
      description: description,
      address: address,
      categories: categories,
      openToProviders: openToProviders,
      active: active,
    );
    _ref.invalidate(wellnessSpaceProvider(space.id));
    _ref.invalidate(wellnessSpacesProvider);
    return space;
  }

  Future<WellnessOffering> saveOffering({
    String? id,
    required String territoryId,
    String? spaceId,
    required String title,
    required String category,
    String? description,
    required WellnessFormat format,
    required int durationMinutes,
    required int capacity,
    required int priceCents,
    required WellnessPaymentMode paymentMode,
    required WellnessAudience audience,
    required int cancellationHours,
    bool active = true,
  }) async {
    final offering = await _repo.saveOffering(
      id: id,
      territoryId: territoryId,
      spaceId: spaceId,
      title: title,
      category: category,
      description: description,
      format: format,
      durationMinutes: durationMinutes,
      capacity: capacity,
      priceCents: priceCents,
      paymentMode: paymentMode,
      audience: audience,
      cancellationHours: cancellationHours,
      active: active,
    );
    _ref.invalidate(wellnessOfferingProvider(offering.id));
    _ref.invalidate(wellnessOfferingsProvider);
    if (spaceId != null) _ref.invalidate(wellnessSpaceProvider(spaceId));
    return offering;
  }

  Future<WellnessSession> addSession(String territoryId, String offeringId, DateTime startsAt) async {
    final session = await _repo.addSession(offeringId, startsAt);
    _afterSession(territoryId, session);
    return session;
  }

  /// Abre o horário e repete por [weeks] semanas.
  Future<WellnessSessionBatch> addSessions(String territoryId, WellnessOffering offering, DateTime startsAt, int weeks) async {
    final batch = await _repo.addSessions(offering.id, startsAt, weeks);
    _ref.invalidate(wellnessOfferingProvider(offering.id));
    _ref.invalidate(wellnessMySessionsProvider(territoryId));
    if (offering.spaceId != null) _ref.invalidate(wellnessSpaceProvider(offering.spaceId!));
    return batch;
  }

  Future<WellnessOffering> decideSpaceRequest(String spaceId, WellnessOffering offering, {required bool approve}) async {
    final decided = await _repo.decideSpaceRequest(offering.id, approve: approve);
    _ref.invalidate(wellnessSpaceRequestsProvider(spaceId));
    _ref.invalidate(wellnessSpaceProvider(spaceId));
    _ref.invalidate(wellnessOfferingsProvider);
    return decided;
  }

  Future<WellnessReview> review(String territoryId, WellnessBooking booking, {required int rating, String? comment}) async {
    final review = await _repo.review(booking.id, rating: rating, comment: comment);
    _ref.invalidate(wellnessReviewsProvider(booking.offeringId));
    _ref.invalidate(wellnessOfferingProvider(booking.offeringId));
    _ref.invalidate(wellnessBookingsProvider((territoryId: territoryId, mine: true)));
    return review;
  }

  /// Troca as fotos do espaço ou do serviço (só quando mudaram).
  Future<void> saveMedia({String? spaceId, String? offeringId, required MediaDraft draft}) async {
    if (!draft.changed) return;
    final owner = spaceId != null ? 'wellness-space' : 'wellness-offering';
    final saved = await draft.save(_ref.read(mediaRepositoryProvider), owner, spaceId ?? offeringId!);
    if (saved == null) return;
    if (spaceId != null) {
      _ref.invalidate(wellnessSpaceProvider(spaceId));
      _ref.invalidate(wellnessSpacesProvider);
    } else {
      _ref.invalidate(wellnessOfferingProvider(offeringId!));
      _ref.invalidate(wellnessOfferingsProvider);
    }
  }

  Future<WellnessSession> cancelSession(String territoryId, WellnessSession session) async {
    final cancelled = await _repo.cancelSession(session.id);
    _afterSession(territoryId, cancelled);
    _ref.invalidate(wellnessSessionBookingsProvider(session.id));
    _ref.invalidate(wellnessReceivablesProvider(territoryId));
    return cancelled;
  }

  Future<WellnessBooking> book(String territoryId, WellnessSession session) =>
      _afterBooking(territoryId, _repo.book(session.id), session.offeringId, session.spaceId);

  Future<WellnessBooking> pay(String territoryId, WellnessBooking booking) =>
      _afterBooking(territoryId, _repo.pay(booking.id), booking.offeringId, null);

  Future<WellnessBooking> confirmPayment(String territoryId, WellnessBooking booking) =>
      _afterBooking(territoryId, _repo.confirmPayment(booking.id), booking.offeringId, null);

  Future<WellnessBooking> cancelBooking(String territoryId, WellnessBooking booking, {bool requireRefund = false}) async {
    final cancelled =
        await _afterBooking(territoryId, _repo.cancelBooking(booking.id, requireRefund: requireRefund), booking.offeringId, null);
    _ref.invalidate(wellnessSessionBookingsProvider(booking.sessionId));
    _ref.invalidate(wellnessReceivablesProvider(territoryId));
    return cancelled;
  }

  void _afterSession(String territoryId, WellnessSession session) {
    _ref.invalidate(wellnessOfferingProvider(session.offeringId));
    _ref.invalidate(wellnessMySessionsProvider(territoryId));
    if (session.spaceId != null) _ref.invalidate(wellnessSpaceProvider(session.spaceId!));
  }

  Future<WellnessBooking> _afterBooking(String territoryId, Future<WellnessBooking> action, String offeringId, String? spaceId) async {
    final booking = await action;
    _ref.invalidate(wellnessOfferingProvider(offeringId));
    if (spaceId != null) _ref.invalidate(wellnessSpaceProvider(spaceId));
    _ref.invalidate(wellnessBookingsProvider((territoryId: territoryId, mine: false)));
    _ref.invalidate(wellnessBookingsProvider((territoryId: territoryId, mine: true)));
    return booking;
  }
}

final wellnessActionsProvider = Provider<WellnessActions>((ref) => WellnessActions(ref));
