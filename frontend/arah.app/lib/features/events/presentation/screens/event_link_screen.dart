import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../l10n/app_localizations.dart';
import '../providers/territory_events_provider.dart';
import 'create_event_screen.dart';
import 'event_detail_screen.dart';

/// `/events/:eventId`: abre o evento direto (cartões do feed e "Precisa de
/// você"), sem passar pela lista. O evento vem da lista do território, que é
/// a fonte viva do detalhe; se não estiver lá, oferece a agenda.
class EventLinkScreen extends ConsumerWidget {
  const EventLinkScreen({super.key, required this.eventId, this.territoryId});

  final String eventId;
  final String? territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final tid = territoryId ?? ref.watch(selectedTerritoryIdValueProvider) ?? '';
    if (tid.isEmpty) {
      return ArahPage(title: l10n.events, body: ArahEmptyState(symbol: 'event', title: l10n.chooseTerritory));
    }
    final state = ref.watch(territoryEventsProvider(tid));
    for (final item in state.items) {
      if (item.id == eventId) return EventDetailScreen(territoryId: tid, event: item);
    }
    if (state.isLoading || (state.items.isEmpty && state.error == null)) {
      return ArahPage(title: l10n.events, body: const ArahListSkeleton(itemCount: 3));
    }
    return ArahPage(
      title: l10n.events,
      body: ArahEmptyState(
        key: const ValueKey('event-link-missing'),
        symbol: 'event',
        title: l10n.eventLinkMissing,
        actionLabel: l10n.eventsSeeAgenda,
        onAction: () => context.pushReplacement('/events?territoryId=$tid'),
      ),
    );
  }
}

/// `/events/new`: formulário de evento direto da folha "Criar".
class EventCreateLinkScreen extends ConsumerWidget {
  const EventCreateLinkScreen({super.key, this.territoryId});

  final String? territoryId;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final tid = territoryId ?? ref.watch(selectedTerritoryIdValueProvider) ?? '';
    if (tid.isEmpty) {
      return ArahPage(title: l10n.events, body: ArahEmptyState(symbol: 'event', title: l10n.chooseTerritory));
    }
    return CreateEventScreen(territoryId: tid);
  }
}
