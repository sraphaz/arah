import '../../../../core/config/constants.dart';
import '../../../../core/network/api_exception.dart';
import '../../../../core/network/bff_client.dart';
import '../models/event_item.dart';

/// Repositório da jornada BFF events (territory-events).
class EventsRepository {
  EventsRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// GET events/territory-events?territoryId=&pageNumber=&pageSize=
  Future<EventsPage> getTerritoryEvents({
    required String territoryId,
    int pageNumber = 1,
    int pageSize = AppConstants.defaultPageSize,
    DateTime? from,
    DateTime? to,
    String? status,
  }) async {
    var path =
        'territory-events?territoryId=$territoryId&pageNumber=$pageNumber&pageSize=$pageSize';
    if (from != null) path += '&from=${from.toIso8601String()}';
    if (to != null) path += '&to=${to.toIso8601String()}';
    if (status != null && status.isNotEmpty) path += '&status=$status';

    final response = await _client.get('events', path);
    final data = response.data as Map<String, dynamic>?;
    if (data == null) return EventsPage(items: [], hasMore: false, pageNumber: pageNumber);

    final itemsList = data['items'] as List? ?? [];
    final items = itemsList
        .map((e) => EventItem.fromJson(e as Map<String, dynamic>))
        .toList();
    final pagination = data['pagination'] as Map<String, dynamic>?;
    final totalPages = (pagination?['totalPages'] as num?)?.toInt() ?? 1;
    final hasMore = pageNumber < totalPages;

    return EventsPage(
      items: items,
      hasMore: hasMore,
      pageNumber: pageNumber,
    );
  }

  /// POST events/participate — status: INTERESTED | CONFIRMED. Numa feira de trocas, [bringing] é o que a
  /// pessoa vai levar (null mantém o que ela já disse, vazio apaga).
  Future<void> participate({required String eventId, required String status, String? bringing}) async {
    await _client.post(
      'events',
      'participate',
      body: {'eventId': eventId, 'status': status, if (bringing != null) 'bringing': bringing},
    );
  }

  /// POST events/create-event — cria um evento no território ativo.
  /// Datas em UTC (ISO 8601). Retorna o evento criado.
  Future<EventItem> createEvent({
    required String territoryId,
    required String title,
    String? description,
    required DateTime startsAtUtc,
    DateTime? endsAtUtc,
    double? latitude,
    double? longitude,
    String? locationLabel,
    String? coverMediaId,
    List<String> additionalMediaIds = const [],
    bool tradeFair = false,
  }) async {
    final response = await _client.post(
      'events',
      'create-event',
      body: {
        'territoryId': territoryId,
        'title': title,
        if (description != null && description.isNotEmpty) 'description': description,
        'startsAtUtc': startsAtUtc.toUtc().toIso8601String(),
        if (endsAtUtc != null) 'endsAtUtc': endsAtUtc.toUtc().toIso8601String(),
        if (latitude != null) 'latitude': latitude,
        if (longitude != null) 'longitude': longitude,
        if (locationLabel != null && locationLabel.isNotEmpty) 'locationLabel': locationLabel,
        if (coverMediaId != null) 'coverMediaId': coverMediaId,
        if (additionalMediaIds.isNotEmpty) 'additionalMediaIds': additionalMediaIds,
        if (tradeFair) 'kind': 'TradeFair',
      },
    );
    final data = response.data;
    if (data is Map<String, dynamic>) {
      return EventItem.fromJson(data);
    }
    throw ApiException('Resposta inválida ao criar evento.', statusCode: response.statusCode);
  }

  /// GET events-v1/trade-fairs — as próximas feiras de trocas do território.
  Future<List<EventItem>> tradeFairs(String territoryId) async {
    final response = await _client.get('events-v1', 'trade-fairs', queryParameters: {'territoryId': territoryId});
    final data = response.data;
    if (data is! List) return const [];
    return data.whereType<Map<String, dynamic>>().map(EventItem.fromV1Json).toList();
  }

  /// GET events-v1/{id}/participants — confirmados e interessados.
  Future<List<EventParticipant>> participants(String eventId) async {
    final response = await _client.get(
        'events-v1', '${Uri.encodeComponent(eventId)}/participants');
    final data = response.data;
    if (data is! List) return const [];
    return data.map(EventParticipant.fromJson).whereType<EventParticipant>().toList();
  }

  /// DELETE events-v1/{id}/participation — desiste (tira interesse/presença).
  Future<void> withdraw(String eventId) async {
    await _client.delete(
        'events-v1', '${Uri.encodeComponent(eventId)}/participation');
  }

  /// POST events-v1/{id}/cancel — quem criou (ou a curadoria) cancela.
  Future<void> cancel(String eventId) async {
    await _client.post('events-v1', '${Uri.encodeComponent(eventId)}/cancel');
  }
}

class EventsPage {
  const EventsPage({
    required this.items,
    required this.hasMore,
    required this.pageNumber,
  });

  final List<EventItem> items;
  final bool hasMore;
  final int pageNumber;
}
