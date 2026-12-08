import '../../../../core/network/api_exception.dart';
import '../../../../core/network/bff_client.dart';
import '../models/map_pin.dart';
import '../models/map_place_details.dart';

/// Valores hídricos (legado em Type ou ponte WA-E1 em Subtype) — CSV para assetTypes.
const String kWaterBodySubtypesCsv =
    'river,stream,spring,waterfall,well,potable_water';

/// Repositório da jornada BFF map (pins, entidades). Consome GET map/pins.
class MapRepository {
  MapRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  /// GET map/pins?territoryId=...&types=...&assetTypes=...&assetSubtypes=...
  Future<List<MapPin>> getPins({
    required String territoryId,
    String? types,
    String? assetTypes,
    String? assetSubtypes,
  }) async {
    var path = 'pins?territoryId=$territoryId';
    if (types != null && types.isNotEmpty) {
      path += '&types=$types';
    }
    if (assetTypes != null && assetTypes.isNotEmpty) {
      path += '&assetTypes=$assetTypes';
    }
    if (assetSubtypes != null && assetSubtypes.isNotEmpty) {
      path += '&assetSubtypes=$assetSubtypes';
    }
    final response = await _client.get('map', path);
    final list = response.data is List ? response.data as List : null;
    if (list == null) return [];
    return list
        .map((e) => MapPin.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  /// POST map/entities?territoryId= — sugere um lugar. Entra como sugerido
  /// (a curadoria valida) e devolve o pin para mostrar na hora.
  Future<MapPin> suggestPlace({
    required String territoryId,
    required String name,
    required String category,
    required double latitude,
    required double longitude,
  }) async {
    final response = await _client.post(
      'map',
      'entities',
      queryParameters: {'territoryId': territoryId},
      body: {
        'name': name.trim(),
        'category': category,
        'latitude': latitude,
        'longitude': longitude,
      },
    );
    final data = response.data;
    final json = data is Map<String, dynamic> ? data : const <String, dynamic>{};
    return MapPin(
      pinType: 'entity',
      latitude: (json['latitude'] as num?)?.toDouble() ?? latitude,
      longitude: (json['longitude'] as num?)?.toDouble() ?? longitude,
      title: json['name']?.toString() ?? name.trim(),
      entityId: json['id']?.toString(),
      status: json['status']?.toString() ?? 'SUGGESTED',
    );
  }

  /// POST map/entities/{id}/confirmations?territoryId= — "esse lugar existe".
  Future<void> confirmPlace({
    required String territoryId,
    required String entityId,
  }) async {
    await _client.post(
      'map',
      'entities/${Uri.encodeComponent(entityId)}/confirmations',
      queryParameters: {'territoryId': territoryId},
    );
  }

  /// GET map/entities/{id}/details?territoryId= — foto, descrição, endereço... das fontes abertas.
  /// Nulo quando o lugar não tem detalhes (404).
  Future<MapPlaceDetails?> getPlaceDetails({
    required String territoryId,
    required String entityId,
  }) async {
    try {
      final response = await _client.get(
        'map',
        'entities/${Uri.encodeComponent(entityId)}/details',
        queryParameters: {'territoryId': territoryId},
      );
      final data = response.data;
      if (data is! Map) return null;
      final details = MapPlaceDetails.fromJson(Map<String, dynamic>.from(data));
      return details.isEmpty ? null : details;
    } on ApiException catch (e) {
      if (e.statusCode == 404) return null;
      rethrow;
    }
  }
}
