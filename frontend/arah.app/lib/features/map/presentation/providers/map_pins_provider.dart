import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../../core/providers/app_providers.dart';
import '../../data/models/map_pin.dart';
import '../../data/models/map_place_details.dart';
import '../../data/repositories/map_repository.dart';

final mapRepositoryProvider = Provider<MapRepository>((ref) {
  return MapRepository(client: ref.watch(bffClientProvider));
});

/// Filtro de pins do mapa (WA-E2: corpos d'água via assetTypes no servidor).
enum MapPinsFilter {
  all,
  waterBodies,
}

final mapPinsFilterProvider = StateProvider<MapPinsFilter>((ref) => MapPinsFilter.all);

class MapPinsQuery {
  const MapPinsQuery({required this.territoryId, required this.filter});

  final String? territoryId;
  final MapPinsFilter filter;

  @override
  bool operator ==(Object other) =>
      identical(this, other) ||
      other is MapPinsQuery &&
          runtimeType == other.runtimeType &&
          territoryId == other.territoryId &&
          filter == other.filter;

  @override
  int get hashCode => Object.hash(territoryId, filter);
}

/// Pins do mapa para o território. BFF map/pins (filtro server-side).
final mapPinsProvider =
    FutureProvider.autoDispose.family<List<MapPin>, MapPinsQuery>((ref, query) async {
  final territoryId = query.territoryId;
  if (territoryId == null || territoryId.isEmpty) return [];
  final repo = ref.watch(mapRepositoryProvider);
  if (query.filter == MapPinsFilter.waterBodies) {
    // assetTypes casa Type OU Subtype — inclui legado (type=river) e WA-E1 (natural+subtype).
    return repo.getPins(
      territoryId: territoryId,
      types: 'asset',
      assetTypes: kWaterBodySubtypesCsv,
    );
  }
  return repo.getPins(territoryId: territoryId);
});

/// Lugares sugeridos nesta sessão, por território: aparecem na hora, mesmo
/// antes da lista de pins do servidor (que tem cache) trazer.
final suggestedPinsProvider =
    StateProvider.family<List<MapPin>, String>((ref, territoryId) => const []);

/// Categorias de lugar (valor gravado, no mesmo padrão dos lugares já
/// cadastrados: minúsculas em português).
const kPlaceCategories = [
  'estabelecimento',
  'órgão do governo',
  'espaço público',
  'espaço natural',
];

/// Detalhes do lugar tocado no mapa (foto, descrição, endereço...). Chave: (territoryId, entityId).
/// Falha de rede vira "sem detalhes": a folha do pin continua útil só com o nome.
final mapPlaceDetailsProvider = FutureProvider.autoDispose
    .family<MapPlaceDetails?, (String, String)>((ref, key) async {
  try {
    return await ref.watch(mapRepositoryProvider).getPlaceDetails(territoryId: key.$1, entityId: key.$2);
  } catch (_) {
    return null;
  }
});
