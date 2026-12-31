import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';

/// Pedido de entrega entre vizinhos (FASE21).
class Delivery {
  const Delivery({
    required this.id,
    required this.pickup,
    required this.dropoff,
    required this.description,
    this.size = 'Small',
    this.feeCents,
    this.status = 'Open',
    required this.requesterId,
    this.requesterName = '',
    this.courierId,
    this.courierName,
    this.courierVehicle,
    this.isRequester = false,
    this.isCourier = false,
    this.createdAt,
    this.acceptedAt,
    this.pickedUpAt,
    this.deliveredAt,
  });

  final String id;
  final String pickup;
  final String dropoff;
  final String description;

  /// `Small`, `Medium` ou `Large`.
  final String size;

  /// Quanto quem pede paga ao entregador; null = a combinar.
  final int? feeCents;

  /// `Open`, `Accepted`, `PickedUp`, `Delivered` ou `Cancelled`.
  final String status;
  final String requesterId;
  final String requesterName;
  final String? courierId;
  final String? courierName;

  /// `OnFoot`, `Bicycle`, `Motorcycle` ou `Car`.
  final String? courierVehicle;
  final bool isRequester;
  final bool isCourier;
  final DateTime? createdAt;
  final DateTime? acceptedAt;
  final DateTime? pickedUpAt;
  final DateTime? deliveredAt;

  bool get isOpen => status == 'Open';
  bool get isDone => status == 'Delivered' || status == 'Cancelled';
  /// A corrida: do aceite à entrega.
  bool get isUnderWay => status == 'Accepted' || status == 'PickedUp';
  bool get canCancel => isRequester && (status == 'Open' || status == 'Accepted');

  static DateTime? _date(Object? v) => DateTime.tryParse(v?.toString() ?? '');

  static Delivery? fromJson(Object? json) {
    if (json is! Map) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    final requester = json['requester'] is Map ? json['requester'] as Map : const {};
    final courier = json['courier'] is Map ? json['courier'] as Map : null;
    return Delivery(
      id: id,
      pickup: json['pickup']?.toString() ?? '',
      dropoff: json['dropoff']?.toString() ?? '',
      description: json['description']?.toString() ?? '',
      size: json['size']?.toString() ?? 'Small',
      feeCents: (json['feeCents'] as num?)?.toInt(),
      status: json['status']?.toString() ?? 'Open',
      requesterId: requester['userId']?.toString() ?? '',
      requesterName: requester['displayName']?.toString() ?? '',
      courierId: courier?['userId']?.toString(),
      courierName: courier?['displayName']?.toString(),
      courierVehicle: json['courierVehicle']?.toString(),
      isRequester: json['isRequester'] == true,
      isCourier: json['isCourier'] == true,
      createdAt: _date(json['createdAtUtc']),
      acceptedAt: _date(json['acceptedAtUtc']),
      pickedUpAt: _date(json['pickedUpAtUtc']),
      deliveredAt: _date(json['deliveredAtUtc']),
    );
  }
}

/// A última posição que o entregador mandou durante a corrida, e quando.
class CourierLocation {
  const CourierLocation({required this.latitude, required this.longitude, this.at});

  final double latitude;
  final double longitude;
  final DateTime? at;

  static CourierLocation? fromJson(Object? json) {
    if (json is! Map) return null;
    final latitude = json['latitude'];
    final longitude = json['longitude'];
    if (latitude is! num || longitude is! num) return null;
    return CourierLocation(
      latitude: latitude.toDouble(),
      longitude: longitude.toDouble(),
      at: DateTime.tryParse(json['atUtc']?.toString() ?? ''),
    );
  }
}

/// Minha situação de entregador no território.
class Courier {
  const Courier({required this.vehicle, required this.isAvailable});

  final String vehicle;
  final bool isAvailable;

  static Courier? fromJson(Object? json) => json is Map
      ? Courier(vehicle: json['vehicle']?.toString() ?? 'OnFoot', isAvailable: json['isAvailable'] == true)
      : null;
}

class DeliveryPage {
  const DeliveryPage({this.items = const [], this.hasMore = false});

  final List<Delivery> items;
  final bool hasMore;

  static DeliveryPage fromJson(Object? json) {
    if (json is! Map) return const DeliveryPage();
    final items = json['items'];
    return DeliveryPage(
      items: items is List ? items.map(Delivery.fromJson).whereType<Delivery>().toList() : const [],
      hasMore: json['hasMore'] == true,
    );
  }
}

/// Jornada `deliveries` do BFF → api/v1/deliveries.
class DeliveriesRepository {
  DeliveriesRepository({required BffClient client}) : _client = client;

  final BffClient _client;
  static const _journey = 'deliveries';
  static const pageSize = 50;

  /// [scope]: `mine` (pedi), `open` (para entregar) ou `courier` (aceitei).
  Future<DeliveryPage> list(String territoryId, {required String scope, int page = 1}) async {
    final response = await _client.get(_journey, '', queryParameters: {
      'territoryId': territoryId,
      'scope': scope,
      'pageNumber': page,
      'pageSize': pageSize,
    });
    _ensure(response.statusCode);
    return DeliveryPage.fromJson(response.data);
  }

  Future<Delivery> get(String id) async {
    final response = await _client.get(_journey, Uri.encodeComponent(id));
    _ensure(response.statusCode);
    return _delivery(response.data, response.statusCode);
  }

  Future<Delivery> create({
    required String territoryId,
    required String pickup,
    required String dropoff,
    required String description,
    required String size,
    int? feeCents,
  }) async {
    final response = await _client.post(_journey, '', body: {
      'territoryId': territoryId,
      'pickup': pickup.trim(),
      'dropoff': dropoff.trim(),
      'description': description.trim(),
      'size': size,
      if (feeCents != null) 'feeCents': feeCents,
    });
    _ensure(response.statusCode);
    return _delivery(response.data, response.statusCode);
  }

  /// `accept`, `pickup`, `deliver`, `release` ou `cancel`.
  Future<Delivery> act(String id, String action) async {
    final response = await _client.post(_journey, '${Uri.encodeComponent(id)}/$action');
    _ensure(response.statusCode);
    return _delivery(response.data, response.statusCode);
  }

  /// Onde o entregador estava por último (null: ele não mostra). Só para quem pediu.
  Future<CourierLocation?> courierLocation(String id) async {
    final response = await _client.get(_journey, _location(id));
    _ensure(response.statusCode);
    return CourierLocation.fromJson(response.data);
  }

  /// O entregador mostra onde está.
  Future<void> shareLocation(String id, {required double latitude, required double longitude}) async {
    final response = await _client.put(_journey, _location(id), body: {'latitude': latitude, 'longitude': longitude});
    _ensure(response.statusCode);
  }

  /// O entregador para de mostrar onde está: a posição é apagada.
  Future<void> stopSharingLocation(String id) async {
    final response = await _client.delete(_journey, _location(id));
    _ensure(response.statusCode);
  }

  static String _location(String id) => '${Uri.encodeComponent(id)}/courier-location';

  /// Minha situação de entregador (null: ainda não sou).
  Future<Courier?> courier(String territoryId) async {
    final response = await _client.get(_journey, 'courier', queryParameters: {'territoryId': territoryId});
    if (response.statusCode == 204) return null;
    _ensure(response.statusCode);
    return Courier.fromJson(response.data);
  }

  Future<Courier> setCourier(String territoryId, {required String vehicle, required bool isAvailable}) async {
    final response = await _client.put(_journey, 'courier', body: {
      'territoryId': territoryId,
      'vehicle': vehicle,
      'isAvailable': isAvailable,
    });
    _ensure(response.statusCode);
    final courier = Courier.fromJson(response.data);
    if (courier == null) throw ApiException('Resposta inválida', statusCode: response.statusCode);
    return courier;
  }

  Delivery _delivery(Object? data, int statusCode) {
    final delivery = Delivery.fromJson(data);
    if (delivery == null) throw ApiException('Resposta inválida', statusCode: statusCode);
    return delivery;
  }

  void _ensure(int statusCode) {
    if (statusCode < 200 || statusCode >= 300) throw ApiException('HTTP $statusCode', statusCode: statusCode);
  }
}
