import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../../../core/design_system.dart';
import '../../../../core/providers/territory_provider.dart';
import '../../../../l10n/app_localizations.dart';
import '../../../home/presentation/providers/territory_attention_providers.dart';
import '../../data/models/event_item.dart';
import '../providers/territory_events_provider.dart';
import 'create_event_screen.dart';
import 'event_detail_screen.dart';

/// `/events/:eventId`: abre o evento direto (cartões do feed e "Precisa de
/// você"), sem passar pela lista. O evento vem da lista do território, que é
/// a fonte viva do detalhe; se não estiver lá, oferece a agenda.
class EventLinkScreen extends ConsumerWidget {
  const EventLinkScreen({super.key, required this.eventId, this.territoryId, this.initial});

  final String eventId;
  final String? territoryId;

  /// O evento já carregado por quem abriu (busca): mostrado mesmo fora das listas curtas.
  final EventItem? initial;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final tid = territoryId ?? ref.watch(selectedTerritoryIdValueProvider) ?? '';
    if (tid.isEmpty) {
      return ArahPage(title: l10n.events, body: ArahEmptyState(symbol: 'event', title: l10n.chooseTerritory));
    }
    final state = ref.watch(territoryEventsProvider(tid));
    // Os cartões vêm dos próximos eventos (filtrados por data e status); a lista do território
    // começa pelos mais antigos e pode não ter o evento na 1ª página: procura nas duas.
    final upcoming = ref.watch(upcomingEventsProvider(tid));
    for (final item in [...state.items, ...?upcoming.valueOrNull]) {
      if (item.id == eventId) return EventDetailScreen(territoryId: tid, event: item);
    }
    final given = initial;
    if (given != null && given.id == eventId) return EventDetailScreen(territoryId: tid, event: given);
    if (state.isLoading || upcoming.isLoading) {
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
  const EventCreateLinkScreen({super.key, this.territoryId, this.tradeFair = false});

  final String? territoryId;

  /// Vem de Trocas: o formulário abre como feira de trocas.
  final bool tradeFair;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = AppLocalizations.of(context)!;
    final tid = territoryId ?? ref.watch(selectedTerritoryIdValueProvider) ?? '';
    if (tid.isEmpty) {
      return ArahPage(title: l10n.events, body: ArahEmptyState(symbol: 'event', title: l10n.chooseTerritory));
    }
    // Sem a agenda por baixo, ninguém mais segura a lista do território (autoDispose) enquanto o
    // formulário cria o evento: observar aqui a mantém viva até o fim.
    ref.watch(territoryEventsProvider(tid));
    return CreateEventScreen(territoryId: tid, tradeFair: tradeFair);
  }
}
