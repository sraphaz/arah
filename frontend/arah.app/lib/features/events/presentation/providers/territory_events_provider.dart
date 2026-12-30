import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/config/constants.dart';
import '../../../../core/providers/app_providers.dart';
import '../../data/models/event_item.dart';
import '../../data/repositories/events_repository.dart';
import '../../../home/presentation/providers/territory_attention_providers.dart';

final eventsRepositoryProvider = Provider<EventsRepository>((ref) {
  return EventsRepository(client: ref.watch(bffClientProvider));
});

/// Estado da lista de eventos: itens, página, hasMore, loading, error.
class TerritoryEventsState {
  const TerritoryEventsState({
    this.items = const [],
    this.page = 1,
    this.hasMore = false,
    this.isLoading = false,
    this.error,
  });

  final List<EventItem> items;
  final int page;
  final bool hasMore;
  final bool isLoading;
  final Object? error;

  static const initial = TerritoryEventsState();
}

class TerritoryEventsNotifier extends StateNotifier<TerritoryEventsState> {
  TerritoryEventsNotifier(this._ref, this.territoryId) : super(TerritoryEventsState.initial) {
    if (territoryId != null && territoryId!.isNotEmpty) {
      loadPage(1, append: false);
    }
  }

  final Ref _ref;
  final String? territoryId;

  EventsRepository get _repo => _ref.read(eventsRepositoryProvider);

  Future<void> loadPage(int pageNumber, {required bool append}) async {
    final tid = territoryId ?? '';
    if (tid.isEmpty) return;

    state = TerritoryEventsState(
      items: append ? state.items : [],
      page: state.page,
      hasMore: state.hasMore,
      isLoading: true,
      error: null,
    );
    try {
      final page = await _repo.getTerritoryEvents(
        territoryId: tid,
        pageNumber: pageNumber,
        pageSize: AppConstants.defaultPageSize,
      );
      state = TerritoryEventsState(
        items: append ? [...state.items, ...page.items] : page.items,
        page: pageNumber,
        hasMore: page.hasMore,
        isLoading: false,
        error: null,
      );
    } catch (e) {
      state = TerritoryEventsState(
        items: state.items,
        page: state.page,
        hasMore: state.hasMore,
        isLoading: false,
        error: e,
      );
    }
  }

  Future<void> refresh() async {
    if (territoryId == null || territoryId!.isEmpty) return;
    await loadPage(1, append: false);
  }

  Future<void> loadMore() async {
    if (state.isLoading || !state.hasMore) return;
    await loadPage(state.page + 1, append: true);
  }

  /// Cria um evento no território ativo e recarrega a lista.
  Future<EventItem> createEvent({
    required String title,
    String? description,
    required DateTime startsAtUtc,
    DateTime? endsAtUtc,
    String? locationLabel,
    List<String> mediaIds = const [],
    bool tradeFair = false,
  }) async {
    final tid = territoryId ?? '';
    if (tid.isEmpty) {
      throw StateError('Território ativo não definido.');
    }
    final created = await _repo.createEvent(
      territoryId: tid,
      title: title,
      description: description,
      startsAtUtc: startsAtUtc,
      endsAtUtc: endsAtUtc,
      locationLabel: locationLabel,
      // A primeira foto é a capa; as outras vão como adicionais.
      coverMediaId: mediaIds.isEmpty ? null : mediaIds.first,
      additionalMediaIds: mediaIds.length > 1 ? mediaIds.sublist(1) : const [],
      tradeFair: tradeFair,
    );
    _ref.invalidate(tradeFairsProvider(tid));
    _ref.invalidate(upcomingEventsProvider(tid));
    await loadPage(1, append: false);
    return created;
  }

  /// Eventos abertos de fora da lista (próximos, feiras de trocas) em que a pessoa mexeu: o detalhe os
  /// procura por [byId].
  final _outsideList = <String, EventItem>{};

  void _replace(EventItem updated) {
    if (state.items.every((e) => e.id != updated.id)) _outsideList[updated.id] = updated;
    state = TerritoryEventsState(
      items: [for (final e in state.items) e.id == updated.id ? updated : e],
      page: state.page,
      hasMore: state.hasMore,
      isLoading: state.isLoading,
      error: state.error,
    );
  }

  EventItem? byId(String id) {
    for (final e in state.items) {
      if (e.id == id) return e;
    }
    return _outsideList[id];
  }

  /// Marca participação (INTERESTED ou CONFIRMED) e atualiza o item na lista. Numa feira de trocas,
  /// [bringing] diz o que a pessoa vai levar.
  Future<void> participate(EventItem item, String status, {String? bringing}) async {
    if (territoryId == null || territoryId!.isEmpty) return;
    await _repo.participate(eventId: item.id, status: status, bringing: bringing);
    if (mounted) _replace((byId(item.id) ?? item).withParticipation(status, bringing: bringing));
  }

  /// Desiste do evento (tira interesse ou presença).
  Future<void> withdraw(EventItem item) async {
    await _repo.withdraw(item.id);
    if (mounted) _replace((byId(item.id) ?? item).withParticipation(null));
  }

  /// Cancela o evento (quem criou ou a curadoria).
  Future<void> cancel(EventItem item) async {
    await _repo.cancel(item.id);
    _ref.invalidate(upcomingEventsProvider(item.territoryId));
    _ref.invalidate(tradeFairsProvider(item.territoryId));
    if (mounted) _replace((byId(item.id) ?? item).copyWith(status: 'CANCELED'));
  }
}

/// Participantes de um evento (lista viva só enquanto o detalhe está aberto).
final eventParticipantsProvider = FutureProvider.autoDispose
    .family<List<EventParticipant>, String>(
  (ref, eventId) => ref.watch(eventsRepositoryProvider).participants(eventId),
);

/// As próximas feiras de trocas do território (tela Trocas).
final tradeFairsProvider = FutureProvider.autoDispose.family<List<EventItem>, String>(
  (ref, territoryId) => ref.watch(eventsRepositoryProvider).tradeFairs(territoryId),
);

final territoryEventsProvider = StateNotifierProvider.autoDispose
    .family<TerritoryEventsNotifier, TerritoryEventsState, String?>((ref, territoryId) {
  return TerritoryEventsNotifier(ref, territoryId);
});
