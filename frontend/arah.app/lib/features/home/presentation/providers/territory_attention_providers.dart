import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../../../events/data/models/event_item.dart';
import '../../../events/presentation/providers/territory_events_provider.dart';
import '../../../governance/data/models/voting.dart';
import '../../../governance/presentation/providers/governance_provider.dart';

/// Consultas próprias de "o que pede atenção" (Meu Território e cartões do
/// feed, ADR-026). Ficam separadas das listas das jornadas para não herdar
/// paginação nem filtro escolhido pela pessoa em Eventos ou Governança.

/// Próximos eventos do território: a API aplica `from` antes de paginar.
final upcomingEventsProvider =
    FutureProvider.autoDispose.family<List<EventItem>, String>((ref, territoryId) async {
  if (territoryId.isEmpty) return const [];
  final now = DateTime.now().toUtc();
  final page = await ref.read(eventsRepositoryProvider).getTerritoryEvents(
        territoryId: territoryId,
        pageNumber: 1,
        pageSize: 10,
        from: now,
        // Cancelados ficam de fora antes da paginação.
        status: 'Scheduled',
      );
  return page.items.where((e) => !e.isCancelled && e.startsAtUtc.isAfter(now)).toList();
});

/// Votações abertas do território, independentes do filtro da tela Governança.
final openVotingsProvider =
    FutureProvider.autoDispose.family<List<Voting>, String>((ref, territoryId) async {
  if (territoryId.isEmpty) return const [];
  final votings =
      await ref.read(governanceRepositoryProvider).listVotings(territoryId, status: 'Open');
  return votings.where((v) => v.status.toLowerCase() == 'open').toList();
});
