import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';
import 'demand.dart';
import 'weekly_slot.dart';

/// Demandas e ofertas (jornada `demands` do BFF → api/v1/demands).
class DemandsRepository {
  DemandsRepository({required BffClient client}) : _client = client;

  final BffClient _client;
  static const _journey = 'demands';
  static const pageSize = 20;

  /// GET demands — abertos do território ou os meus (`mine: true`).
  Future<DemandPage> list(String territoryId, {bool mine = false, int page = 1, String? direction, DemandsFilter filter = noDemandsFilter}) async {
    final response = await _client.get(_journey, '', queryParameters: {
      'territoryId': territoryId,
      'scope': mine ? 'mine' : 'open',
      if (direction != null) 'direction': direction,
      if (filter.category != null) 'category': filter.category,
      if (filter.maxBudgetCents != null) 'maxBudgetCents': filter.maxBudgetCents,
      if (filter.withinDays != null) 'neededWithinDays': filter.withinDays,
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    return DemandPage.fromJson(response.data);
  }

  /// GET demands/{id}.
  Future<DemandDetail> get(String demandId) async {
    final response = await _client.get(_journey, Uri.encodeComponent(demandId));
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// GET demands/{id}/matches — trocas dos vizinhos que combinam com a minha, as melhores primeiro.
  Future<List<TradeMatch>> matches(String tradeId) async {
    final response = await _client.get(_journey, '${Uri.encodeComponent(tradeId)}/matches');
    _ensure(response.statusCode);
    final data = response.data;
    final items = data is Map && data['items'] is List ? data['items'] as List : const [];
    return items.map(TradeMatch.fromJson).whereType<TradeMatch>().toList();
  }

  /// POST demands — abre um pedido.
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
  }) async {
    final response = await _client.post(_journey, '', body: {
      'territoryId': territoryId,
      'kind': kind,
      'title': title,
      if (description != null && description.trim().isNotEmpty) 'description': description.trim(),
      if (category != null && category.trim().isNotEmpty) 'category': category.trim(),
      if (budgetCents != null) 'budgetCents': budgetCents,
      if (neededBy != null) 'neededByUtc': neededBy.toUtc().toIso8601String(),
      'visibility': visibility,
      'direction': direction,
      if (wants != null && wants.trim().isNotEmpty) 'wants': wants.trim(),
      if (offerMode != null) 'offerMode': offerMode,
      if (conditions != null && conditions.trim().isNotEmpty) 'conditions': conditions.trim(),
      if (weeklySlots.isNotEmpty) 'weeklySlots': [for (final slot in weeklySlots) slot.toJson()],
    });
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// PUT demands/{id}/weekly-slots — troca os dias e horários da oferta de serviço; lista vazia tira todos.
  Future<DemandDetail> setWeeklySlots(String demandId, List<WeeklySlot> slots) async {
    final response = await _client.put(_journey, '${Uri.encodeComponent(demandId)}/weekly-slots', body: {
      'slots': [for (final slot in slots) slot.toJson()],
    });
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  /// POST demands/{id}/offers — faz uma oferta.
  Future<DemandDetail> offer(
    String demandId, {
    required String message,
    int? priceCents,
    String? availability,
  }) async {
    final response = await _client.post(_journey, '${Uri.encodeComponent(demandId)}/offers', body: {
      'message': message,
      if (priceCents != null) 'priceCents': priceCents,
      if (availability != null && availability.trim().isNotEmpty) 'availability': availability.trim(),
    });
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  Future<DemandDetail> accept(String demandId, String offerId) => _offerAction(demandId, offerId, 'accept');

  Future<DemandDetail> decline(String demandId, String offerId) => _offerAction(demandId, offerId, 'decline');

  Future<DemandDetail> withdraw(String demandId, String offerId) => _offerAction(demandId, offerId, 'withdraw');

  /// POST demands/{id}/offers/{offerId}/counter — contraproposta de quem pediu; o que for nulo não muda.
  Future<DemandDetail> proposeCounter(String demandId, String offerId, DemandCounter counter) =>
      _offerAction(demandId, offerId, 'counter', body: {
        if (counter.priceCents != null) 'priceCents': counter.priceCents,
        if (counter.availability != null) 'availability': counter.availability,
      });

  Future<DemandDetail> acceptCounter(String demandId, String offerId, String counterId) =>
      _offerAction(demandId, offerId, 'counter/${Uri.encodeComponent(counterId)}/accept');

  Future<DemandDetail> declineCounter(String demandId, String offerId, String counterId) =>
      _offerAction(demandId, offerId, 'counter/${Uri.encodeComponent(counterId)}/decline');

  Future<DemandDetail> cancel(String demandId) => _action(demandId, 'cancel');

  Future<DemandDetail> fulfill(String demandId) => _action(demandId, 'fulfill');

  Future<DemandDetail> _offerAction(String demandId, String offerId, String action, {Map<String, dynamic>? body}) =>
      _action(demandId, 'offers/${Uri.encodeComponent(offerId)}/$action', body: body);

  Future<DemandDetail> _action(String demandId, String path, {Map<String, dynamic>? body}) async {
    final response = await _client.post(_journey, '${Uri.encodeComponent(demandId)}/$path', body: body);
    _ensure(response.statusCode);
    return _detail(response.data, response.statusCode);
  }

  DemandDetail _detail(Object? data, int? statusCode) {
    final detail = DemandDetail.fromJson(data);
    if (detail == null) {
      throw ApiException('Resposta inválida.', statusCode: statusCode);
    }
    return detail;
  }

  void _ensure(int? statusCode) {
    final code = statusCode ?? 0;
    if (code < 200 || code >= 300) {
      throw ApiException('HTTP $code', statusCode: code);
    }
  }
}
