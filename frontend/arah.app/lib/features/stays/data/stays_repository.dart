import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';
import 'stay.dart';

/// Hospedagem (jornada `stays` do BFF → api/v1/stays).
class StaysRepository {
  StaysRepository({required BffClient client}) : _client = client;

  final BffClient _client;
  static const _journey = 'stays';
  static const pageSize = 20;

  /// O máximo que a API devolve de uma vez, usado no mapa.
  static const mapPageSize = 50;

  /// GET stays — ativas do território ou as minhas (`mine: true`). Com [area], só as marcadas naquele
  /// pedaço do mapa; com [search], só as livres nas datas, que comportam o grupo e têm
  /// todas as comodidades.
  Future<StayPage<StayListing>> list(String territoryId, {bool mine = false, int page = 1, StayArea? area, StaySearch search = noStaySearch}) async {
    final (checkIn, checkOut) = (search.checkIn, search.checkOut);
    final response = await _client.get(_journey, '', queryParameters: {
      'territoryId': territoryId,
      'scope': mine ? 'mine' : 'all',
      'pageNumber': page,
      'pageSize': area == null ? pageSize : mapPageSize,
      if (area != null) ...{
        'south': area.south,
        'west': area.west,
        'north': area.north,
        'east': area.east,
      },
      if (checkIn != null && checkOut != null) ...{'checkIn': stayApiDate(checkIn), 'checkOut': stayApiDate(checkOut)},
      if (search.guests > 1) 'guests': search.guests,
      if (search.amenities.isNotEmpty) 'amenities': _names(search.amenities).join(','),
    });
    _ensure(response.statusCode);
    return StayPage.fromJson(response.data, StayListing.fromJson);
  }

  /// GET stays?scope=favorites — as que salvei no território, a última primeiro.
  Future<StayPage<StayListing>> favorites(String territoryId, {int page = 1}) async {
    final response = await _client.get(_journey, '', queryParameters: {
      'territoryId': territoryId,
      'scope': 'favorites',
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    return StayPage.fromJson(response.data, StayListing.fromJson);
  }

  /// PUT ou DELETE stays/{id}/favorite — salva ou tira das salvas.
  Future<void> setFavorite(String id, {required bool favorite}) async {
    final path = '${Uri.encodeComponent(id)}/favorite';
    final response = favorite ? await _client.put(_journey, path) : await _client.delete(_journey, path);
    _ensure(response.statusCode);
  }

  /// GET stays/{id}/reviews — as avaliações de quem se hospedou, as mais novas primeiro.
  Future<StayPage<StayReview>> reviews(String listingId, {int page = 1}) async {
    final response = await _client.get(_journey, '${Uri.encodeComponent(listingId)}/reviews',
        queryParameters: {'pageNumber': page, 'pageSize': pageSize});
    _ensure(response.statusCode);
    return StayPage.fromJson(response.data, StayReview.fromJson);
  }

  /// POST stays/requests/{id}/review — quem se hospedou avalia, uma vez.
  Future<void> review(String requestId, {required int rating, String? comment}) async {
    final response = await _client.post(_journey, 'requests/${Uri.encodeComponent(requestId)}/review', body: {
      'rating': rating,
      if (comment != null && comment.trim().isNotEmpty) 'comment': comment.trim(),
    });
    _ensure(response.statusCode);
  }

  Future<StayListing> get(String id) async {
    final response = await _client.get(_journey, Uri.encodeComponent(id));
    _ensure(response.statusCode);
    return _listing(response.data, response.statusCode);
  }

  /// POST stays (novo) ou PUT stays/{id} (editar, pausar, reativar). Sem [amenities], os
  /// preços de semana e mês ou as regras da reserva automática, a API mantém o que estava; 0 tira o preço ou a regra.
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
    final body = {
      'territoryId': territoryId,
      'title': title,
      if (description != null && description.trim().isNotEmpty) 'description': description.trim(),
      'kind': kind.api,
      'maxGuests': maxGuests,
      'nightlyPriceCents': nightlyPriceCents,
      'minNights': minNights,
      if (houseRules != null && houseRules.trim().isNotEmpty) 'houseRules': houseRules.trim(),
      'status': active ? 'Active' : 'Paused',
      'cleaningFeeCents': cleaningFeeCents,
      'instantBook': instantBook,
      if (checkInInstructions != null) 'checkInInstructions': checkInInstructions.trim(),
      if (amenities != null) 'amenities': _names(amenities),
      if (weekPriceCents != null) 'weekNightlyPriceCents': weekPriceCents,
      if (monthPriceCents != null) 'monthNightlyPriceCents': monthPriceCents,
      if (instantMaxNights != null) 'instantMaxNights': instantMaxNights,
      if (instantMinNoticeDays != null) 'instantMinNoticeDays': instantMinNoticeDays,
      if (instantVerifiedOnly != null) 'instantVerifiedGuestsOnly': instantVerifiedOnly,
    };
    final response = id == null
        ? await _client.post(_journey, '', body: body)
        : await _client.put(_journey, Uri.encodeComponent(id), body: body);
    _ensure(response.statusCode);
    return _listing(response.data, response.statusCode);
  }

  /// PUT stays/{id}/status — pausa ou reativa, sem mandar o resto dos dados.
  Future<StayListing> setStatus(String id, {required bool active}) async {
    final response = await _client.put(_journey, '${Uri.encodeComponent(id)}/status', body: {'status': active ? 'Active' : 'Paused'});
    _ensure(response.statusCode);
    return _listing(response.data, response.statusCode);
  }

  /// PUT stays/{id}/location — marca o ponto e o tamanho da região que quem procura vê.
  Future<StayListing> setLocation(String id, StayLocation point) async {
    final response = await _client.put(_journey, '${Uri.encodeComponent(id)}/location', body: {
      'latitude': point.latitude,
      'longitude': point.longitude,
      'radiusMeters': point.radiusMeters,
    });
    _ensure(response.statusCode);
    return _listing(response.data, response.statusCode);
  }

  /// DELETE stays/{id}/location — tira do mapa; a hospedagem continua na lista.
  Future<StayListing> removeLocation(String id) async {
    final response = await _client.delete(_journey, '${Uri.encodeComponent(id)}/location');
    _ensure(response.statusCode);
    return _listing(response.data, response.statusCode);
  }

  /// POST stays/{id}/blocks — bloqueia as noites de [from] até [to] (o primeiro dia livre).
  Future<StayListing> block(String id, {required DateTime from, required DateTime to}) async {
    final response = await _client.post(_journey, '${Uri.encodeComponent(id)}/blocks', body: {
      'from': stayApiDate(from),
      'to': stayApiDate(to),
    });
    _ensure(response.statusCode);
    return _listing(response.data, response.statusCode);
  }

  /// DELETE stays/{id}/blocks/{blockId} — libera um período bloqueado.
  Future<StayListing> unblock(String id, String blockId) async {
    final response = await _client.delete(_journey, '${Uri.encodeComponent(id)}/blocks/${Uri.encodeComponent(blockId)}');
    _ensure(response.statusCode);
    return _listing(response.data, response.statusCode);
  }

  /// POST stays/{id}/requests — pede uma estadia.
  Future<StayRequest> request(String listingId,
      {required DateTime checkIn, required DateTime checkOut, required int guests, String? message}) async {
    final response = await _client.post(_journey, '${Uri.encodeComponent(listingId)}/requests', body: {
      'checkIn': stayApiDate(checkIn),
      'checkOut': stayApiDate(checkOut),
      'guests': guests,
      if (message != null && message.trim().isNotEmpty) 'message': message.trim(),
    });
    _ensure(response.statusCode);
    return _request(response.data, response.statusCode);
  }

  /// GET stays/requests — pedidos que fiz ou que recebi (`asHost: true`).
  Future<StayPage<StayRequest>> requests(String territoryId, {bool asHost = false, int page = 1}) async {
    final response = await _client.get(_journey, 'requests', queryParameters: {
      'territoryId': territoryId,
      'role': asHost ? 'host' : 'guest',
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    return StayPage.fromJson(response.data, StayRequest.fromJson);
  }

  Future<StayRequest> accept(String requestId) => _action(requestId, 'accept');

  Future<StayRequest> decline(String requestId) => _action(requestId, 'decline');

  Future<StayRequest> cancel(String requestId) => _action(requestId, 'cancel');

  Future<StayRequest> checkIn(String requestId) => _action(requestId, 'check-in');

  Future<StayRequest> checkOut(String requestId) => _action(requestId, 'check-out');

  Future<StayRequest> _action(String requestId, String action) async {
    final response = await _client.post(_journey, 'requests/${Uri.encodeComponent(requestId)}/$action');
    _ensure(response.statusCode);
    return _request(response.data, response.statusCode);
  }

  /// Os nomes da API, sempre na mesma ordem.
  static List<String> _names(Set<StayAmenity> amenities) => [
        for (final amenity in StayAmenity.values)
          if (amenities.contains(amenity)) amenity.api,
      ];

  StayListing _listing(Object? data, int? statusCode) {
    final listing = StayListing.fromJson(data);
    if (listing == null) throw ApiException('Resposta inválida.', statusCode: statusCode);
    return listing;
  }

  StayRequest _request(Object? data, int? statusCode) {
    final request = StayRequest.fromJson(data);
    if (request == null) throw ApiException('Resposta inválida.', statusCode: statusCode);
    return request;
  }

  void _ensure(int? statusCode) {
    final code = statusCode ?? 0;
    if (code < 200 || code >= 300) throw ApiException('HTTP $code', statusCode: code);
  }
}
