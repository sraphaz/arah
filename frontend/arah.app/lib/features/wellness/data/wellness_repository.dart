import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';
import 'wellness.dart';

/// Bem-estar (jornada `wellness` do BFF → api/v1/wellness).
class WellnessRepository {
  WellnessRepository({required BffClient client}) : _client = client;

  final BffClient _client;
  static const _journey = 'wellness';
  static const pageSize = 20;

  Future<WellnessSettings> settings() async {
    final response = await _client.get(_journey, 'settings');
    _ensure(response.statusCode);
    final data = response.data;
    if (data is! Map<String, dynamic>) throw ApiException('Resposta inválida.', statusCode: response.statusCode);
    return WellnessSettings.fromJson(data);
  }

  Future<WellnessPage<WellnessSpace>> spaces(String territoryId, {bool mine = false, int page = 1}) async {
    final response = await _client.get(_journey, 'spaces', queryParameters: {
      'territoryId': territoryId,
      'scope': mine ? 'mine' : 'all',
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    return WellnessPage.fromJson(response.data, WellnessSpace.fromJson);
  }

  Future<WellnessSpace> space(String id) async {
    final response = await _client.get(_journey, 'spaces/${Uri.encodeComponent(id)}');
    _ensure(response.statusCode);
    return _parse(response.data, response.statusCode, WellnessSpace.fromJson);
  }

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
    final body = {
      'territoryId': territoryId,
      'name': name.trim(),
      'description': description?.trim(),
      'address': address?.trim(),
      'categories': categories,
      'openToProviders': openToProviders,
      'status': active ? 'Active' : 'Paused',
    };
    final response = id == null
        ? await _client.post(_journey, 'spaces', body: body)
        : await _client.put(_journey, 'spaces/${Uri.encodeComponent(id)}', body: body);
    _ensure(response.statusCode);
    return _parse(response.data, response.statusCode, WellnessSpace.fromJson);
  }

  Future<WellnessPage<WellnessOffering>> offerings(
    String territoryId, {
    bool mine = false,
    String? spaceId,
    String? category,
    int page = 1,
  }) async {
    final response = await _client.get(_journey, 'offerings', queryParameters: {
      'territoryId': territoryId,
      'scope': mine ? 'mine' : 'all',
      if (spaceId != null) 'spaceId': spaceId,
      if (category != null && category.isNotEmpty) 'category': category,
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    return WellnessPage.fromJson(response.data, WellnessOffering.fromJson);
  }

  Future<WellnessOffering> offering(String id) async {
    final response = await _client.get(_journey, 'offerings/${Uri.encodeComponent(id)}');
    _ensure(response.statusCode);
    return _parse(response.data, response.statusCode, WellnessOffering.fromJson);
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
    final body = {
      'territoryId': territoryId,
      'spaceId': spaceId,
      'title': title.trim(),
      'category': category.trim(),
      'description': description?.trim(),
      'format': format.api,
      'durationMinutes': durationMinutes,
      'capacity': format == WellnessFormat.individual ? 1 : capacity,
      'priceCents': paymentMode == WellnessPaymentMode.free ? 0 : priceCents,
      'paymentMode': paymentMode.api,
      'audience': audience.api,
      'cancellationHours': cancellationHours,
      'status': active ? 'Active' : 'Paused',
    };
    final response = id == null
        ? await _client.post(_journey, 'offerings', body: body)
        : await _client.put(_journey, 'offerings/${Uri.encodeComponent(id)}', body: body);
    _ensure(response.statusCode);
    return _parse(response.data, response.statusCode, WellnessOffering.fromJson);
  }

  /// POST offerings/{id}/sessions — abre um horário (enviado em UTC).
  Future<WellnessSession> addSession(String offeringId, DateTime startsAt) async {
    final response = await _client.post(_journey, 'offerings/${Uri.encodeComponent(offeringId)}/sessions',
        body: {'startsAtUtc': startsAt.toUtc().toIso8601String()});
    _ensure(response.statusCode);
    return _parse(response.data, response.statusCode, WellnessSession.fromJson);
  }

  /// POST offerings/{id}/sessions/batch — abre e repete toda semana ([weeks] vezes ao todo).
  Future<WellnessSessionBatch> addSessions(String offeringId, DateTime startsAt, int weeks) async {
    final response = await _client.post(_journey, 'offerings/${Uri.encodeComponent(offeringId)}/sessions/batch',
        body: {'startsAtUtc': startsAt.toUtc().toIso8601String(), 'repeatWeeks': weeks});
    _ensure(response.statusCode);
    return WellnessSessionBatch.fromJson(response.data);
  }

  /// Pedidos de outros profissionais para atender no espaço (quem cuida dele).
  Future<WellnessPage<WellnessOffering>> spaceRequests(String spaceId, {int page = 1}) async {
    final response = await _client.get(_journey, 'spaces/${Uri.encodeComponent(spaceId)}/requests',
        queryParameters: {'pageNumber': page, 'pageSize': pageSize});
    _ensure(response.statusCode);
    return WellnessPage.fromJson(response.data, WellnessOffering.fromJson);
  }

  Future<WellnessOffering> decideSpaceRequest(String offeringId, {required bool approve}) async {
    final response = await _client.post(_journey, 'offerings/${Uri.encodeComponent(offeringId)}/space-decision',
        body: {'approve': approve});
    _ensure(response.statusCode);
    return _parse(response.data, response.statusCode, WellnessOffering.fromJson);
  }

  Future<WellnessPage<WellnessReview>> reviews(String offeringId, {int page = 1}) async {
    final response = await _client.get(_journey, 'offerings/${Uri.encodeComponent(offeringId)}/reviews',
        queryParameters: {'pageNumber': page, 'pageSize': pageSize});
    _ensure(response.statusCode);
    return WellnessPage.fromJson(response.data, WellnessReview.fromJson);
  }

  Future<WellnessReview> review(String bookingId, {required int rating, String? comment}) async {
    final response = await _client.post(_journey, 'bookings/${Uri.encodeComponent(bookingId)}/review',
        body: {'rating': rating, 'comment': comment?.trim()});
    _ensure(response.statusCode);
    return _parse(response.data, response.statusCode, WellnessReview.fromJson);
  }

  Future<List<WellnessSession>> mySessions(String territoryId) async {
    final response = await _client.get(_journey, 'sessions/mine', queryParameters: {'territoryId': territoryId});
    _ensure(response.statusCode);
    final data = response.data;
    return data is List ? data.map(WellnessSession.fromJson).whereType<WellnessSession>().toList() : const [];
  }

  Future<WellnessSession> cancelSession(String sessionId) async {
    final response = await _client.post(_journey, 'sessions/${Uri.encodeComponent(sessionId)}/cancel');
    _ensure(response.statusCode);
    return _parse(response.data, response.statusCode, WellnessSession.fromJson);
  }

  Future<List<WellnessBooking>> sessionBookings(String sessionId) async {
    final response = await _client.get(_journey, 'sessions/${Uri.encodeComponent(sessionId)}/bookings');
    _ensure(response.statusCode);
    final data = response.data;
    return data is List ? data.map(WellnessBooking.fromJson).whereType<WellnessBooking>().toList() : const [];
  }

  Future<WellnessBooking> book(String sessionId) => _bookingAction('sessions/${Uri.encodeComponent(sessionId)}/book');

  Future<WellnessPage<WellnessBooking>> bookings(String territoryId, {bool past = false, int page = 1}) async {
    final response = await _client.get(_journey, 'bookings', queryParameters: {
      'territoryId': territoryId,
      'when': past ? 'past' : 'upcoming',
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    return WellnessPage.fromJson(response.data, WellnessBooking.fromJson);
  }

  Future<WellnessBooking> pay(String bookingId) => _bookingAction('bookings/${Uri.encodeComponent(bookingId)}/pay');

  Future<WellnessBooking> confirmPayment(String bookingId) =>
      _bookingAction('bookings/${Uri.encodeComponent(bookingId)}/confirm-payment');

  /// [requireRefund]: o app mostrou que o valor volta; se o prazo passou no meio, a API responde 409 em vez
  /// de cancelar sem reembolso.
  Future<WellnessBooking> cancelBooking(String bookingId, {bool requireRefund = false}) =>
      _bookingAction('bookings/${Uri.encodeComponent(bookingId)}/cancel', query: requireRefund ? const {'requireRefund': true} : null);

  Future<WellnessReceivables> receivables(String territoryId) async {
    final response = await _client.get(_journey, 'receivables', queryParameters: {'territoryId': territoryId, 'pageSize': 50});
    _ensure(response.statusCode);
    return WellnessReceivables.fromJson(response.data);
  }

  Future<WellnessBooking> _bookingAction(String path, {Map<String, dynamic>? query}) async {
    final response = await _client.post(_journey, path, queryParameters: query);
    _ensure(response.statusCode);
    return _parse(response.data, response.statusCode, WellnessBooking.fromJson);
  }

  T _parse<T>(Object? data, int? statusCode, T? Function(Object?) parse) {
    final value = parse(data);
    if (value == null) throw ApiException('Resposta inválida.', statusCode: statusCode);
    return value;
  }

  void _ensure(int? statusCode) {
    final code = statusCode ?? 0;
    if (code < 200 || code >= 300) throw ApiException('HTTP $code', statusCode: code);
  }
}
