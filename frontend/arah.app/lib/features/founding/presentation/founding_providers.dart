import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../core/providers/app_providers.dart';
import '../../../core/providers/territory_provider.dart';
import '../data/territory_founding.dart';

final territoryFoundingRepositoryProvider = Provider<TerritoryFoundingRepository>(
  (ref) => TerritoryFoundingRepository(client: ref.watch(bffClientProvider)),
);

/// Fundação de um território.
final territoryFoundingProvider = FutureProvider.autoDispose.family<TerritoryFounding, String>(
  (ref, territoryId) => ref.watch(territoryFoundingRepositoryProvider).status(territoryId),
);

/// Fundação do território selecionado (null sem território ou se a consulta falhar).
final currentTerritoryFoundingProvider = Provider.autoDispose<TerritoryFounding?>((ref) {
  final territoryId = ref.watch(selectedTerritoryIdValueProvider);
  if (territoryId == null || territoryId.isEmpty) return null;
  return ref.watch(territoryFoundingProvider(territoryId)).valueOrNull;
});
