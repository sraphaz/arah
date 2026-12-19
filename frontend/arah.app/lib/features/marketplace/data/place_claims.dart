import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/api_exception.dart';
import '../../../core/network/bff_client.dart';
import '../../../core/providers/app_providers.dart';

/// Pedido "esta loja é minha" sobre um lugar do mapa (PlaceClaimResponse).
class PlaceClaim {
  const PlaceClaim({
    required this.id,
    required this.mapEntityId,
    required this.placeName,
    required this.storeName,
    required this.claimantName,
    required this.status,
    required this.createdAt,
    this.placeCategory,
  });

  final String id;
  final String mapEntityId;
  final String placeName;
  final String? placeCategory;
  final String storeName;
  final String claimantName;

  /// PENDING | APPROVED | REJECTED
  final String status;
  final DateTime createdAt;

  bool get isPending => status == 'PENDING';
  bool get isApproved => status == 'APPROVED';

  static PlaceClaim? fromJson(Object? json) {
    if (json is! Map<String, dynamic>) return null;
    final id = json['id']?.toString() ?? '';
    if (id.isEmpty) return null;
    final category = json['placeCategory']?.toString();
    return PlaceClaim(
      id: id,
      mapEntityId: json['mapEntityId']?.toString() ?? '',
      placeName: json['placeName']?.toString() ?? '',
      placeCategory: category == null || category.isEmpty ? null : category,
      storeName: json['storeName']?.toString() ?? '',
      claimantName: json['claimantName']?.toString() ?? '',
      status: (json['status']?.toString() ?? '').toUpperCase(),
      createdAt: DateTime.tryParse(json['createdAtUtc']?.toString() ?? '') ??
          DateTime.fromMillisecondsSinceEpoch(0, isUtc: true),
    );
  }
}

/// Loja confirmada de um lugar do mapa.
class PlaceStore {
  const PlaceStore({required this.storeId, required this.storeName});

  final String storeId;
  final String storeName;
}

/// Pedidos de lugar: pedir, acompanhar, e a curadoria decidir.
class PlaceClaimsRepository {
  PlaceClaimsRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  String _base(String territoryId) => '${Uri.encodeComponent(territoryId)}/place-claims';

  /// POST territories/{id}/place-claims — 409 `needs_store` / `place_taken`.
  Future<PlaceClaim?> claim(String territoryId, String mapEntityId) async {
    final response = await _client.post('territories', _base(territoryId), body: {'mapEntityId': mapEntityId});
    return PlaceClaim.fromJson(response.data);
  }

  Future<List<PlaceClaim>> mine(String territoryId) async {
    final response = await _client.get('territories', '${_base(territoryId)}/me');
    final data = response.data;
    if (data is! List) return const [];
    return data.map(PlaceClaim.fromJson).whereType<PlaceClaim>().toList();
  }

  /// Curadoria: pedidos esperando decisão.
  Future<List<PlaceClaim>> pending(String territoryId) async {
    final response = await _client.get('territories', _base(territoryId));
    final data = response.data;
    if (data is! List) return const [];
    return data.map(PlaceClaim.fromJson).whereType<PlaceClaim>().toList();
  }

  Future<void> decide(String territoryId, String claimId, {required bool approve}) async {
    await _client.post('territories', '${_base(territoryId)}/${Uri.encodeComponent(claimId)}/${approve ? 'approve' : 'reject'}');
  }

  /// Loja confirmada do lugar; nulo se não há (404).
  Future<PlaceStore?> storeForPlace(String territoryId, String mapEntityId) async {
    try {
      final response = await _client.get('territories', '${_base(territoryId)}/places/${Uri.encodeComponent(mapEntityId)}');
      final data = response.data;
      if (data is! Map<String, dynamic>) return null;
      final id = data['storeId']?.toString() ?? '';
      if (id.isEmpty) return null;
      return PlaceStore(storeId: id, storeName: data['storeName']?.toString() ?? '');
    } on ApiException catch (e) {
      if (e.statusCode == 404) return null;
      rethrow;
    }
  }
}

final placeClaimsRepositoryProvider = Provider<PlaceClaimsRepository>(
  (ref) => PlaceClaimsRepository(client: ref.watch(bffClientProvider)),
);

final myPlaceClaimsProvider = FutureProvider.autoDispose.family<List<PlaceClaim>, String>(
  (ref, territoryId) => ref.watch(placeClaimsRepositoryProvider).mine(territoryId),
);

final pendingPlaceClaimsProvider = FutureProvider.autoDispose.family<List<PlaceClaim>, String>(
  (ref, territoryId) => ref.watch(placeClaimsRepositoryProvider).pending(territoryId),
);

/// Loja do lugar no mapa. Falha de rede vira "sem loja": a folha do pin continua útil.
final placeStoreProvider = FutureProvider.autoDispose.family<PlaceStore?, (String, String)>((ref, key) async {
  try {
    return await ref.watch(placeClaimsRepositoryProvider).storeForPlace(key.$1, key.$2);
  } catch (_) {
    return null;
  }
});
