import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/network/bff_client.dart';
import '../../../core/providers/app_providers.dart';

/// Recursos que a curadoria liga e desliga no território (`territories/{id}/features`).
/// A API devolve os nomes em maiúsculas; aqui eles ficam normalizados assim.
class TerritoryFeaturesRepository {
  TerritoryFeaturesRepository({required BffClient client}) : _client = client;

  final BffClient _client;

  Future<Set<String>> load(String territoryId) async {
    final response = await _client.get('territories', '${Uri.encodeComponent(territoryId)}/features');
    return _parse(response.data);
  }

  /// Grava a lista inteira (a API substitui o conjunto) e devolve o que ficou ligado.
  Future<Set<String>> save(String territoryId, Set<String> enabled) async {
    final response = await _client.put(
      'territories',
      '${Uri.encodeComponent(territoryId)}/features',
      body: {'enabledFlags': enabled.toList()..sort()},
    );
    return _parse(response.data);
  }

  static Set<String> _parse(Object? data) {
    final list = data is Map<String, dynamic> ? data['enabledFlags'] : null;
    if (list is! List) return <String>{};
    return list.map((e) => e.toString().toUpperCase()).toSet();
  }
}

final territoryFeaturesRepositoryProvider = Provider<TerritoryFeaturesRepository>(
  (ref) => TerritoryFeaturesRepository(client: ref.watch(bffClientProvider)),
);

/// Recursos ligados no território (para a tela da curadoria).
final territoryFeaturesProvider = FutureProvider.autoDispose.family<Set<String>, String>(
  (ref, territoryId) => ref.watch(territoryFeaturesRepositoryProvider).load(territoryId),
);
